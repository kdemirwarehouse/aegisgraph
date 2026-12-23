<div class="cover" markdown="1">

<img class="logo" src="assets/firat_logo.png" alt="Fırat Üniversitesi">

**FIRAT ÜNİVERSİTESİ**

TEKNOLOJİ FAKÜLTESİ<br>Yazılım Mühendisliği Bölümü

&nbsp;

**YMH219 – NESNE TABANLI PROGRAMLAMA**<br>Dersi Proje Uygulaması ve Dokümantasyonu

&nbsp;

# AegisGraph
## Kural Tabanlı Dolandırıcılık (Fraud) Tespit Sistemi

&nbsp;

**Geliştiren**<br>240541007 Abdulkadir DEMİR

&nbsp;

**Proje Yürütücüleri**<br>Dr. Öğr. Üyesi V. Cem BAYDOĞAN<br>Arş. Gör. Beyzanur DURMUŞ

&nbsp;

**ARALIK – 2026**

</div>

<div class="pagebreak"></div>

<div class="preface" markdown="1">

## ÖNSÖZ VE TEŞEKKÜR

Hayatım boyunca ve bu çalışma süresince desteklerini esirgemeyen ailem ve arkadaşlarıma teşekkürü bir borç bilirim. Bu projeyi gerçekleştirme aşamasında yararlandığım her kaynağı kaynaklar kısmında bildirdiğimi taahhüt ederim.

**Abdulkadir DEMİR**

</div>

<div class="pagebreak"></div>

## İÇİNDEKİLER

**1. GİRİŞ**<br>1.1. Projenin Tanıtılması<br>1.2. Projenin Amacı<br>1.3. Projenin Kapsamı<br>1.4. Kullanılacak Teknolojiler

**2. PROJE PLANI**<br>2.1. Sistemin Kullanıcıları<br>2.2. GANTT İş Akış Diyagramı<br>2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)<br>2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)<br>2.5. UML Diyagramları

**3. PROJE GERÇEKLEŞTİRİLMESİ**<br>3.1. Modüllerin ve Tüm Formların Tasarımı<br>3.2. Veritabanı Tasarımı (ER Diyagramı)<br>3.3. Çıktılar ve Raporlar

**4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER**<br>4.1. Planlanmış Ancak Eksik Kalan Modüller<br>4.2. İçeriği Zenginleştirecek Modüller

**5. PROJE TESLİM**

**6. SONUÇ**

**7. KAYNAKLAR**

<div class="pagebreak"></div>

## 1. GİRİŞ

### 1.1. Projenin Tanıtılması

**AegisGraph**, bankacılık işlemlerini gerçek zamanlı izleyerek dolandırıcılık girişimlerini tespit eden bir karar destek sistemidir. Sistemin çekirdeği **açıklanabilir bir kural motorudur**: her işlem, uzman bilgisine dayanan 12 kuraldan geçirilir; tetiklenen kurallar ve kanıtları analistin önüne konur. Kural katmanı, isteğe bağlı olarak bir makine öğrenmesi (LightGBM) ve graf analizi katmanıyla birleştirilebilir (**hibrit mod**); böylece kuralların yakalayamadığı koordineli saldırılar (katır ağları, dolandırıcılık halkaları) da görülür.

Sistem; FastAPI tabanlı bir servis, PostgreSQL (varsayılan/test için SQLite) veritabanı, canlı olay akışı (SSE), otonom bir soruşturma ajanı, PDF raporlama ve web tabanlı SOC panosundan oluşur. Windows masaüstü istemcisi **C# Windows Forms + DevExpress** ile geliştirilmiştir.

### 1.2. Projenin Amacı

1. Bir bankacılık işleminin riskini **milisaniyeler içinde** ve **neden riskli olduğunu açıklayarak** belirlemek.
2. Kural tabanlı yaklaşımın güçlü (şeffaflık, denetlenebilirlik) ve zayıf (yeni örüntülere uyum, yanlış pozitif) yönlerini **ölçerek** göstermek.
3. Nesne tabanlı programlama ilkelerini (kapsülleme, kalıtım/arayüz, çok biçimlilik, kompozisyon, tek sorumluluk) gerçek bir alan problemi üzerinde uygulamak.
4. Analistin son kararı verdiği (**Human-in-the-Loop**) bir iş akışı kurmak.

### 1.3. Projenin Kapsamı

| Kapsam içi | Kapsam dışı |
|---|---|
| 12 kurallı açıklanabilir kural motoru (R01–R13, R09 çıkarıldı) | Gerçek banka verisiyle canlı entegrasyon |
| Hibrit (kural + ML + graf) karar birleştirme modları | Otomatik hesap bloklama (karar daima analistte) |
| Sentetik veri üretici, zaman bazlı değerlendirme | Çok kiracılı (multi-tenant) kimlik yönetimi |
| Canlı panel, otonom soruşturma raporu (MASAK/SAR formatı) | Ödeme ağı/kart şeması entegrasyonu |
| PDF çıktıları, kurulum paketi (Setup.exe) | Mobil istemci |

> **Not:** Tüm veriler sentetiktir (gerçek müşteri verisi kullanılmamıştır; sentetik finansal işlem üretiminin AML araştırmasındaki yeri için bkz. [8]); raporlanan başarım değerleri gerçek bankacılık verisine göre iyimser bir üst sınırdır.

### 1.4. Kullanılacak Teknolojiler

| Katman | Teknoloji | Gerekçe |
|---|---|---|
| Kural motoru | Python 3.10+, `dataclass`, Pydantic | Saf, test edilebilir, ayarlanabilir kurallar |
| Makine öğrenmesi | LightGBM, scikit-learn | Tablo verisinde ağaç tabanlı modellerin güçlü başarımı [9][1] |
| Açıklanabilirlik | SHAP | Tekil karar açıklaması [2] |
| Graf özellikleri | NetworkX | Ortak cihaz/IP, döngü, fan-in/fan-out |
| Servis | FastAPI, Uvicorn, SSE | Gerçek zamanlı API ve canlı akış |
| Veritabanı | PostgreSQL 16 + SQLAlchemy 2 (psycopg 3) | Eşzamanlı yazma, bağlantı havuzu, ölçeklenebilirlik; geliştirme/test için SQLite yedeği |
| PDF | ReportLab | Türkçe karakter destekli rapor üretimi |
| Web panosu | HTML, Tailwind, Cytoscape.js | Ağ haritası, canlı akış |
| **Masaüstü istemci** | **C# Windows Forms + DevExpress 26.1** | Ders gereği form tabanlı arayüz |
| Paketleme | PyInstaller + IExpress (`Setup.exe`) | Tek tıkla kurulum |
| Altyapı | Docker, GitHub Actions (ruff + pytest) | Tekrarlanabilir derleme ve test |

#### Seçilen yaklaşımların literatür dayanakları

Projede benimsenen yaklaşımların her biri için dayanak alınan çalışmalar aşağıdadır (tam künye için bkz. Bölüm 7). Cümleler, kaynakların kendi özetlerinde bildirdiği bulgularla sınırlıdır.

| Yaklaşımımız | Dayanak | Kaynağın söylediği |
|---|---|---|
| Kararın **yorumlanabilir** olması (kural kimliği + kanıt) | Rudin (2019) [10] | Yüksek riskli kararlarda kara kutuyu sonradan açıklamak yerine baştan yorumlanabilir model kullanılması savunulur; doğruluk–yorumlanabilirlik takasının zorunlu olmadığı ileri sürülür |
| Kuralların **esneksiz** olduğu, eşiklerin elle güncellendiği | Deloitte [15] | Kural tabanlı izleme esnek değildir, yeni eşiklere otomatik uyum sağlamaz |
| **Hibrit** yapı: kural + ML | Hibrit/bolt-on çalışma [12], sektör yazısı [16] | Mevcut kural tabanlı izlemenin üzerine ML eklenerek alarm önceliklendirilir (gerçek banka uygulaması); üretimde ikisinin birleştirildiği bildirilir (hakemsiz) |
| **Hız (velocity) ve toplulaştırma** özellikleri (R02, R03, R04) | Bahnsen vd. (2016) [3] | İşlem toplulaştırma tabanlı özellikler ve gün saati (periyodik) özellikleri kart sahtekârlığı tespitinde kullanılır |
| **Zaman bazlı** değerlendirme, gecikmeli etiket, kavram kayması | Dal Pozzolo vd. (2018) [6] | Gerçek sistemlerde sınıf dengesizliği, kavram kayması ve doğrulama gecikmesi birlikte ele alınmalıdır |
| Dengesiz veride **eşik/olasılık** seçimi | Dal Pozzolo vd. (2015) [7] | Örnekleme sınıflandırma doğruluğunu ve olasılık kalibrasyonunu etkiler; Bayes minimum risk ile eşik düzeltilir |
| Tablo verisinde **ağaç tabanlı** model (LightGBM) | Ke vd. (2017) [1], Grinsztajn vd. (2022) [9] | LightGBM verimli bir GBDT uygulamasıdır; orta ölçekli tablo verisinde ağaç tabanlı modeller güçlü kalır |
| **SHAP** ile tekil karar açıklaması | Lundberg & Lee (2017) [2] | Her özelliğe tekil tahmin için önem puanı veren birleştirici çerçeve |
| **Graf** özellikleri (ortak cihaz, döngü, fan-in) | Weber vd. (2019) [4], Cheng vd. (2025) [5] | Finansal ağlarda ilişkisel örüntüleri yakalamak için graf yöntemleri incelenir; geniş ölçekli ve dinamik graf zorlukları belirtilir |
| **Katır hesap** ve profesyonel kara para aklama tipolojileri (R07, R10, R13) | FATF (2018) [13], FCA [14] | Dolandırıcılık gelirleri birbirine bağlı katır hesaplardan geçirilerek gizlenir |
| Denetimsiz + denetimli sinyallerin **birleştirilmesi** | Carcillo vd. (2021) [11] | Denetimsiz aykırılık skorları denetimli modelle birleştirilir; çok sayıda skoru aynı anda kullanmanın zararlı olabildiği bildirilir (bu yüzden kural sayısını sınırlı tuttuk ve budadık) |
| **Sentetik veri** ile AML deneyleri | Altman vd. (2023) [8] | Sentetik veri, hangi işlemlerin ve hangi örüntülerin (ör. döngüler) yasa dışı olduğunu kesin biçimde bilmeyi sağlar |

<div class="pagebreak"></div>

## 2. PROJE PLANI

### 2.1. Sistemin Kullanıcıları

| Kullanıcı | Rol | Başlıca işlemleri |
|---|---|---|
| **Fraud Analisti** | Alarmları inceler, nihai kararı verir | Canlı akışı izler, alarm detayını okur, soruşturma raporu ister, durum günceller, PDF alır |
| **Sistem Yöneticisi** | Kuralları ve eşikleri yapılandırır | Kural kataloğunu inceler, eşikleri `settings.rules` ile ayarlar |
| **Bankacılık Kanalı** (sistem aktörü) | İşlem kaynağı | `POST /transactions/score` ile işlem gönderir |
| **Trafik Simülatörü** (sistem aktörü) | Demo/test | Senaryo bazlı sentetik trafik üretir |

### 2.2. GANTT İş Akış Diyagramı

Aşağıdaki çizelge, deponun commit geçmişindeki gerçek tarihlerden türetilmiştir; henüz yapılmamış işler "planlanan" olarak işaretlidir.

![GANTT iş akış diyagramı](diagrams/07_gantt.png)

### 2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)

| No | İhtiyaç | Karşılığı |
|---|---|---|
| F1 | Her işlem gerçek zamanlı değerlendirilmeli | `POST /transactions/score` (ortalama ~30 ms) |
| F2 | Karar kurallara dayanmalı ve açıklanabilmeli | `RuleEngine`, 12 kural, kanıt metni |
| F3 | Eşikler koddan bağımsız ayarlanabilmeli | `settings.rules` (ortam değişkeniyle ezilebilir) |
| F4 | Riskli işlem alarm üretmeli ve kaydedilmeli | `alerts` tablosu, SSE `alert` olayı |
| F5 | Analist alarm durumunu yönetmeli (HITL) | `PATCH /alerts/{id}`, geçerli durum geçişleri |
| F6 | Alarm için soruşturma özeti üretilmeli | Otonom ajan, MASAK/SAR formatı |
| F7 | **PDF çıktısı** üretilmeli | `/alerts/{id}/report.pdf`, `/reports/summary.pdf` |
| F8 | Kurallar test edilebilmeli ve ölçülmeli | `pytest` + `src.rules.benchmark` |

### 2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)

| No | İhtiyaç | Karşılığı |
|---|---|---|
| N1 | **Açıklanabilirlik** | Her alarmda tetiklenen kural kimliği + kanıt değeri |
| N2 | **Gizlilik** | IBAN maskeleme (`TR** **** … **12 34`), hesap sahibi adı maskeleme |
| N3 | **Güvenlik** | İsteğe bağlı `X-API-Key` ile yazma uçlarını koruma |
| N4 | **Tekrarlanabilirlik** | Tüm rastgelelik tohumlu (`default_rng(seed)`) |
| N5 | **Sızıntısız değerlendirme** | Zaman bazlı train/val/test, etiket sütunları özellik üretimine giremez |
| N6 | **Taşınabilirlik** | Python 3.10/3.11, Docker, Windows kurulum paketi |
| N7 | **Kalite güvencesi** | 105 otomatik test, `ruff`, GitHub Actions CI |

### 2.5. UML Diyagramları

**Kullanım durumu (Use-Case)**

![Use-Case](diagrams/01_use_case.png)

**Sınıf (Class)**

![Class](diagrams/02_class.png)

**Etkinlik (Activity)**

![Activity](diagrams/03_activity.png)

**Sıra (Sequence)**

![Sequence](diagrams/04_sequence.png)

**Etkileşim / İşbirliği (Interaction – Communication)**

![Communication](diagrams/05_communication.png)

**Nesne tabanlı tasarım özeti**

| İlke | Projedeki karşılığı |
|---|---|
| Kapsülleme | `Rule`, `RuleHit`, `RuleResult` değişmez (`frozen`) veri nesneleri; eşikler yalnızca `RuleSettings` içinde |
| Kompozisyon | `ScoringService` → `RuleEngine`, `RiskScorer`, `EventBroadcaster`, `FraudInvestigatorAgent` içerir |
| Çok biçimlilik | Her `Rule`, aynı `condition(features, cfg)` imzasını farklı biçimde uygular; motor kuralları tek tip dolaşır |
| Açık/Kapalı ilkesi | Yeni kural = kataloğa yeni `Rule` eklemek; motor koduna dokunulmaz |
| Tek sorumluluk | Özellik çıkarımı, kural değerlendirme, ML skorlama, kalıcılık, raporlama ayrı sınıf/modüllerde |
| Bağımlılık yönetimi | Tüm eşikler `get_settings()` üzerinden; sabit eşik yasak |

<div class="pagebreak"></div>

## 3. PROJE GERÇEKLEŞTİRİLMESİ

### 3.1. Modüllerin ve Tüm Formların Tasarımı

#### 3.1.1. Kural Motoru Modülü (`src/rules`)

Her kural, point-in-time özellik sözlüğünü okuyan saf bir koşuldur. Tetiklenen kuralların ağırlıkları **noisy-OR** ile tek skora indirgenir: `skor = 1 − Π(1 − wᵢ)`. Böylece her ek kanıt riski artırır, skor [0, 1] aralığında kalır ve analist hangi kuralın neden tetiklendiğini birebir görür.

| Kural | Ad | Tipoloji | Şiddet | Ağırlık |
|---|---|---|---|---:|
| R01 | Yüksek tutar + yeni cihaz | Hesap ele geçirme | HIGH | 0,45 |
| R02 | İşlem hızı patlaması (10 dk) | Hız (velocity) | MEDIUM | 0,40 |
| R03 | Kart deneme (mikro tutar serisi) | Kart deneme | HIGH | 0,60 |
| R04 | Tutar sapması | Hesap ele geçirme | MEDIUM | 0,25 |
| R05 | Yabancı IP + yeni cihaz | Hesap ele geçirme | CRITICAL | 0,65 |
| R06 | Emülatör cihaz | Hesap ele geçirme | MEDIUM | 0,40 |
| R07 | Yeni ve düşük KYC'li alıcı | Katır hesap | MEDIUM | 0,30 |
| R08 | Ortak cihaz ağı | Dolandırıcılık halkası | HIGH | 0,35 |
| R10 | Katır hesap fan-in (üye işyeri hariç) | Katır hesap | HIGH | 0,60 |
| R11 | Dairesel para akışı | Dolandırıcılık halkası | CRITICAL | 0,70 |
| R12 | Gece yüksek tutar | Hesap ele geçirme | MEDIUM | 0,25 |
| R13 | Katır hub çıkışı (cash-out) | Katır hesap | HIGH | 0,50 |

**Karar kuralı:** skor ≥ 0,40 → `REVIEW`; ≥ 0,70 veya herhangi bir `CRITICAL` kural → `ALERT`; ≥ 0,90 → `BLOCK` önerisi. Birleştirme modu `settings.rules.mode` ile seçilir: `hybrid` (varsayılan), `rules_only`, `ml_only`.

**Eşik ayarı ve kural budama.** Eşikler yalnızca **doğrulama (validation)** bölmesine bakılarak seçilmiştir; test bölmesi yalnızca raporlanır. Bu süreçte iki somut bulgu elde edildi:

- Alıcı fan-in özelliği üye işyerlerinden (günde 300+ gönderici) etkilendiği için ilk sürüm R10, doğrulama bölmesinde 6 588 işlemi (%0,8 precision) işaretliyordu. Üye işyerleri hariç tutulup eşik 6'ya çekildiğinde precision **%100**'e çıktı.
- Ortak IP bloğu kuralı (eski R09) doğrulamada ayırt edici değildi (normal hesapların medyanı 3, hile hesaplarının 4); **katalogdan çıkarıldı**. Hız ve toplulaştırma özellikleri kart sahtekârlığı literatüründeki yaklaşımı izler [3].

#### 3.1.2. Web SOC Panosu

Canlı olay akışı, ağ haritası ve SHAP/kural gerekçeleri tek ekranda görülür. Kural isabetleri **KURAL** rozetiyle, SHAP faktörleri **DAVRANIŞ/GRAF** rozetiyle ayrışır.

![SOC Panosu genel görünüm](assets/screens/01_dashboard_genel.png)

*Şekil 3.1 – Canlı akış (sol), dolandırıcılık ağı haritası (orta), gerekçeler (sağ).*

![Alarm detayı – kural ve SHAP gerekçeleri](assets/screens/02_alarm_detay_kural_ve_shap.png)

*Şekil 3.2 – Seçili alarm: SHAP gerekçeleri ve `[R01]`, `[R06]`, `[R07]` kural kanıtları.*

![Otonom soruşturma](assets/screens/03_otonom_sorusturma.png)

*Şekil 3.3 – Otonom soruşturma ajanı çıktısı ve analist karar düğmeleri (HITL).*

![API dokümanı](assets/screens/04_api_swagger.png)

*Şekil 3.4 – Otomatik üretilen OpenAPI/Swagger dokümanı (`/docs`).*

#### 3.1.3. C# Windows Forms + DevExpress Formları

İstemci `client/AegisGraph.Client` altındadır (.NET 9, DevExpress WinForms 26.1). Arayüzde yalnızca DevExpress bileşenleri kullanılmıştır.

**`FrmAna`** — Ana pencere: koyu (WXI Darkness) temada sol yan menü, üstte sunucu bağlantı hapı, alarm sayısı rozeti ve ekranların gömüldüğü içerik alanı.

**`FrmDashboard`** — `TileControl` KPI'ları ve SSE ile akan canlı işlemler; kural isabetleri (R01, R06…) satırda görünür, ALERT/BLOCK satırları kırmızı vurgulanır.

![FrmDashboard](assets/winforms/FrmDashboard.png)

*Şekil 3.5 – FrmAna penceresi içinde açık FrmDashboard ekranı.*

**`FrmAlarmlar`** — `GridControl` ile alarm listesi; durum ve minimum skor filtresi, sütun filtresi ve gruplama.

![FrmAlarmlar](assets/winforms/FrmAlarmlar.png)

*Şekil 3.6 – FrmAlarmlar ekranı.*

**`FrmAlarmDetay`** — Kural isabetleri (sarı) ve SHAP etkenleri (ilerleme çubuğu), otonom soruşturma özeti ve analist kararı düğmeleri (Human-in-the-Loop).

![FrmAlarmDetay](assets/winforms/FrmAlarmDetay.png)

*Şekil 3.7 – FrmAlarmDetay ekranı.*

**`FrmKurallar`** — Kural kataloğu ve geçerli eşik değerleri.

![FrmKurallar](assets/winforms/FrmKurallar.png)

*Şekil 3.8 – FrmKurallar ekranı.*

**`FrmGraf`** — Koyu, özel çizimli `GraphCanvas` ile hesap ağ haritası: merkez hesap, ortak cihaz ve IP blokları, oklu para akışı kenarları; radyal yerleşim, yakınlaştırma/kaydırma, hover vurgusu ve gerçek verili araç ipucu. (`DiagramControl` tuvali API ile koyulaştırılamadığı için değiştirildi.)

![FrmGraf](assets/winforms/FrmGraf.png)

*Şekil 3.9 – FrmGraf ekranı.*

**`FrmSimulator`** — Senaryo seçip demo trafiği başlatma.

![FrmSimulator](assets/winforms/FrmSimulator.png)

*Şekil 3.10 – FrmSimulator ekranı.*

**`FrmRaporlar`** — `PdfViewer` ile alarm raporunun görüntülenmesi; özet rapor ve kaydetme.

![FrmRaporlar](assets/winforms/FrmRaporlar.png)

*Şekil 3.11 – FrmRaporlar ekranı.*

### 3.2. Veritabanı Tasarımı (ER Diyagramı)

Altı tablo: `accounts`, `devices`, `account_devices` (çoka-çok ilişki tablosu), `transactions`, `alerts`, `investigations`. Para birimi **kuruş (`amount_minor`, BigInteger)** olarak tutulur; kayan nokta tutar veritabanına yazılmaz.

![ER Diyagramı](diagrams/06_er.png)

### 3.3. Çıktılar ve Raporlar

Sistem iki tür **PDF** üretir: (1) tek alarm için işlem özeti, tetiklenen kurallar/gerekçeler ve soruşturma özetini içeren **alarm raporu**; (2) durum ve kural dağılımını içeren **yönetici özet raporu**. Türkçe karakterler paketlenmiş DejaVu Sans fontuyla doğru basılır.

| Uç | Çıktı |
|---|---|
| `GET /alerts/{id}/report.pdf` | Alarm raporu |
| `GET /reports/summary.pdf` | Özet rapor |

![Örnek alarm raporu (PDF)](assets/ciktilar/ornek_alarm_raporu.png)

*Şekil 3.12 – Örnek alarm raporu (`docs/assets/ciktilar/ornek_alarm_raporu.pdf`).*

![Örnek özet rapor (PDF)](assets/ciktilar/ornek_ozet_rapor.png)

*Şekil 3.13 – Örnek özet rapor.*

#### Başarım Raporu (zaman bazlı test bölmesi)

Test bölmesi: 13 600 işlem, 140 dolandırıcılık (%1,03). Aynı eşik (≥ 0,70) altında üç yapı karşılaştırıldı:

| Yapı | Recall | Precision | Yanlış pozitif oranı | Bayraklanan |
|---|---:|---:|---:|---:|
| Yalnızca kurallar (≥ ALERT) | %50,0 | %69,3 | %0,2 | 101 |
| Yalnızca ML | %88,6 | %92,5 | %0,1 | 134 |
| **Hibrit (kural ∪ ML)** | **%89,3** | %80,1 | %0,2 | 156 |

Senaryo bazında recall:

| Senaryo | Kurallar | ML | Hibrit |
|---|---:|---:|---:|
| Kart deneme (n=25) | %80,0 | %100,0 | %100,0 |
| Dolandırıcılık halkası (n=32) | %78,1 | %93,8 | %96,9 |
| Hesap ele geçirme (n=26) | %42,3 | %100,0 | %100,0 |
| Katır hesap (n=57) | %24,6 | %75,4 | %75,4 |

Kural bazında test sonuçları (tam tablo: `artifacts/rules_report.md`):

| Kural | Tetik | Recall | Precision |
|---|---:|---:|---:|
| R05 Yabancı IP + yeni cihaz | 6 | %4,3 | %100,0 |
| R10 Katır fan-in | 42 | %30,0 | %100,0 |
| R12 Gece yüksek tutar | 11 | %6,4 | %81,8 |
| R02 İşlem hızı | 28 | %12,1 | %60,7 |
| R01 Yüksek tutar + yeni cihaz | 16 | %6,4 | %56,2 |
| R06 Emülatör cihaz | 94 | %36,4 | %54,3 |
| R11 Dairesel akış | 42 | %15,7 | %52,4 |
| R08 Ortak cihaz | 132 | %37,1 | %39,4 |
| R03 Kart deneme | 58 | %13,6 | %32,8 |
| R04 Tutar sapması | 168 | %27,1 | %22,6 |

**Yorum.** Kurallar tek başına dolandırıcılığın yarısını **yüksek kesinlikle ve tam açıklanabilirlikle** yakalar; ancak koordineli katır ağlarında zayıftır (%24,6) çünkü bu örüntü tek işlemin özelliklerinden değil ağ yapısından anlaşılır. Hibrit yapı recall'u %88,6'dan %89,3'e çıkarır; bunun bedeli precision'daki düşüştür (%92,5 → %80,1). Bu, literatürdeki "kurallar şeffaf ama esnek değil, ML esnek ama açıklaması zor" gözlemiyle uyumludur [10][15][16].

<div class="pagebreak"></div>

## 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER

### 4.1. Proje Planında Yapılması Planlanmış Ancak Eksik Kalan Modüller

| Modül | Durum | Not |
|---|---|---|
| C# Windows Forms + DevExpress istemci | Tamamlandı | 8 form, `client/AegisGraph.Client` |
| Rapor 3.1.3'teki form ekran görüntüleri | Tamamlandı | `docs/assets/winforms/` |
| Setup (.exe) içinde istemcinin paketlenmesi | Bekliyor | Setup yalnızca sunucuyu içerir; istemci `dotnet run` ile çalışır |
| Katır hesap kuralı iyileştirmesi | Kısmi | Kural recall'u %24,6; ağ özelliği gerektirir |

### 4.2. Projeye Eklenmesi İçeriği Zenginleştirecek Modüller

1. **Kural öğrenme / öneri:** ML modelinden (karar ağacı yolları) aday kural üretip analiste önermek (sektörde ML'in analiste yeni kural önermesi fikri [16]).
2. **Kural performans izleme:** Kural bazında canlı precision/recall paneli ve otomatik "ölü kural" uyarısı.
3. **Kural simülasyonu (what-if):** Eşik değiştirmeden önce geçmiş trafikte etkisini ölçmek.
4. **Geri bildirim döngüsü:** Analist kararlarıyla (`FALSE_POSITIVE`) eşik/ağırlık güncelleme; gecikmeli etiketlerle uyumlu öğrenme [6].
5. **Graf sinir ağı katmanı:** Katır ağları için GNN tabanlı skor [4][5].
6. **Gerçek veriye uyum:** Anonimleştirilmiş gerçek işlem verisiyle doğrulama.
7. **Kullanıcı kimlik doğrulama ve rol yönetimi** (analist/yönetici).

<div class="pagebreak"></div>

## 5. PROJE TESLİM

Proje, kaynak kodlarla birlikte `Setup.exe` kurulum paketi olarak teslim edilir. Kurulum paketi PyInstaller ile derlenen sunucu uygulamasını ve örnek veritabanını içerir; Windows'ta yerleşik gelen **IExpress** ile tek dosyada birleştirilmiştir.

**Kurulum adımları**

**1. Adım.** `AegisGraph-Setup.exe` dosyasını çalıştırın ve onay penceresinde **Evet** düğmesine basın.

![Kurulum onayı](assets/kurulum/01_kurulum_onayi.png)

*Şekil 5.1 – Kurulum onayı.*

**2. Adım.** Kurulum paketi dosyaları ayıklar; uygulama `%LOCALAPPDATA%\Programs\AegisGraph` klasörüne kurulur.

![Dosyaların ayıklanması](assets/kurulum/02_ayiklama.png)

*Şekil 5.2 – Dosyaların ayıklanması.*

**3. Adım.** Kurulum bittiğinde bilgi penceresini **Tamam** ile kapatın.

![Kurulum tamamlandı](assets/kurulum/03_tamamlandi.png)

*Şekil 5.3 – Kurulumun tamamlanması.*

**4. Adım.** Başlat menüsündeki **AegisGraph** klasöründe üç kısayol bulunur: uygulama, tarayıcısız sunucu (C# masaüstü istemcisi için) ve kaldırma.

![Başlat menüsü kısayolları](assets/kurulum/04_baslat_menusu.png)

*Şekil 5.4 – Başlat menüsü kısayolları.*

**5. Adım.** **AegisGraph** kısayolunu açın. Sunucu penceresinde `Application startup complete` satırı görününce sistem hazırdır; açılış birkaç on saniye sürebilir. Varsayılan adres `http://127.0.0.1:8000` olup görseldeki örnekte 8010 portu kullanılmıştır.

![Sunucu penceresi](assets/kurulum/05_sunucu_penceresi.png)

*Şekil 5.5 – Sunucu penceresi.*

**6. Adım.** SOC panosu tarayıcıda açılır (`/dashboard`).

![SOC panosu](assets/kurulum/06_dashboard.png)

*Şekil 5.6 – Kurulu uygulamanın SOC panosu: işlem akışı, hesap ağı ve risk gerekçeleri.*

**Kaldırma.** Başlat menüsündeki **AegisGraph'i Kaldır** kısayolunu kullanın.

**Kaynak koddan çalıştırma**

```powershell
python -m venv .venv ; .\.venv\Scripts\Activate.ps1
pip install -r requirements-dev.txt
python -m src.generator.synthetic_data ; python -m src.models.train
python -m src.api.main            # http://127.0.0.1:8000
python -m src.rules.benchmark     # kural başarım raporu
pytest                            # 105 test
```

<div class="pagebreak"></div>

## 6. SONUÇ

### Projenin genel değerlendirmesi

**Artıları**

- Her karar **kural kimliği ve kanıt değeriyle** açıklanır; denetim ve analist güveni için güçlü bir temel sunar.
- Kurallar, ML ve graf katmanları **ayrı ve değiştirilebilir**; mod tek ayarla seçilir.
- Kurallar sayısal olarak ölçülür; zayıf kurallar veriyle **budanır** (R09 çıkarıldı, R10 düzeltildi).
- Zaman bazlı değerlendirme ve etiket sızıntısı koruması sayesinde sonuçlar dürüsttür.
- 105 otomatik test ve CI ile geliştirme güvenlidir.

**Eksileri**

- Veri sentetiktir; kural eşikleri gerçek müşteri davranışına yeniden ayarlanmalıdır.
- Kural tabanlı katman katır ağlarında zayıftır (%24,6); hibrit/graf katmanına ihtiyaç duyar.
- Masaüstü istemci Setup paketine dahil değildir; ayrı derlenir.

**Tercih edilme sebebi.** Düzenlemeye tabi finans alanında kararın gerekçesinin sunulabilmesi zorunludur; yüksek riskli kararlarda kendiliğinden yorumlanabilir modellerin tercih edilmesi önerilir [10]. Kural motoru bu gereksinimi doğrudan karşılar; ML ve graf katmanı ise kuralların kaçırdığı örüntüleri yakalayan tamamlayıcı bir güvenlik ağıdır.

### Projenin geliştirme süresi boyunca bana katkısı

Bu proje, nesne tabanlı programlamayı ders notlarından çıkarıp gerçek bir problem üzerinde uygulamamı sağladı.

- **Tasarım:** Kural motorunu `Rule`, `RuleHit`, `RuleResult` ve `RuleEngine` sınıflarına ayırmak; servis katmanında kompozisyon kullanmak ve yeni kuralı motoru değiştirmeden ekleyebilmek, kapsülleme ile açık/kapalı ilkesinin pratikte ne işe yaradığını gösterdi.
- **Ölçme alışkanlığı:** Kuralları yalnızca yazmakla yetinmeyip doğrulama verisinde ölçtüm. Bir kuralın (fan-in) üye işyerleri yüzünden neredeyse tüm trafiği işaretlediğini, bir diğerinin (ortak IP) ise hiç ayırt edici olmadığını bu sayede gördüm ve kuralları düzeltip budadım.
- **Dürüst değerlendirme:** Zaman bazlı bölme ve etiket sızıntısından kaçınmanın, sonuçların güvenilirliği için ne kadar önemli olduğunu öğrendim.
- **Yazılım mühendisliği pratiği:** Küçük ve anlamlı commit'ler, otomatik test, CI, istemci–sunucu ayrımı (REST/SSE), PDF raporlama ve Windows kurulum paketi hazırlama deneyimi kazandım.
- **Sınırları görmek:** Kuralların katır ağlarında zayıf kaldığını görmek, hibrit yaklaşımın neden gerekli olduğunu somut olarak anlamamı sağladı.

<div class="pagebreak"></div>

## 7. KAYNAKLAR

**Akademik makaleler**

1. Ke, G., Meng, Q., Finley, T., Wang, T., Chen, W., Ma, W., Ye, Q., Liu, T.-Y. (2017). *LightGBM: A Highly Efficient Gradient Boosting Decision Tree.* NeurIPS 30. <https://proceedings.neurips.cc/paper/2017/file/6449f44a102fde848669bdd9eb6b76fa-Paper.pdf>
2. Lundberg, S. M., Lee, S.-I. (2017). *A Unified Approach to Interpreting Model Predictions.* NeurIPS 30. <https://arxiv.org/abs/1705.07874>
3. Bahnsen, A. C., Aouada, D., Stojanovic, A., Ottersten, B. (2016). *Feature Engineering Strategies for Credit Card Fraud Detection.* Expert Systems with Applications. <https://albahnsen.github.io/files/Feature%20Engineering%20Strategies%20for%20Credit%20Card%20Fraud%20Detection_published.pdf>
4. Weber, M. et al. (2019). *Anti-Money Laundering in Bitcoin: Experimenting with Graph Convolutional Networks for Financial Forensics.* KDD'19 Workshop. <https://arxiv.org/abs/1908.02591>
5. Cheng, D., Zou, Y., Xiang, S., Jiang, C. (2025). *Graph Neural Networks for Financial Fraud Detection: A Review.* Frontiers of Computer Science. <https://arxiv.org/abs/2411.05815>
6. Dal Pozzolo, A., Boracchi, G., Caelen, O., Alippi, C., Bontempi, G. (2018). *Credit Card Fraud Detection: A Realistic Modeling and a Novel Learning Strategy.* IEEE TNNLS 29(8). <https://boracchi.faculty.polimi.it/docs/2017_FraudsTNNLS.pdf>
7. Dal Pozzolo, A., Caelen, O., Johnson, R., Bontempi, G. (2015). *Calibrating Probability with Undersampling for Unbalanced Classification.* IEEE SSCI. <https://ieeexplore.ieee.org/document/7376606>
8. Altman, E., Blanuša, J., von Niederhäusern, L., Egressy, B., Anghel, A., Atasu, K. (2023). *Realistic Synthetic Financial Transactions for Anti-Money Laundering Models.* NeurIPS 36, Datasets and Benchmarks. <https://arxiv.org/abs/2306.16424>
9. Grinsztajn, L., Oyallon, E., Varoquaux, G. (2022). *Why do tree-based models still outperform deep learning on typical tabular data?* NeurIPS 35, Datasets and Benchmarks. <https://arxiv.org/abs/2207.08815>
10. Rudin, C. (2019). *Stop Explaining Black Box Machine Learning Models for High Stakes Decisions and Use Interpretable Models Instead.* Nature Machine Intelligence 1, 206–215. <https://www.nature.com/articles/s42256-019-0048-x>
11. Carcillo, F., Le Borgne, Y.-A., Caelen, O., Kessaci, Y., Oblé, F., Bontempi, G. (2021). *Combining unsupervised and supervised learning in credit card fraud detection.* Information Sciences 557, 317–331. DOI: 10.1016/j.ins.2019.05.042 — <https://dblp.dagstuhl.de/rec/journals/isci/CarcilloBCKOB21.html>
12. *Machine-learning "bolt-on" over rule-based transaction monitoring (alert scoring in a real bank deployment).* Journal of Money Laundering Control (2025). DOI: 10.1108/jmlc-09-2024-0152 — <https://www.emerald.com/insight/content/doi/10.1108/jmlc-09-2024-0152/full/html>

**Kurumsal / sektör kaynakları**

13. FATF (2018). *Professional Money Laundering.* <https://www.fatf-gafi.org/content/dam/fatf-gafi/reports/Professional-Money-Laundering.pdf.coredownload.pdf>
14. UK Financial Conduct Authority. *Proceeds of fraud – Detecting and preventing money mules.* <https://www.fca.org.uk/publications/multi-firm-reviews/proceeds-fraud-detecting-preventing-money-mules>
15. Deloitte. *Optimizing rule-based transaction monitoring systems.* <https://www2.deloitte.com/content/dam/Deloitte/de/Documents/finance/Deloitte-Optimizing-rule-based-transaction-monitoring-systems.pdf>
16. PayPal. *Rules vs machine learning for effective fraud prevention* (sektör yazısı, hakemsiz). <https://www.paypal.com/us/brc/article/fraud-prevention-with-rules-vs-machine-learning>

**GitHub depoları**

17. AegisGraph kaynak kodu. <https://github.com/kdemirwarehouse/aegisgraph>
18. LightGBM. <https://github.com/microsoft/LightGBM>
19. SHAP. <https://github.com/shap/shap>
20. NetworkX. <https://github.com/networkx/networkx>
21. FastAPI. <https://github.com/fastapi/fastapi>
22. Cytoscape.js. <https://github.com/cytoscape/cytoscape.js>

**Teknik dokümantasyon**

23. DevExpress. *WinForms Data Grid (GridControl).* <https://docs.devexpress.com/WindowsForms/3455>
24. DevExpress. *Get Started with WinForms PDF Viewer (.NET).* <https://docs.devexpress.com/WindowsForms/405119>
25. DevExpress. *DevExtreme jQuery/JS – Licensing.* <https://js.devexpress.com/jquery/documentation/26_1/guide/common/licensing/>

**Not:** 15 ve 16 numaralı kaynaklar sektör/pazarlama yazılarıdır; bulguları yönlendirici kabul edilmeli, hakemli kaynakların yerine geçmez.
