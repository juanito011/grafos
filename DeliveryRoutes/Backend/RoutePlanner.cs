namespace Backend;

public class RoutePlanner
{
    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;
    private readonly ShortestPaths _sp;
    private readonly Random _rng;

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city;
        _packages = packages;
        _start = start;
        _sp = new ShortestPaths(city);
        _rng = new Random(42); // fixed seed for reproducibility
    }

    public List<Stop> Plan()
    {
        // Precompute distances from start and all relevant points
        var points = new HashSet<string> { _start };
        foreach (var p in _packages)
        {
            points.Add(p.Pickup);
            points.Add(p.Delivery);
        }

        foreach (var p in points)
            _sp.ComputeFrom(p);

        // Validate reachability
        foreach (var p in _packages)
        {
            if (!_sp.IsReachable(_start, p.Pickup))
                throw new InvalidOperationException($"Pickup of package {p.Id} at {p.Pickup} is not reachable from start {_start}.");
            if (!_sp.IsReachable(p.Pickup, p.Delivery))
                throw new InvalidOperationException($"Delivery of package {p.Id} at {p.Delivery} is not reachable from its pickup {p.Pickup}.");
        }

        // Multiple random-order insertion runs + local improvements
        List<Stop>? best = null;
        double bestCost = double.PositiveInfinity;

        // First: pure nearest neighbor
        var nn = NearestNeighbor();
        double nnCost = TotalDistance(nn);
        if (nnCost < bestCost) { best = nn; bestCost = nnCost; }

        // Insertion with different package orders
        for (int trial = 0; trial < 40; trial++)
        {
            var order = _packages.ToList();
            if (trial > 0)
                Shuffle(order);

            var route = BuildByInsertion(order);
            route = ImproveByRelocate(route);
            route = ImproveByMoveStop(route);

            double cost = TotalDistance(route);
            if (cost < bestCost)
            {
                best = route;
                bestCost = cost;
            }
        }

        // Extra polish on the best
        best = ImproveByRelocate(best!);
        best = ImproveByMoveStop(best);
        best = ImproveByRelocate(best);

        return best;
    }

    private List<Stop> NearestNeighbor()
    {
        var route = new List<Stop>();
        var remainingPickups = _packages.Select(p => p.Id).ToHashSet();
        var carried = new HashSet<int>();
        string current = _start;

        while (remainingPickups.Count > 0 || carried.Count > 0)
        {
            string? bestLoc = null;
            StopKind bestKind = StopKind.Pickup;
            int bestPkg = -1;
            double bestDist = double.PositiveInfinity;

            // Possible pickups
            foreach (var id in remainingPickups)
            {
                var pkg = _packages.First(p => p.Id == id);
                double d = _sp.Distance(current, pkg.Pickup);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestLoc = pkg.Pickup;
                    bestKind = StopKind.Pickup;
                    bestPkg = id;
                }
            }

            // Possible deliveries
            foreach (var id in carried)
            {
                var pkg = _packages.First(p => p.Id == id);
                double d = _sp.Distance(current, pkg.Delivery);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestLoc = pkg.Delivery;
                    bestKind = StopKind.Delivery;
                    bestPkg = id;
                }
            }

            if (bestLoc == null) break;

            // If we are already at the location, still add the stop
            route.Add(new Stop(bestLoc, bestKind, bestPkg));
            current = bestLoc;

            if (bestKind == StopKind.Pickup)
            {
                remainingPickups.Remove(bestPkg);
                carried.Add(bestPkg);
            }
            else
            {
                carried.Remove(bestPkg);
            }
        }

        return CollapseSameLocation(route);
    }

    private List<Stop> BuildByInsertion(List<Package> order)
    {
        var route = new List<Stop>();

        foreach (var pkg in order)
        {
            // Try all positions to insert Pickup then Delivery (pickup before delivery)
            double bestIncrease = double.PositiveInfinity;
            int bestPickPos = 0;
            int bestDelPos = 0;

            int n = route.Count;
            for (int i = 0; i <= n; i++)
            {
                for (int j = i; j <= n; j++) // j is position after insertion of pickup, so delivery at j+1 relative
                {
                    // Simulate cost of inserting pickup at i, delivery at j+1 (after pickup)
                    double increase = InsertionCost(route, i, j, pkg);
                    if (increase < bestIncrease)
                    {
                        bestIncrease = increase;
                        bestPickPos = i;
                        bestDelPos = j; // delivery will be inserted at bestDelPos + 1 after pickup is in
                    }
                }
            }

            // Insert (careful with indices)
            route.Insert(bestPickPos, new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id));
            // After inserting pickup, the delivery index shifts by 1 if it was after
            int delInsert = bestDelPos + 1;
            route.Insert(delInsert, new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id));
        }

        return CollapseSameLocation(route);
    }

    private double InsertionCost(List<Stop> route, int pickPos, int delPos, Package pkg)
    {
        // Compute the delta of adding pickup at pickPos and delivery at delPos+1
        // Using path distances between consecutive stops
        string prevPick = pickPos == 0 ? _start : route[pickPos - 1].Location;
        string nextAfterPick;
        if (pickPos == route.Count)
            nextAfterPick = pkg.Delivery; // will connect later
        else
            nextAfterPick = route[pickPos].Location;

        // Simplified: full recompute is safer and still fast for n=60
        var temp = new List<Stop>(route);
        temp.Insert(pickPos, new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id));
        temp.Insert(delPos + 1, new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id));
        return TotalDistance(temp) - TotalDistance(route);
    }

    private List<Stop> ImproveByRelocate(List<Stop> route)
    {
        bool improved = true;
        var current = new List<Stop>(route);
        double currentCost = TotalDistance(current);

        while (improved)
        {
            improved = false;
            foreach (var pkg in _packages)
            {
                // Remove both stops of this package
                var without = current.Where(s => s.PackageId != pkg.Id).ToList();
                // Re-insert in best place
                double bestCost = currentCost;
                List<Stop>? bestRoute = null;

                int n = without.Count;
                for (int i = 0; i <= n; i++)
                {
                    for (int j = i; j <= n; j++)
                    {
                        var candidate = new List<Stop>(without);
                        candidate.Insert(i, new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id));
                        candidate.Insert(j + 1, new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id));
                        double c = TotalDistance(candidate);
                        if (c < bestCost - 1e-6)
                        {
                            bestCost = c;
                            bestRoute = candidate;
                        }
                    }
                }

                if (bestRoute != null)
                {
                    current = bestRoute;
                    currentCost = bestCost;
                    improved = true;
                }
            }
        }

        return CollapseSameLocation(current);
    }

    private List<Stop> ImproveByMoveStop(List<Stop> route)
    {
        bool improved = true;
        var current = new List<Stop>(route);
        double currentCost = TotalDistance(current);

        while (improved)
        {
            improved = false;
            for (int i = 0; i < current.Count; i++)
            {
                var stop = current[i];
                // Check precedence if we move it
                for (int j = 0; j <= current.Count; j++)
                {
                    if (j == i || j == i + 1) continue;

                    var candidate = new List<Stop>(current);
                    candidate.RemoveAt(i);
                    int insertAt = j > i ? j - 1 : j;
                    candidate.Insert(insertAt, stop);

                    if (!IsValid(candidate)) continue;

                    double c = TotalDistance(candidate);
                    if (c < currentCost - 1e-6)
                    {
                        current = candidate;
                        currentCost = c;
                        improved = true;
                        break;
                    }
                }
                if (improved) break;
            }
        }

        return CollapseSameLocation(current);
    }

    private List<Stop> CollapseSameLocation(List<Stop> route)
    {
        // Merge consecutive stops at the same location (keep order of actions)
        if (route.Count == 0) return route;
        var collapsed = new List<Stop> { route[0] };
        for (int i = 1; i < route.Count; i++)
        {
            if (route[i].Location == collapsed[^1].Location)
            {
                // Already at same place; just append the action (will be grouped later in printer)
                collapsed.Add(route[i]);
            }
            else
            {
                collapsed.Add(route[i]);
            }
        }
        return collapsed;
    }

    public double TotalDistance(List<Stop> route)
    {
        if (route.Count == 0) return 0;
        double total = 0;
        string prev = _start;
        foreach (var stop in route)
        {
            if (stop.Location != prev)
            {
                total += _sp.Distance(prev, stop.Location);
                prev = stop.Location;
            }
        }
        return total;
    }

    public bool IsValid(List<Stop> route)
    {
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var s in route)
        {
            if (s.Kind == StopKind.Pickup)
            {
                if (picked.Contains(s.PackageId)) return false;
                picked.Add(s.PackageId);
            }
            else
            {
                if (!picked.Contains(s.PackageId)) return false;
                if (delivered.Contains(s.PackageId)) return false;
                delivered.Add(s.PackageId);
            }
        }

        return picked.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    public List<string> PathBetween(string from, string to) => _sp.Path(from, to);

    private void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}