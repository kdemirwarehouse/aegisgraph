"""PDF rapor çıktıları testleri."""

from __future__ import annotations

from src.reports.pdf import build_alert_report_pdf, build_summary_report_pdf

ALERT = {
    "alert_id": 7,
    "transaction_id": "TX-00000042",
    "status": "OPEN",
    "sender_account_id": "ACC-000001",
    "receiver_account_id": "ACC-000002",
    "sender_masked_iban": "TR** **** **** **** **** **12 34",
    "receiver_masked_iban": "TR** **** **** **** **** **56 78",
    "amount": 45_000.0,
    "currency": "TRY",
    "channel": "INTERNET_BANKING",
    "risk_score": 0.93,
    "ml_score": 0.91,
    "graph_score": 0.4,
    "reasons": [
        {"feature": "amount", "shap_value": 2.1, "family": "tabular", "description": "Tutar çok yüksek (45.000 TRY)"},
        {"feature": "R05", "shap_value": 0.65, "family": "rule", "description": "[R05] Yabancı IP + yeni cihaz"},
    ],
}
INVESTIGATION = {
    "suspected_typology": "ACCOUNT_TAKEOVER",
    "confidence_score": 0.9,
    "recommended_action": "FREEZE_ACCOUNT",
    "executive_summary_tr": "Şüpheli hesap ele geçirme: ilk kez görülen cihaz ve yabancı IP. İğdır, çığ, şüphe.",
    "evidence_chain": ["TX-00000042 yabancı IP'den", "Cihaz DEV-9 ilk kez görüldü"],
}


def test_alert_report_is_valid_pdf_with_turkish_text() -> None:
    pdf = build_alert_report_pdf(ALERT, INVESTIGATION)
    assert pdf.startswith(b"%PDF")
    assert len(pdf) > 3_000


def test_alert_report_without_investigation_or_reasons() -> None:
    pdf = build_alert_report_pdf({**ALERT, "reasons": []}, None)
    assert pdf.startswith(b"%PDF")


def test_summary_report_handles_empty_and_filled_lists() -> None:
    assert build_summary_report_pdf([]).startswith(b"%PDF")
    assert build_summary_report_pdf([ALERT, {**ALERT, "alert_id": 8, "status": "CLOSED"}]).startswith(b"%PDF")
