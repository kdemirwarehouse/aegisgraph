"""PDF çıktıları: tekil alarm (SAR) raporu ve yönetici özet raporu.

ReportLab + paketlenmiş DejaVu Sans fontu kullanır (Türkçe karakter desteği, sistem fontundan bağımsız).
IBAN'lar çağıran katmanda zaten maskelidir; bu modül ham IBAN görmez.
"""

from __future__ import annotations

import io
from collections import Counter
from collections.abc import Mapping, Sequence
from datetime import datetime
from pathlib import Path
from typing import Any
from xml.sax.saxutils import escape

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph, SimpleDocTemplate, Spacer, Table, TableStyle

from src.compat import UTC

FONT_DIR = Path(__file__).parent / "fonts"
_REGULAR, _BOLD = "DejaVuSans", "DejaVuSans-Bold"
_ACCENT = colors.HexColor("#9b1c3b")
_fonts_ready = False


def _register_fonts() -> None:
    global _fonts_ready
    if _fonts_ready:
        return
    pdfmetrics.registerFont(TTFont(_REGULAR, str(FONT_DIR / "DejaVuSans.ttf")))
    pdfmetrics.registerFont(TTFont(_BOLD, str(FONT_DIR / "DejaVuSans-Bold.ttf")))
    pdfmetrics.registerFontFamily(_REGULAR, normal=_REGULAR, bold=_BOLD)
    _fonts_ready = True


def _styles() -> dict[str, ParagraphStyle]:
    _register_fonts()
    base = getSampleStyleSheet()
    return {
        "title": ParagraphStyle("t", parent=base["Title"], fontName=_BOLD, fontSize=18, textColor=_ACCENT),
        "h2": ParagraphStyle("h2", parent=base["Heading2"], fontName=_BOLD, fontSize=12, textColor=_ACCENT,
                             spaceBefore=10, spaceAfter=4),
        "body": ParagraphStyle("b", parent=base["BodyText"], fontName=_REGULAR, fontSize=9, leading=12.5),
        "small": ParagraphStyle("s", parent=base["BodyText"], fontName=_REGULAR, fontSize=7.5, leading=10,
                                textColor=colors.HexColor("#555555")),
        "cell": ParagraphStyle("c", parent=base["BodyText"], fontName=_REGULAR, fontSize=8, leading=10),
    }


def _p(text: object, style: ParagraphStyle) -> Paragraph:
    return Paragraph(escape(str(text)), style)


def _table(rows: Sequence[Sequence[Any]], widths: Sequence[float], *, header: bool = True) -> Table:
    table = Table(rows, colWidths=list(widths), repeatRows=1 if header else 0)
    style = [
        ("FONTNAME", (0, 0), (-1, -1), _REGULAR),
        ("FONTSIZE", (0, 0), (-1, -1), 8),
        ("GRID", (0, 0), (-1, -1), 0.4, colors.HexColor("#c9c9c9")),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.HexColor("#f6f1f3")]),
    ]
    if header:
        style += [("BACKGROUND", (0, 0), (-1, 0), _ACCENT), ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
                  ("FONTNAME", (0, 0), (-1, 0), _BOLD)]
    table.setStyle(TableStyle(style))
    return table


def _footer(canvas: Any, doc: Any) -> None:
    canvas.saveState()
    canvas.setFont(_REGULAR, 7)
    canvas.setFillColor(colors.HexColor("#777777"))
    canvas.drawString(2 * cm, 1.2 * cm, "AegisGraph · Kural tabanlı + hibrit fraud tespiti · İnsan onayı zorunludur")
    canvas.drawRightString(A4[0] - 2 * cm, 1.2 * cm, f"Sayfa {doc.page}")
    canvas.restoreState()


def _now() -> str:
    return datetime.now(UTC).strftime("%d.%m.%Y %H:%M UTC")


def build_alert_report_pdf(alert: Mapping[str, Any], investigation: Mapping[str, Any] | None = None) -> bytes:
    """Tek alarm için SAR (şüpheli işlem) formatında Türkçe PDF üretir."""
    st = _styles()
    buf = io.BytesIO()
    doc = SimpleDocTemplate(buf, pagesize=A4, leftMargin=2 * cm, rightMargin=2 * cm, topMargin=1.8 * cm,
                            bottomMargin=2 * cm, title=f"Alarm #{alert.get('alert_id')} Raporu", author="AegisGraph")
    story: list[Any] = [
        _p(f"Alarm Raporu #{alert.get('alert_id')}", st["title"]),
        _p(f"Oluşturulma: {_now()} · İşlem: {alert.get('transaction_id')} · Durum: {alert.get('status')}", st["small"]),
        Spacer(1, 6),
        _p("1. İşlem Özeti", st["h2"]),
        _table(
            [
                ["Alan", "Değer"],
                ["Gönderen", f"{alert.get('sender_account_id')} ({alert.get('sender_masked_iban')})"],
                ["Alıcı", f"{alert.get('receiver_account_id')} ({alert.get('receiver_masked_iban')})"],
                ["Tutar", f"{alert.get('amount', 0):,.2f} {alert.get('currency')}"],
                ["Kanal", alert.get("channel")],
                ["Risk skoru", f"{alert.get('risk_score', 0):.3f}"],
                ["ML skoru / Graf payı", f"{alert.get('ml_score') or 0:.3f} / {alert.get('graph_score') or 0:.2f}"],
            ],
            [4.5 * cm, 12.5 * cm],
        ),
        _p("2. Tetiklenen Kurallar ve Risk Gerekçeleri", st["h2"]),
    ]
    reasons = list(alert.get("reasons") or [])
    if reasons:
        story.append(_table(
            [["Tür", "Gerekçe", "Etki"]]
            + [[
                {"rule": "KURAL", "graph": "GRAF"}.get(r.get("family"), "DAVRANIŞ"),
                _p(r.get("description") or r.get("feature"), st["cell"]),
                f"{float(r.get('shap_value') or 0):+.2f}",
            ] for r in reasons],
            [2.2 * cm, 12.8 * cm, 2 * cm],
        ))
    else:
        story.append(_p("Gerekçe kaydı bulunamadı.", st["body"]))

    story.append(_p("3. Otonom Soruşturma Özeti (MASAK/SAR)", st["h2"]))
    if investigation:
        story += [
            _p(f"Şüpheli tipoloji: {investigation.get('suspected_typology')} · "
               f"güven: {float(investigation.get('confidence_score') or 0):.2f} · "
               f"önerilen aksiyon: {investigation.get('recommended_action')}", st["body"]),
            Spacer(1, 4),
            _p(investigation.get("executive_summary_tr") or "", st["body"]),
        ]
        chain = list(investigation.get("evidence_chain") or [])
        if chain:
            story.append(_p("Kanıt zinciri", st["h2"]))
            story.append(_table(
                [["#", "Kanıt"]] + [[i + 1, _p(c, st["cell"])] for i, c in enumerate(chain)],
                [1 * cm, 16 * cm],
            ))
    else:
        story.append(_p("Bu alarm için kayıtlı soruşturma raporu yok.", st["body"]))

    story += [Spacer(1, 10), _p("Bu rapor karar destek amaçlıdır; nihai karar analist onayı gerektirir "
                                "(Human-in-the-Loop).", st["small"])]
    doc.build(story, onFirstPage=_footer, onLaterPages=_footer)
    return buf.getvalue()


def build_summary_report_pdf(alerts: Sequence[Mapping[str, Any]], *, rule_mode: str = "hybrid") -> bytes:
    """Alarm listesi için yönetici özet PDF'i (durum/kural dağılımı + son alarmlar tablosu)."""
    st = _styles()
    buf = io.BytesIO()
    doc = SimpleDocTemplate(buf, pagesize=A4, leftMargin=2 * cm, rightMargin=2 * cm, topMargin=1.8 * cm,
                            bottomMargin=2 * cm, title="AegisGraph Özet Rapor", author="AegisGraph")
    by_status = Counter(str(a.get("status")) for a in alerts)
    rule_counter: Counter[str] = Counter()
    for a in alerts:
        for r in a.get("reasons") or []:
            if r.get("family") == "rule":
                rule_counter[str(r.get("feature"))] += 1
    total_amount = sum(float(a.get("amount") or 0) for a in alerts)

    story: list[Any] = [
        _p("AegisGraph Özet Raporu", st["title"]),
        _p(f"Oluşturulma: {_now()} · Karar modu: {rule_mode}", st["small"]),
        _p("1. Genel Durum", st["h2"]),
        _table(
            [["Gösterge", "Değer"], ["Toplam alarm", len(alerts)], ["Riskli toplam tutar", f"{total_amount:,.2f} TRY"]]
            + [[f"Durum: {k}", v] for k, v in sorted(by_status.items())],
            [8 * cm, 9 * cm],
        ),
        _p("2. Kural Tetik Dağılımı", st["h2"]),
    ]
    if rule_counter:
        story.append(_table([["Kural", "Alarm sayısı"]] + [[k, v] for k, v in rule_counter.most_common()],
                            [8 * cm, 9 * cm]))
    else:
        story.append(_p("Alarmlarda kural gerekçesi bulunmuyor.", st["body"]))
    story.append(_p("3. Son Alarmlar", st["h2"]))
    rows: list[list[Any]] = [["ID", "İşlem", "Tutar", "Risk", "Durum"]]
    rows += [[a.get("alert_id"), a.get("transaction_id"), f"{float(a.get('amount') or 0):,.2f}",
              f"{float(a.get('risk_score') or 0):.2f}", a.get("status")] for a in list(alerts)[:40]]
    story.append(_table(rows, [1.5 * cm, 3.5 * cm, 4 * cm, 2.5 * cm, 5.5 * cm]))
    doc.build(story, onFirstPage=_footer, onLaterPages=_footer)
    return buf.getvalue()
