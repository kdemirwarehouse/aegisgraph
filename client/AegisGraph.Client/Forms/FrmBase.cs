using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Tüm alt formların ortak tabanı: hata gösterimi ve güvenli asenkron çalıştırma.</summary>
public abstract class FrmBase : XtraForm
{
    protected FrmBase(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 680);
    }

    /// <summary>Asenkron işi çalıştırır; hata olursa kullanıcıya Türkçe mesaj gösterir.</summary>
    protected async Task RunAsync(Func<Task> work)
    {
        try { await work(); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            XtraMessageBox.Show(this, $"Sunucuya erişilemedi veya istek başarısız oldu.\n\n{ex.Message}",
                "AegisGraph", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
