using System.Drawing.Drawing2D;
using AegisGraph.Client.Models;

namespace AegisGraph.Client.UI;

/// <summary>
/// Koyu temalı, özel çizimli ağ haritası: yuvarlatılmış düğümler, oklu kenarlar, yakınlaştırma / kaydırma,
/// üzerine gelince vurgulama, seçim ve gerçek verilerle dolu araç ipucu. Veri yoksa alan göstermez (uydurma bilgi yok).
/// </summary>
public sealed class GraphCanvas : Control
{
    public static readonly Color Bg = ColorTranslator.FromHtml("#151B23");
    public static readonly Color NormalAccount = ColorTranslator.FromHtml("#374151");
    public static readonly Color CenterAccount = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color RiskyAccount = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color Device = ColorTranslator.FromHtml("#8B5CF6");
    public static readonly Color IpBlock = ColorTranslator.FromHtml("#14B8A6");
    public static readonly Color Line = ColorTranslator.FromHtml("#64748B");
    public static readonly Color TextColor = ColorTranslator.FromHtml("#F1F5F9");

    private List<VNode> _nodes = new();
    private List<VEdge> _edges = new();
    private AccountGraph? _graph;
    private float _scale = 1f;
    private PointF _off;
    private VNode? _hoverNode, _selNode;
    private VEdge? _hoverEdge;
    private Point _mouse;
    private bool _drag, _moved, _needFit;
    private Point _dragStart;
    private PointF _offStart;

    public string EmptyText { get; set; } = "Ağ verisi bekleniyor…";

    public GraphCanvas()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Bg;
        DoubleBuffered = true;
    }

    /// <summary>Grafiği yerleştirir, seçimi temizler ve ekrana sığdırır.</summary>
    public void SetGraph(AccountGraph g)
    {
        _graph = g;
        (_nodes, _edges) = GraphLayout.Radial(g);
        _selNode = _hoverNode = null;
        _hoverEdge = null;
        EmptyText = "Düğüm bulunamadı";
        FitToScreen();
        Invalidate();
    }

    /// <summary>Tüm düğümleri görünür alana sığdırır.</summary>
    public void FitToScreen()
    {
        if (_nodes.Count == 0) { Invalidate(); return; }
        if (Width < 80 || Height < 80) { _needFit = true; return; }
        var minX = _nodes.Min(n => n.X - n.W / 2); var maxX = _nodes.Max(n => n.X + n.W / 2);
        var minY = _nodes.Min(n => n.Y - n.H / 2); var maxY = _nodes.Max(n => n.Y + n.H / 2);
        const float margin = 48;
        var s = Math.Min((Width - margin * 2) / (maxX - minX), (Height - margin * 2) / (maxY - minY));
        _scale = Math.Clamp(s, 0.15f, 1.25f);
        _off = new PointF(Width / 2f - (minX + maxX) / 2 * _scale, Height / 2f - (minY + maxY) / 2 * _scale);
        _needFit = false;
        Invalidate();
    }

    /// <summary>Yerleşimi yeniden hesaplar, seçimi temizler ve sığdırır.</summary>
    public void ResetView()
    {
        if (_graph is not null) SetGraph(_graph); else FitToScreen();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_needFit) FitToScreen();
    }

    // ---- Koordinat yardımcıları ----
    private PointF ToScreen(float x, float y) => new(x * _scale + _off.X, y * _scale + _off.Y);
    private RectangleF ScreenRect(VNode n) => new(n.Bounds.X * _scale + _off.X, n.Bounds.Y * _scale + _off.Y, n.W * _scale, n.H * _scale);

    private static PointF Clip(RectangleF r, PointF from, PointF to, float gap)
    {
        // `from` merkezli dikdörtgenin `to` yönündeki sınır noktası
        var c = new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);
        var dx = to.X - c.X; var dy = to.Y - c.Y;
        if (Math.Abs(dx) < 1e-3 && Math.Abs(dy) < 1e-3) return c;
        var tx = Math.Abs(dx) < 1e-3 ? float.MaxValue : r.Width / 2 / Math.Abs(dx);
        var ty = Math.Abs(dy) < 1e-3 ? float.MaxValue : r.Height / 2 / Math.Abs(dy);
        var t = Math.Min(tx, ty);
        var len = (float)Math.Sqrt(dx * dx + dy * dy);
        var k = t + gap / len;
        return new PointF(c.X + dx * k, c.Y + dy * k);
    }

    private bool Segment(VEdge e, out PointF a, out PointF b)
    {
        var ra = ScreenRect(e.From); var rb = ScreenRect(e.To);
        var ca = new PointF(ra.X + ra.Width / 2, ra.Y + ra.Height / 2);
        var cb = new PointF(rb.X + rb.Width / 2, rb.Y + rb.Height / 2);
        var dx = cb.X - ca.X; var dy = cb.Y - ca.Y;
        var len = (float)Math.Sqrt(dx * dx + dy * dy);
        a = b = default;
        if (len < 1) return false;
        var ox = -dy / len * e.Offset * _scale; var oy = dx / len * e.Offset * _scale;
        var pa = new PointF(ca.X + ox, ca.Y + oy); var pb = new PointF(cb.X + ox, cb.Y + oy);
        a = Clip(ra, pa, pb, 2f); b = Clip(rb, pb, pa, 3f);
        return true;
    }

    // ---- Vurgulama ----
    private (HashSet<VNode> Nodes, HashSet<VEdge> Edges)? Focus()
    {
        var f = _hoverNode ?? _selNode;
        if (f is null && _hoverEdge is null) return null;
        var ns = new HashSet<VNode>(); var es = new HashSet<VEdge>();
        if (f is not null)
        {
            ns.Add(f);
            foreach (var e in _edges.Where(e => e.From == f || e.To == f)) { es.Add(e); ns.Add(e.From); ns.Add(e.To); }
        }
        if (_hoverEdge is not null) { es.Add(_hoverEdge); ns.Add(_hoverEdge.From); ns.Add(_hoverEdge.To); }
        return (ns, es);
    }

    private static Color NodeFill(VNode n) => n.Node.node_type switch
    {
        "device" => Theme.Lerp(Bg, Device, 0.55),
        "ip_block" => Theme.Lerp(Bg, IpBlock, 0.5),
        _ => n.Node.is_center ? CenterAccount : n.Risky ? RiskyAccount : NormalAccount,
    };

    private static Color NodeBorder(VNode n) => n.Risky ? ColorTranslator.FromHtml("#F87171")
        : n.Node.node_type switch
        {
            "device" => Device,
            "ip_block" => IpBlock,
            _ => n.Node.is_center ? ColorTranslator.FromHtml("#93C5FD") : Theme.Alpha(Line, 160),
        };

    private static string KindLabel(string t) => t switch { "device" => "CİHAZ", "ip_block" => "IP BLOĞU", _ => "HESAP" };

    private static string EdgeLabel(string t) => t switch
    {
        "money_flow" => "Para transferi", "uses_device" => "Ortak cihaz kullanımı", "uses_ip_block" => "Ortak IP bloğu", _ => t,
    };

    // ---- Çizim ----
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(Bg);
        DrawDots(g);
        if (_nodes.Count == 0)
        {
            Painter.Text(g, EmptyText, Theme.Font(10f), Theme.Muted, new RectangleF(0, 0, Width, Height), StringAlignment.Center);
            return;
        }
        var focus = Focus();
        var labels = new List<(PointF Mid, string Text)>();
        foreach (var edge in _edges) DrawEdge(g, edge, focus, labels);
        foreach (var n in _nodes.OrderBy(n => focus is { } f && f.Nodes.Contains(n) ? 1 : 0)) DrawNode(g, n, focus);
        foreach (var (mid, text) in labels) DrawPill(g, mid, text);
        DrawTooltip(g);
    }

    private void DrawDots(Graphics g)
    {
        var step = Math.Max(18f, 36f * _scale);
        using var b = new SolidBrush(Theme.Alpha(Color.White, 12));
        var x0 = _off.X % step; var y0 = _off.Y % step;
        for (var x = x0; x < Width; x += step)
            for (var y = y0; y < Height; y += step) g.FillRectangle(b, x, y, 1.6f, 1.6f);
    }

    private void DrawEdge(Graphics g, VEdge e, (HashSet<VNode> Nodes, HashSet<VEdge> Edges)? focus, List<(PointF, string)> labels)
    {
        if (!Segment(e, out var a, out var b)) return;
        var hi = focus is { } f && f.Edges.Contains(e);
        var dim = focus is not null && !hi;
        var color = hi ? ColorTranslator.FromHtml("#CBD5E1") : Theme.Alpha(Line, dim ? 38 : 200);
        var width = hi ? 2.6f : 1.8f;
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        if (!e.Directed) pen.DashPattern = new[] { 4f, 3f };
        g.DrawLine(pen, a, b);
        if (e.Directed)
        {
            var dx = b.X - a.X; var dy = b.Y - a.Y; var len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 14)
            {
                var ux = dx / len; var uy = dy / len; var sz = 10f;
                var p1 = new PointF(b.X - ux * sz + -uy * sz * 0.42f, b.Y - uy * sz + ux * sz * 0.42f);
                var p2 = new PointF(b.X - ux * sz - -uy * sz * 0.42f, b.Y - uy * sz - ux * sz * 0.42f);
                using var br = new SolidBrush(color);
                g.FillPolygon(br, new[] { b, p1, p2 });
            }
        }
        // İşlem sayısı yalnızca vurgulu (hover / seçili) kenarlarda gösterilir
        if (hi && e.Edge.tx_count is { } c) labels.Add((new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2), $"{c:n0} işlem"));
    }

    private void DrawPill(Graphics g, PointF mid, string text)
    {
        var font = Theme.Semibold(8f);
        var sz = Painter.Measure(g, text, font);
        var r = new RectangleF(mid.X - sz.Width / 2 - 8, mid.Y - 10, sz.Width + 16, 20);
        Painter.FillRound(g, r, 10, Theme.Surface2, ColorTranslator.FromHtml("#CBD5E1"));
        Painter.Text(g, text, font, TextColor, r, StringAlignment.Center);
    }

    private void DrawNode(Graphics g, VNode n, (HashSet<VNode> Nodes, HashSet<VEdge> Edges)? focus)
    {
        var r = ScreenRect(n);
        if (r.Right < 0 || r.Bottom < 0 || r.X > Width || r.Y > Height) return;
        var dim = focus is { } f && !f.Nodes.Contains(n);
        var fa = dim ? 70 : 255;
        Painter.FillRound(g, r, 10 * _scale, Theme.Alpha(NodeFill(n), fa), Theme.Alpha(NodeBorder(n), dim ? 60 : 255));
        if (n.Risky || n.Node.is_center || n == _selNode)
        {
            using var path = Painter.Round(r, 10 * _scale);
            using var pen = new Pen(Theme.Alpha(NodeBorder(n), dim ? 60 : 255), n.Node.is_center ? 2.6f : 2f);
            g.DrawPath(pen, path);
        }
        if (n == _selNode)
        {
            var halo = RectangleF.Inflate(r, 4, 4);
            using var path = Painter.Round(halo, 12 * _scale);
            using var pen = new Pen(TextColor, 1.6f);
            g.DrawPath(pen, path);
        }
        var fs = (float)Math.Round(Math.Clamp(_scale, 0.7f, 1.5f) * 2) / 2;
        var textColor = Theme.Alpha(TextColor, dim ? 90 : 255);
        var muted = Theme.Alpha(ColorTranslator.FromHtml("#CBD5E1"), dim ? 60 : 190);
        var inner = RectangleF.Inflate(r, -9 * _scale, 0);
        if (_scale < 0.5f)
        {
            Painter.Text(g, n.Node.node_type == "account" ? n.Node.id : n.Node.label, Theme.Semibold(7f), textColor, RectangleF.Inflate(r, -2, 0), StringAlignment.Center);
            return;
        }
        var top = new RectangleF(inner.X, r.Y + r.Height * 0.08f, inner.Width, r.Height * 0.46f);
        var bot = new RectangleF(inner.X, r.Y + r.Height * 0.50f, inner.Width, r.Height * 0.42f);
        if (n.Node.node_type == "account")
        {
            if (_scale < 0.7f)
            {
                // Küçük ölçekte ad sığmaz: kısa ve benzersiz hesap numarası tek satırda gösterilir (tam ad araç ipucunda)
                Painter.Text(g, n.Node.id, Theme.Semibold(7.5f), textColor, RectangleF.Inflate(r, -2, 0), StringAlignment.Center);
                return;
            }
            Painter.Text(g, n.Node.label, Theme.Semibold((n.Node.is_center ? 10f : 9f) * fs), textColor, top, StringAlignment.Center);
            Painter.Text(g, n.Node.id, Theme.Font(7.5f * fs), muted, bot, StringAlignment.Center);
        }
        else
        {
            Painter.Text(g, KindLabel(n.Node.node_type), Theme.Semibold(7f * fs), muted, top, StringAlignment.Center);
            Painter.Text(g, n.Node.label, Theme.Semibold(8.5f * fs), textColor, bot, StringAlignment.Center);
        }
    }

    // ---- Araç ipucu ----
    private List<(string Key, string Value)>? TooltipLines()
    {
        var lines = new List<(string, string)>();
        if (_hoverNode is { } n)
        {
            var d = n.Node;
            var degree = _edges.Count(e => e.From == n || e.To == n);
            lines.Add(("Tür", d.node_type switch { "device" => "Cihaz", "ip_block" => "IP bloğu", _ => d.is_center ? "Merkez hesap" : n.Risky ? "Riskli hesap" : "Hesap" }));
            if (d.node_type == "account")
            {
                lines.Add(("Hesap no", d.id));
                if (!string.IsNullOrWhiteSpace(d.label)) lines.Add(("Hesap sahibi", d.label));
                if (!string.IsNullOrWhiteSpace(d.masked_iban)) lines.Add(("IBAN", d.masked_iban!));
                if (d.in_degree is { } i && d.out_degree is { } o) lines.Add(("Gelen / giden", $"{i} / {o}"));
                lines.Add(("Alarm sayısı", d.alert_count.ToString()));
                if (d.max_risk_score is { } r) lines.Add(("En yüksek risk", r.ToString("0.000")));
            }
            else if (!string.IsNullOrWhiteSpace(d.label)) lines.Add(("Etiket", d.label));
            lines.Add(("Bağlantı sayısı", degree.ToString()));
            return lines;
        }
        if (_hoverEdge is { } e)
        {
            lines.Add(("Bağlantı türü", EdgeLabel(e.Edge.edge_type)));
            lines.Add(("Kaynak", e.From.Node.label));
            lines.Add(("Hedef", e.To.Node.label));
            if (e.Edge.tx_count is { } c) lines.Add(("İşlem sayısı", c.ToString("n0")));
            if (e.Edge.total_amount is { } a) lines.Add(("Toplam tutar", a.ToString("n2")));
            return lines;
        }
        return null;
    }

    private void DrawTooltip(Graphics g)
    {
        var lines = TooltipLines();
        if (lines is null || _drag && _moved) return;
        var kf = Theme.Font(8.5f); var vf = Theme.Semibold(8.5f);
        var kw = lines.Max(l => Painter.Measure(g, l.Key, kf).Width);
        var vw = Math.Min(260f, lines.Max(l => Painter.Measure(g, l.Value, vf).Width));
        const float lh = 20, pad = 12;
        var w = kw + vw + pad * 2 + 14; var h = lines.Count * lh + pad * 2 - 4;
        float x = _mouse.X + 16, y = _mouse.Y + 16;
        if (x + w > Width - 6) x = _mouse.X - w - 12;
        if (y + h > Height - 6) y = _mouse.Y - h - 12;
        x = Math.Max(6, x); y = Math.Max(6, y);
        var rect = new RectangleF(x, y, w, h);
        Painter.FillRound(g, new RectangleF(rect.X + 2, rect.Y + 3, rect.Width, rect.Height), 10, Theme.Alpha(Color.Black, 70));
        Painter.FillRound(g, rect, 10, Theme.Surface2, Theme.Border);
        for (var i = 0; i < lines.Count; i++)
        {
            var ry = y + pad - 2 + i * lh;
            Painter.Text(g, lines[i].Key, kf, Theme.Muted, new RectangleF(x + pad, ry, kw + 4, lh));
            Painter.Text(g, lines[i].Value, vf, TextColor, new RectangleF(x + pad + kw + 14, ry, vw + 4, lh));
        }
    }

    // ---- Etkileşim ----
    private VNode? HitNode(Point p)
    {
        for (var i = _nodes.Count - 1; i >= 0; i--) if (ScreenRect(_nodes[i]).Contains(p)) return _nodes[i];
        return null;
    }

    private VEdge? HitEdge(Point p)
    {
        VEdge? best = null; var bestD = 7f;
        foreach (var e in _edges)
        {
            if (!Segment(e, out var a, out var b)) continue;
            var d = DistToSegment(p, a, b);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    private static float DistToSegment(PointF p, PointF a, PointF b)
    {
        var dx = b.X - a.X; var dy = b.Y - a.Y;
        var l2 = dx * dx + dy * dy;
        var t = l2 < 1e-3 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2, 0, 1);
        var cx = a.X + t * dx; var cy = a.Y + t * dy;
        return (float)Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        _drag = true; _moved = false; _dragStart = e.Location; _offStart = _off;
        Focus();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        if (_drag)
        {
            if (!_moved && (Math.Abs(e.X - _dragStart.X) > 3 || Math.Abs(e.Y - _dragStart.Y) > 3)) _moved = true;
            if (_moved)
            {
                _off = new PointF(_offStart.X + e.X - _dragStart.X, _offStart.Y + e.Y - _dragStart.Y);
                Cursor = Cursors.SizeAll;
                Invalidate();
                return;
            }
        }
        var n = HitNode(e.Location);
        var ed = n is null ? HitEdge(e.Location) : null;
        Cursor = n is not null ? Cursors.Hand : Cursors.Default;
        if (n != _hoverNode || ed != _hoverEdge || n is not null || ed is not null)
        {
            _hoverNode = n; _hoverEdge = ed;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (_drag && !_moved)
        {
            var n = HitNode(e.Location);
            _selNode = n == _selNode ? null : n;
        }
        _drag = false;
        Cursor = HitNode(e.Location) is not null ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverNode = null; _hoverEdge = null; _drag = false;
        Invalidate();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (HitNode(e.Location) is null) FitToScreen();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var factor = (float)Math.Pow(1.12, e.Delta / 120.0);
        var ns = Math.Clamp(_scale * factor, 0.15f, 3.5f);
        if (Math.Abs(ns - _scale) < 1e-4) return;
        // İmleç altındaki dünya noktası sabit kalacak şekilde yakınlaştır
        var wx = (e.X - _off.X) / _scale; var wy = (e.Y - _off.Y) / _scale;
        _scale = ns;
        _off = new PointF(e.X - wx * _scale, e.Y - wy * _scale);
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Escape || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) { _selNode = null; Invalidate(); }
    }
}
