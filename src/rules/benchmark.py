"""Kural motoru benchmark'ı: kural-only vs ML vs hibrit (zaman bazlı train/val/test).

    python -m src.rules.benchmark          # artifacts/rules_report.{json,md} üretir

Eşikler `settings.rules` altındadır ve **validasyon** bölmesine bakılarak ayarlanır; test bölmesi yalnızca
raporlanır (model eğitimiyle aynı dürüst değerlendirme disiplini).
"""

from __future__ import annotations

import argparse
import json
import logging
from typing import Any

import lightgbm as lgb
import numpy as np

from config.settings import Settings, get_settings
from src.features.pipeline import FEATURE_COLUMNS, FeatureExtractor
from src.models.train import SCENARIOS, DataSplit, temporal_split
from src.rules.engine import DECISION_ORDER, RULES, RuleEngine

logger = logging.getLogger(__name__)


def _prf(y: np.ndarray, pred: np.ndarray) -> dict[str, float]:
    tp = int(((pred == 1) & (y == 1)).sum())
    fp = int(((pred == 1) & (y == 0)).sum())
    pos, neg = int((y == 1).sum()), int((y == 0).sum())
    return {
        "flagged": int(pred.sum()),
        "tp": tp,
        "fp": fp,
        "recall": tp / pos if pos else float("nan"),
        "precision": tp / (tp + fp) if tp + fp else float("nan"),
        "fpr": fp / neg if neg else float("nan"),
    }


def evaluate_rules(split: DataSplit, engine: RuleEngine) -> dict[str, Any]:
    """Bir bölmede kural bazında ve birleşik karar bazında metrikleri hesaplar."""
    y = split.y
    hits_by_rule = {r.rule_id: np.zeros(len(y), dtype=int) for r in RULES}
    scores = np.zeros(len(y))
    decisions = np.zeros(len(y), dtype=int)
    for i, feats in enumerate(split.X.to_dict("records")):
        res = engine.evaluate(feats)
        scores[i] = res.score
        decisions[i] = DECISION_ORDER[res.decision.value]
        for h in res.hits:
            hits_by_rule[h.rule_id][i] = 1

    per_rule = {
        r.rule_id: {"name": r.name, "typology": r.typology, **_prf(y, hits_by_rule[r.rule_id])} for r in RULES
    }
    alert_pred = (decisions >= DECISION_ORDER["ALERT"]).astype(int)
    review_pred = (decisions >= DECISION_ORDER["REVIEW"]).astype(int)
    scen = split.meta["fraud_scenario"].to_numpy()
    by_scenario = {
        s: {"n": int((scen == s).sum()), "recall_at_alert": float(alert_pred[scen == s].mean())}
        for s in SCENARIOS
        if (scen == s).any()
    }
    return {
        "n": len(y),
        "n_fraud": int(y.sum()),
        "per_rule": per_rule,
        "combined_alert": _prf(y, alert_pred),
        "combined_review": _prf(y, review_pred),
        "recall_by_scenario": by_scenario,
        "scores": scores,
        "alert_pred": alert_pred,
    }


def run(settings: Settings | None = None) -> dict[str, Any]:
    from src.database.db import get_engine, load_table

    settings = settings or get_settings()
    db = get_engine()
    accounts, devices, transactions = (load_table(t, db) for t in ("accounts", "devices", "transactions"))
    features = FeatureExtractor(accounts, devices, settings.features).fit_transform(transactions)
    splits = temporal_split(
        features, transactions, start=settings.generator.start_date,
        train_days=settings.model.train_days, val_days=settings.model.val_days,
    )
    engine = RuleEngine(settings)
    booster = lgb.Booster(model_file=str(settings.model.artifacts_dir / "model.txt"))
    alert_thr = settings.FRAUD_THRESHOLD

    report: dict[str, Any] = {"thresholds": settings.rules.model_dump(), "splits": {}}
    for name in ("val", "test"):
        split = splits[name]
        rules = evaluate_rules(split, engine)
        ml_scores = booster.predict(split.X[list(FEATURE_COLUMNS)])
        ml_pred = (ml_scores >= alert_thr).astype(int)
        hybrid_pred = np.maximum(ml_pred, rules["alert_pred"])
        scen = split.meta["fraud_scenario"].to_numpy()
        report["splits"][name] = {
            "n": rules["n"],
            "n_fraud": rules["n_fraud"],
            "rules": {k: v for k, v in rules.items() if k not in {"scores", "alert_pred"}},
            "ml": {
                "alert": _prf(split.y, ml_pred),
                "recall_by_scenario": {
                    s: float(ml_pred[scen == s].mean()) for s in SCENARIOS if (scen == s).any()
                },
            },
            "hybrid": {
                "alert": _prf(split.y, hybrid_pred),
                "recall_by_scenario": {
                    s: float(hybrid_pred[scen == s].mean()) for s in SCENARIOS if (scen == s).any()
                },
            },
        }
    return report


def to_markdown(report: dict[str, Any]) -> str:
    def pct(x: float) -> str:
        return "—" if x != x else f"{100 * x:.1f}%"

    lines = ["# Kural Motoru Benchmark Raporu", ""]
    for name, sp in report["splits"].items():
        lines += [f"## {name.upper()} bölmesi — {sp['n']} işlem, {sp['n_fraud']} fraud", ""]
        lines += ["| Katman | Recall | Precision | FPR | Bayraklanan |", "|---|---:|---:|---:|---:|"]
        for label, m in (
            ("Yalnızca kurallar (≥ALERT)", sp["rules"]["combined_alert"]),
            ("Yalnızca ML (≥0.70)", sp["ml"]["alert"]),
            ("Hibrit (kural ∪ ML)", sp["hybrid"]["alert"]),
        ):
            lines.append(
                f"| {label} | {pct(m['recall'])} | {pct(m['precision'])} | {pct(m['fpr'])} | {m['flagged']} |"
            )
        lines += ["", "| Kural | Ad | Tetik | Recall | Precision |", "|---|---|---:|---:|---:|"]
        for rid, m in sp["rules"]["per_rule"].items():
            lines.append(f"| {rid} | {m['name']} | {m['flagged']} | {pct(m['recall'])} | {pct(m['precision'])} |")
        lines += ["", "| Senaryo | Kurallar | ML | Hibrit |", "|---|---:|---:|---:|"]
        for s, m in sp["rules"]["recall_by_scenario"].items():
            lines.append(
                f"| {s} (n={m['n']}) | {pct(m['recall_at_alert'])} | "
                f"{pct(sp['ml']['recall_by_scenario'][s])} | {pct(sp['hybrid']['recall_by_scenario'][s])} |"
            )
        lines.append("")
    return "\n".join(lines)


def main(argv: list[str] | None = None) -> int:
    argparse.ArgumentParser(description="Kural motoru benchmark").parse_args(argv)
    settings = get_settings()
    logging.basicConfig(level=settings.log_level, format="%(asctime)s %(levelname)s %(name)s | %(message)s")
    report = run(settings)
    out = settings.model.artifacts_dir
    (out / "rules_report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    md = to_markdown(report)
    (out / "rules_report.md").write_text(md, encoding="utf-8")
    print(md)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
