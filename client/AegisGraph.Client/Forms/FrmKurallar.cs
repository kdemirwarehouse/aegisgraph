using AegisGraph.Client.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AegisGraph.Client.Forms;

/// <summary>Kural kataloğu (R01…R13) ve geçerli eşikler (salt okunur).</summary>
public sealed class FrmKurallar : FrmBase
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly GridControl _thr = new() { Dock = DockStyle.Right, Width = 340 };
    private readonly GridView _thrView = new();
    private readonly LabelControl _info = new() { Dock = DockStyle.Top, Height = 30, Padding = new Padding(8, 8, 0, 0) };

    public FrmKurallar() : base("Kural Kataloğu")
    {
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.GridControl = _grid;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _thr.MainView = _thrView;
        _thr.ViewCollection.Add(_thrView);
        _thrView.GridControl = _thr;
        _thrView.OptionsBehavior.Editable = false;
        _thrView.OptionsView.ShowGroupPanel = false;
        Controls.Add(_grid);
        Controls.Add(_thr);
        Controls.Add(_info);
        Shown += async (_, _) => await RunAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        var cat = await Session.Api.GetRulesAsync();
        _info.Text = $"Mod: {cat.mode.ToUpperInvariant()}  ·  Kural motoru: {(cat.enabled ? "açık" : "kapalı")}  ·  {cat.rules.Count} kural";
        _grid.DataSource = cat.rules.Select(r => new { Kural = r.rule_id, Ad = r.name, Tipoloji = r.typology, Siddet = r.severity, Agirlik = r.weight, Aciklama = r.description }).ToList();
        _view.PopulateColumns();
        _view.Columns["Siddet"].Caption = "Şiddet";
        _view.Columns["Agirlik"].Caption = "Ağırlık";
        _view.Columns["Aciklama"].Caption = "Açıklama";
        _view.BestFitColumns();
        _thr.DataSource = cat.thresholds.Select(k => new { Esik = k.Key, Deger = k.Value.ToString() }).ToList();
        _thrView.PopulateColumns();
        _thrView.Columns["Esik"].Caption = "Eşik / parametre";
        _thrView.Columns["Deger"].Caption = "Değer";
        _thrView.BestFitColumns();
    }
}
