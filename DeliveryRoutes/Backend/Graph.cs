namespace Backend;

/// <summary>Weighted graph stored as an adjacency list.</summary>
public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adj = new();

    public bool Directed { get; }

    public Graph(bool directed = false)
    {
        Directed = directed;
    }

    public IEnumerable<T> Vertices => _adj.Keys;

    public int VertexCount => _adj.Count;

    /// <summary>Number of edges (for an undirected graph each edge is counted once).</summary>
    public int EdgeCount
    {
        get
        {
            int count = 0;
            foreach (var list in _adj.Values)
                count += list.Count;
            return Directed ? count : count / 2;
        }
    }

    public void AddVertex(T v)
    {
        if (!_adj.ContainsKey(v))
            _adj[v] = new List<Edge<T>>();
    }

    public void AddEdge(T from, T to, double weight)
    {
        AddVertex(from);
        AddVertex(to);
        _adj[from].Add(new Edge<T>(from, to, weight));
        if (!Directed)
            _adj[to].Add(new Edge<T>(to, from, weight));
    }

    public IReadOnlyList<Edge<T>> Neighbors(T v)
    {
        return _adj.TryGetValue(v, out var list) ? list : Array.Empty<Edge<T>>();
    }

    public bool ContainsVertex(T v) => _adj.ContainsKey(v);
}
