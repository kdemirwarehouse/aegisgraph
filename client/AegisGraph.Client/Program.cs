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
        DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle(DevExpress.LookAndFeel.SkinStyle.WXICompact);
        var url = args.FirstOrDefault() ?? Environment.GetEnvironmentVariable("AEGIS_URL") ?? "http://127.0.0.1:8000";
        Session.Api = new ApiClient(url, Environment.GetEnvironmentVariable("AEGIS_API_KEY"));
        Application.Run(new FrmAna());
    }
}
