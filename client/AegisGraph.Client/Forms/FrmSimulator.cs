using AegisGraph.Client.Services;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Demo trafiği üretir; sonuçlar Dashboard'daki canlı akışta görünür.</summary>
public sealed class FrmSimulator : FrmBase
{
    private readonly RadioGroup _scenario = new() { Dock = DockStyle.Top, Height = 190 };
    private readonly SpinEdit _count = new() { Width = 100 };
    private readonly LabelControl _result = new() { Dock = DockStyle.Fill, Padding = new Padding(10) };

    public FrmSimulator() : base("Trafik Simülatörü")
    {
        Size = new Size(520, 420);
        _scenario.Properties.Items.AddRange(new[]
        {
            new DevExpress.XtraEditors.Controls.RadioGroupItem("ALL", "Karışık trafik (tüm senaryolar)"),
            new DevExpress.XtraEditors.Controls.RadioGroupItem("NORMAL", "Normal müşteri trafiği"),
            new DevExpress.XtraEditors.Controls.RadioGroupItem("FRAUD_RING", "Dolandırıcılık halkası"),
            new DevExpress.XtraEditors.Controls.RadioGroupItem("ACCOUNT_TAKEOVER", "Hesap ele geçirme"),
            new DevExpress.XtraEditors.Controls.RadioGroupItem("CARD_TESTING", "Kart deneme (card testing)"),
        });
        _scenario.EditValue = "ALL";
        _count.Properties.MinValue = 1;
        _count.Properties.MaxValue = 100;
        _count.Value = 15;
        var run = new SimpleButton { Text = "Çalıştır", Width = 120 };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6) };
        bar.Controls.AddRange(new Control[] { new LabelControl { Text = "İşlem adedi:", Padding = new Padding(0, 6, 0, 0) }, _count, run });
        Controls.Add(_result);
        Controls.Add(bar);
        Controls.Add(_scenario);
        run.Click += async (_, _) => await RunAsync(async () =>
        {
            run.Enabled = false;
            try
            {
                var r = await Session.Api.RunSimulatorAsync((string)_scenario.EditValue, (int)_count.Value);
                _result.Text = $"Gönderildi: {r.count} işlem · senaryo: {r.scenario}\nSonuçlar Dashboard canlı akışında görünür.";
            }
            finally { run.Enabled = true; }
        });
    }
}
