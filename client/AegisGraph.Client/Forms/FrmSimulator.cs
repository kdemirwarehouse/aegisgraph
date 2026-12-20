using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Demo trafiği üretir; sonuçlar Dashboard'daki canlı akışta görünür.</summary>
public sealed class FrmSimulator : FrmBase
{
    private readonly ChoiceList _scenario = new() { Dock = DockStyle.Fill };
    private readonly SpinEdit _count = new() { Width = 110 };
    private readonly Label _result = new() { Dock = DockStyle.Fill, ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = Theme.Font(10f) };
    private readonly PillButton _run;

    public FrmSimulator() : base("Trafik Simülatörü", "Seçilen senaryoda sentetik işlem üretip skorlama hattına gönderir")
    {
        var s = Theme.Scale(this);
        _scenario.SetItems(new (string, string, string, Color)[]
        {
            ("ALL", "Karışık trafik", "Tüm senaryolar birlikte — gerçekçi dengesizlikle", Theme.Accent),
            ("NORMAL", "Normal müşteri trafiği", "Meşru ödeme, maaş, fatura ve alışveriş akışı", Theme.Blue),
            ("FRAUD_RING", "Dolandırıcılık halkası", "Yeni hesaplar, ortak cihaz/IP, dairesel ve azalan transferler", Theme.Red),
            ("ACCOUNT_TAKEOVER", "Hesap ele geçirme", "Yeni cihaz, yabancı IP, medyanın kat kat üstünde transfer", Theme.Orange),
            ("CARD_TESTING", "Kart deneme (card testing)", "Saniyeler arayla mikro tutarlı denemeler, ardından büyük alışveriş", Theme.Purple),
        });
        var left = new CardPanel("Senaryo seç") { Dock = DockStyle.Fill };
        left.Controls.Add(_scenario);

        _count.Properties.MinValue = 1;
        _count.Properties.MaxValue = 100;
        _count.Value = 15;
        _run = new PillButton("Simülasyonu çalıştır", true, 200) { Height = (int)(40 * s), Margin = new Padding(0, (int)(10 * s), 0, 0) };

        var right = new CardPanel("Parametreler") { Dock = DockStyle.Right, Width = (int)(380 * s) };
        var stack = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(130 * s), FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        stack.Controls.Add(new Label { Text = "İşlem adedi", AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Font(9f) });
        stack.Controls.Add(_count);
        stack.Controls.Add(_run);
        _result.Text = "Sonuçlar Dashboard'daki canlı akışta ve alarm kuyruğunda görünür.";
        _result.Padding = new Padding(0, (int)(8 * s), 0, 0);
        right.Controls.Add(_result);
        right.Controls.Add(stack);

        Body.Controls.Add(left);
        Body.Controls.Add(new Panel { Dock = DockStyle.Right, Width = (int)(16 * s), BackColor = Theme.Bg });
        Body.Controls.Add(right);

        _run.Click += async (_, _) => await RunAsync(async () =>
        {
            _run.Enabled = false;
            _run.Caption = "Çalışıyor…";
            try
            {
                var r = await Session.Api.RunSimulatorAsync(_scenario.SelectedKey, (int)_count.Value);
                _result.ForeColor = Theme.Green;
                _result.Text = $"✓ Gönderildi: {r.count} işlem\nSenaryo: {r.scenario}\n\nSonuçlar Dashboard canlı akışında görünür.";
            }
            finally { _run.Enabled = true; _run.Caption = "Simülasyonu çalıştır"; }
        });
    }
}
