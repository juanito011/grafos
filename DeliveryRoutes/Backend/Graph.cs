namespace Backend;

public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<(T Neighbor, double Weight)>> _adj = new();
    public bool Directed { get; }

    public Graph(bool directed = false)
    {
        Directed = directed;
    }

    public IEnumerable<T> Vertices => _adj.Keys;

    public int VertexCount => _adj.Count;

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
            _adj[v] = new List<(T, double)>();
    }

    public void AddEdge(T from, T to, double weight)
    {
        AddVertex(from);
        AddVertex(to);
        _adj[from].Add((to, weight));
        if (!Directed)
            _adj[to].Add((from, weight));
    }

    public IReadOnlyList<(T Neighbor, double Weight)> Neighbors(T v)
    {
        return _adj.TryGetValue(v, out var list) ? list : Array.Empty<(T, double)>();
    }

    public bool ContainsVertex(T v) => _adj.ContainsKey(v);
}