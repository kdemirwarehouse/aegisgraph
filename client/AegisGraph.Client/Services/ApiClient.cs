using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AegisGraph.Client.Models;

namespace AegisGraph.Client.Services;

/// <summary>AegisGraph sunucusuna HTTP üzerinden erişen tek giriş noktası.</summary>
public sealed class ApiClient : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;

    public ApiClient(string baseUrl, string? apiKey = null)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(60) };
        if (!string.IsNullOrWhiteSpace(apiKey)) _http.DefaultRequestHeaders.Add("X-API-Key", apiKey);
    }

    public string BaseUrl => _http.BaseAddress!.ToString();

    public async Task<Health> GetHealthAsync(CancellationToken ct = default)
        => (await _http.GetFromJsonAsync<Health>("/health", Json, ct))!;

    public async Task<AlertList> GetAlertsAsync(string? status = null, double? minScore = null, int limit = 200, CancellationToken ct = default)
    {
        var q = new StringBuilder($"/alerts?limit={limit}");
        if (!string.IsNullOrEmpty(status)) q.Append($"&status={status}");
        if (minScore is not null) q.Append($"&min_score={minScore.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        return (await _http.GetFromJsonAsync<AlertList>(q.ToString(), Json, ct))!;
    }

    public async Task<AlertItem> GetAlertAsync(int id, CancellationToken ct = default)
        => (await _http.GetFromJsonAsync<AlertItem>($"/alerts/{id}", Json, ct))!;

    /// <summary>Human-in-the-Loop: analist kararını kaydeder.</summary>
    public async Task UpdateAlertAsync(int id, string status, string? note, CancellationToken ct = default)
    {
        var body = new { status, assigned_to = "analist", resolution_note = note };
        using var resp = await _http.PatchAsJsonAsync($"/alerts/{id}", body, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task<Investigation?> GetInvestigationAsync(int id, CancellationToken ct = default)
    {
        using var resp = await _http.GetAsync($"/alerts/{id}/investigation", ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<Investigation>(Json, ct);
    }

    public async Task<Investigation?> InvestigateAsync(int id, CancellationToken ct = default)
    {
        using var resp = await _http.PostAsync($"/alerts/{id}/investigate", null, ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<Investigation>(Json, ct);
    }

    public async Task<RuleCatalog> GetRulesAsync(CancellationToken ct = default)
        => (await _http.GetFromJsonAsync<RuleCatalog>("/rules", Json, ct))!;

    public async Task<AccountGraph> GetGraphAsync(string accountId, int hops = 2, CancellationToken ct = default)
        => (await _http.GetFromJsonAsync<AccountGraph>($"/graph/{accountId}?hops={hops}", Json, ct))!;

    public async Task<SimulatorResult> RunSimulatorAsync(string scenario, int count, CancellationToken ct = default)
    {
        using var resp = await _http.PostAsJsonAsync("/simulator/run", new { scenario, count }, ct);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<SimulatorResult>(Json, ct))!;
    }

    public Task<byte[]> GetAlertPdfAsync(int id, CancellationToken ct = default)
        => _http.GetByteArrayAsync($"/alerts/{id}/report.pdf", ct);

    public Task<byte[]> GetSummaryPdfAsync(int limit = 200, CancellationToken ct = default)
        => _http.GetByteArrayAsync($"/reports/summary.pdf?limit={limit}", ct);

    /// <summary>SSE canlı akışını okur; her olay için <paramref name="onEvent"/> çağrılır.</summary>
    public async Task ReadStreamAsync(Action<StreamEvent> onEvent, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/stream/events");
        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await resp.Content.ReadAsStreamAsync(ct));
        string type = "message";
        while (!ct.IsCancellationRequested && await reader.ReadLineAsync(ct) is { } line)
        {
            if (line.StartsWith("event:")) type = line[6..].Trim();
            else if (line.StartsWith("data:")) onEvent(new StreamEvent(type, line[5..].Trim()));
        }
    }

    public void Dispose() => _http.Dispose();
}
