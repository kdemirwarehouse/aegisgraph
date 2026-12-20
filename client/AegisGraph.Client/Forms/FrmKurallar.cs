using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Kural kataloğu (R01…R13) ve geçerli eşikler (salt okunur).</summary>
public sealed class FrmKurallar : FrmBase
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly GridControl _thr = new() { Dock = DockStyle.Fill };
    private readonly GridView _thrView = new();
    private readonly CardPanel _rulesCard = new("Kural kataloğu") { Dock = DockStyle.Fill };
    private readonly StatusPill _mode = new();

    public FrmKurallar() : base("Kurallar", "Noisy-OR ile birleşen, doğrulama bölmesinde ayarlanmış kural motoru")
    {
        var s = Theme.Scale(this);
        _mode.Set("yükleniyor…", Theme.Faint);
        _mode.Margin = new Padding(0, (int)(6 * s), 0, 0);
        Actions.Controls.Add(_mode);

        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        GridStyler.Apply(_grid, _view);
        _thr.MainView = _thrView;
        _thr.ViewCollection.Add(_thrView);
        _thrView.GridControl = _thr;
        GridStyler.Apply(_thr, _thrView);
        _thrView.RowHeight = 40;
        GridStyler.PadText(_view, s, "Kural", "Ad", "Tipoloji", "Aciklama");
        GridStyler.ChipColumn(_view, "Siddet", t => Theme.Severity(t), s);
        GridStyler.BarColumn(_view, "Agirlik", s, null, "0.00");
        GridStyler.PadText(_thrView, s, "Esik", "Deger");

        _rulesCard.Controls.Add(_grid);
        var thrCard = new CardPanel("Eşikler ve parametreler") { Dock = DockStyle.Right, Width = (int)(380 * s) };
        thrCard.Controls.Add(_thr);
        Body.Controls.Add(_rulesCard);
        Body.Controls.Add(new Panel { Dock = DockStyle.Right, Width = (int)(16 * s), BackColor = Theme.Bg });
        Body.Controls.Add(thrCard);
        Shown += async (_, _) => await RunAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        var cat = await Session.Api.GetRulesAsync();
        _mode.Set($"Mod: {cat.mode.ToUpperInvariant()}  ·  motor {(cat.enabled ? "açık" : "kapalı")}", cat.enabled ? Theme.Green : Theme.Red);
        _mode.Left = Actions.Width - _mode.Width;
        _rulesCard.Subtitle = $"{cat.rules.Count} kural";
        _grid.DataSource = cat.rules.Select(r => new RuleRow { Kural = r.rule_id, Ad = r.name, Tipoloji = r.typology, Siddet = r.severity, Agirlik = r.weight, Aciklama = r.description }).ToList();
        _view.PopulateColumns();
        GridStyler.Prepare(_view);
        _view.Columns["Siddet"].Caption = "ŞİDDET";
        _view.Columns["Agirlik"].Caption = "AĞIRLIK";
        _view.Columns["Aciklama"].Caption = "AÇIKLAMA";
        _view.Columns["Kural"].Width = 60;
        _view.Columns["Ad"].Width = 200;
        _view.Columns["Tipoloji"].Width = 130;
        _view.Columns["Siddet"].Width = 110;
        _view.Columns["Agirlik"].Width = 150;
        _view.Columns["Aciklama"].Width = 420;
        _thr.DataSource = cat.thresholds.Select(k => new ThresholdRow { Esik = k.Key, Deger = k.Value.ToString() }).ToList();
        _thrView.PopulateColumns();
        GridStyler.Prepare(_thrView);
        _thrView.Columns["Esik"].Caption = "EŞİK / PARAMETRE";
        _thrView.Columns["Deger"].Caption = "DEĞER";
        _thrView.Columns["Deger"].Width = 90;
    }

    private sealed class RuleRow
    {
        public string Kural { get; init; } = "";
        public string Ad { get; init; } = "";
        public string Tipoloji { get; init; } = "";
        public string Siddet { get; init; } = "";
        public double Agirlik { get; init; }
        public string Aciklama { get; init; } = "";
    }

    private sealed class ThresholdRow
    {
        public string Esik { get; init; } = "";
        public string Deger { get; init; } = "";
    }
}
