using System.Text.Json;
using AegisGraph.Client.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>KPI kutucukları ve SSE ile beslenen canlı işlem akışı.</summary>
public sealed class FrmDashboard : FrmBase
{
    private readonly TileControl _tiles = new() { Dock = DockStyle.Top, Height = 140, ItemSize = 110 };
    private readonly TileItem _tTx = Tile("Toplam işlem", Color.FromArgb(32, 84, 147));
    private readonly TileItem _tAlerts = Tile("Toplam alarm", Color.FromArgb(166, 38, 57));
    private readonly TileItem _tOpen = Tile("Açık alarm", Color.FromArgb(200, 120, 20));
    private readonly TileItem _tLive = Tile("Canlı akış", Color.FromArgb(40, 120, 70));
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly List<LiveRow> _rows = new();
    private readonly CancellationTokenSource _cts = new();
    private int _liveCount;

    private sealed record LiveRow(string Zaman, string Islem, string Gonderen, string Alici, double Tutar, double Risk, string Karar, string Kurallar);

    public FrmDashboard() : base("Dashboard")
    {
        var group = new TileGroup();
        _tiles.Groups.Add(group);
        foreach (var t in new[] { _tTx, _tAlerts, _tOpen, _tLive }) { t.ItemSize = TileItemSize.Wide; group.Items.Add(t); }
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        Controls.Add(_grid);
        Controls.Add(_tiles);
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0) return;
            var karar = _view.GetRowCellValue(e.RowHandle, "Karar") as string;
            if (karar is "ALERT" or "BLOCK") e.Appearance.BackColor = Color.FromArgb(255, 226, 226);
            else if (karar == "REVIEW") e.Appearance.BackColor = Color.FromArgb(255, 244, 214);
        };
        Shown += async (_, _) => { await RunAsync(RefreshKpiAsync); _ = StartStreamAsync(); };
        FormClosing += (_, _) => _cts.Cancel();
    }

    private static TileItem Tile(string title, Color color)
    {
        var t = new TileItem { AppearanceItem = { Normal = { BackColor = color, ForeColor = Color.White } } };
        t.Elements.Add(new TileItemElement { Text = title, TextAlignment = TileItemContentAlignment.TopLeft });
        t.Elements.Add(new TileItemElement { Text = "—", TextAlignment = TileItemContentAlignment.MiddleCenter, Appearance = { Normal = { Font = new Font("Segoe UI", 20f, FontStyle.Bold) } } });
        return t;
    }

    private static void SetValue(TileItem t, string value) => t.Elements[1].Text = value;

    private async Task RefreshKpiAsync()
    {
        var h = await Session.Api.GetHealthAsync();
        var all = await Session.Api.GetAlertsAsync(limit: 1);
        var open = await Session.Api.GetAlertsAsync("OPEN", limit: 1);
        SetValue(_tTx, h.processed_transactions.ToString("n0"));
        SetValue(_tAlerts, all.total.ToString("n0"));
        SetValue(_tOpen, open.total.ToString("n0"));
    }

    private async Task StartStreamAsync()
    {
        try
        {
            await Task.Run(() => Session.Api.ReadStreamAsync(ev =>
            {
                if (ev.Type != "transaction") return;
                var row = Parse(ev.Data);
                if (row is not null && IsHandleCreated && !IsDisposed) BeginInvoke(() => AddRow(row));
            }, _cts.Token));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException) { }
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
            return new LiveRow(DateTime.Now.ToString("HH:mm:ss"), r.GetProperty("transaction_id").GetString() ?? "",
                r.GetProperty("sender_account_id").GetString() ?? "", r.GetProperty("receiver_account_id").GetString() ?? "",
                r.GetProperty("amount").GetDouble(), r.GetProperty("risk_score").GetDouble(),
                r.GetProperty("decision").GetString() ?? "", hits);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    private void AddRow(LiveRow row)
    {
        _rows.Insert(0, row);
        if (_rows.Count > 200) _rows.RemoveAt(_rows.Count - 1);
        SetValue(_tLive, (++_liveCount).ToString("n0") + " olay");
        _grid.DataSource = _rows.ToList();
        if (_view.Columns.Count > 0 && _view.Columns["Risk"] is { } c) c.DisplayFormat.FormatString = "0.000";
        if (_liveCount == 1) { _view.PopulateColumns(); _view.Columns["Risk"].DisplayFormat.FormatString = "0.000"; _view.Columns["Risk"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; _view.BestFitColumns(); }
        if (_liveCount % 10 == 0) _ = RunAsync(RefreshKpiAsync);
    }
}
