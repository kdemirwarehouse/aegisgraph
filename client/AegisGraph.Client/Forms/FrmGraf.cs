using AegisGraph.Client.Models;
using AegisGraph.Client.Services;
using DevExpress.Diagram.Core;
using DevExpress.XtraDiagram;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Hesap ağ haritası: merkez hesap, paylaşılan cihaz/IP ve para akışı (DiagramControl).</summary>
public sealed class FrmGraf : FrmBase
{
    private readonly DiagramControl _diagram = new() { Dock = DockStyle.Fill };
    private readonly TextEdit _account = new() { Width = 140 };
    private readonly SpinEdit _hops = new() { Width = 60 };
    private readonly LabelControl _info = new() { Padding = new Padding(12, 6, 0, 0) };

    public FrmGraf(string? accountId = null) : base("Hesap Ağ Haritası")
    {
        _hops.Properties.MinValue = 1;
        _hops.Properties.MaxValue = 3;
        _hops.Value = 1;
        _account.Text = accountId ?? "";
        var go = new SimpleButton { Text = "Haritayı çiz", Width = 110 };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        bar.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Hesap no:", Padding = new Padding(0, 6, 0, 0) }, _account,
            new LabelControl { Text = "Atlama:", Padding = new Padding(10, 6, 0, 0) }, _hops, go, _info,
        });
        Controls.Add(_diagram);
        Controls.Add(bar);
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
        _info.Text = $"{g.node_count} düğüm · {g.edge_count} kenar" + (g.short_cycle_detected ? " · KISA DÖNGÜ TESPİT EDİLDİ" : "");
        Render(g);
    }

    private const int MaxNodes = 40;

    private void Render(AccountGraph full)
    {
        // Çok büyük ağlarda çizim kilitlenmesin diye merkez + en çok uyarılı düğümlerle sınırlanır.
        var keep = full.nodes.OrderByDescending(n => n.is_center).ThenByDescending(n => n.alert_count)
            .Take(MaxNodes).Select(n => n.id).ToHashSet();
        var g = full with { nodes = full.nodes.Where(n => keep.Contains(n.id)).ToList(), edges = full.edges.Where(e => keep.Contains(e.source) && keep.Contains(e.target)).ToList() };
        if (g.nodes.Count < full.nodes.Count) _info.Text += $" (ilk {g.nodes.Count} düğüm gösteriliyor)";
        _diagram.Items.Clear();
        var shapes = new Dictionary<string, DiagramShape>();
        var center = g.nodes.FirstOrDefault(n => n.is_center) ?? g.nodes.First();
        var others = g.nodes.Where(n => n.id != center.id).ToList();
        const double cx = 520, cy = 300;
        for (var i = 0; i < g.nodes.Count; i++)
        {
            var n = g.nodes[i];
            var isCenter = n.id == center.id;
            var idx = others.IndexOf(n);
            var radius = 130 + (idx % 3) * 70;
            var angle = 2 * Math.PI * idx / Math.Max(1, others.Count);
            var pos = isCenter ? new DevExpress.Utils.PointFloat((float)cx, (float)cy) : new DevExpress.Utils.PointFloat((float)(cx + radius * Math.Cos(angle) * 1.6), (float)(cy + radius * Math.Sin(angle)));
            var shape = new DiagramShape(n.node_type == "account" ? BasicShapes.Ellipse : BasicShapes.Rectangle)
            {
                Position = pos,
                Width = isCenter ? 120 : 90,
                Height = isCenter ? 60 : 44,
                Content = n.node_type == "account" ? n.label : $"{n.node_type}\n{n.label}",
                Appearance = { BackColor = NodeColor(n, isCenter), ForeColor = Color.White },
            };
            _diagram.Items.Add(shape);
            shapes[n.id] = shape;
        }
        foreach (var e in g.edges)
        {
            if (!shapes.TryGetValue(e.source, out var a) || !shapes.TryGetValue(e.target, out var b)) continue;
            var c = new DiagramConnector(a, b) { Type = ConnectorType.Straight, EndArrow = ArrowDescriptions.Filled90 };
            if (e.edge_type == "money_flow") c.Content = $"{e.tx_count} işlem";
            else c.Appearance.BorderColor = Color.Gray;
            _diagram.Items.Add(c);
        }
        _diagram.FitToDrawing();
    }

    private static Color NodeColor(GraphNode n, bool isCenter)
    {
        if (isCenter) return Color.FromArgb(32, 84, 147);
        if (n.node_type == "device") return Color.FromArgb(120, 80, 160);
        if (n.node_type == "ip_block") return Color.FromArgb(40, 120, 120);
        return n.alert_count > 0 ? Color.FromArgb(180, 40, 60) : Color.FromArgb(90, 100, 110);
    }
}
