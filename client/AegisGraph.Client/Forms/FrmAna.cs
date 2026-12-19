using AegisGraph.Client.Services;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraTabbedMdi;

namespace AegisGraph.Client.Forms;

/// <summary>Ana pencere: Ribbon gezinti + sekmeli MDI alanı.</summary>
public sealed class FrmAna : RibbonForm
{
    private readonly RibbonControl _ribbon = new();
    private readonly RibbonPageGroup _group = new("Ekranlar");
    private readonly BarStaticItem _status = new();
    private readonly XtraTabbedMdiManager _tabs = new();
    private readonly Dictionary<string, Form> _open = new();

    public FrmAna()
    {
        Text = "AegisGraph — Kural Tabanlı Fraud Tespit İstemcisi";
        Size = new Size(1280, 780);
        StartPosition = FormStartPosition.CenterScreen;
        IsMdiContainer = true;

        var page = new RibbonPage("Gezinti");
        page.Groups.Add(_group);
        _ribbon.Pages.Add(page);
        _ribbon.Items.Add(_status);
        _ribbon.StatusBar = new RibbonStatusBar { Ribbon = _ribbon };
        _ribbon.StatusBar.ItemLinks.Add(_status);
        Controls.Add(_ribbon.StatusBar);
        Controls.Add(_ribbon);
        _ribbon.Dock = DockStyle.Top;
        _tabs.MdiParent = this;

        RegisterScreens();
        Shown += async (_, _) => await ShowHealthAsync();
    }

    /// <summary>Ekranları Ribbon'a ekler; her ekran tek örnek olarak açılır.</summary>
    private void RegisterScreens()
    {
        Add("Dashboard", () => new FrmDashboard());
        Add("Ağ Haritası", () => new FrmGraf());
        Add("Simülatör", () => new FrmSimulator());
        Add("Alarmlar", () => new FrmAlarmlar());
        Add("Kurallar", () => new FrmKurallar());
        Add("PDF Raporlar", () => new FrmRaporlar());
    }

    private void Add(string caption, Func<Form> factory)
    {
        var item = new BarButtonItem { Caption = caption };
        item.ItemClick += (_, _) => Open(caption, factory);
        _ribbon.Items.Add(item);
        _group.ItemLinks.Add(item);
    }

    private void Open(string key, Func<Form> factory)
    {
        if (_open.TryGetValue(key, out var existing) && !existing.IsDisposed) { existing.Activate(); return; }
        var form = factory();
        form.MdiParent = this;
        form.FormClosed += (_, _) => _open.Remove(key);
        _open[key] = form;
        form.Show();
    }

    private async Task ShowHealthAsync()
    {
        try
        {
            var h = await Session.Api.GetHealthAsync();
            _status.Caption = $"Bağlı: {Session.Api.BaseUrl} · işlenen işlem: {h.processed_transactions:n0} · alarm eşiği: {h.alert_threshold:0.00}";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _status.Caption = $"Sunucuya bağlanılamadı: {Session.Api.BaseUrl}";
        }
    }
}
