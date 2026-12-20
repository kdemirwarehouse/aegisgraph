using AegisGraph.Client.Forms;
using AegisGraph.Client.Services;

namespace AegisGraph.Client;

internal static class Program
{
    /// <summary>Sunucu adresi: ilk argüman, AEGIS_URL ortam değişkeni veya varsayılan.</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => DevExpress.XtraEditors.XtraMessageBox.Show(
            $"Beklenmeyen hata: {e.Exception.Message}", "AegisGraph", MessageBoxButtons.OK, MessageBoxIcon.Error);
        DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle(DevExpress.LookAndFeel.SkinStyle.WXI, DevExpress.LookAndFeel.SkinSvgPalette.WXI.Darkness);
        var shots = args.SkipWhile(a => a != "--shots").Skip(1).FirstOrDefault();
        args = args.TakeWhile(a => a != "--shots").ToArray();
        var url = args.FirstOrDefault() ?? Environment.GetEnvironmentVariable("AEGIS_URL") ?? "http://127.0.0.1:8000";
        Session.Api = new ApiClient(url, Environment.GetEnvironmentVariable("AEGIS_API_KEY"));
        var main = new FrmAna();
        if (shots is not null) main.Shown += async (_, _) => await main.CaptureAllAsync(shots);
        Application.Run(main);
    }
}
