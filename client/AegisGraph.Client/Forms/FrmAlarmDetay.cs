using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Tek alarmın detayı: kural isabetleri, SHAP etkenleri, soruşturma ve analist kararı (HITL).</summary>
public sealed class FrmAlarmDetay : FrmBase
{
    private readonly AlertItem _alert;
    private readonly LabelControl _header = new() { Dock = DockStyle.Top, Height = 54, Padding = new Padding(8) };
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly MemoEdit _memo = new() { Dock = DockStyle.Bottom, Height = 150 };
    private readonly MemoEdit _note = new() { Width = 260, Height = 30 };

    public FrmAlarmDetay(AlertItem alert) : base($"Alarm #{alert.alert_id} — {alert.transaction_id}")
    {
        _alert = alert;
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowAutoFilterRow = true;
        _memo.Properties.ReadOnly = true;
        _memo.Text = "Soruşturma özeti için “Soruştur” düğmesine basın.";

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(6) };
        buttons.Controls.Add(Button("Soruştur", async () => await InvestigateAsync()));
        buttons.Controls.Add(Button("Dolandırıcılık onayla", () => DecideAsync("CONFIRMED_FRAUD")));
        buttons.Controls.Add(Button("Yanlış alarm", () => DecideAsync("FALSE_POSITIVE")));
        buttons.Controls.Add(Button("Yükselt", () => DecideAsync("ESCALATED")));
        buttons.Controls.Add(Button("PDF raporu", ShowPdfAsync));
        buttons.Controls.Add(new LabelControl { Text = "Not:", Padding = new Padding(10, 6, 0, 0) });
        buttons.Controls.Add(_note);

        Controls.Add(_grid);
        Controls.Add(_memo);
        Controls.Add(buttons);
        Controls.Add(_header);
        Fill();
        Shown += async (_, _) => await RunAsync(LoadInvestigationAsync);
    }

    private static SimpleButton Button(string text, Func<Task> click)
    {
        var b = new SimpleButton { Text = text, Width = 150 };
        b.Click += async (_, _) => await click();
        return b;
    }

    private void Fill()
    {
        _header.Appearance.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _header.AutoSizeMode = LabelAutoSizeMode.None;
        _header.Text = $"Risk {_alert.risk_score:0.000}  ·  Durum: {_alert.status}  ·  Tutar: {_alert.amount:n2} {_alert.currency}\n" +
                       $"Gönderen {_alert.sender_account_id} → Alıcı {_alert.receiver_account_id}  ·  Kanal: {_alert.channel}";
        var max = Math.Max(0.0001, _alert.reasons.Max(r => Math.Abs(r.shap_value)));
        var rows = _alert.reasons
            .OrderByDescending(r => r.family == "rule").ThenByDescending(r => Math.Abs(r.shap_value))
            .Select(r => new
            {
                Tur = r.family == "rule" ? "KURAL" : r.family == "graph" ? "GRAF" : "ML (SHAP)",
                Etken = r.feature,
                Etki = Math.Round(Math.Abs(r.shap_value) / max * 100),
                Aciklama = r.description,
            }).ToList();
        _grid.DataSource = rows;
        _view.PopulateColumns();
        var bar = new RepositoryItemProgressBar { Minimum = 0, Maximum = 100, ShowTitle = true };
        _grid.RepositoryItems.Add(bar);
        _view.Columns["Etki"].ColumnEdit = bar;
        _view.Columns["Aciklama"].Caption = "Açıklama";
        _view.Columns["Aciklama"].Width = 520;
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _view.GetRowCellValue(e.RowHandle, "Tur") as string == "KURAL")
                e.Appearance.BackColor = Color.FromArgb(255, 244, 214);
        };
    }

    private Task LoadInvestigationAsync() => Task.Run(async () =>
    {
        var inv = await Session.Api.GetInvestigationAsync(_alert.alert_id);
        if (inv is not null) BeginInvoke(() => ShowInvestigation(inv));
    });

    private void ShowInvestigation(Investigation inv)
        => _memo.Text = $"Tipoloji: {inv.suspected_typology} (güven {inv.confidence_score:0.00}) · Önerilen: {inv.recommended_action}\r\n\r\n{inv.executive_summary_tr}";

    private Task InvestigateAsync() => RunAsync(async () =>
    {
        var inv = await Session.Api.InvestigateAsync(_alert.alert_id);
        if (inv is null) XtraMessageBox.Show(this, "Soruşturma üretilemedi.", "AegisGraph");
        else ShowInvestigation(inv);
    });

    /// <summary>Analist kararını sunucuya yazar (Human-in-the-Loop).</summary>
    private Task DecideAsync(string status) => RunAsync(async () =>
    {
        await Session.Api.UpdateAlertAsync(_alert.alert_id, status, string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text);
        XtraMessageBox.Show(this, $"Karar kaydedildi: {status}", "AegisGraph");
        DialogResult = DialogResult.OK;
        Close();
    });

    private Task ShowPdfAsync() => RunAsync(async () =>
    {
        var f = new FrmRaporlar { StartPosition = FormStartPosition.CenterScreen };
        f.Show(this);
        await f.OpenAlertAsync(_alert.alert_id);
    });
}
