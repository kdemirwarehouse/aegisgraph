using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraPdfViewer;

namespace AegisGraph.Client.Forms;

/// <summary>PDF çıktıları: özet rapor ve tek alarm raporu, PdfViewer içinde gösterilir.</summary>
public sealed class FrmRaporlar : FrmBase
{
    private readonly PdfViewer _viewer = new() { Dock = DockStyle.Fill };
    private readonly SpinEdit _alertId = new() { Width = 80 };
    private readonly CardPanel _card = new("Rapor önizleme", "henüz rapor açılmadı") { Dock = DockStyle.Fill };
    private byte[]? _current;
    private string _currentName = "rapor.pdf";

    public FrmRaporlar() : base("PDF Raporlar", "ReportLab ile üretilen özet ve alarm raporları")
    {
        var s = Theme.Scale(this);
        var btnSummary = new PillButton("Özet raporu aç", true, 140) { Height = (int)(34 * s) };
        var btnAlert = new PillButton("Alarm raporunu aç", false, 160) { Height = (int)(34 * s) };
        var btnSave = new PillButton("Kaydet…", false, 100) { Height = (int)(34 * s) };
        foreach (var b in new[] { btnSummary, btnAlert, btnSave }) b.Margin = new Padding((int)(10 * s), (int)(2 * s), 0, 0);
        _alertId.Properties.MinValue = 1;
        _alertId.Properties.MaxValue = 10_000_000;
        _alertId.Value = 1;
        _alertId.Properties.Increment = 1;
        Actions.Controls.Add(btnSummary);
        AddField("Alarm no", _alertId);
        Actions.Controls.Add(btnAlert);
        Actions.Controls.Add(btnSave);
        _card.Controls.Add(_viewer);
        Body.Controls.Add(_card);

        btnSummary.Click += async (_, _) => await RunAsync(async () =>
            Show(await Session.Api.GetSummaryPdfAsync(), "AegisGraph_ozet_rapor.pdf"));
        btnAlert.Click += async (_, _) => await RunAsync(async () =>
            Show(await Session.Api.GetAlertPdfAsync((int)_alertId.Value), $"alarm_{(int)_alertId.Value}_raporu.pdf"));
        btnSave.Click += (_, _) => Save();
    }

    /// <summary>Belirli bir alarmın raporunu açarak formu hazırlar.</summary>
    public async Task OpenAlertAsync(int alertId)
    {
        _alertId.Value = alertId;
        await RunAsync(async () => Show(await Session.Api.GetAlertPdfAsync(alertId), $"alarm_{alertId}_raporu.pdf"));
    }

    private void Show(byte[] pdf, string name)
    {
        _current = pdf;
        _currentName = name;
        _card.Subtitle = name;
        _viewer.LoadDocument(new MemoryStream(pdf));
    }

    private void Save()
    {
        if (_current is null) { XtraMessageBox.Show(this, "Önce bir rapor açın.", "AegisGraph"); return; }
        using var dlg = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = _currentName };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try { File.WriteAllBytes(dlg.FileName, _current); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(this, $"Dosya kaydedilemedi.\n\n{ex.Message}", "AegisGraph", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
