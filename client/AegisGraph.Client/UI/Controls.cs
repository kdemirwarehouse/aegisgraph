using System.Drawing.Drawing2D;

namespace AegisGraph.Client.UI;

/// <summary>Özel çizimli, çift tamponlu ve saydam arka planlı bileşenlerin tabanı.</summary>
public abstract class PaintControl : Control
{
    protected PaintControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        SetStyle(ControlStyles.Selectable, false);
        BackColor = Color.Transparent;
        DoubleBuffered = true;
    }

    protected float S => Theme.Scale(this);

    private bool _dpiScaled;

    /// <summary>Kurucuda 96 dpi'a göre verilen boyutları ilk tutamakta gerçek DPI'a ölçekler.</summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_dpiScaled) return;
        _dpiScaled = true;
        if (ScaleOnCreate && DeviceDpi != 96) Size = new Size((int)(Width * S), (int)(Height * S));
    }

    /// <summary>Sabit piksel boyutlu bileşenler true döndürür; Dock ile boyutlanan kartlar false.</summary>
    protected virtual bool ScaleOnCreate => false;
}

/// <summary>Yuvarlak köşeli kart; başlık ve alt başlık çizer, içeriği iç boşluğa yerleştirir.</summary>
public sealed class CardPanel : PaintControl
{
    private string _title = "";
    private string _subtitle = "";

    public CardPanel(string title = "", string subtitle = "")
    {
        _title = title;
        _subtitle = subtitle;
        Padding = new Padding(1);
        ApplyPadding();
        DpiChangedAfterParent += (_, _) => ApplyPadding();
    }

    public string Title { get => _title; set { _title = value; ApplyPadding(); Invalidate(); } }
    public string Subtitle { get => _subtitle; set { _subtitle = value; Invalidate(); } }

    private void ApplyPadding()
    {
        var s = S;
        var p = (int)(16 * s);
        var head = string.IsNullOrEmpty(_title) ? 0 : (int)(34 * s);
        Padding = new Padding(p, p + head, p, p);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyPadding(); }

    /// <summary>Düz Control, Padding'i yerleşimde dikkate almaz; çocuklar iç boşluğun içine yerleşsin diye geçersiz kılınır.</summary>
    public override Rectangle DisplayRectangle
        => new(Padding.Left, Padding.Top, Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));

    protected override void OnPaddingChanged(EventArgs e) { base.OnPaddingChanged(e); PerformLayout(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        Painter.FillRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14 * s, Theme.Surface, Theme.Border);
        if (string.IsNullOrEmpty(_title)) return;
        var x = 18 * s;
        var titleFont = Theme.Semibold(11f);
        var titleW = Painter.Measure(g, _title, titleFont).Width + 12 * s;
        Painter.Text(g, _title, titleFont, Theme.Text, new RectangleF(x, 14 * s, Math.Min(titleW, Width - x * 2), 24 * s));
        if (!string.IsNullOrEmpty(_subtitle))
        {
            var sx = x + titleW + 8 * s;
            Painter.Text(g, _subtitle, Theme.Font(8.5f), Theme.Muted, new RectangleF(sx, 14 * s, Math.Max(0, Width - x - sx), 24 * s), StringAlignment.Far);
        }
    }
}

/// <summary>KPI kartı: ikon, başlık, büyük değer, alt metin ve isteğe bağlı sparkline.</summary>
public sealed class KpiCard : PaintControl
{
    private readonly List<double> _series = new();
    private string _fitValue = "";
    private float _fitWidth, _fitSize = 24f;
    public string Title { get; set; } = "";
    public string Value { get; set; } = "—";
    public string Sub { get; set; } = "";
    public Color SubColor { get; set; } = Theme.Muted;
    public Color Accent { get; set; } = Theme.Accent;
    public string IconKind { get; set; } = "pulse";
    public int MaxPoints { get; set; } = 32;

    public void Set(string value, string sub, Color? subColor = null)
    {
        Value = value; Sub = sub;
        if (subColor is { } c) SubColor = c;
        Invalidate();
    }

    public void Push(double v)
    {
        _series.Add(v);
        while (_series.Count > MaxPoints) _series.RemoveAt(0);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        Painter.FillRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14 * s, Theme.Surface, Theme.Border);

        var chip = new RectangleF(16 * s, 16 * s, 30 * s, 30 * s);
        Painter.FillRound(g, chip, 9 * s, Theme.Alpha(Accent, 32));
        Painter.Icon(g, IconKind, new RectangleF(chip.X + 7 * s, chip.Y + 7 * s, 16 * s, 16 * s), Accent);
        Painter.Text(g, Title, Theme.Font(9f), Theme.Muted, new RectangleF(chip.Right + 10 * s, chip.Y, Width - chip.Right - 20 * s, chip.Height));

        var vw = _series.Count >= 2 ? Width * 0.5f : Width - 32 * s;
        if (_fitValue != Value || _fitWidth != vw)
        {
            _fitValue = Value; _fitWidth = vw; _fitSize = 24f;
            while (_fitSize > 11f && Painter.Measure(g, Value, Theme.Semibold(_fitSize)).Width > vw) _fitSize -= 1f;
        }
        var vsize = _fitSize;
        Painter.Text(g, Value, Theme.Semibold(vsize), Theme.Text, new RectangleF(16 * s, 54 * s, vw, 40 * s));
        if (!string.IsNullOrEmpty(Sub))
            Painter.Text(g, Sub, Theme.Font(8.5f), SubColor, new RectangleF(16 * s, Height - 30 * s, Width - 32 * s, 20 * s));

        if (_series.Count >= 2)
        {
            var area = new RectangleF(Width * 0.52f, 54 * s, Width * 0.48f - 16 * s, Height - 54 * s - 20 * s);
            Spark.Draw(g, area, _series, Accent);
        }
    }
}

/// <summary>Sparkline / alan grafiği çizimi.</summary>
public static class Spark
{
    public static void Draw(Graphics g, RectangleF area, IReadOnlyList<double> data, Color color, double? min = null, double? max = null)
    {
        if (data.Count < 2 || area.Width < 4 || area.Height < 4) return;
        var lo = min ?? data.Min();
        var hi = max ?? data.Max();
        if (hi - lo < 1e-9) { hi = lo + 1; lo -= 1; }
        var pts = new PointF[data.Count];
        for (var i = 0; i < data.Count; i++)
        {
            var t = (data[i] - lo) / (hi - lo);
            pts[i] = new PointF(area.X + area.Width * i / (data.Count - 1), (float)(area.Bottom - area.Height * t));
        }
        using var fillPath = new GraphicsPath();
        fillPath.AddCurve(pts, 0.35f);
        fillPath.AddLine(pts[^1], new PointF(pts[^1].X, area.Bottom));
        fillPath.AddLine(new PointF(pts[0].X, area.Bottom), pts[0]);
        fillPath.CloseFigure();
        using (var br = new LinearGradientBrush(new RectangleF(area.X, area.Y - 1, area.Width, area.Height + 2), Theme.Alpha(color, 70), Theme.Alpha(color, 0), 90f))
            g.FillPath(br, fillPath);
        using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round };
        g.DrawCurve(pen, pts, 0.35f);
        Painter.Dot(g, pts[^1], 3.2f, color);
    }
}

/// <summary>Son N işlemin risk skorunu gösteren çizgi grafiği (0..1 ekseni).</summary>
public sealed class TrendChart : PaintControl
{
    private readonly List<double> _data = new();
    public int MaxPoints { get; set; } = 60;
    public Color Line { get; set; } = Theme.Accent;

    public void Push(double v)
    {
        _data.Add(v);
        while (_data.Count > MaxPoints) _data.RemoveAt(0);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var plot = new RectangleF(34 * s, 6 * s, Width - 34 * s - 6 * s, Height - 22 * s);
        using var grid = new Pen(Theme.Border, 1f) { DashStyle = DashStyle.Dash };
        foreach (var v in new[] { 0.0, 0.5, 1.0 })
        {
            var y = (float)(plot.Bottom - plot.Height * v);
            g.DrawLine(grid, plot.X, y, plot.Right, y);
            Painter.Text(g, v.ToString("0.0"), Theme.Font(8f), Theme.Faint, new RectangleF(0, y - 8 * s, 30 * s, 16 * s), StringAlignment.Far);
        }
        Painter.Text(g, _data.Count == 0 ? "veri bekleniyor…" : $"son {_data.Count} işlem", Theme.Font(8f), Theme.Faint,
            new RectangleF(plot.X, plot.Bottom + 2 * s, plot.Width, 16 * s));
        Spark.Draw(g, plot, _data, Line, 0, 1);
    }
}

/// <summary>Halka grafik ve sağında renkli açıklama listesi.</summary>
public sealed class DonutChart : PaintControl
{
    private readonly List<(string Label, double Value, Color Color)> _segments = new();
    public string CenterLabel { get; set; } = "işlem";

    public void SetSegments(IEnumerable<(string Label, double Value, Color Color)> segments)
    {
        _segments.Clear();
        _segments.AddRange(segments);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var total = _segments.Sum(x => x.Value);
        var d = Math.Min(Height - 8 * s, Width * 0.46f);
        var ring = new RectangleF(4 * s, (Height - d) / 2, d, d);
        var th = 15f * s;
        if (d <= th + 4) return;
        var arcRect = new RectangleF(ring.X + th / 2, ring.Y + th / 2, ring.Width - th, ring.Height - th);
        using (var track = new Pen(Theme.Border, th)) g.DrawEllipse(track, arcRect);
        if (total > 0)
        {
            float start = -90;
            foreach (var seg in _segments.Where(x => x.Value > 0))
            {
                var sweep = (float)(seg.Value / total * 360);
                var gap = _segments.Count(x => x.Value > 0) > 1 ? 3f : 0f;
                using var pen = new Pen(seg.Color, th) { StartCap = LineCap.Flat, EndCap = LineCap.Flat };
                g.DrawArc(pen, arcRect, start + gap / 2, Math.Max(0.5f, sweep - gap));
                start += sweep;
            }
        }
        Painter.Text(g, total.ToString("n0"), Theme.Semibold(17f), Theme.Text, new RectangleF(ring.X, ring.Y + d / 2 - 22 * s, d, 26 * s), StringAlignment.Center);
        Painter.Text(g, CenterLabel, Theme.Font(8.5f), Theme.Muted, new RectangleF(ring.X, ring.Y + d / 2 + 2 * s, d, 18 * s), StringAlignment.Center);

        var lx = ring.Right + 22 * s;
        var rowH = 28 * s;
        var y0 = (Height - rowH * _segments.Count) / 2;
        for (var i = 0; i < _segments.Count; i++)
        {
            var (label, value, color) = _segments[i];
            var y = y0 + i * rowH;
            Painter.Dot(g, new PointF(lx + 4 * s, y + rowH / 2), 4.5f * s, color);
            Painter.Text(g, label, Theme.Font(9f), Theme.Muted, new RectangleF(lx + 16 * s, y, Width - lx - 90 * s, rowH));
            var pct = total > 0 ? value / total : 0;
            Painter.Text(g, $"{value:n0}  ·  {pct:P0}", Theme.Semibold(9f), Theme.Text, new RectangleF(Width - 110 * s, y, 106 * s, rowH), StringAlignment.Far);
        }
    }
}

/// <summary>Yuvarlak, vurgulu veya çerçeveli düğme.</summary>
public sealed class PillButton : PaintControl
{
    protected override bool ScaleOnCreate => true;
    private bool _hover, _down;
    public bool Primary { get; set; } = true;
    public Color Tint { get; set; } = Theme.Accent;
    public string Caption { get => Text; set { Text = value; Invalidate(); } }

    public PillButton(string text, bool primary = true, int width = 130)
    {
        Text = text;
        Primary = primary;
        Cursor = Cursors.Hand;
        Size = new Size(width, 36);
        Margin = new Padding(8, 0, 0, 0);
        SetStyle(ControlStyles.Selectable, false);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        var dim = !Enabled;
        Color fill, border, fore;
        if (Primary)
        {
            fill = dim ? Theme.Alpha(Tint, 70) : _down ? Theme.Lerp(Tint, Color.Black, 0.2) : _hover ? Theme.Lerp(Tint, Color.White, 0.12) : Tint;
            border = fill;
            fore = Color.FromArgb(8, 24, 20);
        }
        else
        {
            fill = _hover ? Theme.Surface2 : Theme.Surface;
            border = _hover ? Theme.Faint : Theme.Border;
            fore = dim ? Theme.Faint : Theme.Text;
        }
        Painter.FillRound(g, r, r.Height / 2, fill, border);
        Painter.Text(g, Text, Theme.Semibold(9.5f), fore, r, StringAlignment.Center);
    }
}

/// <summary>Hap biçimli segment filtresi (Stripe/Velrix tarzı sekme çipleri).</summary>
public sealed class Segmented : PaintControl
{
    protected override bool ScaleOnCreate => true;
    private readonly List<string> _items = new();
    private readonly List<RectangleF> _rects = new();
    private int _selected;
    public event EventHandler? SelectedChanged;

    public Segmented() { Cursor = Cursors.Hand; Height = 38; }

    public int SelectedIndex
    {
        get => _selected;
        set { if (_selected == value) return; _selected = value; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); }
    }

    public string SelectedText => _selected >= 0 && _selected < _items.Count ? _items[_selected] : "";

    public void SetItems(IEnumerable<string> items) { _items.Clear(); _items.AddRange(items); Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        for (var i = 0; i < _rects.Count; i++) if (_rects[i].Contains(e.Location)) { SelectedIndex = i; break; }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        _rects.Clear();
        var x = 1f;
        var font = Theme.Semibold(9f);
        for (var i = 0; i < _items.Count; i++)
        {
            var w = Painter.Measure(g, _items[i], font).Width + 30 * s;
            var r = new RectangleF(x, 2, w, Height - 5);
            _rects.Add(r);
            var on = i == _selected;
            Painter.FillRound(g, r, r.Height / 2, on ? Theme.Accent : Theme.Surface, on ? Theme.Accent : Theme.Border);
            Painter.Text(g, _items[i], font, on ? Color.FromArgb(8, 24, 20) : Theme.Muted, r, StringAlignment.Center);
            x += w + 8 * s;
        }
    }
}

/// <summary>Başlık + açıklamalı tek seçimli kart listesi (simülatör senaryoları).</summary>
public sealed class ChoiceList : PaintControl
{
    private readonly List<(string Key, string Title, string Desc, Color Color)> _items = new();
    private int _selected;
    public event EventHandler? SelectedChanged;

    public ChoiceList() { Cursor = Cursors.Hand; }

    public string SelectedKey => _items.Count == 0 ? "" : _items[Math.Min(_selected, _items.Count - 1)].Key;

    public void SetItems(IEnumerable<(string Key, string Title, string Desc, Color Color)> items)
    {
        _items.Clear();
        _items.AddRange(items);
        _selected = Math.Min(_selected, Math.Max(0, _items.Count - 1));
        Invalidate();
    }

    private float RowH => 74 * S;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var i = (int)(e.Y / (RowH + 10 * S));
        if (i >= 0 && i < _items.Count && i != _selected) { _selected = i; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        for (var i = 0; i < _items.Count; i++)
        {
            var (_, title, desc, color) = _items[i];
            var r = new RectangleF(0.5f, i * (RowH + 10 * s) + 0.5f, Width - 1.5f, RowH);
            var on = i == _selected;
            Painter.FillRound(g, r, 12 * s, on ? Theme.Alpha(color, 22) : Theme.Surface2, on ? color : Theme.Border);
            var chip = new RectangleF(r.X + 16 * s, r.Y + (r.Height - 36 * s) / 2, 36 * s, 36 * s);
            Painter.FillRound(g, chip, 10 * s, Theme.Alpha(color, 36));
            Painter.Dot(g, new PointF(chip.X + chip.Width / 2, chip.Y + chip.Height / 2), 5 * s, color);
            Painter.Text(g, title, Theme.Semibold(10.5f), Theme.Text, new RectangleF(chip.Right + 14 * s, r.Y + 12 * s, r.Width - chip.Width - 70 * s, 24 * s));
            Painter.Text(g, desc, Theme.Font(8.75f), Theme.Muted, new RectangleF(chip.Right + 14 * s, r.Y + 36 * s, r.Width - chip.Width - 70 * s, 22 * s));
            var radio = new RectangleF(r.Right - 34 * s, r.Y + r.Height / 2 - 8 * s, 16 * s, 16 * s);
            using var pen = new Pen(on ? color : Theme.Faint, 1.6f);
            g.DrawEllipse(pen, radio);
            if (on) Painter.Dot(g, new PointF(radio.X + radio.Width / 2, radio.Y + radio.Height / 2), 4.5f * s, color);
        }
    }
}

/// <summary>Yan menü düğmesi: ikon, metin, rozet ve seçili/üzerinde durum görünümü.</summary>
public sealed class NavButton : PaintControl
{
    private bool _hover;
    public string IconKind { get; set; } = "dashboard";
    public string Badge { get; set; } = "";
    public bool Selected { get; set; }

    public NavButton(string text, string icon)
    {
        Text = text;
        IconKind = icon;
        Cursor = Cursors.Hand;
        Height = 44;
    }

    public void SetSelected(bool on) { Selected = on; Invalidate(); }
    public void SetBadge(string badge) { Badge = badge; Invalidate(); }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var r = new RectangleF(0, 3 * s, Width - 1, Height - 6 * s);
        if (Selected) Painter.FillRound(g, r, 10 * s, Theme.Alpha(Theme.Accent, 28), Theme.Alpha(Theme.Accent, 70));
        else if (_hover) Painter.FillRound(g, r, 10 * s, Theme.Alpha(Color.White, 12));
        var fore = Selected ? Theme.Accent : _hover ? Theme.Text : Theme.Muted;
        Painter.Icon(g, IconKind, new RectangleF(16 * s, Height / 2f - 9 * s, 18 * s, 18 * s), fore);
        Painter.Text(g, Text, Selected ? Theme.Semibold(10f) : Theme.Font(10f), Selected ? Theme.Text : fore,
            new RectangleF(46 * s, 0, Width - 90 * s, Height));
        if (!string.IsNullOrEmpty(Badge))
        {
            var font = Theme.Semibold(8f);
            var w = Math.Max(22 * s, Painter.Measure(g, Badge, font).Width + 14 * s);
            var b = new RectangleF(Width - w - 12 * s, Height / 2f - 10 * s, w, 20 * s);
            Painter.FillRound(g, b, 10 * s, Theme.Alpha(Theme.Red, 40), Theme.Alpha(Theme.Red, 110));
            Painter.Text(g, Badge, font, Theme.Red, b, StringAlignment.Center);
        }
    }
}

/// <summary>Renkli nokta + metinli durum hapı.</summary>
public sealed class StatusPill : PaintControl
{
    protected override bool ScaleOnCreate => true;
    public Color Dot { get; set; } = Theme.Faint;
    public StatusPill() { Height = 32; }

    public void Set(string text, Color dot)
    {
        Text = text; Dot = dot;
        Width = (int)(TextRenderer.MeasureText(text, Theme.Font(9f)).Width + 46 * S);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Painter.FillRound(g, r, r.Height / 2, Theme.Surface, Theme.Border);
        Painter.Dot(g, new PointF(16 * s, Height / 2f), 4 * s, Dot);
        Painter.Text(g, Text, Theme.Font(9f), Theme.Text, new RectangleF(28 * s, 0, Width - 34 * s, Height));
    }
}

/// <summary>Renk açıklaması (lejant) şeridi.</summary>
public sealed class Legend : PaintControl
{
    protected override bool ScaleOnCreate => true;
    private readonly List<(string Label, Color Color)> _items = new();
    public Legend() { Height = 28; }
    public void SetItems(IEnumerable<(string, Color)> items) { _items.Clear(); _items.AddRange(items); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var x = 4f;
        foreach (var (label, color) in _items)
        {
            Painter.Dot(g, new PointF(x + 5 * s, Height / 2f), 4.5f * s, color);
            var w = Painter.Measure(g, label, Theme.Font(8.75f)).Width;
            Painter.Text(g, label, Theme.Font(8.75f), Theme.Muted, new RectangleF(x + 16 * s, 0, w + 4, Height));
            x += w + 38 * s;
        }
    }
}

/// <summary>Gezinti çubuğundaki marka alanı.</summary>
public sealed class Brand : PaintControl
{
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var s = S;
        var logo = new RectangleF(20 * s, 22 * s, 38 * s, 38 * s);
        Painter.FillRound(g, logo, 11 * s, Theme.Alpha(Theme.Accent, 36), Theme.Alpha(Theme.Accent, 90));
        Painter.Icon(g, "shield", new RectangleF(logo.X + 9 * s, logo.Y + 8 * s, 20 * s, 22 * s), Theme.Accent);
        Painter.Text(g, "AegisGraph", Theme.Semibold(13f), Theme.Text, new RectangleF(logo.Right + 12 * s, logo.Y - 2 * s, Width - logo.Right - 20 * s, 24 * s));
        Painter.Text(g, "FRAUD DETECTION", Theme.Font(7.5f), Theme.Faint, new RectangleF(logo.Right + 12 * s, logo.Y + 20 * s, Width - logo.Right - 20 * s, 18 * s));
    }
}
