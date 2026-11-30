namespace Backend;

/// <summary>Dijkstra from any source (results are cached), with path reconstruction.</summary>
public class ShortestPaths
{
    private readonly Graph<string> _graph;
    private readonly Dictionary<string, Dictionary<string, double>> _dist = new();
    private readonly Dictionary<string, Dictionary<string, string?>> _prev = new();

    public ShortestPaths(Graph<string> graph)
    {
        _graph = graph;
    }

    public void ComputeFrom(string source)
    {
        if (_dist.ContainsKey(source))
            return;
        if (!_graph.ContainsVertex(source))
            throw new ArgumentException($"La ubicación '{source}' no existe en el mapa.");

        var dist = new Dictionary<string, double>();
        var prev = new Dictionary<string, string?>();
        foreach (var v in _graph.Vertices)
        {
            dist[v] = double.PositiveInfinity;
            prev[v] = null;
        }
        dist[source] = 0;

        var pq = new PriorityQueue<string, double>();
        pq.Enqueue(source, 0);

        while (pq.TryDequeue(out var u, out var du))
        {
            if (du > dist[u])
                continue; // stale queue entry

            foreach (var e in _graph.Neighbors(u))
            {
                double alt = du + e.Weight;
                if (alt < dist[e.To])
                {
                    dist[e.To] = alt;
                    prev[e.To] = u;
                    pq.Enqueue(e.To, alt);
                }
            }
        }

        _dist[source] = dist;
        _prev[source] = prev;
    }

    /// <summary>Shortest distance in meters; PositiveInfinity when there is no path.</summary>
    public double Distance(string from, string to)
    {
        ComputeFrom(from);
        return _dist[from][to];
    }

    public bool IsReachable(string from, string to) => !double.IsPositiveInfinity(Distance(from, to));

    /// <summary>Vertices of the shortest path, both ends included.</summary>
    public List<string> Path(string from, string to)
    {
        if (!IsReachable(from, to))
            throw new InvalidOperationException($"No hay camino de {from} a {to}.");

        var path = new List<string>();
        string? cur = to;
        while (cur != null)
        {
            path.Add(cur);
            cur = _prev[from][cur];
        }
        path.Reverse();
        return path;
    }
}
