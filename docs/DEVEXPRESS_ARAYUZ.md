# C# Windows Forms + DevExpress Arayüz Rehberi

Bu belge, AegisGraph sunucusunu tüketen **DevExpress WinForms** istemcisinin (`client/AegisGraph.Client`) API sözleşmesini ve tasarım notlarını toplar: API sözleşmesi, önerilen formlar, kontrol eşleştirmesi ve örnek C# iskeleti.
İstemci uygulanmıştır; ekran görüntüleri `docs/assets/winforms/` altındadır. Ekran yakalama için `AegisGraph.Client.exe <adres> --shots <klasör>`.

> Makinede DevExpress 26.1 (`C:\Program Files\DevExpress 26.1`) ve .NET SDK 9/10/11 kurulu görünüyor.

## 1. Mimari

```
┌─────────────────────────┐   HTTP/JSON + SSE    ┌──────────────────────────────┐
│ C# WinForms + DevExpress │ ───────────────────► │ AegisGraph sunucusu (Python) │
│ (bu rehberin konusu)     │ ◄─────────────────── │ FastAPI · Kural Motoru · ML  │
└─────────────────────────┘      PDF (bytes)      └──────────────────────────────┘
```

Sunucuyu başlatma: `python -m src.api.main` (veya kurulu `AegisGraph.exe --no-browser`) → `http://127.0.0.1:8000`.
Etkileşimli API dokümanı: `http://127.0.0.1:8000/docs`.

## 2. Proje kurulumu

```powershell
dotnet new winforms -n AegisGraph.Client -f net9.0
cd AegisGraph.Client
# DevExpress paketleri için NuGet beslemesi (DevExpress hesabınızdaki feed URL'si) eklenmeli:
dotnet nuget add source "<DevExpress-NuGet-Feed-URL>" -n DevExpress
dotnet add package DevExpress.Win.Design      # GridControl, ChartControl, PdfViewer vb.
```

Alternatif: Visual Studio + DevExpress Template Kit ile *DevExpress WinForms* şablonundan proje açın.

## 3. API sözleşmesi

| Amaç | Uç | Not |
|---|---|---|
| Sağlık / eşikler | `GET /health` | `write_auth_required` doğruysa yazma uçlarında `X-API-Key` gerekir |
| İşlem skorla | `POST /transactions/score` | Yanıtta `rule_score`, `rule_decision`, `rule_hits[]` |
| Kural kataloğu | `GET /rules` | Kural kimliği, tipoloji, şiddet, ağırlık, eşikler |
| Alarm listesi | `GET /alerts?status=&min_score=&limit=` | `reasons[]` içinde `family`: `tabular` / `graph` / `rule` |
| Alarm durumu | `PATCH /alerts/{id}` | Gövde: `{"status":"CONFIRMED_FRAUD","resolution_note":"..."}` |
| Soruşturma | `POST /alerts/{id}/investigate`, `GET /alerts/{id}/investigation` | MASAK/SAR özeti |
| Ağ grafiği | `GET /graph/{account_id}?hops=2` | `nodes[]`, `edges[]` |
| Demo trafiği | `POST /simulator/run` | `{"scenario":"FRAUD_RING","count":10}` |
| Canlı akış | `GET /stream/events` (SSE) | `transaction`, `alert`, `investigation`, `alert_updated` |
| **PDF** alarm raporu | `GET /alerts/{id}/report.pdf` | `application/pdf` |
| **PDF** özet raporu | `GET /reports/summary.pdf?limit=200` | `application/pdf` |

### Örnek yanıt — `POST /transactions/score`

```json
{
  "transaction_id": "TX-00081135",
  "amount": 45000.0, "currency": "TRY", "channel": "INTERNET_BANKING",
  "risk_score": 0.891719, "ml_score": 0.035849, "graph_score": 0.0856,
  "rule_score": 0.891719, "rule_decision": "ALERT",
  "rule_hits": [
    {"rule_id": "R05", "name": "Yabancı IP + yeni cihaz", "typology": "ACCOUNT_TAKEOVER",
     "severity": "CRITICAL", "weight": 0.65, "description": "...", "evidence": "yabancı IP, yeni cihaz"}
  ],
  "decision": "ALERT", "is_alert": true, "alert_id": 163,
  "reasons": [
    {"feature": "amount", "shap_value": 3.51, "family": "tabular", "description": "İşlem tutarı 45,000.00 TRY"},
    {"feature": "R01", "shap_value": 0.45, "family": "rule", "description": "[R01] ..."}
  ]
}
```

## 4. Önerilen formlar ve DevExpress kontrolleri

| Form | Amaç | Kontroller |
|---|---|---|
| `FrmAna` | Ana pencere, gezinti | `RibbonControl`, `RibbonForm`/`XtraForm`, `AccordionControl` veya `NavBarControl`, `DocumentManager` |
| `FrmDashboard` | KPI'lar + canlı akış | `TileControl`/`TileBar` (toplam işlem, açık alarm, riskli tutar), `GridControl` (canlı akış), `ChartControl` (karar dağılımı) |
| `FrmAlarmlar` | Alarm listesi ve filtre | `GridControl`+`GridView` (durum/skor filtresi), `LookUpEdit` (durum), `SimpleButton` (yenile) |
| `FrmAlarmDetay` | Gerekçeler, kural isabetleri, karar | `GridControl` (`rule_hits`), `ProgressBarControl` (SHAP etkisi), `MemoEdit` (soruşturma özeti), karar butonları (HITL) |
| `FrmKurallar` | Kural kataloğu ve eşikler | `GridControl` (R01..R13), `PropertyGridControl` (eşikler, salt-okunur) |
| `FrmGraf` | Hesap ağ haritası | Özel çizimli `GraphCanvas` (DevExpress `DiagramControl` tuvali koyulaştırılamadığı için) |
| `FrmSimulator` | Demo trafiği | `RadioGroup` (senaryo), `SpinEdit` (adet), `SimpleButton` |
| `FrmRaporlar` | PDF çıktıları | `PdfViewer` (`LoadDocument(Stream)`), `SimpleButton` (kaydet/yazdır) |
| `FrmGiris` (ops.) | `X-API-Key` girişi | `TextEdit`, `SimpleButton` |

Her formun ekran görüntüsünü rapora koyup kısa açıklama ekleyin (şablon 3.1).

## 5. Örnek C# iskeleti

```csharp
// ApiClient.cs — tek HttpClient, System.Text.Json
public sealed class ApiClient : IDisposable
{
    private readonly HttpClient _http = new() { BaseAddress = new Uri("http://127.0.0.1:8000") };
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public async Task<AlertList> GetAlertsAsync(int limit = 100)
        => (await _http.GetFromJsonAsync<AlertList>($"/alerts?limit={limit}", Json))!;

    public Task<byte[]> GetAlertPdfAsync(int id) => _http.GetByteArrayAsync($"/alerts/{id}/report.pdf");
    public Task<byte[]> GetSummaryPdfAsync()      => _http.GetByteArrayAsync("/reports/summary.pdf");

    public void Dispose() => _http.Dispose();
}

public record RuleHit(string rule_id, string name, string typology, string severity,
                      double weight, string description, string evidence);
public record AlertItem(int alert_id, string transaction_id, double risk_score, string status,
                        double? amount, string? currency, List<Reason> reasons);
public record Reason(string feature, double shap_value, string family, string description);
public record AlertList(int total, List<AlertItem> items);
```

```csharp
// FrmAlarmlar.cs
private async void FrmAlarmlar_Load(object sender, EventArgs e)
{
    var data = await _api.GetAlertsAsync();
    gridControl1.DataSource = data.items;        // GridView sütunları otomatik oluşur
    gridView1.Columns["risk_score"].DisplayFormat.FormatString = "n3";
}

// FrmRaporlar.cs — PDF'i PdfViewer'da göster
private async void btnOzet_Click(object sender, EventArgs e)
{
    var bytes = await _api.GetSummaryPdfAsync();
    pdfViewer1.LoadDocument(new MemoryStream(bytes));
}
```

SSE (canlı akış) için `HttpClient.GetStreamAsync("/stream/events")` + `StreamReader.ReadLineAsync()` ile
`event:` / `data:` satırlarını okuyup `BeginInvoke` ile grid'e ekleyin.

## 6. Kabul listesi

- [ ] Alarm listesi grid'de görünüyor, durum/skor filtresi çalışıyor
- [ ] Alarm detayında kural isabetleri (`family == "rule"`) ve SHAP faktörleri ayrı gösteriliyor
- [ ] Analist kararı `PATCH /alerts/{id}` ile kaydediliyor (Human-in-the-Loop)
- [ ] `PdfViewer` ile alarm ve özet PDF'i açılıyor, dosyaya kaydedilebiliyor
- [ ] Tüm formların ekran görüntüsü `docs/assets/winforms/` altına eklendi ve rapora yerleştirildi
