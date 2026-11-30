namespace Backend;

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
        if (_dist.ContainsKey(source)) return;

        var dist = new Dictionary<string, double>();
        var prev = new Dictionary<string, string?>();
        var pq = new PriorityQueue<string, double>();

        foreach (var v in _graph.Vertices)
        {
            dist[v] = double.PositiveInfinity;
            prev[v] = null;
        }
        dist[source] = 0;
        pq.Enqueue(source, 0);

        while (pq.Count > 0)
        {
            var u = pq.Dequeue();
            foreach (var (v, w) in _graph.Neighbors(u))
            {
                double alt = dist[u] + w;
                if (alt < dist[v])
                {
                    dist[v] = alt;
                    prev[v] = u;
                    pq.Enqueue(v, alt);
                }
            }
        }

        _dist[source] = dist;
        _prev[source] = prev;
    }

    public double Distance(string from, string to)
    {
        ComputeFrom(from);
        if (!_dist[from].TryGetValue(to, out double d) || double.IsPositiveInfinity(d))
            throw new InvalidOperationException($"No path from {from} to {to}.");
        return d;
    }

    public List<string> Path(string from, string to)
    {
        ComputeFrom(from);
        if (!_dist[from].TryGetValue(to, out double d) || double.IsPositiveInfinity(d))
            throw new InvalidOperationException($"No path from {from} to {to}.");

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

    public bool IsReachable(string from, string to)
    {
        ComputeFrom(from);
        return _dist[from].TryGetValue(to, out double d) && !double.IsPositiveInfinity(d);
    }
}