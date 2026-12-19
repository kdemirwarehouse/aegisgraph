"""Kural tabanlı fraud motoru testleri."""

from __future__ import annotations

import pytest

from config.settings import RuleSettings, Settings
from src.features.pipeline import FEATURE_COLUMNS
from src.rules.engine import RULES, RULES_BY_ID, RuleDecision, RuleEngine


@pytest.fixture
def engine() -> RuleEngine:
    return RuleEngine(Settings())


def _feats(**overrides: float) -> dict[str, float]:
    base = dict.fromkeys(FEATURE_COLUMNS, 0.0)
    base.update(overrides)
    return base


def test_rule_ids_unique_and_weights_valid() -> None:
    assert len({r.rule_id for r in RULES}) == len(RULES)
    assert all(0 < r.weight < 1 for r in RULES)
    assert set(RULES_BY_ID) == {r.rule_id for r in RULES}


def test_benign_transaction_allowed(engine: RuleEngine) -> None:
    res = engine.evaluate(_feats(amount=250.0, amount_to_user_avg_ratio=1.0, receiver_account_age_days=400))
    assert not res.triggered
    assert res.score == 0.0
    assert res.decision is RuleDecision.ALLOW


def test_card_testing_rule(engine: RuleEngine) -> None:
    res = engine.evaluate(_feats(amount=3.0, receiver_is_merchant=1, tx_count_10m=5, receiver_account_age_days=400))
    assert [h.rule_id for h in res.hits] == ["R03"]
    assert res.decision is RuleDecision.REVIEW  # 0.60 ≥ review(0.40) ama < alert(0.70)


def test_account_takeover_combination_blocks(engine: RuleEngine) -> None:
    res = engine.evaluate(
        _feats(amount=45_000, is_new_device_for_account=1, is_foreign_ip=1, amount_to_user_avg_ratio=20,
               receiver_account_age_days=400)
    )
    ids = {h.rule_id for h in res.hits}
    assert {"R01", "R04", "R05"} <= ids
    assert res.score > 0.85
    assert res.decision in {RuleDecision.ALERT, RuleDecision.BLOCK}


def test_critical_rule_alone_forces_alert(engine: RuleEngine) -> None:
    res = engine.evaluate(_feats(amount=100, short_cycle_risk=1.0, receiver_account_age_days=400))
    assert [h.rule_id for h in res.hits] == ["R11"]
    assert res.decision is RuleDecision.ALERT


def test_noisy_or_is_monotonic_and_bounded(engine: RuleEngine) -> None:
    one = engine.evaluate(_feats(device_is_emulator=1, receiver_account_age_days=400))
    two = engine.evaluate(_feats(device_is_emulator=1, shared_device_account_count=4, receiver_account_age_days=400))
    assert 0 < one.score < two.score < 1


def test_nan_features_are_treated_as_zero(engine: RuleEngine) -> None:
    res = engine.evaluate(_feats(amount=float("nan"), tx_count_10m=float("nan"), receiver_account_age_days=400))
    assert res.score == 0.0


def test_thresholds_come_from_settings() -> None:
    strict = Settings(rules=RuleSettings(velocity_max_tx_10m=2))
    assert RuleEngine(strict).evaluate(_feats(tx_count_10m=2, receiver_account_age_days=400)).triggered
    assert not RuleEngine(Settings()).evaluate(_feats(tx_count_10m=2, receiver_account_age_days=400)).triggered


def test_rule_settings_validate_threshold_order() -> None:
    with pytest.raises(ValueError):
        RuleSettings(review_score=0.9, alert_score=0.5)


def test_hit_reason_is_compatible_with_alert_reasons(engine: RuleEngine) -> None:
    res = engine.evaluate(_feats(device_is_emulator=1, receiver_account_age_days=400))
    reason = res.hits[0].to_reason()
    assert {"feature", "value", "shap_value", "family", "description"} <= set(reason)
    assert reason["family"] == "rule"
    assert "R06" in reason["description"]
