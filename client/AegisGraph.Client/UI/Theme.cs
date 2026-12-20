using System.Drawing.Drawing2D;

namespace AegisGraph.Client.UI;

/// <summary>Tasarım jetonları: renkler, yazı tipleri ve ölçekleme yardımcıları (koyu SOC teması).</summary>
public static class Theme
{
    public static readonly Color Bg = Color.FromArgb(13, 17, 23);
    public static readonly Color Sidebar = Color.FromArgb(9, 12, 17);
    public static readonly Color Surface = Color.FromArgb(21, 26, 34);
    public static readonly Color Surface2 = Color.FromArgb(29, 36, 46);
    public static readonly Color Border = Color.FromArgb(38, 46, 58);
    public static readonly Color Text = Color.FromArgb(230, 237, 243);
    public static readonly Color Muted = Color.FromArgb(139, 148, 158);
    public static readonly Color Faint = Color.FromArgb(96, 106, 118);

    public static readonly Color Accent = Color.FromArgb(45, 212, 167);
    public static readonly Color Blue = Color.FromArgb(88, 166, 255);
    public static readonly Color Purple = Color.FromArgb(167, 139, 250);
    public static readonly Color Green = Color.FromArgb(63, 185, 80);
    public static readonly Color Yellow = Color.FromArgb(227, 179, 65);
    public static readonly Color Orange = Color.FromArgb(240, 136, 62);
    public static readonly Color Red = Color.FromArgb(248, 81, 73);

    private static readonly Dictionary<(float, FontStyle, string), Font> Fonts = new();

    /// <summary>Önbellekli yazı tipi (Segoe UI ailesi).</summary>
    public static Font Font(float size, FontStyle style = FontStyle.Regular, string family = "Segoe UI")
    {
        var key = (size, style, family);
        if (!Fonts.TryGetValue(key, out var f)) Fonts[key] = f = new Font(family, size, style, GraphicsUnit.Point);
        return f;
    }

    public static Font Semibold(float size) => Font(size, FontStyle.Regular, "Segoe UI Semibold");

    public static float Scale(Control c) => c.DeviceDpi / 96f;

    public static Color Alpha(Color c, int a) => Color.FromArgb(a, c);

    public static Color Lerp(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    /// <summary>0..1 risk değerini yeşil → sarı → kırmızı sürekli renk skalasına çevirir (sabit eşik yok).</summary>
    public static Color Risk(double v) => v < 0.5 ? Lerp(Green, Yellow, v * 2) : Lerp(Yellow, Red, (v - 0.5) * 2);

    public static Color Decision(string? d) => (d ?? "").ToUpperInvariant() switch
    {
        "ALLOW" => Green,
        "REVIEW" => Yellow,
        "ALERT" => Orange,
        "BLOCK" => Red,
        _ => Muted,
    };

    public static Color Status(string? s) => (s ?? "").ToUpperInvariant() switch
    {
        "OPEN" => Orange,
        "INVESTIGATING" => Blue,
        "ESCALATED" => Purple,
        "CONFIRMED_FRAUD" => Red,
        "FALSE_POSITIVE" => Green,
        "CLOSED" => Muted,
        _ => Muted,
    };

    public static Color Severity(string? s) => (s ?? "").ToUpperInvariant() switch
    {
        "CRITICAL" => Red,
        "HIGH" => Orange,
        "MEDIUM" => Yellow,
        "LOW" => Blue,
        _ => Muted,
    };

    public static void HighQuality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }
}
