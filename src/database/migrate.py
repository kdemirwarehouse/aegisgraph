"""Veritabanları arası veri taşıma (ör. SQLite → PostgreSQL).

Mevcut kayıtlar birebir kopyalanır (ID'ler dahil); kaynak veritabanına yazılmaz. Şema
`Base.metadata` üzerinden hedefte eksik tablolar için oluşturulur, hedefte veri varsa
`--replace` verilmedikçe işlem reddedilir. Sonunda satır sayıları doğrulanır ve PostgreSQL'de
otomatik artan kimlik dizileri (`alerts`, `investigations`) taşınan en büyük ID'ye ayarlanır.

Kullanım:
    python -m src.database.migrate --target postgresql+psycopg://user:pass@host:5432/aegis
Kaynak verilmezse `settings.database.path` altındaki SQLite dosyası kullanılır.
"""

from __future__ import annotations

import argparse
import logging
from typing import Any

from sqlalchemy import Engine, func, insert, select, text

from config.settings import get_settings
from src.database.db import create_db_engine, init_db
from src.database.models import Base

logger = logging.getLogger(__name__)

# FK bağımlılık sırası: ebeveynler önce, çocuklar sonra
MIGRATION_ORDER: tuple[str, ...] = (
    "accounts",
    "devices",
    "account_devices",
    "transactions",
    "alerts",
    "investigations",
)
# Otomatik artan birincil anahtar taşıyan tablolar → sütun
SEQUENCE_COLUMNS: dict[str, str] = {"alerts": "alert_id", "investigations": "investigation_id"}


def _table_order() -> list[str]:
    """Bilinen sıra + (varsa) katalogdaki diğer tablolar, FK sırasına uygun."""
    known = [name for name in MIGRATION_ORDER if name in Base.metadata.tables]
    extra = [t.name for t in Base.metadata.sorted_tables if t.name not in known]
    return known + extra


def _count(engine: Engine, table: str) -> int:
    with engine.connect() as conn:
        return int(conn.execute(select(func.count()).select_from(Base.metadata.tables[table])).scalar_one())


def _reset_sequences(engine: Engine) -> None:
    """PostgreSQL'de ID dizilerini taşınan en büyük değerden devam ettirir."""
    if engine.dialect.name != "postgresql":
        return
    with engine.begin() as conn:
        for table, column in SEQUENCE_COLUMNS.items():
            conn.execute(
                text(
                    f"SELECT setval(pg_get_serial_sequence('{table}', '{column}'), "
                    f"COALESCE((SELECT MAX({column}) FROM {table}), 0) + 1, false)"
                )
            )


def migrate(
    source: Engine, target: Engine, *, chunk_size: int = 10_000, replace: bool = False
) -> dict[str, int]:
    """`source` içindeki tüm tabloları `target`a kopyalar; tablo başına taşınan satır sayısını döner."""
    init_db(target)
    tables = _table_order()
    if replace:
        with target.begin() as conn:
            for name in reversed(tables):
                conn.execute(Base.metadata.tables[name].delete())
    else:
        dolu = [name for name in tables if _count(target, name) > 0]
        if dolu:
            raise RuntimeError(f"Hedef veritabanı boş değil ({', '.join(dolu)}); üzerine yazmak için --replace verin")

    moved: dict[str, int] = {}
    with source.connect() as src, target.begin() as dst:
        for name in tables:
            table = Base.metadata.tables[name]
            total = 0
            result = src.execute(select(table).order_by(*table.primary_key.columns)).mappings()
            while chunk := result.fetchmany(chunk_size):
                rows: list[dict[str, Any]] = [dict(r) for r in chunk]
                dst.execute(insert(table), rows)
                total += len(rows)
            moved[name] = total
            logger.info("%s: %d satır taşındı", name, total)

    _reset_sequences(target)

    for name, n in moved.items():
        hedef = _count(target, name)
        if hedef != n:
            raise RuntimeError(f"Doğrulama başarısız: {name} kaynak={n} hedef={hedef}")
    return moved


def main() -> None:
    parser = argparse.ArgumentParser(description="SQLite → PostgreSQL veri taşıma")
    parser.add_argument("--source", help="Kaynak URL (varsayılan: yerel SQLite dosyası)")
    parser.add_argument("--target", required=True, help="Hedef URL, ör. postgresql+psycopg://...")
    parser.add_argument("--chunk-size", type=int, default=10_000)
    parser.add_argument("--replace", action="store_true", help="Hedefteki mevcut verileri silip yeniden yükle")
    args = parser.parse_args()

    logging.basicConfig(level=logging.INFO, format="%(message)s")
    source_url = args.source or f"sqlite:///{get_settings().database.path.resolve().as_posix()}"
    moved = migrate(
        create_db_engine(source_url),
        create_db_engine(args.target),
        chunk_size=args.chunk_size,
        replace=args.replace,
    )
    print("Taşıma tamamlandı ve doğrulandı:")
    for name, n in moved.items():
        print(f"  {name:<18}{n:>10,}")


if __name__ == "__main__":
    main()
