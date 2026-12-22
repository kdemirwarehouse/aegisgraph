---
title: AegisGraph
emoji: 🛡️
colorFrom: red
colorTo: gray
sdk: gradio
sdk_version: "5.23.1"
python_version: "3.11"
app_file: app.py
pinned: false
---

# 🛡️ AegisGraph — Kural Tabanlı Dolandırıcılık (Fraud) Tespit Sistemi

**YMH219 Nesne Tabanlı Programlama — Dönem Sonu Projesi.** Açıklanabilir bir **kural motoru** çekirdeğine, isteğe bağlı olarak makine öğrenmesi (LightGBM + SHAP) ve graf analizi katmanı ekleyen, gerçek zamanlı bir bankacılık dolandırıcılık tespit sistemi.

[![Live Demo](https://img.shields.io/badge/%F0%9F%A4%97%20Live%20Demo-Hugging%20Face%20Spaces-yellow)](https://huggingface.co/spaces/kdemirwarehouse/aegisgraph)
![Python](https://img.shields.io/badge/python-3.11-blue)
![Rules](https://img.shields.io/badge/kural%20motoru-12%20kural-9b1c3b)
![LightGBM](https://img.shields.io/badge/model-LightGBM%20%2B%20SHAP-green)
![FastAPI](https://img.shields.io/badge/API-FastAPI%20%2B%20SSE-009688)
[![CI](https://github.com/kdemirwarehouse/aegisgraph/actions/workflows/ci.yml/badge.svg)](https://github.com/kdemirwarehouse/aegisgraph/actions/workflows/ci.yml)
![License](https://img.shields.io/badge/license-MIT-lightgrey)

> 🚀 **Canlı demo:** [huggingface.co/spaces/kdemirwarehouse/aegisgraph](https://huggingface.co/spaces/kdemirwarehouse/aegisgraph) — kurulum gerektirmeden SOC panosunu açıp simülatör butonlarıyla canlı fraud trafiği başlatabilirsiniz.

## İçindekiler

[Neden kural tabanlı?](#neden-kural-tabanlı) · [Kural motoru](#kural-motoru) · [Sonuçlar](#sonuçlar) · [Arayüz ve ekran görüntüleri](#arayüz-ve-ekran-görüntüleri) · [Literatür](#literatürdeki-dayanaklar) · [Kurulum](#kurulum) · [API](#soc-dashboard-ve-gerçek-zamanlı-api) · [PDF çıktıları](#pdf-çıktıları) · [UML ve ER](#uml-ve-er-diyagramları) · [Windows kurulumu](#windows-kurulum-paketi-setupexe) · [C# arayüzü](#c-windows-forms--devexpress-arayüzü) · [Rapor](#ders-raporu)

## Neden kural tabanlı?

Bankacılıkta bir işlemin neden durdurulduğu **açıklanabilmek zorundadır**. Kurallar şeffaf, denetlenebilir ve analistin diliyle konuşur; ancak yeni örüntülere uyum sağlamaz ve koordineli ağ saldırılarını (katır hesaplar, halkalar) tek işlem düzeyinde göremez. AegisGraph bu dengeyi **ölçerek** kurar:

1. **Kural motoru (çekirdek):** 12 kural, tetiklenen kuralın kimliği ve kanıt değeri her alarmda görünür.
2. **ML skoru (isteğe bağlı):** LightGBM + SHAP, kuralların kaçırdığı örüntüler için.
3. **Graf özellikleri:** ortak cihaz/IP, döngü, fan-in/fan-out.

Birleştirme modu tek ayarla seçilir: `AEGIS_RULES__MODE=hybrid | rules_only | ml_only`.

```mermaid
flowchart LR
    A["İşlem<br/>POST /transactions/score"] --> B["Özellik Motoru<br/>point-in-time + graf"]
    B --> C["Kural Motoru<br/>R01..R13 • noisy-OR"]
    B --> D["LightGBM + SHAP<br/>risk • graf payı"]
    C --> E{"Birleştirme<br/>hybrid / rules_only / ml_only"}
    D --> E
    E -->|"ALERT/BLOCK"| F["Alarm + SSE yayını"]
    F --> G["Otonom Ajan<br/>MASAK/SAR özeti"]
    F --> H["Analist (HITL)<br/>PATCH /alerts/{id}"]
    G --> I["PDF rapor"]
```

## Kural motoru

Her kural `src/rules/engine.py` içinde, `settings.rules` eşiklerini okuyan saf bir koşuldur. Tetiklenen kuralların ağırlıkları **noisy-OR** ile birleşir: `skor = 1 − Π(1 − wᵢ)`.

| Kural | Ad | Tipoloji | Şiddet | Ağırlık |
| :--- | :--- | :--- | :---: | ---: |
| R01 | Yüksek tutar + yeni cihaz | Hesap ele geçirme | HIGH | 0.45 |
| R02 | İşlem hızı patlaması (10 dk) | Hız | MEDIUM | 0.40 |
| R03 | Kart deneme (mikro tutar serisi) | Kart deneme | HIGH | 0.60 |
| R04 | Tutar sapması | Hesap ele geçirme | MEDIUM | 0.25 |
| R05 | Yabancı IP + yeni cihaz | Hesap ele geçirme | CRITICAL | 0.65 |
| R06 | Emülatör cihaz | Hesap ele geçirme | MEDIUM | 0.40 |
| R07 | Yeni ve düşük KYC'li alıcı | Katır hesap | MEDIUM | 0.30 |
| R08 | Ortak cihaz ağı | Dolandırıcılık halkası | HIGH | 0.35 |
| R10 | Katır hesap fan-in (üye işyeri hariç) | Katır hesap | HIGH | 0.60 |
| R11 | Dairesel para akışı | Dolandırıcılık halkası | CRITICAL | 0.70 |
| R12 | Gece yüksek tutar | Hesap ele geçirme | MEDIUM | 0.25 |
| R13 | Katır hub çıkışı (cash-out) | Katır hesap | HIGH | 0.50 |

**Karar:** skor ≥ 0.40 → `REVIEW`; ≥ 0.70 veya herhangi bir `CRITICAL` kural → `ALERT`; ≥ 0.90 → `BLOCK` önerisi. Karar nihai değildir: alarm daima analist onayına sunulur (Human-in-the-Loop).

**Eşikler veriyle ayarlandı, kurallar veriyle budandı.** Eşikler yalnızca *doğrulama* bölmesinde seçildi, test bölmesi sadece raporlandı. Üye işyerlerini hariç tutmayan ilk fan-in kuralı doğrulamada %0.8 precision veriyordu; düzeltilince **%100**'e çıktı. Ortak IP bloğu kuralı (eski R09) ayırt edici olmadığı için **katalogdan çıkarıldı**.

Yeni kural eklemek için `RULES` kataloğuna bir `Rule(...)` eklemek yeterlidir; motor koduna dokunulmaz.

```bash
python -m src.rules.benchmark      # artifacts/rules_report.{md,json}
curl http://127.0.0.1:8000/rules   # kural kataloğu ve eşikler
```

## Sonuçlar

Zaman bazlı **test bölmesi**: 13 600 işlem, 140 dolandırıcılık (%1.03). Alarm eşiği 0.70.

| Yapı | Recall | Precision | Yanlış pozitif oranı |
| :--- | :---: | :---: | :---: |
| Yalnızca kurallar | %50.0 | %69.3 | %0.2 |
| Yalnızca ML | %88.6 | %92.5 | %0.1 |
| **Hibrit (kural ∪ ML)** | **%89.3** | %80.1 | %0.2 |

| Senaryo | Kurallar | ML | Hibrit |
| :--- | :---: | :---: | :---: |
| Kart deneme (n=25) | %80.0 | %100 | %100 |
| Dolandırıcılık halkası (n=32) | %78.1 | %93.8 | %96.9 |
| Hesap ele geçirme (n=26) | %42.3 | %100 | %100 |
| Katır hesap (n=57) | %24.6 | %75.4 | %75.4 |

**Yorum:** Kurallar tek başına dolandırıcılığın yarısını yüksek kesinlik ve tam açıklanabilirlikle yakalar, ancak katır ağlarında zayıftır; çünkü bu örüntü tek işlemin özelliklerinden değil ağ yapısından anlaşılır. Hibrit yapı recall'u artırır, bedeli precision'daki düşüştür. *Veri sentetik olduğundan değerler gerçek bankacılık verisine göre iyimser bir üst sınırdır.*

Ayrıntılı kural bazında tablo: [`artifacts/rules_report.md`](artifacts/rules_report.md). ML metrikleri: [`artifacts/report.md`](artifacts/report.md).

## Arayüz ve ekran görüntüleri

FastAPI sunucusu çalışırken web arayüzü `http://127.0.0.1:8000/dashboard` adresinden açılır.

1. **Durum özeti ve canlı akış.** Üst kartlar işlem sayısını, açık veya incelenen alarmları, riskli tutarı ve ortalama gecikmeyi gösterir. Sol paneldeki SSE akışı alarm ve SAR kayıtlarına göre filtrelenebilir.
2. **Hesap ağı haritası.** Seçilen işlemin gönderici veya alıcı hesabı etrafındaki bağlantılar bir ya da iki adım derinlikte incelenebilir.
3. **Alarm inceleme ve analist kararı.** Kural isabetleri, SHAP gerekçeleri ve varsa SAR özeti aynı panelde görüntülenir. Analist alarm hakkındaki kararını burada kaydeder.
4. **Demo trafiği.** Normal akış, dolandırıcılık halkası, hesap ele geçirme ve kart deneme senaryoları sentetik işlem üreterek panoyu besler.

> Web arayüzünün görüntülerini otomatik üretmek için yerel demo sunucusunu çalıştırın. Playwright ve Chrome kuruluysa `python scripts/capture_screenshots.py --base http://127.0.0.1:8000` komutunu kullanın. Betik demo senaryolarını tetikler ve pano, alarm detayı, soruşturma ve Swagger görüntülerini `docs/assets/screens/` klasörüne kaydeder. Edge için `--channel msedge` seçeneğini ekleyebilirsiniz.

## Literatürdeki dayanaklar

Yaklaşımımızı destekleyen çalışmalar (cümleler kaynakların kendi özetleriyle sınırlıdır; tam künye ve tüm bağlantılar için [`docs/RAPOR.md`](docs/RAPOR.md) Bölüm 7):

| Yaklaşım | Dayanak |
| :--- | :--- |
| Yorumlanabilir karar (kural kimliği + kanıt) | Rudin (2019), *Stop Explaining Black Box ML Models for High Stakes Decisions…*, Nature Machine Intelligence — [bağlantı](https://www.nature.com/articles/s42256-019-0048-x) |
| Kural tabanlı izlemenin esnek olmaması | Deloitte, *Optimizing rule-based transaction monitoring systems* — [bağlantı](https://www2.deloitte.com/content/dam/Deloitte/de/Documents/finance/Deloitte-Optimizing-rule-based-transaction-monitoring-systems.pdf) |
| Kuralların üzerine ML ekleyen hibrit yapı | *ML bolt-on over rule-based monitoring*, J. Money Laundering Control (2025) — [bağlantı](https://www.emerald.com/insight/content/doi/10.1108/jmlc-09-2024-0152/full/html) |
| Hız/toplulaştırma özellikleri | Bahnsen vd. (2016), *Feature Engineering Strategies for Credit Card Fraud Detection* — [bağlantı](https://albahnsen.github.io/files/Feature%20Engineering%20Strategies%20for%20Credit%20Card%20Fraud%20Detection_published.pdf) |
| Zaman bazlı değerlendirme, kavram kayması, gecikmeli etiket | Dal Pozzolo vd. (2018), IEEE TNNLS — [bağlantı](https://boracchi.faculty.polimi.it/docs/2017_FraudsTNNLS.pdf) |
| Dengesiz veride eşik/kalibrasyon | Dal Pozzolo vd. (2015), IEEE SSCI — [bağlantı](https://ieeexplore.ieee.org/document/7376606) |
| LightGBM | Ke vd. (2017), NeurIPS — [bağlantı](https://proceedings.neurips.cc/paper/2017/file/6449f44a102fde848669bdd9eb6b76fa-Paper.pdf) |
| Tablo verisinde ağaç tabanlı modeller | Grinsztajn vd. (2022), NeurIPS — [bağlantı](https://arxiv.org/abs/2207.08815) |
| SHAP açıklamaları | Lundberg & Lee (2017), NeurIPS — [bağlantı](https://arxiv.org/abs/1705.07874) |
| Graf yöntemleri | Weber vd. (2019) — [bağlantı](https://arxiv.org/abs/1908.02591); Cheng vd. (2025) — [bağlantı](https://arxiv.org/abs/2411.05815) |
| Denetimsiz + denetimli birleşim | Carcillo vd. (2021), Information Sciences — [bağlantı](https://dblp.dagstuhl.de/rec/journals/isci/CarcilloBCKOB21.html) |
| Katır hesap tipolojileri | FATF (2018) — [bağlantı](https://www.fatf-gafi.org/content/dam/fatf-gafi/reports/Professional-Money-Laundering.pdf.coredownload.pdf); FCA — [bağlantı](https://www.fca.org.uk/publications/multi-firm-reviews/proceeds-fraud-detecting-preventing-money-mules) |
| Sentetik AML verisi | Altman vd. (2023), NeurIPS D&B — [bağlantı](https://arxiv.org/abs/2306.16424) |

## Kurulum

Gereksinim: **Python ≥ 3.10** (geliştirme 3.11+, Hugging Face Spaces 3.10)

```bash
cd aegisgraph
python -m venv .venv
.\.venv\Scripts\Activate.ps1          # Linux/macOS: source .venv/bin/activate
pip install -r requirements-dev.txt     # çalışma zamanı + pytest/ruff (sadece çalıştırmak için: requirements.txt)
copy .env.example .env                 # isteğe bağlı
```

## Sentetik veri üretimi

```bash
python -m src.generator.synthetic_data                          # varsayılan: 2.000 müşteri, 30 gün
python -m src.generator.synthetic_data --customers 5000 --days 60 --seed 7
python -m src.generator.synthetic_data --no-db                   # sadece CSV
```

**Çıktılar:**
- `data/raw/{accounts,devices,account_devices,transactions}.csv`
- `data/aegisgraph.db` (SQLite: `accounts`, `devices`, `account_devices`, `transactions`, `alerts`)

## Veritabanı: PostgreSQL

Varsayılan yerel SQLite'tır; üretim için PostgreSQL 16 önerilir (havuz + `pool_pre_ping`, eşzamanlı yazma).

```bash
# 1) PostgreSQL'i başlat (parola .env içindeki POSTGRES_PASSWORD'den gelir)
docker compose up -d db
# 2) Mevcut SQLite verisini (tablolar, ID'ler, alarmlar, soruşturmalar) olduğu gibi taşı; satır sayıları doğrulanır
python -m src.database.migrate --target postgresql+psycopg://aegis:<parola>@localhost:5432/aegisgraph
# 3) Uygulamayı PostgreSQL'e yönlendir
$env:AEGIS_DATABASE__URL = "postgresql+psycopg://aegis:<parola>@localhost:5432/aegisgraph"
python -m src.api.main
```

Taşıma aracı kaynağa yazmaz; hedef boş değilse `--replace` verilmedikçe durur.

## Model eğitimi

```bash
python -m src.models.train            # özellik çıkarımı → eğitim → artifacts/ → alerts tablosu
```

Sonuçlar `artifacts/report.md` dosyasında. Test seti = son 5 gün (temporal hold-out):

| Metrik | LightGBM (hibrit) | LightGBM (graf yok) | LogReg baseline |
| :--- | :---: | :---: | :---: |
| **PR-AUC** | **0.9992** | 0.7112 | 0.9089 |
| **ROC-AUC** | **1.0000** | 0.9482 | 0.9984 |
| **Recall @ %1 FPR** | **1.000** | 0.693 | 0.986 |

Graf özellikleri çıkarıldığında Money Mule recall'u `1.00 → 0.25`'e düşüyor: hibrit mimarinin katkısı en net bu senaryoda görülür. *Not: Veri sentetik olduğundan metrikler gerçek bankacılık verisine göre iyimser bir üst sınırdır.*

Her alert için SHAP ile en çok riski artıran 3 faktör Türkçe olarak saklanır:

```text
TX-00067511  MONEY_MULE  risk=0.962  graf payı=%43
  +3.63  Alıcı bir üye işyeri değil (kişi/kurum hesabına transfer)
  +2.60  İşlem tutarı 7,964.76 TRY
  +2.55  Alıcı şimdiye kadar 0 farklı hesaba para gönderdi
```

## Testler

```bash
pytest          # kural motoru, PDF, generator, özellik/model, API, ajan, dashboard testleri
ruff check .
```

GitHub Actions (`.github/workflows/ci.yml`) her push ve PR'da `ruff` ve testleri Python 3.10 ve 3.11'de çalıştırır.

## SOC Dashboard ve gerçek zamanlı API

Sıfır Node.js kurulumu gerektirmeyen etkileşimli SOC Dashboard doğrudan FastAPI tarafından servis edilir:

```bash
python -m src.api.main                          # FastAPI + SSE + Dashboard (http://127.0.0.1:8000)
python -m src.api.simulator --count 30 --tps 5  # CLI üzerinden canlı trafik basar
```

Tarayıcıda `http://127.0.0.1:8000/` (veya `/dashboard`) adresini açtığınızda:
- **Üst Bar (KPI & Demo Kontrolü):** `● SSE Live` bağlantı göstergesi, toplam işlem, açık alarm, riskli tutar (`₺`), ortalama gecikme kartları ve `POST /simulator/run` ucunu çağıran tek tık demo butonları (`Normal Akış`, `Fraud Ring`, `Account Takeover`, `Card Testing`).
- **Sol Sütun (%30):** SSE (`GET /stream/events`) üzerinden akan maskeli IBAN'lı işlemler, karar rozetleri (`ALLOW` / `REVIEW` / `ALERT` / `BLOCK`) ve `ml_score` vs `graph_score` katkı çubuğu.
- **Orta Sütun (%40):** Cytoscape.js ile `GET /graph/{account_id}` komşuluk haritası (hedef hesap, ilişkili hesaplar, ortak cihazlar, `/24` IP alt ağları) ve `1-Hop / 2-Hop` geçiş kontrolü.
- **Sağ Sütun (%30):** Türkçe SHAP top-3 etki çubukları, otonom ajan SAR raporu (`POST /alerts/{alert_id}/investigate`) ve Human-in-the-Loop analist karar butonları (`PATCH /alerts/{alert_id}`).

API uçları:
- `GET /`, `GET /dashboard` — Etkileşimli SOC Dashboard arayüzünü servis eder (`/static/*` statik dosyalarıyla)
- `POST /transactions/score` — Tekil işlemi milisaniyeler içinde skorlar, graf payı ve SHAP top-3 gerekçeleri döner
- `POST /simulator/run` — Seçilen senaryo (`ALL`, `NORMAL`, `FRAUD_RING`, `ACCOUNT_TAKEOVER`, `CARD_TESTING`) için arka planda canlı trafik başlatır
- `GET /stream/events` — Yeni işlemleri (`transaction`), alarmları (`alert`) ve otonom soruşturmaları (`investigation`, `investigation_failed`) Server-Sent Events (SSE) ile canlı yayınlar
- `GET /alerts`, `GET/PATCH /alerts/{alert_id}` — Alarmları filtreler, görüntüler ve durum günceller
- `POST /alerts/{alert_id}/investigate` — İlgili alarm için otonom soruşturmayı başlatır ve SAR raporunu kaydeder
- `GET /alerts/{alert_id}/investigation` — Kayıtlı otonom soruşturma (SAR) raporunu döndürür
- `GET /graph/{account_id}` — Şüpheli hesabın para akışı ve cihaz/IP komşuluk alt grafını JSON olarak döner
- `GET /rules` — Kural kataloğu ve geçerli eşikler; `POST /transactions/score` yanıtı `rule_score`, `rule_decision`, `rule_hits` alanlarını içerir
- `GET /alerts/{alert_id}/report.pdf`, `GET /reports/summary.pdf` — PDF çıktıları

## Docker ve Hugging Face Spaces

```bash
docker build -t aegisgraph .            # build sırasında sentetik veri üretilir ve model eğitilir
docker run -p 7860:7860 aegisgraph      # http://localhost:7860
```

Docker imajı ve Hugging Face Spaces aynı giriş noktasını (`app.py`) kullanır: eksikse veri ve modeli ilk açılışta üretir, FastAPI uygulamasını (API + SSE + Dashboard) Gradio ile aynı sunucuya bağlar ve `7860` portundan yayınlar.

### Yazma uçları için API anahtarı (opsiyonel)

Varsayılan demo modunda uçlar açıktır. `AEGIS_API__WRITE_API_KEY` tanımlanırsa yazma uçları (`POST /transactions/score`, `PATCH /alerts/{id}`, `POST /alerts/{id}/investigate`, `POST /simulator/run`) `X-API-Key` başlığı ister, yoksa `401` döner. Okuma uçları ve SSE akışı açık kalır. Dashboard `401` aldığında anahtarı bir kez sorar ve oturum boyunca (`sessionStorage`) hatırlar. `GET /health` yanıtındaki `write_auth_required` alanı anahtarın aktif olup olmadığını gösterir.

```bash
curl -X PATCH http://127.0.0.1:8000/alerts/12 -H "X-API-Key: $AEGIS_API__WRITE_API_KEY"      -H "Content-Type: application/json" -d '{"status": "INVESTIGATING"}'
```

## Otonom soruşturma ajanı

Kritik alarmlarda (`AEGIS_AGENT__AUTO_INVESTIGATE_MIN_SCORE`, varsayılan `0.85`) otomatik tetiklenen veya `POST /alerts/{alert_id}/investigate` ile çağrılan `FraudInvestigatorAgent` (`src/agent/`), salt-okunur kanıt araçlarıyla (`get_alert_evidence`, `get_account_profile`, `get_recent_transactions`, `get_network_connections`) delil zinciri toplar, tüm IBAN'ları maskeler ve Türkçe MASAK/SAR formatında rapor üretir:

- **Tipolojiler:** `FRAUD_RING`, `ACCOUNT_TAKEOVER`, `MONEY_MULE`, `CARD_TESTING`, `ANOMALOUS_ACTIVITY`
- **Human-in-the-Loop:** Önerilen aksiyonlar (`BLOCK_ACCOUNT`, `FREEZE_TX`, `ENHANCED_DUE_DILIGENCE`, `FALSE_POSITIVE_DISMISS`) daima `requires_human_approval=true` ile insan analist onayına sunulur; alarm en fazla `INVESTIGATING` durumuna alınır, asla otomatik `CONFIRMED_FRAUD` olmaz.
- **Rapor alanları (`InvestigationReport`):** `alert_id`, `tx_id`, `suspected_typology`, `confidence_score`, `executive_summary_tr`, `evidence_chain` (kaynak işlem/cihaz/IP kimlikli), `related_accounts`, `recommended_action`, `tool_trace`. Raporlar `investigations` tablosunda saklanır.
- **KVKK / gizlilik:** IBAN'lar `mask_iban` ile (`TR** **** **** **** **** **12 34`), hesap sahibi adları `mask_holder_name` ile maskelenir; tüm araç, rapor ve LLM çıktıları ayrıca `redact_ibans` süzgecinden geçer.
- **Point-in-time:** Araçlar yalnızca alarm anına kadarki veriyi kullanır; ground-truth etiketlerine hiçbir koşulda erişmez.
- **Sağlayıcı:** Varsayılan `local` mod harici API anahtarı gerektirmeden deterministik kanıt sentezi yapar. Opsiyonel OpenAI uyumlu LLM modu (`AEGIS_AGENT__PROVIDER=openai`, `AEGIS_AGENT__API_KEY`, `AEGIS_AGENT__LLM_BASE_URL`) yalnızca yönetici özetini zenginleştirir; hata durumunda yerel özete dönülür.
- **Dayanıklılık:** Otomatik soruşturma başarısız olursa skorlama yanıtı etkilenmez; alarm `OPEN` kalır ve SSE akışına `investigation_failed` olayı düşer.
- **Ayarlar:** Tüm eşikler (`max_tool_steps`, `history_lookback_days`, `mule_min_fan_in`, `card_testing_min_burst`, `min_typology_signal`, `block_min_confidence` vb.) `config/settings.py` → `AgentSettings` (`settings.agent`) altındadır.

## Veri modeli

| Tablo | Açıklama |
| :--- | :--- |
| `accounts` | Bireysel / kurumsal / üye işyeri hesapları, geçerli TR IBAN, KYC seviyesi |
| `devices` | Cihaz parmak izi, tip, emülatör bayrağı |
| `account_devices` | Hesap ↔ cihaz kenarları (graf için bipartit ilişki) |
| `transactions` | Tutar (kuruş), kanal, IP, konum + ground-truth etiketleri |
| `alerts` | Risk skoru, graf katkı payı ve SHAP gerekçeleri |
| `investigations` | Otonom soruşturma ajanının ürettiği SAR raporu, kanıt zinciri ve öneri |

## Fraud senaryoları

| Senaryo | Nasıl modellendi |
| :--- | :--- |
| **Fraud Ring** | 4-8 yeni hesap, ortak cihaz ve IP alt ağı; kurbandan giren para dakikalar içinde A→B→…→A döngüsünde birkaç tur döner |
| **Account Takeover** | Kurbanın hesabına yeni cihaz + yabancı IP ile girilir, normal tutarın 8-30 katı transferler; saldırgan cihazı birden fazla kurbanda tekrar görülür |
| **Money Mule** | 15-40 kurbandan tek hub hesaba fan-in, saatler içinde 3-6 cash-out hesabına fan-out |
| **Card Testing** | Saniyeler arayla 1-20 TRY'lik denemeler, ardından büyük e-ticaret alışverişi |

Varsayılan ayarlarla ~81 bin işlemin yaklaşık %1.0'ı fraud (gerçekçi sınıf dengesizliği). Meşru trafikte de fraud'a benzeyen davranışlar (seyahat, VPN, telefon değişimi, aile cihazı, mikro-ödeme seansları) bulunur; model tek bir kısayol özelliğe yaslanamaz. Hesap ve cihaz ID'leri rastgele permüte edilir; fraud hesapları ID sırasından tanınamaz.

## Konfigürasyon

Tüm parametreler `config/settings.py` içinde (Pydantic `BaseSettings`), `AEGIS_` önekli ortam değişkenleriyle ezilebilir (iç içe alanlar için `__`):

```env
AEGIS_GENERATOR__N_CUSTOMERS=5000
AEGIS_RISK__ALERT_SCORE=0.65
```

## Proje yapısı

```text
aegisgraph/
├── .antigravity/rules.md      # Domain + kod kuralları (ajanlar için bağlayıcı)
├── CLAUDE.md                  # Mimari ve teknik kurallar
├── config/settings.py         # Merkezi konfigürasyon
├── .github/workflows/ci.yml   # GitHub Actions: ruff + pytest (3.10 / 3.11)
├── data/raw/                  # Üretilen veri (git'e girmez)
├── src/
│   ├── database/              # ORM + Pydantic şemalar, engine, toplu yükleme
│   ├── generator/             # Sentetik veri motoru
│   ├── features/              # Tabular + graf özellikleri, FeatureExtractor
│   ├── rules/                 # Kural motoru (engine.py) ve benchmark
│   ├── reports/               # PDF raporları (ReportLab + DejaVu fontları)
│   ├── models/                # Train, explainer (SHAP), scorer (alert)
│   ├── api/                   # Gerçek zamanlı skorlama API, SSE akışı ve simülatör tetikleyicisi
│   ├── agent/                 # Otonom soruşturma ajanı ve SAR raporlayıcı
│   └── dashboard/             # Sıfır Node.js SOC Dashboard arayüzü (index.html, styles.css, app.js)
├── client/AegisGraph.Client/  # C# WinForms + DevExpress masaüstü istemcisi
├── docs/                      # Rapor, UML (.puml), ekran görüntüleri, DevExpress rehberi
├── packaging/                 # Windows başlatıcısı ve kurulum paketi betikleri
├── scripts/                   # Ekran görüntüsü ve rapor üretici betikler
├── app.py                     # Hugging Face Spaces giriş noktası (Gradio + FastAPI)
├── Dockerfile                 # Konteyner imajı (build'de veri + eğitim)
├── artifacts/                 # report.md, metrics.json (model ikilileri git dışı)
└── tests/                     # test_generator.py, test_features_and_model.py, test_api.py, test_agent.py, test_dashboard.py
```

## Bilinen sınırlamalar ve yol haritası

- **Sentetik veri:** Metrikler (PR-AUC ≈ 0.999) sentetik senaryolar üzerindedir; gerçek veride performans daha düşük olacaktır. Sıradaki adım: IEEE-CIS / PaySim gibi açık veri setlerinde doğrulama.
- **Money Mule:** Kurallar katır ağlarında zayıftır (recall %24.6); `0.70` alarm eşiğinde ML ile ~%75. Hesap-seviyesi graf modeli planlanıyor.
- **Tek süreç:** `ScoringService` durumu bellekte tutar; veritabanı PostgreSQL olsa da yatay ölçekleme için paylaşımlı özellik deposu (Redis) gerekir.
- **Kimlik doğrulama:** Yazma uçları için opsiyonel API anahtarı var; üretim için analist bazlı OAuth2/JWT ve rol bazlı yetki (RBAC) eklenmelidir.
- **Model sürümleme / drift izleme:** MLflow ile model kaydı ve özellik dağılımı drift alarmı henüz yok.

## PDF çıktıları

| Uç | Çıktı |
| :--- | :--- |
| `GET /alerts/{id}/report.pdf` | Tek alarm: işlem özeti, tetiklenen kurallar, SHAP gerekçeleri, soruşturma özeti |
| `GET /reports/summary.pdf` | Yönetici özeti: durum ve kural dağılımı, son alarmlar |

Türkçe karakterler paketlenmiş DejaVu Sans ile doğru basılır. Örnekler: [`docs/assets/ciktilar/`](docs/assets/ciktilar/).

## UML ve ER diyagramları

PlantUML kaynakları [`docs/diagrams/`](docs/diagrams/) altındadır: [use-case](docs/diagrams/01_use_case.puml), [class](docs/diagrams/02_class.puml), [activity](docs/diagrams/03_activity.puml), [sequence](docs/diagrams/04_sequence.puml), [communication](docs/diagrams/05_communication.puml), [ER](docs/diagrams/06_er.puml), [GANTT](docs/diagrams/07_gantt.puml).

```bash
java -jar plantuml.jar -tpng docs/diagrams/*.puml
```

## Windows kurulum paketi (Setup.exe)

`packaging/` klasörü PyInstaller başlatıcısını ve kurulum betiklerini içerir. Kurulum, uygulamayı `%LOCALAPPDATA%\Programs\AegisGraph` altına açar, Başlat menüsü kısayolu ekler ve SOC panosunu açar. Ayrıntı ve adımlar: [`docs/RAPOR.md`](docs/RAPOR.md) Bölüm 5.

## C# Windows Forms + DevExpress arayüzü

Masaüstü istemcisi yalnızca **DevExpress WinForms 26.1** bileşenleriyle yazılmıştır (`client/AegisGraph.Client`, .NET 9). Sunucuya REST ve SSE ile bağlanır; formlarda iş mantığı yoktur, tüm HTTP erişimi `ApiClient` sınıfındadır.

| Form | DevExpress kontrolleri | İşlev |
|---|---|---|
| `FrmAna` | `XtraForm` + özel çizimli yan menü (`UI/`) | Sol gezinti, üst durum çubuğu, ekranların gömüldüğü içerik alanı |
| `FrmDashboard` | `TileControl`, `GridControl` | KPI kutucukları ve SSE ile canlı işlem akışı (tetiklenen kurallar görünür) |
| `FrmAlarmlar` | `GridControl`, `ComboBoxEdit`, `SpinEdit` | Durum ve minimum skor filtresi, çift tıkla detay |
| `FrmAlarmDetay` | `GridControl`, `RepositoryItemProgressBar`, `MemoEdit` | Kural isabetleri ve SHAP etkenleri, soruşturma özeti, analist kararı (HITL) |
| `FrmKurallar` | `GridControl` | Kural kataloğu (R01…R13) ve geçerli eşikler |
| `FrmGraf` | Özel çizimli `GraphCanvas` (`UI/`) | Koyu ağ haritası: radyal yerleşim, zoom/pan, hover vurgusu, araç ipucu |
| `FrmSimulator` | `RadioGroup`, `SpinEdit` | Demo trafiği başlatma |
| `FrmRaporlar` | `PdfViewer` | Alarm ve özet PDF raporlarını görüntüleme ve kaydetme |

Çalıştırma (DevExpress 26.1 kurulu olmalı; paketler `client/AegisGraph.Client/nuget.config` ile yerel kurulumdan alınır):

```powershell
.\.venv\Scripts\python.exe -m src.api.main          # sunucu: http://127.0.0.1:8000
dotnet run --project client/AegisGraph.Client          # istemci (farklı adres için ilk argüman)
```

Ekran görüntüleri `docs/assets/winforms/` altındadır. API sözleşmesi ve tasarım notları: [`docs/DEVEXPRESS_ARAYUZ.md`](docs/DEVEXPRESS_ARAYUZ.md).

![Dashboard](docs/assets/winforms/FrmDashboard.png)

## Ders raporu

Ders şablonuna (Giriş → Proje Planı → Gerçekleştirme → Eksiklikler → Teslim → Sonuç → Kaynaklar) uygun rapor: [`docs/RAPOR.md`](docs/RAPOR.md).

## Lisans ve uyarı

[MIT](LICENSE) lisansı ile dağıtılır. Tüm veriler sentetiktir; gerçek kişi veya hesap bilgisi içermez. Proje eğitim ve portföy amaçlıdır.

---

**Öğrenci:** Abdulkadir Demir · **Öğrenci No:** 240541007  
**Ders:** YMH219 - Nesne Tabanlı Programlama (Dönem Sonu Projesi)
