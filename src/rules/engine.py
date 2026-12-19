"""Kural tabanlı dolandırıcılık tespit motoru (Rule Engine).

Her kural, işlem anındaki *point-in-time* özellik sözlüğünü (`FeatureExtractor.transform_one` çıktısı)
okuyan saf, deterministik ve açıklanabilir bir koşuldur. Kural eşiklerinin tamamı
`settings.rules` altındadır; kod içine sabit eşik yazılmaz.

Birleştirme: tetiklenen kuralların ağırlıkları *noisy-OR* ile tek bir kural skoruna indirgenir:
`score = 1 - Π(1 - wᵢ)`. Böylece her ek kanıt riski artırır, skor [0, 1] aralığında kalır ve
analist hangi kuralların neden tetiklendiğini birebir görür (Rudin, 2019: yüksek riskli kararlarda
doğası gereği yorumlanabilir model tercihi).
"""

from __future__ import annotations

import math
from collections.abc import Callable, Mapping
from dataclasses import dataclass
from typing import Any

from config.settings import RuleSettings, Settings, get_settings
from src.compat import StrEnum

Features = Mapping[str, float]


class Severity(StrEnum):
    """Kural şiddeti (raporlama ve sıralama için)."""

    MEDIUM = "MEDIUM"
    HIGH = "HIGH"
    CRITICAL = "CRITICAL"


class RuleDecision(StrEnum):
    """Kural motorunun önerdiği aksiyon."""

    ALLOW = "ALLOW"
    REVIEW = "REVIEW"
    ALERT = "ALERT"
    BLOCK = "BLOCK"


DECISION_ORDER: dict[str, int] = {"ALLOW": 0, "REVIEW": 1, "ALERT": 2, "BLOCK": 3}


@dataclass(frozen=True, slots=True)
class Rule:
    """Tek bir tespit kuralı: kimlik, açıklama, ağırlık ve koşul fonksiyonu."""

    rule_id: str
    name: str
    typology: str
    severity: Severity
    weight: float
    description_tr: str
    condition: Callable[[Features, RuleSettings], bool]
    evidence: Callable[[Features], str]


@dataclass(frozen=True, slots=True)
class RuleHit:
    """Bir işlemde tetiklenen kural ve kanıtı."""

    rule_id: str
    name: str
    typology: str
    severity: str
    weight: float
    description_tr: str
    evidence: str

    def to_reason(self) -> dict[str, Any]:
        """Alarm `reasons` listesiyle uyumlu (SHAP gerekçesiyle aynı anahtarlar) sözlük."""
        return {
            "feature": self.rule_id,
            "value": self.weight,
            "shap_value": self.weight,
            "family": "rule",
            "description": f"[{self.rule_id}] {self.description_tr} ({self.evidence})",
        }


@dataclass(frozen=True, slots=True)
class RuleResult:
    """Kural motoru çıktısı."""

    hits: tuple[RuleHit, ...]
    score: float
    decision: RuleDecision

    @property
    def triggered(self) -> bool:
        return bool(self.hits)

    def to_dict(self) -> dict[str, Any]:
        return {
            "score": round(self.score, 6),
            "decision": self.decision.value,
            "hits": [
                {
                    "rule_id": h.rule_id,
                    "name": h.name,
                    "typology": h.typology,
                    "severity": h.severity,
                    "weight": h.weight,
                    "description": h.description_tr,
                    "evidence": h.evidence,
                }
                for h in self.hits
            ],
        }


def _f(feats: Features, key: str) -> float:
    """Özelliği float olarak okur; eksik/NaN değer 0.0 sayılır."""
    value = feats.get(key, 0.0)
    try:
        number = float(value)
    except (TypeError, ValueError):
        return 0.0
    return 0.0 if math.isnan(number) else number


# --------------------------------------------------------------------------- #
# Kural kataloğu
# --------------------------------------------------------------------------- #
RULES: tuple[Rule, ...] = (
    Rule(
        "R01", "Yüksek tutar + yeni cihaz", "ACCOUNT_TAKEOVER", Severity.HIGH, 0.45,
        "Hesap için ilk kez görülen cihazdan yüksek tutarlı transfer",
        lambda f, c: _f(f, "is_new_device_for_account") >= 1 and _f(f, "amount") >= c.high_value_amount_try,
        lambda f: f"tutar={_f(f, 'amount'):,.0f} TRY, yeni cihaz",
    ),
    Rule(
        "R02", "İşlem hızı patlaması", "VELOCITY", Severity.MEDIUM, 0.40,
        "Son 10 dakikada olağandışı sayıda işlem",
        lambda f, c: _f(f, "tx_count_10m") >= c.velocity_max_tx_10m,
        lambda f: f"10 dk işlem sayısı={_f(f, 'tx_count_10m'):.0f}",
    ),
    Rule(
        "R03", "Kart deneme (card testing)", "CARD_TESTING", Severity.HIGH, 0.60,
        "Üye işyerine art arda mikro tutarlı denemeler",
        lambda f, c: (
            _f(f, "receiver_is_merchant") >= 1
            and _f(f, "amount") <= c.micro_amount_try
            and _f(f, "tx_count_10m") >= c.card_testing_min_burst
        ),
        lambda f: f"tutar={_f(f, 'amount'):.2f} TRY, 10 dk={_f(f, 'tx_count_10m'):.0f} işlem",
    ),
    Rule(
        "R04", "Tutar sapması", "ACCOUNT_TAKEOVER", Severity.MEDIUM, 0.25,
        "İşlem tutarı hesabın tipik tutarının kat kat üzerinde",
        lambda f, c: (
            _f(f, "amount_to_user_avg_ratio") >= c.deviation_ratio and _f(f, "amount") >= c.deviation_min_amount_try
        ),
        lambda f: f"ortalamanın {_f(f, 'amount_to_user_avg_ratio'):.1f} katı",
    ),
    Rule(
        "R05", "Yabancı IP + yeni cihaz", "ACCOUNT_TAKEOVER", Severity.CRITICAL, 0.65,
        "Yurt dışı IP adresinden, hesapta ilk kez görülen cihazla işlem",
        lambda f, c: _f(f, "is_foreign_ip") >= 1 and _f(f, "is_new_device_for_account") >= 1,
        lambda f: "yabancı IP, yeni cihaz",
    ),
    Rule(
        "R06", "Emülatör cihaz", "ACCOUNT_TAKEOVER", Severity.MEDIUM, 0.40,
        "İşlem emülatör olarak işaretli bir cihazdan geldi",
        lambda f, c: _f(f, "device_is_emulator") >= 1,
        lambda f: "device_is_emulator=1",
    ),
    Rule(
        "R07", "Yeni ve düşük KYC'li alıcı", "MONEY_MULE", Severity.MEDIUM, 0.30,
        "Yeni açılmış, düşük KYC seviyeli bir kişi hesabına yüksek tutarlı transfer",
        lambda f, c: (
            _f(f, "receiver_account_age_days") <= c.new_receiver_max_age_days
            and _f(f, "receiver_kyc_level") <= 1
            and _f(f, "receiver_is_merchant") < 1
            and _f(f, "amount") >= c.new_receiver_min_amount_try
        ),
        lambda f: f"alıcı yaşı={_f(f, 'receiver_account_age_days'):.1f} gün, KYC={_f(f, 'receiver_kyc_level'):.0f}",
    ),
    Rule(
        "R08", "Ortak cihaz ağı", "FRAUD_RING", Severity.HIGH, 0.35,
        "Aynı cihaz birden çok hesapta kullanılıyor",
        lambda f, c: _f(f, "shared_device_account_count") >= c.shared_device_min_accounts,
        lambda f: f"cihazı kullanan hesap sayısı={_f(f, 'shared_device_account_count'):.0f}",
    ),
    Rule(
        "R10", "Katır hesap fan-in", "MONEY_MULE", Severity.HIGH, 0.60,
        "Üye işyeri olmayan alıcıya 24 saatte çok sayıda farklı hesaptan para geliyor",
        lambda f, c: _f(f, "receiver_is_merchant") < 1 and _f(f, "receiver_unique_senders_24h") >= c.mule_min_fan_in,
        lambda f: f"24 sa farklı gönderici={_f(f, 'receiver_unique_senders_24h'):.0f}",
    ),
    Rule(
        "R11", "Dairesel para akışı", "FRAUD_RING", Severity.CRITICAL, 0.70,
        "Para, kısa sürede gönderene geri dönen bir döngü oluşturuyor",
        lambda f, c: _f(f, "short_cycle_risk") > 0 or _f(f, "has_reciprocal_flow") >= 1,
        lambda f: f"döngü riski={_f(f, 'short_cycle_risk'):.2f}, karşılıklı akış={_f(f, 'has_reciprocal_flow'):.0f}",
    ),
    Rule(
        "R13", "Katır hub çıkışı (cash-out)", "MONEY_MULE", Severity.HIGH, 0.50,
        "Çok kaynaktan para toplamış, çıkışı girişinden az olan hub hesaptan transfer",
        lambda f, c: (
            _f(f, "sender_in_degree") >= c.hub_min_in_degree and _f(f, "sender_in_out_ratio") >= c.hub_in_out_ratio
        ),
        lambda f: f"giriş/çıkış={_f(f, 'sender_in_out_ratio'):.1f}, gelen bağlantı={_f(f, 'sender_in_degree'):.0f}",
    ),
    Rule(
        "R12", "Gece yüksek tutar", "ACCOUNT_TAKEOVER", Severity.MEDIUM, 0.25,
        "Gece saatlerinde (01:00-05:00) yüksek tutarlı transfer",
        lambda f, c: _f(f, "is_night_tx") >= 1 and _f(f, "amount") >= c.high_value_amount_try,
        lambda f: f"saat={_f(f, 'hour'):.0f}, tutar={_f(f, 'amount'):,.0f} TRY",
    ),
)

RULES_BY_ID: dict[str, Rule] = {r.rule_id: r for r in RULES}


class RuleEngine:
    """Kural kataloğunu bir özellik sözlüğüne uygular ve noisy-OR skoru üretir."""

    def __init__(self, settings: Settings | None = None, rules: tuple[Rule, ...] = RULES) -> None:
        self.cfg: RuleSettings = (settings or get_settings()).rules
        self.rules = rules

    def decide(self, score: float, hits: tuple[RuleHit, ...]) -> RuleDecision:
        """Skor eşikleri; CRITICAL kural tek başına en az ALERT üretir."""
        if score >= self.cfg.block_score:
            return RuleDecision.BLOCK
        if score >= self.cfg.alert_score or any(h.severity == Severity.CRITICAL for h in hits):
            return RuleDecision.ALERT
        if score >= self.cfg.review_score:
            return RuleDecision.REVIEW
        return RuleDecision.ALLOW

    def evaluate(self, features: Features) -> RuleResult:
        hits = tuple(
            RuleHit(r.rule_id, r.name, r.typology, r.severity.value, r.weight, r.description_tr, r.evidence(features))
            for r in self.rules
            if r.condition(features, self.cfg)
        )
        survive = 1.0
        for h in hits:
            survive *= 1.0 - h.weight
        score = 1.0 - survive
        return RuleResult(hits=hits, score=score, decision=self.decide(score, hits))
