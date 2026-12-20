using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Tek alarmın detayı: kural isabetleri, SHAP etkenleri, soruşturma ve analist kararı (HITL).</summary>
public sealed class FrmAlarmDetay : FrmBase
{
    private readonly AlertItem _alert;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly MemoEdit _memo = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _note = new() { Width = 300 };

    public FrmAlarmDetay(AlertItem alert) : base($"Alarm #{alert.alert_id}", $"{alert.transaction_id} · {alert.sender_account_id} → {alert.receiver_account_id}")
    {
        _alert = alert;
        var s = Theme.Scale(this);
        Size = new Size(1240, 780);

        // Üst KPI satırı
        var kpis = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(128 * s), ColumnCount = 4, BackColor = Theme.Bg };
        for (var i = 0; i < 4; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        var risk = new KpiCard { Title = "Risk skoru", IconKind = "alert", Accent = Theme.Risk(alert.risk_score) };
        risk.Set(alert.risk_score.ToString("0.000"), alert.ml_score is { } ml ? $"ML {ml:0.000}" + (alert.graph_score is { } gs ? $" · graf {gs:0.00}" : "") : "kural tabanlı", Theme.Muted);
        var st = new KpiCard { Title = "Durum", IconKind = "layers", Accent = Theme.Status(alert.status) };
        st.Set(alert.status, alert.resolution_note ?? "analist kararı bekliyor", Theme.Muted);
        var amt = new KpiCard { Title = "Tutar", IconKind = "pulse", Accent = Theme.Blue };
        amt.Set($"{alert.amount:n2} {alert.currency}", alert.transaction_timestamp ?? "", Theme.Muted);
        var ch = new KpiCard { Title = "Kanal", IconKind = "graph", Accent = Theme.Purple };
        ch.Set(alert.channel ?? "—", $"{alert.reasons.Count} risk etkeni", Theme.Muted);
        var cards = new[] { risk, st, amt, ch };
        for (var i = 0; i < cards.Length; i++)
        {
            cards[i].Dock = DockStyle.Fill;
            cards[i].Margin = new Padding(0, 0, i < 3 ? (int)(16 * s) : 0, 0);
            kpis.Controls.Add(cards[i], i, 0);
        }

        // Etkenler ve soruşturma
        var reasons = new CardPanel("Risk etkenleri", "kural + SHAP") { Dock = DockStyle.Fill };
        reasons.Controls.Add(_grid);
        var inv = new CardPanel("Soruşturma özeti") { Dock = DockStyle.Right, Width = (int)(430 * s) };
        _memo.Properties.ReadOnly = true;
        _memo.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _memo.Properties.Appearance.BackColor = Theme.Surface;
        _memo.Properties.Appearance.ForeColor = Theme.Text;
        _memo.Properties.Appearance.Font = (Font)Theme.Font(10f).Clone();
        _memo.Properties.Appearance.Options.UseBackColor = true;
        _memo.Properties.Appearance.Options.UseForeColor = true;
        _memo.Properties.Appearance.Options.UseFont = true;
        _memo.Text = "Soruşturma özeti için “Soruştur” düğmesine basın.";
        inv.Controls.Add(_memo);

        // Eylem çubuğu
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = (int)(56 * s), BackColor = Theme.Bg, Padding = new Padding(0, (int)(14 * s), 0, 0), WrapContents = false };
        bar.Controls.Add(Pill("Soruştur", true, 120, () => InvestigateAsync()));
        bar.Controls.Add(Pill("Dolandırıcılık onayla", false, 170, () => DecideAsync("CONFIRMED_FRAUD"), Theme.Red));
        bar.Controls.Add(Pill("Yanlış alarm", false, 120, () => DecideAsync("FALSE_POSITIVE")));
        bar.Controls.Add(Pill("Yükselt", false, 100, () => DecideAsync("ESCALATED")));
        bar.Controls.Add(Pill("PDF raporu", false, 110, ShowPdfAsync));
        var lbl = new Label { Text = "Analist notu", AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding((int)(18 * s), (int)(8 * s), (int)(6 * s), 0), Font = Theme.Font(9f) };
        _note.Margin = new Padding(0, (int)(4 * s), 0, 0);
        bar.Controls.Add(lbl);
        bar.Controls.Add(_note);

        Body.Controls.Add(reasons);
        Body.Controls.Add(new Panel { Dock = DockStyle.Right, Width = (int)(16 * s), BackColor = Theme.Bg });
        Body.Controls.Add(inv);
        Body.Controls.Add(bar);
        Body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = (int)(16 * s), BackColor = Theme.Bg });
        Body.Controls.Add(kpis);
        Fill(s);
        Shown += async (_, _) => await RunAsync(LoadInvestigationAsync);
    }

    private PillButton Pill(string text, bool primary, int width, Func<Task> click, Color? tint = null)
    {
        var s = Theme.Scale(this);
        var b = new PillButton(text, primary, width) { Height = (int)(36 * s), Margin = new Padding(0, 0, (int)(10 * s), 0) };
        if (tint is { } t) b.Tint = t;
        b.Click += async (_, _) =>
        {
            b.Enabled = false;
            try { await click(); }
            finally { if (!IsDisposed) b.Enabled = true; }
        };
        return b;
    }

    private void Fill(float s)
    {
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        GridStyler.Apply(_grid, _view);
        var max = Math.Max(0.0001, _alert.reasons.Count == 0 ? 0 : _alert.reasons.Max(r => Math.Abs(r.shap_value)));
        var rows = _alert.reasons
            .OrderByDescending(r => r.family == "rule").ThenByDescending(r => Math.Abs(r.shap_value))
            .Select(r => new ReasonRow
            {
                Tur = r.family == "rule" ? "KURAL" : r.family == "graph" ? "GRAF" : "ML (SHAP)",
                Etken = r.feature,
                Etki = Math.Round(Math.Abs(r.shap_value) / max, 3),
                Aciklama = r.description,
            }).ToList();
        _grid.DataSource = rows;
        _view.PopulateColumns();
        GridStyler.Prepare(_view);
        _view.Columns["Aciklama"].Caption = "AÇIKLAMA";
        _view.Columns["Tur"].Caption = "TÜR";
        _view.Columns["Tur"].Width = 100;
        _view.Columns["Etken"].Width = 150;
        _view.Columns["Etki"].Width = 150;
        _view.Columns["Aciklama"].Width = 420;
        GridStyler.PadText(_view, s, "Etken", "Aciklama");
        GridStyler.BarColumn(_view, "Etki", s, null, "0%");
        GridStyler.ChipColumn(_view, "Tur", t => t == "KURAL" ? Theme.Yellow : t == "GRAF" ? Theme.Purple : Theme.Blue, s);
    }

    private sealed class ReasonRow
    {
        public string Tur { get; init; } = "";
        public string Etken { get; init; } = "";
        public double Etki { get; init; }
        public string Aciklama { get; init; } = "";
    }

    private async Task LoadInvestigationAsync()
    {
        var inv = await Session.Api.GetInvestigationAsync(_alert.alert_id);
        if (inv is not null && !IsDisposed) ShowInvestigation(inv);
    }

    private void ShowInvestigation(Investigation inv)
        => _memo.Text = $"Tipoloji: {inv.suspected_typology}\r\nGüven: {inv.confidence_score:0.00}\r\nÖnerilen aksiyon: {inv.recommended_action}\r\n\r\n{inv.executive_summary_tr}";

    private Task InvestigateAsync() => RunAsync(async () =>
    {
        var inv = await Session.Api.InvestigateAsync(_alert.alert_id);
        if (inv is null) XtraMessageBox.Show(this, "Soruşturma üretilemedi.", "AegisGraph");
        else ShowInvestigation(inv);
    });

    /// <summary>Analist kararını sunucuya yazar (Human-in-the-Loop).</summary>
    private Task DecideAsync(string status) => RunAsync(async () =>
    {
        if (status == "CONFIRMED_FRAUD" && XtraMessageBox.Show(this,
                "Bu alarm dolandırıcılık olarak onaylanacak. Emin misiniz?", "AegisGraph",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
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
