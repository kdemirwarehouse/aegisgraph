using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Hesap ağ haritası: merkez hesap, paylaşılan cihaz/IP ve para akışı (koyu, özel çizimli GraphCanvas).</summary>
public sealed class FrmGraf : FrmBase
{
    private const int MaxNodes = 60;

    private readonly GraphCanvas _canvas = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _account = new() { Width = 150 };
    private readonly SpinEdit _hops = new() { Width = 60 };
    private readonly CardPanel _card = new("Hesap ilişki ağı") { Dock = DockStyle.Fill };

    public FrmGraf(string? accountId = null) : base("Ağ Haritası", "Ortak cihaz, IP bloğu ve para akışı")
    {
        var s = Theme.Scale(this);
        _hops.Properties.MinValue = 1;
        _hops.Properties.MaxValue = 3;
        _hops.Value = 1;
        _account.Text = accountId ?? "";
        var go = new PillButton("Haritayı çiz", true, 130) { Height = (int)(34 * s) };
        var fit = new PillButton("Sığdır", false, 90) { Height = (int)(34 * s) };
        var reset = new PillButton("Görünümü sıfırla", false, 150) { Height = (int)(34 * s) };
        foreach (var b in new[] { go, fit, reset }) b.Margin = new Padding((int)(10 * s), (int)(2 * s), 0, 0);
        AddField("Hesap no", _account);
        AddField("Atlama", _hops);
        Actions.Controls.Add(go);
        Actions.Controls.Add(fit);
        Actions.Controls.Add(reset);

        var legend = new Legend { Dock = DockStyle.Fill, Height = (int)(30 * s) };
        legend.SetItems(new (string, Color)[]
        {
            ("Merkez hesap", GraphCanvas.CenterAccount), ("Riskli hesap", GraphCanvas.RiskyAccount), ("Hesap", ColorTranslator.FromHtml("#6B7280")),
            ("Cihaz", GraphCanvas.Device), ("IP bloğu", GraphCanvas.IpBlock),
        });
        var hint = new Label
        {
            Text = "Tekerlek: yakınlaştır  ·  Sürükle: kaydır  ·  Tıkla: seç  ·  Çift tık: sığdır",
            Dock = DockStyle.Right, AutoSize = false, Width = (int)(430 * s), TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Theme.Faint, BackColor = Color.Transparent, Font = Theme.Font(8.5f),
        };
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = (int)(30 * s), BackColor = Color.Transparent };
        bottom.Controls.Add(legend);
        bottom.Controls.Add(hint);
        _card.Controls.Add(_canvas);
        _card.Controls.Add(bottom);
        Body.Controls.Add(_card);

        go.Click += async (_, _) => await RunAsync(DrawAsync);
        fit.Click += (_, _) => _canvas.FitToScreen();
        reset.Click += (_, _) => _canvas.ResetView();
        Shown += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_account.Text)) await RunAsync(PickDefaultAccountAsync);
            await RunAsync(DrawAsync);
        };
    }

    /// <summary>Hesap girilmediyse en riskli alarmın göndericisi seçilir.</summary>
    private async Task PickDefaultAccountAsync()
    {
        var list = await Session.Api.GetAlertsAsync(limit: 1);
        _account.Text = list.items.FirstOrDefault()?.sender_account_id ?? "";
    }

    private async Task DrawAsync()
    {
        if (string.IsNullOrWhiteSpace(_account.Text)) return;
        var full = await Session.Api.GetGraphAsync(_account.Text.Trim(), (int)_hops.Value);
        // Çok büyük ağlarda okunabilirlik için merkez + en çok uyarılı düğümlerle sınırlanır.
        var keep = full.nodes.OrderByDescending(n => n.is_center).ThenByDescending(n => n.alert_count)
            .Take(MaxNodes).Select(n => n.id).ToHashSet();
        var g = full with
        {
            nodes = full.nodes.Where(n => keep.Contains(n.id)).ToList(),
            edges = full.edges.Where(e => keep.Contains(e.source) && keep.Contains(e.target)).ToList(),
        };
        _card.Subtitle = $"{full.node_count} düğüm · {full.edge_count} kenar"
            + (full.short_cycle_detected ? " · KISA DÖNGÜ TESPİT EDİLDİ" : "")
            + (g.nodes.Count < full.nodes.Count ? $" (ilk {g.nodes.Count} düğüm gösteriliyor)" : "");
        _canvas.SetGraph(g);
    }
}
