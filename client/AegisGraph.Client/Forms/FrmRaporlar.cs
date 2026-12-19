using AegisGraph.Client.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraPdfViewer;

namespace AegisGraph.Client.Forms;

/// <summary>PDF çıktıları: özet rapor ve tek alarm raporu, PdfViewer içinde gösterilir.</summary>
public sealed class FrmRaporlar : FrmBase
{
    private readonly PdfViewer _viewer = new() { Dock = DockStyle.Fill };
    private readonly SpinEdit _alertId = new() { Width = 80 };
    private byte[]? _current;
    private string _currentName = "rapor.pdf";

    public FrmRaporlar() : base("PDF Raporlar")
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        var btnSummary = new SimpleButton { Text = "Özet raporu aç", Width = 130 };
        var lbl = new LabelControl { Text = "Alarm no:", Padding = new Padding(12, 6, 0, 0) };
        var btnAlert = new SimpleButton { Text = "Alarm raporunu aç", Width = 140 };
        var btnSave = new SimpleButton { Text = "Kaydet…", Width = 90 };
        _alertId.Properties.MinValue = 1;
        _alertId.Properties.MaxValue = 10_000_000;
        _alertId.Value = 1;
        _alertId.Properties.Increment = 1;
        bar.Controls.AddRange(new Control[] { btnSummary, lbl, _alertId, btnAlert, btnSave });
        Controls.Add(_viewer);
        Controls.Add(bar);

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
        _viewer.LoadDocument(new MemoryStream(pdf));
    }

    private void Save()
    {
        if (_current is null) { XtraMessageBox.Show(this, "Önce bir rapor açın.", "AegisGraph"); return; }
        using var dlg = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = _currentName };
        if (dlg.ShowDialog(this) == DialogResult.OK) File.WriteAllBytes(dlg.FileName, _current);
    }
}
