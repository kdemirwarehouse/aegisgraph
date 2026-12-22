"""Veritabanları arası taşıma aracının testleri (SQLite → SQLite; PostgreSQL ortam değişkeniyle)."""

from __future__ import annotations

import os

import pytest
from sqlalchemy import select

from src.database.db import create_db_engine, init_db, load_table, persist_dataset, session_scope
from src.database.migrate import migrate
from src.database.models import Alert
from src.generator.synthetic_data import generate_dataset


@pytest.fixture(scope="module")
def dolu_kaynak(tmp_path_factory):
    from tests.test_generator import TEST_CONFIG

    root = tmp_path_factory.mktemp("migrate")
    engine = create_db_engine(f"sqlite:///{(root / 'src.db').as_posix()}")
    init_db(engine)
    ds = generate_dataset(TEST_CONFIG)
    persist_dataset(ds, engine)
    with session_scope(engine) as s:
        s.add(Alert(transaction_id=ds.transactions["transaction_id"].iloc[0], risk_score=0.9, reasons=[{"a": 1}]))
    return engine


def test_migrate_kopyalar_ve_dogrular(dolu_kaynak, tmp_path):
    hedef = create_db_engine(f"sqlite:///{(tmp_path / 'dst.db').as_posix()}")
    moved = migrate(dolu_kaynak, hedef, chunk_size=50)
    assert moved["alerts"] == 1
    for tablo, n in moved.items():
        assert len(load_table(tablo, hedef)) == n == len(load_table(tablo, dolu_kaynak))
    with session_scope(hedef) as s:
        assert s.scalars(select(Alert)).one().reasons == [{"a": 1}]


def test_dolu_hedef_reddedilir_replace_ile_yazilir(dolu_kaynak, tmp_path):
    hedef = create_db_engine(f"sqlite:///{(tmp_path / 'dst.db').as_posix()}")
    migrate(dolu_kaynak, hedef)
    with pytest.raises(RuntimeError, match="boş değil"):
        migrate(dolu_kaynak, hedef)
    assert migrate(dolu_kaynak, hedef, replace=True)["alerts"] == 1


@pytest.mark.skipif(not os.environ.get("AEGIS_TEST_POSTGRES_URL"), reason="AEGIS_TEST_POSTGRES_URL tanımlı değil")
def test_postgresql_hedefe_tasima(dolu_kaynak):
    hedef = create_db_engine(os.environ["AEGIS_TEST_POSTGRES_URL"])
    moved = migrate(dolu_kaynak, hedef, replace=True)
    assert moved["alerts"] == 1
    with session_scope(hedef) as s:
        tx_id = load_table("transactions", hedef)["transaction_id"].iloc[1]
        s.add(Alert(transaction_id=tx_id, risk_score=0.5, reasons=[]))
    assert len(load_table("alerts", hedef)) == 2  # dizi taşınan ID'den devam etti
