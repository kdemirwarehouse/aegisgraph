namespace AegisGraph.Client.Models;

/// <summary>API sözleşmesindeki veri modelleri (salt-okunur kayıtlar).</summary>
public sealed record Reason(string feature, double? value, double shap_value, string family, string description);

public sealed record AlertItem(
    int alert_id, string transaction_id, string? created_at, double risk_score, double? ml_score,
    double? graph_score, string status, List<Reason> reasons, string? resolution_note,
    string? sender_account_id, string? receiver_account_id, double? amount, string? currency,
    string? channel, string? transaction_timestamp);

public sealed record AlertList(int total, List<AlertItem> items);

public sealed record RuleInfo(string rule_id, string name, string typology, string severity, double weight, string description);

public sealed record RuleCatalog(bool enabled, string mode, Dictionary<string, System.Text.Json.JsonElement> thresholds, List<RuleInfo> rules);

public sealed record Health(string status, string app_name, int processed_transactions,
    double alert_threshold, double review_threshold, double block_threshold);

public sealed record GraphNode(string id, string node_type, string label, bool is_center,
    string? masked_iban, int? in_degree, int? out_degree, int alert_count, double? max_risk_score);

public sealed record GraphEdge(string source, string target, string edge_type, int? tx_count, double? total_amount);

public sealed record AccountGraph(string account_id, int hops, int node_count, int edge_count,
    bool short_cycle_detected, List<GraphNode> nodes, List<GraphEdge> edges);

public sealed record Investigation(int alert_id, string suspected_typology, double confidence_score,
    string executive_summary_tr, List<string> evidence_chain, string recommended_action, bool requires_human_approval);

public sealed record SimulatorResult(string scenario, int count);

/// <summary>Canlı akıştan gelen tek bir olay (SSE).</summary>
public sealed record StreamEvent(string Type, string Data);

/// <summary>Alarm listesi satırı: grid için düzleştirilmiş görünüm.</summary>
public sealed record AlertRow(int Alarm, string Islem, string Durum, double Risk, double? Tutar, string Para,
    string Gonderen, string Alici, string Kanal, string Zaman);
