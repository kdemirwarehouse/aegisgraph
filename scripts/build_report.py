"""`docs/RAPOR.md` dosyasından ders raporunun PDF'ini üretir (`docs/AegisGraph_Rapor.pdf`).

    pip install markdown playwright        # sistemdeki Chrome kullanılır
    python scripts/build_report.py

Eksik görseller (ör. henüz çizilmemiş UML PNG'leri) uyarı olarak listelenir.
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

import markdown
from playwright.sync_api import sync_playwright

DOCS = Path(__file__).resolve().parent.parent / "docs"
SRC = DOCS / "RAPOR.md"
OUT = DOCS / "AegisGraph_Rapor.pdf"

CSS = """
@page { size: A4; margin: 22mm 18mm 20mm 18mm; }
body { font-family: 'Times New Roman', 'DejaVu Serif', serif; font-size: 11.5pt;
       line-height: 1.45; color: #111; }
h1 { font-size: 26pt; color: #7a1530; margin: 6pt 0; }
h2 { font-size: 16pt; border-bottom: 2px solid #7a1530; padding-bottom: 3pt;
     margin-top: 18pt; page-break-after: avoid; }
h3 { font-size: 13pt; color: #7a1530; page-break-after: avoid; }
h4 { font-size: 11.5pt; page-break-after: avoid; }
table { border-collapse: collapse; width: 100%; margin: 8pt 0; font-size: 9.5pt; page-break-inside: auto; }
tr { page-break-inside: avoid; }
th { background: #7a1530; color: #fff; text-align: left; padding: 4pt 6pt; }
td { border: 1px solid #c9c9c9; padding: 3pt 6pt; vertical-align: top; }
tr:nth-child(even) td { background: #f7f2f4; }
code { font-family: Consolas, 'DejaVu Sans Mono', monospace; font-size: 9pt; background: #f1f1f1; padding: 0 2pt; }
pre { background: #f6f6f6; border: 1px solid #ddd; padding: 6pt; font-size: 8.5pt; white-space: pre-wrap; }
pre code { background: none; }
img { max-width: 100%; display: block; margin: 8pt auto; page-break-inside: avoid; }
blockquote { border-left: 4px solid #d9a441; background: #fff8e8; margin: 8pt 0; padding: 4pt 10pt; }
em { color: #444; }
.cover { text-align: center; padding-top: 10mm; }
.cover img.logo { width: 40mm; margin: 0 auto 8mm; }
.preface h2 { text-align: center; border: none; }
.preface p:last-child { text-align: right; }
.pagebreak { page-break-after: always; }
a { color: #7a1530; word-break: break-all; }
"""


def main() -> int:
    text = SRC.read_text(encoding="utf-8")
    missing = [m for m in re.findall(r"!\[[^\]]*\]\(([^)]+)\)", text) if not (DOCS / m).exists()]
    for m in missing:
        print(f"UYARI: görsel bulunamadı → docs/{m}", file=sys.stderr)

    body = markdown.markdown(text, extensions=["tables", "fenced_code", "md_in_html", "sane_lists"])
    html = (
        f"<!doctype html><html lang='tr'><head><meta charset='utf-8'><style>{CSS}</style></head>"
        f"<body>{body}</body></html>"
    )
    tmp = DOCS / "_rapor_build.html"
    tmp.write_text(html, encoding="utf-8")
    try:
        with sync_playwright() as pw:
            browser = pw.chromium.launch(channel="chrome", headless=True)
            page = browser.new_page()
            page.goto(tmp.as_uri(), wait_until="load")
            page.pdf(
                path=str(OUT), format="A4", print_background=True, display_header_footer=True,
                header_template="<span></span>",
                footer_template=(
                    "<div style='font-size:8px;width:100%;text-align:center;color:#666'>"
                    "AegisGraph · YMH219 Nesne Tabanlı Programlama · Sayfa <span class='pageNumber'></span>"
                    "/<span class='totalPages'></span></div>"
                ),
                margin={"top": "20mm", "bottom": "18mm", "left": "18mm", "right": "18mm"},
            )
            browser.close()
    finally:
        tmp.unlink(missing_ok=True)
    print(f"Rapor üretildi: {OUT} (eksik görsel: {len(missing)})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
