namespace Backend;

/// <summary>
/// Plans the pickup and delivery route.
/// 1) Dijkstra gives exact distances between the relevant points (start, pickups, deliveries).
/// 2) The order of the stops is found with a heuristic: cheapest insertion + package relocation
///    from many random starting orders, then a large-neighbourhood search (remove a few packages
///    and re-insert them) with a simulated-annealing acceptance rule.
/// </summary>
public class RoutePlanner
{
    private const double Eps = 1e-9;
    private const int Restarts = 100;
    private const int LnsIterations = 30000;
    private const double StartTemperature = 1500.0; // meters
    private const ulong Seed = 42;                  // fixed seed: reproducible results

    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;
    private readonly ShortestPaths _sp;

    private readonly Dictionary<string, int> _index = new();
    private readonly string[] _points;
    private readonly double[,] _d;        // _d[i, j] = shortest distance from point i to point j
    private readonly int _startIdx;
    private readonly int[] _pickupPt;     // per package position: index of its pickup point
    private readonly int[] _deliveryPt;   // per package position: index of its delivery point

    /// <summary>One stop of the internal route (works with point indexes, not names).</summary>
    private readonly record struct Visit(int Pkg, bool IsPickup, int Pt);

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city;
        _packages = packages;
        _start = start;
        _sp = new ShortestPaths(city);

        var points = new List<string>();
        void AddPoint(string loc)
        {
            if (!_index.ContainsKey(loc))
            {
                _index[loc] = points.Count;
                points.Add(loc);
            }
        }

        AddPoint(start);
        foreach (var p in packages)
        {
            AddPoint(p.Pickup);
            AddPoint(p.Delivery);
        }
        _points = points.ToArray();
        _startIdx = _index[start];

        // Validation: every relevant point must be reachable from the start and from every other relevant point
        foreach (var from in _points)
            _sp.ComputeFrom(from);

        foreach (var from in _points)
        {
            foreach (var to in _points)
            {
                if (from == to || _sp.IsReachable(from, to))
                    continue;

                if (from == start)
                    throw new InvalidOperationException(
                        $"El punto {to} no es alcanzable desde la posición inicial {start}.");
                throw new InvalidOperationException(
                    $"Desde el punto {from} no se puede llegar al punto {to} (revise las calles de un solo sentido).");
            }
        }

        int n = _points.Length;
        _d = new double[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                _d[i, j] = i == j ? 0 : _sp.Distance(_points[i], _points[j]);

        _pickupPt = new int[packages.Count];
        _deliveryPt = new int[packages.Count];
        for (int k = 0; k < packages.Count; k++)
        {
            _pickupPt[k] = _index[packages[k].Pickup];
            _deliveryPt[k] = _index[packages[k].Delivery];
        }
    }

    // ------------------------------------------------------------------ planning

    public List<Stop> Plan()
    {
        var rng = new DeterministicRandom(Seed);
        int m = _packages.Count;

        // Phase 1: many greedy insertions with different package orders, each one polished by relocation
        List<Visit>? best = null;
        double bestCost = double.PositiveInfinity;
        var order = new List<int>();
        for (int k = 0; k < m; k++)
            order.Add(k);

        for (int restart = 0; restart < Restarts; restart++)
        {
            if (restart > 0)
                Shuffle(order, rng);

            var route = new List<Visit>();
            foreach (int pkg in order)
                InsertBest(route, pkg);

            Improve(route);
            double cost = Cost(route);
            if (cost < bestCost - Eps)
            {
                bestCost = cost;
                best = new List<Visit>(route);
            }
        }

        // Phase 2: remove a few packages and re-insert them; accept some worse routes early on
        var current = new List<Visit>(best!);
        double currentCost = bestCost;
        var ids = new List<int>();
        for (int k = 0; k < m; k++)
            ids.Add(k);

        for (int it = 0; it < LnsIterations; it++)
        {
            int k = Math.Min(m, 2 + rng.Next(5)); // remove 2..6 packages
            Shuffle(ids, rng);

            var candidate = new List<Visit>(current);
            for (int t = 0; t < k; t++)
            {
                int pkg = ids[t];
                candidate.RemoveAll(v => v.Pkg == pkg);
            }
            for (int t = 0; t < k; t++)
                InsertBest(candidate, ids[t]);

            double cost = Cost(candidate);
            double temperature = StartTemperature * (1.0 - (double)it / LnsIterations);
            bool accept = cost <= currentCost + Eps;
            if (!accept && temperature > 0)
                accept = rng.NextDouble() < Math.Exp(-(cost - currentCost) / temperature);

            if (accept)
            {
                current = candidate;
                currentCost = cost;
                if (cost < bestCost - Eps)
                {
                    bestCost = cost;
                    best = new List<Visit>(candidate);
                }
            }
        }

        Improve(best!);

        return best!.Select(v => new Stop(
            _points[v.Pt],
            v.IsPickup ? StopKind.Pickup : StopKind.Delivery,
            _packages[v.Pkg].Id)).ToList();
    }

    private static void Shuffle(List<int> list, DeterministicRandom rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private double Cost(List<Visit> route)
    {
        double total = 0;
        int prev = _startIdx;
        foreach (var v in route)
        {
            total += _d[prev, v.Pt];
            prev = v.Pt;
        }
        return total;
    }

    /// <summary>Extra distance of placing point x between a and b (b = -1 means a is the last stop).</summary>
    private double Added(int a, int x, int b)
    {
        return b < 0 ? _d[a, x] : _d[a, x] + _d[x, b] - _d[a, b];
    }

    /// <summary>
    /// Finds the cheapest place to put the pickup and the delivery of a package (pickup first).
    /// pickPos / delPos are gap numbers of the CURRENT route: gap g is the one before route[g].
    /// </summary>
    private double BestInsertion(List<Visit> route, int pkg, out int pickPos, out int delPos)
    {
        int n = route.Count;
        int p = _pickupPt[pkg];
        int q = _deliveryPt[pkg];
        double best = double.PositiveInfinity;
        pickPos = 0;
        delPos = 0;

        for (int i = 0; i <= n; i++)
        {
            int a = i == 0 ? _startIdx : route[i - 1].Pt;
            int b = i < n ? route[i].Pt : -1;

            // Pickup and delivery in the same gap, one after the other
            double together = _d[a, p] + _d[p, q] + (b < 0 ? 0 : _d[q, b] - _d[a, b]);
            if (together < best - Eps)
            {
                best = together;
                pickPos = i;
                delPos = i;
            }

            // Delivery in a later gap
            double pickCost = Added(a, p, b);
            for (int j = i + 1; j <= n; j++)
            {
                int a2 = route[j - 1].Pt;
                int b2 = j < n ? route[j].Pt : -1;
                double c = pickCost + Added(a2, q, b2);
                if (c < best - Eps)
                {
                    best = c;
                    pickPos = i;
                    delPos = j;
                }
            }
        }

        return best;
    }

    private void InsertBest(List<Visit> route, int pkg)
    {
        BestInsertion(route, pkg, out int pickPos, out int delPos);
        route.Insert(pickPos, new Visit(pkg, true, _pickupPt[pkg]));
        route.Insert(delPos + 1, new Visit(pkg, false, _deliveryPt[pkg]));
    }

    /// <summary>Local search: take each package out and put it back in its best place while the route gets shorter.</summary>
    private void Improve(List<Visit> route)
    {
        double cost = Cost(route);
        bool improved = true;

        while (improved)
        {
            improved = false;
            for (int pkg = 0; pkg < _packages.Count; pkg++)
            {
                var without = new List<Visit>(route);
                int id = pkg;
                without.RemoveAll(v => v.Pkg == id);
                double baseCost = Cost(without);
                double inc = BestInsertion(without, pkg, out int pickPos, out int delPos);

                if (baseCost + inc < cost - 1e-6)
                {
                    without.Insert(pickPos, new Visit(pkg, true, _pickupPt[pkg]));
                    without.Insert(delPos + 1, new Visit(pkg, false, _deliveryPt[pkg]));
                    route.Clear();
                    route.AddRange(without);
                    cost = baseCost + inc;
                    improved = true;
                }
            }
        }
    }

    // ------------------------------------------------------------------ public helpers

    /// <summary>Total distance in meters of a route, starting from the initial position.</summary>
    public double TotalDistance(List<Stop> route)
    {
        double total = 0;
        int prev = _startIdx;
        foreach (var s in route)
        {
            int cur = _index[s.Location];
            total += _d[prev, cur];
            prev = cur;
        }
        return total;
    }

    /// <summary>
    /// A route is valid when every package is picked up exactly once, at its pickup point,
    /// and delivered exactly once, at its delivery point, after having been picked up.
    /// </summary>
    public bool IsValid(List<Stop> route)
    {
        var byId = _packages.ToDictionary(p => p.Id);
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var s in route)
        {
            if (!byId.TryGetValue(s.PackageId, out var pkg))
                return false;

            if (s.Kind == StopKind.Pickup)
            {
                if (s.Location != pkg.Pickup || !picked.Add(s.PackageId))
                    return false;
            }
            else
            {
                if (s.Location != pkg.Delivery || !picked.Contains(s.PackageId) || !delivered.Add(s.PackageId))
                    return false;
            }
        }

        return picked.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    public List<string> PathBetween(string from, string to) => _sp.Path(from, to);
}
