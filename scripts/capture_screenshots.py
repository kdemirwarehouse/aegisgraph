"""Çalışan AegisGraph sunucusundan README/rapor için ekran görüntüleri alır.

    python -m src.api.main --port 8765            # ayrı terminalde
    python scripts/capture_screenshots.py --base http://127.0.0.1:8765

Gereksinim: `pip install playwright` (sistemde kurulu Chrome kullanılır, ek tarayıcı indirilmez).
"""

from __future__ import annotations

import argparse
import time
from pathlib import Path

from playwright.sync_api import Page, sync_playwright

OUT = Path(__file__).resolve().parent.parent / "docs" / "assets" / "screens"


def _run_scenarios(page: Page) -> None:
    for scenario in ("NORMAL", "FRAUD_RING", "ACCOUNT_TAKEOVER", "CARD_TESTING"):
        page.click(f'button[data-scenario="{scenario}"]')
        time.sleep(4)
    time.sleep(6)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="http://127.0.0.1:8765")
    parser.add_argument("--channel", default="chrome", help="Playwright tarayıcı kanalı (chrome / msedge)")
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)

    with sync_playwright() as pw:
        browser = pw.chromium.launch(channel=args.channel, headless=True)
        page = browser.new_page(viewport={"width": 1600, "height": 960}, device_scale_factor=1)
        page.goto(f"{args.base}/dashboard", wait_until="networkidle")
        _run_scenarios(page)
        page.screenshot(path=str(OUT / "01_dashboard_genel.png"))

        # Alarm seç → SHAP + kural gerekçeleri, ağ grafiği
        page.click('button[data-filter="alerts"]')
        time.sleep(1)
        first_alert = page.locator("#stream-list > *").first
        first_alert.click()
        time.sleep(3)
        page.screenshot(path=str(OUT / "02_alarm_detay_kural_ve_shap.png"))

        # Otonom ajan raporu
        if page.locator("#btn-run-agent").is_enabled():
            page.click("#btn-run-agent")
            time.sleep(4)
        page.screenshot(path=str(OUT / "03_otonom_sorusturma.png"))

        swagger = browser.new_page(viewport={"width": 1400, "height": 1000})
        swagger.goto(f"{args.base}/docs", wait_until="networkidle")
        time.sleep(2)
        swagger.screenshot(path=str(OUT / "04_api_swagger.png"))
        browser.close()
    print(f"Ekran görüntüleri: {OUT}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
