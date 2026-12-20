using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.Diagram.Core;
using DevExpress.XtraDiagram;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Hesap ağ haritası: merkez hesap, paylaşılan cihaz/IP ve para akışı (DiagramControl).</summary>
public sealed class FrmGraf : FrmBase
{
    private readonly DiagramControl _diagram = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _account = new() { Width = 150 };
    private readonly SpinEdit _hops = new() { Width = 60 };
    private readonly CardPanel _card = new("Hesap ilişki ağı") { Dock = DockStyle.Fill };

    public FrmGraf(string? accountId = null) : base("Ağ Haritası", "Hesapların paylaştığı cihaz, IP bloğu ve para akışı — halka ve mule tespiti için")
    {
        var s = Theme.Scale(this);
        _hops.Properties.MinValue = 1;
        _hops.Properties.MaxValue = 3;
        _hops.Value = 1;
        _account.Text = accountId ?? "";
        var go = new PillButton("Haritayı çiz", true, 130) { Height = (int)(34 * s) };
        go.Margin = new Padding((int)(12 * s), (int)(2 * s), 0, 0);
        AddField("Hesap no", _account);
        AddField("Atlama", _hops);
        Actions.Controls.Add(go);

        _diagram.LookAndFeel.UseDefaultLookAndFeel = false;
        _diagram.LookAndFeel.SetSkinStyle(DevExpress.LookAndFeel.SkinStyle.WXI, DevExpress.LookAndFeel.SkinSvgPalette.WXI.Darkness);
        _diagram.BackColor = Theme.Surface;
        _diagram.OptionsView.ShowRulers = false;
        _diagram.OptionsView.ShowGrid = false;
        _diagram.OptionsView.ShowPageBreaks = false;
        _diagram.OptionsView.CanvasSizeMode = CanvasSizeMode.Fill;
        _diagram.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        var legend = new Legend { Dock = DockStyle.Bottom, Height = (int)(30 * s) };
        legend.SetItems(new (string, Color)[]
        {
            ("Merkez hesap", Theme.Blue), ("Alarmlı hesap", Theme.Red), ("Hesap", Theme.Faint), ("Cihaz", Theme.Purple), ("IP bloğu", Theme.Accent),
        });
        _card.Controls.Add(_diagram);
        _card.Controls.Add(legend);
        Body.Controls.Add(_card);

        go.Click += async (_, _) => await RunAsync(DrawAsync);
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
        var g = await Session.Api.GetGraphAsync(_account.Text.Trim(), (int)_hops.Value);
        _card.Subtitle = $"{g.node_count} düğüm · {g.edge_count} kenar" + (g.short_cycle_detected ? " · KISA DÖNGÜ TESPİT EDİLDİ" : "");
        Render(g);
    }

    private const int MaxNodes = 40;

    private void Render(AccountGraph full)
    {
        // Çok büyük ağlarda çizim kilitlenmesin diye merkez + en çok uyarılı düğümlerle sınırlanır.
        var keep = full.nodes.OrderByDescending(n => n.is_center).ThenByDescending(n => n.alert_count)
            .Take(MaxNodes).Select(n => n.id).ToHashSet();
        var g = full with { nodes = full.nodes.Where(n => keep.Contains(n.id)).ToList(), edges = full.edges.Where(e => keep.Contains(e.source) && keep.Contains(e.target)).ToList() };
        if (g.nodes.Count < full.nodes.Count) _card.Subtitle += $" (ilk {g.nodes.Count} düğüm)";
        _diagram.Items.Clear();
        if (g.nodes.Count == 0) { _card.Subtitle = "düğüm bulunamadı"; return; }
        var shapes = new Dictionary<string, DiagramShape>();
        var center = g.nodes.FirstOrDefault(n => n.is_center) ?? g.nodes.First();
        var others = g.nodes.Where(n => n.id != center.id).ToList();
        const double cx = 520, cy = 300;
        for (var i = 0; i < g.nodes.Count; i++)
        {
            var n = g.nodes[i];
            var isCenter = n.id == center.id;
            var idx = others.IndexOf(n);
            var radius = 150 + (idx % 3) * 70;
            var angle = 2 * Math.PI * idx / Math.Max(1, others.Count);
            var pos = isCenter ? new DevExpress.Utils.PointFloat((float)cx, (float)cy) : new DevExpress.Utils.PointFloat((float)(cx + radius * Math.Cos(angle) * 1.7), (float)(cy + radius * Math.Sin(angle)));
            var color = NodeColor(n, isCenter);
            var shape = new DiagramShape(n.node_type == "account" ? BasicShapes.Ellipse : BasicShapes.RoundedRectangle)
            {
                Position = pos,
                Width = isCenter ? 128 : 96,
                Height = isCenter ? 64 : 46,
                Content = n.node_type == "account" ? n.label : $"{n.node_type}\n{n.label}",
                Appearance = { BackColor = Theme.Lerp(Theme.Surface, color, 0.28), BorderColor = color, ForeColor = Theme.Text, BorderSize = isCenter ? 3 : 2 },
            };
            _diagram.Items.Add(shape);
            shapes[n.id] = shape;
        }
        foreach (var e in g.edges)
        {
            if (!shapes.TryGetValue(e.source, out var a) || !shapes.TryGetValue(e.target, out var b)) continue;
            var c = new DiagramConnector(a, b) { Type = ConnectorType.Curved, EndArrow = ArrowDescriptions.Filled90 };
            if (e.edge_type == "money_flow")
            {
                c.Content = $"{e.tx_count} işlem";
                c.Appearance.BorderColor = Theme.Orange;
                c.Appearance.ForeColor = Theme.Orange;
            }
            else
            {
                c.Appearance.BorderColor = Theme.Faint;
                c.Appearance.ForeColor = Theme.Muted;
            }
            _diagram.Items.Add(c);
        }
        _diagram.FitToDrawing();
    }

    private static Color NodeColor(GraphNode n, bool isCenter)
    {
        if (isCenter) return Theme.Blue;
        if (n.node_type == "device") return Theme.Purple;
        if (n.node_type == "ip_block") return Theme.Accent;
        return n.alert_count > 0 ? Theme.Red : Theme.Faint;
    }
}
