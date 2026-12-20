using AegisGraph.Client.Models;

namespace AegisGraph.Client.UI;

/// <summary>Ağ haritası için konumlandırılmış düğüm (dünya koordinatlarında, merkez noktası).</summary>
public sealed class VNode
{
    public required GraphNode Node { get; init; }
    public float X { get; set; }
    public float Y { get; set; }
    public float W { get; init; }
    public float H { get; init; }
    public int Depth { get; set; }
    public bool Risky => Node.node_type == "account" && Node.alert_count > 0;
    public RectangleF Bounds => new(X - W / 2, Y - H / 2, W, H);
}

/// <summary>Konumlandırılmış kenar; karşılıklı (A→B ve B→A) kenarlar için paralel kaydırma bilgisi taşır.</summary>
public sealed class VEdge
{
    public required GraphEdge Edge { get; init; }
    public required VNode From { get; init; }
    public required VNode To { get; init; }
    public bool Directed => Edge.edge_type == "money_flow";
    public float Offset { get; set; }
}

/// <summary>
/// Radyal yerleşim: incelenen hesap merkezde, BFS derinliğine göre halkalar; her halkada düğümler ebeveyn açısına göre
/// sıralanır (kenar kesişimini azaltır), halka yarıçapı düğüm sayısına göre büyür, kalabalık halkalar kademelendirilir
/// ve son adımda çakışmalar iteratif olarak giderilir.
/// </summary>
public static class GraphLayout
{
    public const float NodeW = 150, NodeH = 46, CenterW = 196, CenterH = 62;
    private const float Pad = 30, RingGap = 170, Stagger = 64, XStretch = 1.6f;

    public static (List<VNode> Nodes, List<VEdge> Edges) Radial(AccountGraph g)
    {
        var nodes = g.nodes.Select(n => new VNode
        {
            Node = n,
            W = n.is_center ? CenterW : NodeW,
            H = n.is_center ? CenterH : NodeH,
        }).ToList();
        if (nodes.Count == 0) return (nodes, new List<VEdge>());
        var byId = nodes.ToDictionary(n => n.Node.id);
        var center = nodes.FirstOrDefault(n => n.Node.is_center) ?? nodes[0];

        var adj = nodes.ToDictionary(n => n.Node.id, _ => new List<string>());
        foreach (var e in g.edges)
        {
            if (!byId.ContainsKey(e.source) || !byId.ContainsKey(e.target)) continue;
            adj[e.source].Add(e.target);
            adj[e.target].Add(e.source);
        }

        // BFS derinliği ve ebeveyn
        var parent = new Dictionary<string, string?> { [center.Node.id] = null };
        var queue = new Queue<VNode>();
        center.Depth = 0;
        queue.Enqueue(center);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            foreach (var nb in adj[cur.Node.id].OrderBy(x => x, StringComparer.Ordinal))
            {
                if (parent.ContainsKey(nb)) continue;
                parent[nb] = cur.Node.id;
                byId[nb].Depth = cur.Depth + 1;
                queue.Enqueue(byId[nb]);
            }
        }
        var maxDepth = parent.Count == 0 ? 0 : nodes.Where(n => parent.ContainsKey(n.Node.id)).Max(n => n.Depth);
        foreach (var n in nodes.Where(n => !parent.ContainsKey(n.Node.id))) n.Depth = maxDepth + 1; // bağlantısız düğümler dış halkaya

        // Halkaları içten dışa konumlandır
        center.X = center.Y = 0;
        var angle = new Dictionary<string, double> { [center.Node.id] = 0 };
        var prevRadius = 0f;
        for (var d = 1; d <= nodes.Max(n => n.Depth); d++)
        {
            var ring = nodes.Where(n => n.Depth == d).ToList();
            if (ring.Count == 0) continue;
            ring = ring
                .OrderBy(n => parent.TryGetValue(n.Node.id, out var p) && p is not null && angle.TryGetValue(p, out var a) ? a : 0)
                .ThenBy(n => n.Node.node_type, StringComparer.Ordinal)
                .ThenBy(n => n.Node.id, StringComparer.Ordinal)
                .ToList();
            // İki kademeli (zigzag) yerleşimde her kademe n/2 düğüm taşır
            var perTier = ring.Count > 10 ? Math.Ceiling(ring.Count / 2.0) : ring.Count;
            var needed = (float)(perTier * (NodeH + Pad) / (2 * Math.PI) * 1.5); // yatay elipste çevre daha uzun
            var radius = Math.Max(prevRadius + RingGap, Math.Max(needed, d == 1 ? RingGap : 0));
            for (var i = 0; i < ring.Count; i++)
            {
                var a = 2 * Math.PI * i / ring.Count - Math.PI / 2;
                var r = radius + (ring.Count > 10 && i % 2 == 1 ? Stagger : 0);
                ring[i].X = (float)(r * Math.Cos(a)) * XStretch;
                ring[i].Y = (float)(r * Math.Sin(a));
                angle[ring[i].Node.id] = a;
            }
            prevRadius = radius + (ring.Count > 10 ? Stagger : 0);
        }

        Relax(nodes, center);

        // Kenarlar; karşılıklı çiftler paralel kaydırılır
        var edges = new List<VEdge>();
        foreach (var e in g.edges)
        {
            if (!byId.TryGetValue(e.source, out var a) || !byId.TryGetValue(e.target, out var b) || a == b) continue;
            edges.Add(new VEdge { Edge = e, From = a, To = b });
        }
        var keys = edges.Select(x => (x.From, x.To, x.Edge.edge_type)).ToHashSet();
        foreach (var e in edges.Where(x => x.Directed && keys.Contains((x.To, x.From, x.Edge.edge_type))))
            e.Offset = string.CompareOrdinal(e.From.Node.id, e.To.Node.id) < 0 ? 6f : -6f;
        return (nodes, edges);
    }

    /// <summary>Çakışan dikdörtgenleri birbirinden iter (merkez sabit).</summary>
    private static void Relax(List<VNode> nodes, VNode center)
    {
        const float margin = 14;
        for (var iter = 0; iter < 60; iter++)
        {
            var moved = false;
            for (var i = 0; i < nodes.Count; i++)
            for (var j = i + 1; j < nodes.Count; j++)
            {
                var a = nodes[i]; var b = nodes[j];
                var dx = b.X - a.X; var dy = b.Y - a.Y;
                var ox = (a.W + b.W) / 2 + margin - Math.Abs(dx);
                var oy = (a.H + b.H) / 2 + margin - Math.Abs(dy);
                if (ox <= 0 || oy <= 0) continue;
                moved = true;
                // En küçük örtüşme ekseninde ayır
                if (ox < oy)
                {
                    var push = ox / 2 * (dx >= 0 ? 1 : -1);
                    if (a != center) a.X -= push; else b.X += push;
                    if (b != center) b.X += push; else a.X -= push;
                }
                else
                {
                    var push = oy / 2 * (dy >= 0 ? 1 : -1);
                    if (a != center) a.Y -= push; else b.Y += push;
                    if (b != center) b.Y += push; else a.Y -= push;
                }
            }
            if (!moved) break;
        }
    }
}
