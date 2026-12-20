using System.ComponentModel;
using System.Text.Json;
using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>KPI kartları, SSE ile beslenen canlı işlem akışı, karar dağılımı ve risk trendi.</summary>
public sealed class FrmDashboard : FrmBase
{
    private readonly KpiCard _kTx = new() { Title = "Toplam işlem", IconKind = "pulse", Accent = Theme.Blue };
    private readonly KpiCard _kAlerts = new() { Title = "Toplam alarm", IconKind = "alert", Accent = Theme.Red };
    private readonly KpiCard _kOpen = new() { Title = "Açık alarm", IconKind = "layers", Accent = Theme.Orange };
    private readonly KpiCard _kLive = new() { Title = "Canlı akış", IconKind = "graph", Accent = Theme.Accent };
    private readonly DonutChart _donut = new();
    private readonly TrendChart _trend = new();
    private readonly StatusPill _stream = new();
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly BindingList<LiveRow> _rows = new();
    private readonly Dictionary<string, int> _decisions = new() { ["ALLOW"] = 0, ["REVIEW"] = 0, ["ALERT"] = 0, ["BLOCK"] = 0 };
    private readonly CancellationTokenSource _cts = new();
    private readonly System.Windows.Forms.Timer _poll = new() { Interval = 4000 };
    private int _liveCount;
    private double _riskSum;
    private int? _firstTotal;
    private readonly System.Collections.Concurrent.ConcurrentQueue<LiveRow> _pending = new();
    private readonly System.Windows.Forms.Timer _flush = new() { Interval = 250 };

    public sealed class LiveRow
    {
        public string Zaman { get; init; } = "";
        public string Islem { get; init; } = "";
        public string Gonderen { get; init; } = "";
        public string Alici { get; init; } = "";
        public double Tutar { get; init; }
        public double Risk { get; init; }
        public string Karar { get; init; } = "";
        public string Kurallar { get; init; } = "";
    }

    public FrmDashboard() : base("Genel Bakış", "Gerçek zamanlı işlem skorlama ve alarm izleme")
    {
        var s = Theme.Scale(this);
        _stream.Set("Canlı akış bağlanıyor…", Theme.Faint);
        _stream.Margin = new Padding(0, (int)(6 * s), 0, 0);
        Actions.Controls.Add(_stream);

        // KPI satırı
        var kpis = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(132 * s), ColumnCount = 4, RowCount = 1, BackColor = Theme.Bg };
        for (var i = 0; i < 4; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        var cards = new[] { _kTx, _kAlerts, _kOpen, _kLive };
        for (var i = 0; i < cards.Length; i++)
        {
            cards[i].Dock = DockStyle.Fill;
            cards[i].Margin = new Padding(0, 0, i < 3 ? (int)(16 * s) : 0, 0);
            kpis.Controls.Add(cards[i], i, 0);
        }

        // Canlı akış kartı
        var feed = new CardPanel("Canlı işlem akışı", "SSE · son 200 işlem") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, (int)(16 * s), 0) };
        SetupGrid();
        feed.Controls.Add(_grid);

        // Sağ kolon
        var decisionCard = new CardPanel("Karar dağılımı", "canlı akış") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, (int)(16 * s)) };
        _donut.Dock = DockStyle.Fill;
        _donut.CenterLabel = "işlem";
        decisionCard.Controls.Add(_donut);
        var trendCard = new CardPanel("Risk trendi", "0 – 1 skor") { Dock = DockStyle.Fill };
        _trend.Dock = DockStyle.Fill;
        trendCard.Controls.Add(_trend);
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Bg };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        right.Controls.Add(decisionCard, 0, 0);
        right.Controls.Add(trendCard, 0, 1);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Bg };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(340 * s)));
        main.Controls.Add(feed, 0, 0);
        main.Controls.Add(right, 1, 0);

        Body.Controls.Add(main);
        Body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = (int)(16 * s), BackColor = Theme.Bg });
        Body.Controls.Add(kpis);

        RefreshDonut();
        Shown += async (_, _) => { await RunAsync(RefreshKpiAsync); _ = StartStreamAsync(); };
        _poll.Tick += async (_, _) => { try { await RefreshKpiAsync(); } catch (Exception) { /* KPI yoklaması sessizce bir sonraki turu bekler */ } };
        _flush.Tick += (_, _) => FlushPending();
        _flush.Start();
        _poll.Start();
    }

    /// <summary>Gömülü formda FormClosing tetiklenmediği için akış ve zamanlayıcı burada sonlandırılır.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _cts.Cancel(); _poll.Dispose(); _flush.Dispose(); _cts.Dispose(); }
        base.Dispose(disposing);
    }

    private void SetupGrid()
    {
        var s = Theme.Scale(this);
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        GridStyler.Apply(_grid, _view);
        _grid.DataSource = _rows;
        foreach (var n in new[] { nameof(LiveRow.Zaman), nameof(LiveRow.Islem), nameof(LiveRow.Gonderen), nameof(LiveRow.Alici), nameof(LiveRow.Tutar), nameof(LiveRow.Risk), nameof(LiveRow.Karar), nameof(LiveRow.Kurallar) })
            _view.Columns.AddVisible(n);
        GridStyler.Prepare(_view);
        _view.Columns[nameof(LiveRow.Gonderen)].Caption = "GÖNDEREN";
        _view.Columns[nameof(LiveRow.Alici)].Caption = "ALICI";
        _view.Columns[nameof(LiveRow.Islem)].Caption = "İŞLEM";
        _view.Columns[nameof(LiveRow.Kurallar)].Caption = "KURALLAR";
        _view.Columns[nameof(LiveRow.Tutar)].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _view.Columns[nameof(LiveRow.Tutar)].DisplayFormat.FormatString = "n2";
        GridStyler.Align(_view.Columns[nameof(LiveRow.Tutar)], DevExpress.Utils.HorzAlignment.Far);
        _view.Columns[nameof(LiveRow.Zaman)].Width = 84;
        _view.Columns[nameof(LiveRow.Islem)].Width = 112;
        _view.Columns[nameof(LiveRow.Gonderen)].Width = 110;
        _view.Columns[nameof(LiveRow.Alici)].Width = 110;
        _view.Columns[nameof(LiveRow.Tutar)].Width = 96;
        _view.Columns[nameof(LiveRow.Risk)].Width = 150;
        _view.Columns[nameof(LiveRow.Karar)].Width = 96;
        _view.Columns[nameof(LiveRow.Kurallar)].Width = 90;
        GridStyler.PadText(_view, s, nameof(LiveRow.Zaman), nameof(LiveRow.Islem), nameof(LiveRow.Gonderen), nameof(LiveRow.Alici), nameof(LiveRow.Tutar), nameof(LiveRow.Kurallar));
        GridStyler.BarColumn(_view, nameof(LiveRow.Risk), s, null, "0.000");
        GridStyler.ChipColumn(_view, nameof(LiveRow.Karar), t => Theme.Decision(t), s);
    }

    private async Task RefreshKpiAsync()
    {
        var h = await Session.Api.GetHealthAsync();
        var all = await Session.Api.GetAlertsAsync(limit: 1);
        var open = await Session.Api.GetAlertsAsync("OPEN", limit: 1);
        _firstTotal ??= h.processed_transactions;
        var gain = h.processed_transactions - _firstTotal.Value;
        _kTx.Push(h.processed_transactions);
        _kTx.Set(h.processed_transactions.ToString("n0"), gain > 0 ? $"▲ {gain:n0} bu oturumda" : "oturum başlangıcı", gain > 0 ? Theme.Green : Theme.Muted);
        _kAlerts.Push(all.total);
        _kAlerts.Set(all.total.ToString("n0"), $"eşik ≥ {h.alert_threshold:0.00}", Theme.Muted);
        _kOpen.Push(open.total);
        _kOpen.Set(open.total.ToString("n0"), all.total > 0 ? $"toplamın %{100.0 * open.total / all.total:0} · analist bekliyor" : "—", open.total > 0 ? Theme.Orange : Theme.Muted);
    }

    /// <summary>SSE akışını okur; kopma durumunda iptal edilene kadar 3 sn arayla yeniden bağlanır.</summary>
    private async Task StartStreamAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                _stream.Set("Canlı akışa bağlanıyor…", Theme.Yellow);
                var first = true;
                await Task.Run(() => Session.Api.ReadStreamAsync(ev =>
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try
                    {
                        if (ev.Type == "transaction" && Parse(ev.Data) is { } row) _pending.Enqueue(row);
                        if (first)
                        {
                            first = false;
                            BeginInvoke(() => _stream.Set("Canlı akış bağlı", Theme.Green));
                        }
                    }
                    catch (InvalidOperationException) { /* tutamak yok edildi */ }
                }, _cts.Token));
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException) { }
            if (_cts.IsCancellationRequested || IsDisposed) break;
            _stream.Set("Yeniden bağlanıyor…", Theme.Red);
            try { await Task.Delay(3000, _cts.Token); } catch (OperationCanceledException) { break; }
        }
    }

    private static LiveRow? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.TryGetProperty("data", out var inner) && inner.ValueKind == JsonValueKind.Object) r = inner;
            var hits = r.TryGetProperty("rule_hits", out var h) && h.ValueKind == JsonValueKind.Array
                ? string.Join(", ", h.EnumerateArray().Select(x => x.GetProperty("rule_id").GetString()))
                : "";
            return new LiveRow
            {
                Zaman = DateTime.Now.ToString("HH:mm:ss"), Islem = r.GetProperty("transaction_id").GetString() ?? "",
                Gonderen = r.GetProperty("sender_account_id").GetString() ?? "", Alici = r.GetProperty("receiver_account_id").GetString() ?? "",
                Tutar = r.GetProperty("amount").GetDouble(), Risk = r.GetProperty("risk_score").GetDouble(),
                Karar = r.GetProperty("decision").GetString() ?? "", Kurallar = hits,
            };
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    /// <summary>Biriken olayları tek seferde gride ve grafiklere uygular (olay başına yeniden çizim yok).</summary>
    private void FlushPending()
    {
        if (_pending.IsEmpty) return;
        var any = false;
        _rows.RaiseListChangedEvents = false;
        while (_pending.TryDequeue(out var row))
        {
            any = true;
            _rows.Insert(0, row);
            if (_rows.Count > 200) _rows.RemoveAt(_rows.Count - 1);
            _liveCount++;
            _riskSum += row.Risk;
            if (_decisions.ContainsKey(row.Karar)) _decisions[row.Karar]++;
            _trend.Push(row.Risk);
        }
        _rows.RaiseListChangedEvents = true;
        if (!any) return;
        _rows.ResetBindings();
        _kLive.Push(_liveCount);
        _kLive.Set(_liveCount.ToString("n0") + " olay", $"ortalama risk {_riskSum / _liveCount:0.000}", Theme.Muted);
        RefreshDonut();
    }

    private void RefreshDonut() => _donut.SetSegments(_decisions.Select(kv => (kv.Key, (double)kv.Value, Theme.Decision(kv.Key))));
}
