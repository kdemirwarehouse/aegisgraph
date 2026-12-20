using AegisGraph.Client.UI;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>
/// Tüm ekranların ortak tabanı: sayfa başlığı (başlık + alt başlık + sağda eylem alanı),
/// içerik gövdesi (<see cref="Body"/>) ve güvenli asenkron çalıştırma. Ana pencerede gömülü, iletişim kutusu olarak da açılabilir.
/// </summary>
public abstract class FrmBase : XtraForm
{
    private readonly Panel _head = new() { Dock = DockStyle.Top, BackColor = Theme.Bg };
    private readonly Label _title = new() { AutoSize = false, ForeColor = Theme.Text, BackColor = Color.Transparent };
    private readonly Label _sub = new() { AutoSize = false, ForeColor = Theme.Muted, BackColor = Color.Transparent };

    /// <summary>Sayfa gövdesi; alt sınıflar içeriği buraya ekler.</summary>
    protected Panel Body { get; } = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };

    /// <summary>Başlığın sağındaki eylem / filtre alanı (soldan sağa akar, sağa yaslıdır).</summary>
    protected FlowLayoutPanel Actions { get; } = new()
    {
        Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
        FlowDirection = FlowDirection.LeftToRight, BackColor = Color.Transparent, Padding = new Padding(0, 14, 0, 0),
    };

    protected FrmBase(string title, string? subtitle = null)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1180, 760);
        BackColor = Theme.Bg;
        Font = Theme.Font(9.5f);
        LookAndFeel.UseDefaultLookAndFeel = true;

        var s = Theme.Scale(this);
        Body.Padding = new Padding((int)(28 * s), (int)(4 * s), (int)(28 * s), (int)(24 * s));
        _head.Height = (int)(92 * s);
        _head.Padding = new Padding((int)(28 * s), (int)(16 * s), (int)(28 * s), 0);
        _title.Text = title;
        _title.Font = Theme.Semibold(19f);
        _title.Dock = DockStyle.Top;
        _title.Height = (int)(38 * s);
        _sub.Text = subtitle ?? "";
        _sub.Font = Theme.Font(10f);
        _sub.Dock = DockStyle.Top;
        _sub.Height = (int)(24 * s);
        var left = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        left.Controls.Add(_sub);
        left.Controls.Add(_title);
        _head.Controls.Add(left);
        _head.Controls.Add(Actions);

        // Dock sırası: önce Fill gövde, sonra üst başlık eklenir.
        Controls.Add(Body);
        Controls.Add(_head);
    }

    protected void SetSubtitle(string text) => _sub.Text = text;

    /// <summary>Asenkron işi çalıştırır; hata olursa kullanıcıya Türkçe mesaj gösterir.</summary>
    protected async Task RunAsync(Func<Task> work)
    {
        try { await work(); }
        catch (Exception) when (IsDisposed) { /* form kapanırken uçuştaki iş sessizce bırakılır */ }
        catch (Exception ex)
        {
            var network = ex is HttpRequestException or TaskCanceledException;
            XtraMessageBox.Show(this,
                (network ? "Sunucuya erişilemedi veya istek başarısız oldu." : "İşlem başarısız oldu.") + $"\n\n{ex.Message}",
                "AegisGraph", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Başlık alanına etiket + editör çifti ekler (hizalı, koyu temaya uygun).</summary>
    protected void AddField(string label, Control editor)
    {
        var s = Theme.Scale(this);
        var l = new Label
        {
            Text = label, AutoSize = true, ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = Theme.Font(9f),
            Margin = new Padding((int)(14 * s), (int)(9 * s), (int)(6 * s), 0),
        };
        editor.Margin = new Padding(0, (int)(3 * s), 0, 0);
        editor.Width = (int)(editor.Width * s);
        Actions.Controls.Add(l);
        Actions.Controls.Add(editor);
    }
}
