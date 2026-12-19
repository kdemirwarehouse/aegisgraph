"""AegisGraph Windows başlatıcısı (PyInstaller giriş noktası).

- Paketlenmiş örnek veritabanını ilk açılışta `%LOCALAPPDATA%\\AegisGraph` altına kopyalar (yazılabilir konum).
- FastAPI + SSE + SOC Dashboard sunucusunu yerel porta açar ve varsayılan tarayıcıda dashboard'u gösterir.
- `--no-browser` ile tarayıcı açılmaz (C# Windows Forms istemcisi API'yi doğrudan tüketir).
"""

from __future__ import annotations

import argparse
import os
import shutil
import sys
import threading
import time
import webbrowser
from pathlib import Path


def _bundle_root() -> Path:
    return Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parents[1]))


def _prepare_user_data() -> Path:
    base = Path(os.environ.get("LOCALAPPDATA", Path.home())) / "AegisGraph"
    base.mkdir(parents=True, exist_ok=True)
    target = base / "aegisgraph.db"
    bundled = _bundle_root() / "data" / "aegisgraph.db"
    if not target.exists() and bundled.exists():
        shutil.copy2(bundled, target)
    return target


def main() -> int:
    parser = argparse.ArgumentParser(description="AegisGraph sunucusu")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8000)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()

    os.environ.setdefault("AEGIS_DATABASE__PATH", str(_prepare_user_data()))

    import uvicorn

    from src.api.main import app

    if not args.no_browser:
        threading.Thread(
            target=lambda: (time.sleep(4), webbrowser.open(f"http://{args.host}:{args.port}/dashboard")),
            daemon=True,
        ).start()
    print(f"AegisGraph çalışıyor: http://{args.host}:{args.port}/dashboard  (kapatmak için Ctrl+C)")
    uvicorn.run(app, host=args.host, port=args.port, log_level="info")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
