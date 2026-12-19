namespace AegisGraph.Client.Services;

/// <summary>Uygulama genelinde paylaşılan tek ApiClient örneği.</summary>
public static class Session
{
    public static ApiClient Api { get; set; } = null!;
}
