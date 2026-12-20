using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Alarm kuyruğu: durum çipleri ve minimum skor filtresi, çift tıkla detay.</summary>
public sealed class FrmAlarmlar : FrmBase
{
    private static readonly string[] Statuses = { "Tümü", "OPEN", "INVESTIGATING", "ESCALATED", "CONFIRMED_FRAUD", "FALSE_POSITIVE", "CLOSED" };

    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly Segmented _status = new() { Dock = DockStyle.Top };
    private readonly SpinEdit _min = new() { Width = 80 };
    private readonly CardPanel _card = new("Alarm kuyruğu") { Dock = DockStyle.Fill };
    private List<AlertItem> _items = new();

    public FrmAlarmlar() : base("Alarmlar", "Kural + ML hibrit skorlamanın ürettiği alarm kuyruğu · detay için çift tıklayın")
    {
        var s = Theme.Scale(this);
        _min.Properties.MinValue = 0;
        _min.Properties.MaxValue = 1;
        _min.Properties.Increment = 0.05m;
        _min.Properties.DisplayFormat.FormatString = "0.00";
        _min.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _min.Value = 0;
        var refresh = new PillButton("Yenile", true, 100) { Height = (int)(34 * s) };
        refresh.Margin = new Padding((int)(12 * s), (int)(2 * s), 0, 0);
        AddField("Min. skor", _min);
        Actions.Controls.Add(refresh);

        _status.SetItems(Statuses);
        _status.Height = (int)(44 * s);
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        GridStyler.Apply(_grid, _view, filterRow: false);
        GridStyler.PadText(_view, s, "Alarm", "Islem", "Tutar", "Para", "Gonderen", "Alici", "Kanal", "Zaman");
        GridStyler.BarColumn(_view, "Risk", s, null, "0.000");
        GridStyler.ChipColumn(_view, "Durum", t => Theme.Status(t), s);
        _card.Controls.Add(_grid);
        Body.Controls.Add(_card);
        Body.Controls.Add(_status);
        Body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = (int)(4 * s), BackColor = Theme.Bg });

        refresh.Click += async (_, _) => await RunAsync(LoadAsync);
        _min.EditValueChanged += async (_, _) => await RunAsync(LoadAsync);
        _status.SelectedChanged += async (_, _) => await RunAsync(LoadAsync);
        _view.DoubleClick += async (_, _) =>
        {
            var hit = _view.CalcHitInfo(_grid.PointToClient(Control.MousePosition));
            if (hit.InRow) await OpenSelectedAsync();
        };
        Shown += async (_, _) => await RunAsync(LoadAsync);
    }

    private int _loadSeq;

    private async Task LoadAsync()
    {
        var seq = ++_loadSeq;
        var status = _status.SelectedIndex > 0 ? _status.SelectedText : null;
        var list = await Session.Api.GetAlertsAsync(status, (double)_min.Value);
        if (seq != _loadSeq) return; // daha yeni bir yükleme başladı: eski yanıtı at
        _items = list.items;
        _grid.DataSource = _items.Select(a => new AlertRow(a.alert_id, a.transaction_id, a.status, a.risk_score, a.amount,
            a.currency ?? "", a.sender_account_id ?? "", a.receiver_account_id ?? "", a.channel ?? "", a.transaction_timestamp ?? "")).ToList();
        _view.Columns.Clear();
        _view.PopulateColumns();
        GridStyler.Prepare(_view);
        _view.Columns["Islem"].Caption = "İŞLEM";
        _view.Columns["Gonderen"].Caption = "GÖNDEREN";
        _view.Columns["Alici"].Caption = "ALICI";
        _view.Columns["Tutar"].DisplayFormat.FormatString = "n2";
        _view.Columns["Tutar"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        GridStyler.Align(_view.Columns["Tutar"], DevExpress.Utils.HorzAlignment.Far);
        _view.Columns["Risk"].SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
        _view.Columns["Alarm"].Width = 60;
        _view.Columns["Islem"].Width = 100;
        _view.Columns["Durum"].Width = 150;
        _view.Columns["Risk"].Width = 170;
        _view.Columns["Tutar"].Width = 110;
        _view.Columns["Para"].Width = 60;
        _view.Columns["Kanal"].Width = 90;
        _card.Subtitle = $"{_items.Count} / {list.total} alarm";
    }

    private async Task OpenSelectedAsync()
    {
        if (_view.GetFocusedRow() is not AlertRow row) return;
        await RunAsync(async () =>
        {
            var alert = await Session.Api.GetAlertAsync(row.Alarm);
            using var dlg = new FrmAlarmDetay(alert);
            if (dlg.ShowDialog(this) == DialogResult.OK) await LoadAsync();
        });
    }
}
