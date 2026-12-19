using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Alarm listesi: durum ve minimum skor filtresi, çift tıkla detay.</summary>
public sealed class FrmAlarmlar : FrmBase
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly ComboBoxEdit _status = new() { Width = 150 };
    private readonly SpinEdit _min = new() { Width = 70 };
    private readonly LabelControl _count = new() { Padding = new Padding(12, 6, 0, 0) };
    private List<AlertItem> _items = new();

    public FrmAlarmlar() : base("Alarmlar")
    {
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowAutoFilterRow = true;
        _view.OptionsView.ShowGroupPanel = true;

        _status.Properties.Items.AddRange(new[] { "(tümü)", "OPEN", "INVESTIGATING", "ESCALATED", "CONFIRMED_FRAUD", "FALSE_POSITIVE", "CLOSED" });
        _status.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _status.SelectedIndex = 0;
        _min.Properties.MinValue = 0;
        _min.Properties.MaxValue = 1;
        _min.Properties.Increment = 0.05m;
        _min.Properties.DisplayFormat.FormatString = "0.00";
        _min.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _min.Value = 0;
        var refresh = new SimpleButton { Text = "Yenile", Width = 90 };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        bar.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Durum:", Padding = new Padding(0, 6, 0, 0) }, _status,
            new LabelControl { Text = "Min. skor:", Padding = new Padding(12, 6, 0, 0) }, _min, refresh, _count,
        });
        Controls.Add(_grid);
        Controls.Add(bar);

        refresh.Click += async (_, _) => await RunAsync(LoadAsync);
        _status.SelectedIndexChanged += async (_, _) => await RunAsync(LoadAsync);
        _view.DoubleClick += async (_, _) => await OpenSelectedAsync();
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0) return;
            if (_view.GetRowCellValue(e.RowHandle, "Risk") is double r && r >= 0.9) e.Appearance.BackColor = Color.FromArgb(255, 226, 226);
        };
        Shown += async (_, _) => await RunAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        var status = _status.SelectedIndex > 0 ? _status.Text : null;
        var list = await Session.Api.GetAlertsAsync(status, (double)_min.Value);
        _items = list.items;
        _grid.DataSource = _items.Select(a => new AlertRow(a.alert_id, a.transaction_id, a.status, a.risk_score, a.amount,
            a.currency ?? "", a.sender_account_id ?? "", a.receiver_account_id ?? "", a.channel ?? "", a.transaction_timestamp ?? "")).ToList();
        _view.PopulateColumns();
        _view.Columns["Risk"].DisplayFormat.FormatString = "0.000";
        _view.Columns["Risk"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _view.Columns["Tutar"].DisplayFormat.FormatString = "n2";
        _view.Columns["Tutar"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _view.Columns["Risk"].SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
        _view.BestFitColumns();
        _count.Text = $"Toplam {list.total} alarm, gösterilen {_items.Count}";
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
