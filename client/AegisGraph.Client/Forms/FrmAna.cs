using AegisGraph.Client.Services;
using AegisGraph.Client.UI;
using DevExpress.XtraEditors;

namespace AegisGraph.Client.Forms;

/// <summary>Ana pencere: sol yan menü, üst durum çubuğu ve ekranların gömüldüğü içerik alanı.</summary>
public sealed class FrmAna : XtraForm
{
    private sealed record Screen(string Key, string Caption, string Icon, Func<Form> Factory);

    private readonly List<Screen> _screens = new();
    private readonly Dictionary<string, (NavButton Nav, Form? Form)> _open = new();
    private readonly Panel _host = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    private readonly Label _crumb = new() { AutoSize = false, Dock = DockStyle.Left, ForeColor = Theme.Muted, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
    private readonly StatusPill _pill = new() { Anchor = AnchorStyles.Top | AnchorStyles.Right };
    private readonly Panel _top = new() { Dock = DockStyle.Top, BackColor = Theme.Bg };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 5000 };
    private string _current = "";

    public FrmAna()
    {
        Text = "AegisGraph — Fraud Tespit İstemcisi";
        var s = Theme.Scale(this);
        Size = new Size(1440, 860);
        MinimumSize = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        Font = Theme.Font(9.5f);

        var side = new Panel { Dock = DockStyle.Left, Width = (int)(244 * s), BackColor = Theme.Sidebar };
        var sep = new Panel { Dock = DockStyle.Left, Width = 1, BackColor = Theme.Border };
        var nav = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Padding = new Padding((int)(14 * s), (int)(8 * s), (int)(14 * s), 0) };

        RegisterScreens();
        for (var i = _screens.Count - 1; i >= 0; i--)
        {
            var sc = _screens[i];
            var btn = new NavButton(sc.Caption, sc.Icon) { Dock = DockStyle.Top, Height = (int)(46 * s) };
            btn.Click += (_, _) => Navigate(sc.Key);
            _open[sc.Key] = (btn, null);
            nav.Controls.Add(btn);
        }
        var foot = new FootCard { Dock = DockStyle.Bottom, Height = (int)(92 * s) };
        side.Controls.Add(nav);
        side.Controls.Add(foot);
        side.Controls.Add(new Brand { Dock = DockStyle.Top, Height = (int)(84 * s) });

        _top.Height = (int)(64 * s);
        _top.Padding = new Padding((int)(28 * s), 0, (int)(28 * s), 0);
        _crumb.Font = Theme.Font(10f);
        _crumb.Width = (int)(420 * s);
        _pill.Set("Bağlanıyor…", Theme.Faint);
        _pill.Location = new Point(_top.Width - _pill.Width - (int)(28 * s), (int)(16 * s));
        _top.Resize += (_, _) => _pill.Left = _top.Width - _pill.Width - (int)(28 * s);
        _top.Controls.Add(_pill);
        _top.Controls.Add(_crumb);

        var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
        var content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        content.Controls.Add(_host);
        content.Controls.Add(divider);
        content.Controls.Add(_top);

        Controls.Add(content);
        Controls.Add(sep);
        Controls.Add(side);

        Shown += async (_, _) => { Navigate("Dashboard"); await RefreshStatusAsync(foot); };
        _timer.Tick += async (_, _) => await RefreshStatusAsync(foot);
        _timer.Start();
        FormClosed += (_, _) => _timer.Dispose();
    }

    private void RegisterScreens()
    {
        _screens.Add(new("Dashboard", "Dashboard", "dashboard", () => new FrmDashboard()));
        _screens.Add(new("Alarmlar", "Alarmlar", "alert", () => new FrmAlarmlar()));
        _screens.Add(new("Ağ Haritası", "Ağ Haritası", "graph", () => new FrmGraf()));
        _screens.Add(new("Simülatör", "Simülatör", "play", () => new FrmSimulator()));
        _screens.Add(new("Kurallar", "Kurallar", "rules", () => new FrmKurallar()));
        _screens.Add(new("PDF Raporlar", "PDF Raporlar", "report", () => new FrmRaporlar()));
    }

    /// <summary>Ekranı içerik alanına gömer; her ekran tek örnektir ve gizlenip gösterilir (canlı akış kesilmez).</summary>
    private void Navigate(string key)
    {
        if (!_open.TryGetValue(key, out var entry)) return;
        var sc = _screens.First(x => x.Key == key);
        var form = entry.Form;
        if (form is null || form.IsDisposed)
        {
            form = sc.Factory();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            _host.Controls.Add(form);
            _open[key] = (entry.Nav, form);
        }
        foreach (var (k, (nav, f)) in _open)
        {
            nav.SetSelected(k == key);
            if (f is not null && !f.IsDisposed && k != key) f.Hide();
        }
        form.Show();
        form.BringToFront();
        _current = key;
        _crumb.Text = $"AegisGraph   /   {sc.Caption}";
    }

    private async Task RefreshStatusAsync(FootCard foot)
    {
        try
        {
            var h = await Session.Api.GetHealthAsync();
            var open = await Session.Api.GetAlertsAsync("OPEN", limit: 1);
            _pill.Set($"Sunucu bağlı  ·  {h.processed_transactions:n0} işlem  ·  alarm eşiği {h.alert_threshold:0.00}", Theme.Green);
            _pill.Left = _top.Width - _pill.Width - (int)(28 * Theme.Scale(this));
            _open["Alarmlar"].Nav.SetBadge(open.total > 0 ? open.total.ToString("n0") : "");
            foot.Set(true, Session.Api.BaseUrl.ToString());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _pill.Set("Sunucuya bağlanılamadı", Theme.Red);
            _pill.Left = _top.Width - _pill.Width - (int)(28 * Theme.Scale(this));
            foot.Set(false, Session.Api.BaseUrl.ToString());
        }
    }

    /// <summary>Rapor için: her ekranı açıp yalnızca bu pencerenin alanını PNG olarak kaydeder.</summary>
    public async Task CaptureAllAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        WindowState = FormWindowState.Normal;
        Bounds = new Rectangle(40, 30, 1440, 860);
        TopMost = true;
        Activate();
        await Task.Delay(1500);
        var first = (await Session.Api.GetAlertsAsync(limit: 1)).items.First();
        var names = new Dictionary<string, string>
        {
            ["Dashboard"] = "FrmDashboard", ["Ağ Haritası"] = "FrmGraf", ["Simülatör"] = "FrmSimulator",
            ["Alarmlar"] = "FrmAlarmlar", ["Kurallar"] = "FrmKurallar", ["PDF Raporlar"] = "FrmRaporlar",
        };
        foreach (var sc in _screens)
        {
            Navigate(sc.Key);
            if (sc.Key == "Dashboard") { await Session.Api.RunSimulatorAsync("ALL", 18); await Task.Delay(7000); }
            if (sc.Key == "PDF Raporlar" && _open[sc.Key].Form is FrmRaporlar r) await r.OpenAlertAsync(first.alert_id);
            await Task.Delay(3500);
            Snap(Path.Combine(dir, names[sc.Key] + ".png"));
        }
        var detail = new FrmAlarmDetay(await Session.Api.GetAlertAsync(first.alert_id))
        {
            StartPosition = FormStartPosition.Manual, Owner = this, TopMost = true,
        };
        detail.Location = new Point(Left + (Width - detail.Width) / 2, Top + (Height - detail.Height) / 2);
        detail.Show();
        await Task.Delay(3500);
        Snap(Path.Combine(dir, "FrmAlarmDetay.png"));
        detail.Close();
        Close();
    }

    private void Snap(string path)
    {
        Activate();
        Application.DoEvents();
        using var bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(Location, Point.Empty, Size);
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    /// <summary>Yan menü altındaki bağlantı kartı.</summary>
    private sealed class FootCard : PaintControl
    {
        private bool _ok;
        private string _url = "";

        public void Set(bool ok, string url) { _ok = ok; _url = url; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.HighQuality(g);
            var s = S;
            var r = new RectangleF(14 * s, 8 * s, Width - 28 * s, Height - 22 * s);
            Painter.FillRound(g, r, 12 * s, Theme.Surface, Theme.Border);
            Painter.Dot(g, new PointF(r.X + 18 * s, r.Y + 24 * s), 4.5f * s, _ok ? Theme.Green : Theme.Red);
            Painter.Text(g, _ok ? "Skorlama motoru çevrimiçi" : "Sunucu erişilemiyor", Theme.Semibold(9f), Theme.Text, new RectangleF(r.X + 32 * s, r.Y + 10 * s, r.Width - 40 * s, 28 * s));
            Painter.Text(g, _url, Theme.Font(8f), Theme.Faint, new RectangleF(r.X + 16 * s, r.Y + 38 * s, r.Width - 28 * s, 22 * s));
        }
    }
}
