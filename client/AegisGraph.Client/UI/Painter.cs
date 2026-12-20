using System.Drawing.Drawing2D;

namespace AegisGraph.Client.UI;

/// <summary>Ortak GDI+ çizim yardımcıları: yuvarlak köşe, çip, risk çubuğu, çizgi ikonlar.</summary>
public static class Painter
{
    private static readonly Dictionary<(StringAlignment, StringAlignment), StringFormat> Formats = new();

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float radius, Color fill, Color? border = null)
    {
        using var path = Round(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
        if (border is { } c)
        {
            using var pen = new Pen(c, 1f);
            g.DrawPath(pen, path);
        }
    }

    public static void Text(Graphics g, string text, Font font, Color color, RectangleF r,
        StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center)
    {
        StringFormat sf;
        lock (Formats)
        {
            if (!Formats.TryGetValue((h, v), out sf!))
                Formats[(h, v)] = sf = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = h, LineAlignment = v, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap,
                };
        }
        using var b = new SolidBrush(color);
        g.DrawString(text, font, b, r, sf);
    }

    public static SizeF Measure(Graphics g, string text, Font font)
        => g.MeasureString(text, font, int.MaxValue, StringFormat.GenericTypographic);

    /// <summary>Hücre içine renkli "hap" biçiminde durum çipi çizer.</summary>
    public static void Chip(Graphics g, Rectangle cell, string text, Color color, float scale, bool center = false)
    {
        Theme.HighQuality(g);
        var font = Theme.Semibold(8f);
        var size = Measure(g, text, font);
        var h = 22f * scale;
        var w = size.Width + 20f * scale;
        var x = center ? cell.X + (cell.Width - w) / 2 : cell.X + 10f * scale;
        var rect = new RectangleF(x, cell.Y + (cell.Height - h) / 2, Math.Min(w, cell.Width - 12f * scale), h);
        FillRound(g, rect, h / 2, Theme.Alpha(color, 34), Theme.Alpha(color, 110));
        Text(g, text, font, color, rect, StringAlignment.Center);
    }

    /// <summary>Hücre içine 0..1 risk çubuğu ve sayısal değer çizer.</summary>
    public static void RiskBar(Graphics g, Rectangle cell, double value, string label, float scale)
    {
        Theme.HighQuality(g);
        var v = Math.Clamp(value, 0, 1);
        var pad = 10f * scale;
        var textW = 46f * scale;
        var track = new RectangleF(cell.X + pad, cell.Y + (cell.Height - 6f * scale) / 2, Math.Max(10, cell.Width - pad * 2 - textW), 6f * scale);
        FillRound(g, track, track.Height / 2, Theme.Border);
        if (v > 0)
        {
            var fill = new RectangleF(track.X, track.Y, Math.Max(track.Height, (float)(track.Width * v)), track.Height);
            FillRound(g, fill, track.Height / 2, Theme.Risk(v));
        }
        Text(g, label, Theme.Semibold(9f), Theme.Text, new RectangleF(track.Right + 6f * scale, cell.Y, textW - 4f * scale, cell.Height), StringAlignment.Far);
    }

    public static void Dot(Graphics g, PointF c, float r, Color color)
    {
        using var b = new SolidBrush(color);
        g.FillEllipse(b, c.X - r, c.Y - r, r * 2, r * 2);
    }

    /// <summary>Çizgi ikonlar (özel ikon yazı tipi gerektirmez).</summary>
    public static void Icon(Graphics g, string kind, RectangleF r, Color color)
    {
        Theme.HighQuality(g);
        using var pen = new Pen(color, Math.Max(1.5f, r.Width / 12f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);
        float x = r.X, y = r.Y, w = r.Width, h = r.Height;
        switch (kind)
        {
            case "dashboard":
            {
                var s = w * 0.42f;
                foreach (var (dx, dy) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
                {
                    var rc = new RectangleF(x + dx * (w - s), y + dy * (h - s), s, s);
                    using var p = Round(rc, s * 0.25f);
                    g.DrawPath(pen, p);
                }
                break;
            }
            case "graph":
            {
                var a = new PointF(x + w * 0.22f, y + h * 0.28f);
                var b = new PointF(x + w * 0.80f, y + h * 0.22f);
                var c = new PointF(x + w * 0.50f, y + h * 0.80f);
                g.DrawLine(pen, a, c); g.DrawLine(pen, b, c); g.DrawLine(pen, a, b);
                foreach (var pt in new[] { a, b, c })
                {
                    var rr = w * 0.14f;
                    g.FillEllipse(brush, pt.X - rr, pt.Y - rr, rr * 2, rr * 2);
                }
                break;
            }
            case "play":
            {
                g.DrawEllipse(pen, x + w * 0.04f, y + h * 0.04f, w * 0.92f, h * 0.92f);
                g.FillPolygon(brush, new[] { new PointF(x + w * 0.40f, y + h * 0.30f), new PointF(x + w * 0.40f, y + h * 0.70f), new PointF(x + w * 0.72f, y + h * 0.50f) });
                break;
            }
            case "alert":
            {
                var tri = new[] { new PointF(x + w * 0.5f, y + h * 0.08f), new PointF(x + w * 0.96f, y + h * 0.88f), new PointF(x + w * 0.04f, y + h * 0.88f) };
                g.DrawPolygon(pen, tri);
                g.DrawLine(pen, x + w * 0.5f, y + h * 0.38f, x + w * 0.5f, y + h * 0.62f);
                g.FillEllipse(brush, x + w * 0.5f - 1.3f, y + h * 0.74f - 1.3f, 2.6f, 2.6f);
                break;
            }
            case "rules":
            {
                for (var i = 0; i < 3; i++)
                {
                    var yy = y + h * (0.22f + i * 0.28f);
                    g.FillEllipse(brush, x + w * 0.04f, yy - 1.8f, 3.6f, 3.6f);
                    g.DrawLine(pen, x + w * 0.30f, yy, x + w * 0.96f, yy);
                }
                break;
            }
            case "report":
            {
                var fold = w * 0.28f;
                var pts = new[] { new PointF(x + w * 0.16f, y + h * 0.04f), new PointF(x + w * 0.84f - fold, y + h * 0.04f), new PointF(x + w * 0.84f, y + h * 0.04f + fold), new PointF(x + w * 0.84f, y + h * 0.96f), new PointF(x + w * 0.16f, y + h * 0.96f) };
                g.DrawPolygon(pen, pts);
                g.DrawLine(pen, x + w * 0.30f, y + h * 0.58f, x + w * 0.70f, y + h * 0.58f);
                g.DrawLine(pen, x + w * 0.30f, y + h * 0.76f, x + w * 0.58f, y + h * 0.76f);
                break;
            }
            case "shield":
            {
                var pts = new[]
                {
                    new PointF(x + w * 0.5f, y + h * 0.04f), new PointF(x + w * 0.92f, y + h * 0.20f), new PointF(x + w * 0.88f, y + h * 0.58f),
                    new PointF(x + w * 0.5f, y + h * 0.96f), new PointF(x + w * 0.12f, y + h * 0.58f), new PointF(x + w * 0.08f, y + h * 0.20f),
                };
                g.DrawPolygon(pen, pts);
                g.DrawLines(pen, new[] { new PointF(x + w * 0.32f, y + h * 0.50f), new PointF(x + w * 0.46f, y + h * 0.64f), new PointF(x + w * 0.70f, y + h * 0.36f) });
                break;
            }
            case "pulse":
            {
                g.DrawLines(pen, new[]
                {
                    new PointF(x, y + h * 0.5f), new PointF(x + w * 0.28f, y + h * 0.5f), new PointF(x + w * 0.40f, y + h * 0.14f),
                    new PointF(x + w * 0.58f, y + h * 0.86f), new PointF(x + w * 0.70f, y + h * 0.5f), new PointF(x + w, y + h * 0.5f),
                });
                break;
            }
            case "layers":
            {
                g.DrawPolygon(pen, new[] { new PointF(x + w * 0.5f, y + h * 0.08f), new PointF(x + w * 0.96f, y + h * 0.34f), new PointF(x + w * 0.5f, y + h * 0.60f), new PointF(x + w * 0.04f, y + h * 0.34f) });
                g.DrawLines(pen, new[] { new PointF(x + w * 0.04f, y + h * 0.58f), new PointF(x + w * 0.5f, y + h * 0.84f), new PointF(x + w * 0.96f, y + h * 0.58f) });
                break;
            }
        }
    }
}
