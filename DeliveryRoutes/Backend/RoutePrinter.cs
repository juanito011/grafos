namespace Backend;

public static class RoutePrinter
{
    /// <summary>Prints the route step by step and returns the total distance in meters.</summary>
    public static double Print(string start, CityMap map, IReadOnlyList<Package> packages,
                               List<Stop> route, RoutePlanner planner)
    {
        Console.WriteLine($"Posición inicial: {start}");
        Console.WriteLine($"Paquetes: {packages.Count}   Ubicaciones: {map.Graph.VertexCount}   " +
                          $"Calles: {map.StreetCount} ({map.OneWayCount} de un solo sentido)");
        Console.WriteLine();

        // Consecutive stops at the same location become one single stop
        var grouped = new List<(string Loc, List<Stop> Stops)>();
        foreach (var s in route)
        {
            if (grouped.Count > 0 && grouped[^1].Loc == s.Location)
                grouped[^1].Stops.Add(s);
            else
                grouped.Add((s.Location, new List<Stop> { s }));
        }

        string prev = start;
        double totalMeters = 0;
        int step = 1;
        int idx = 0;

        // First task at the starting point: a stop without movement
        if (grouped.Count > 0 && grouped[0].Loc == start)
        {
            Console.WriteLine($"{step,2}. En {start}: {FormatActions(grouped[0].Stops)}.");
            step++;
            idx = 1;
        }

        for (; idx < grouped.Count; idx++)
        {
            var (loc, stops) = grouped[idx];
            var path = planner.PathBetween(prev, loc);

            double meters = 0;
            for (int k = 0; k < path.Count - 1; k++)
                meters += EdgeWeight(map.Graph, path[k], path[k + 1]);
            totalMeters += meters;

            Console.WriteLine($"{step,2}. Ir de {prev} a {loc} ({meters:0} m): {FormatActions(stops)}.");
            Console.WriteLine($"      Camino: {string.Join(" -> ", path)}");
            step++;
            prev = loc;
        }

        Console.WriteLine();
        Console.WriteLine("Todos los paquetes fueron recogidos y entregados.");
        Console.WriteLine($"Recorrido total: {totalMeters / 1000.0:F2} km");
        return totalMeters;
    }

    /// <summary>Deliveries first, then pickups; ids in ascending order.</summary>
    private static string FormatActions(List<Stop> stops)
    {
        var deliveries = stops.Where(s => s.Kind == StopKind.Delivery).Select(s => s.PackageId).OrderBy(x => x).ToList();
        var pickups = stops.Where(s => s.Kind == StopKind.Pickup).Select(s => s.PackageId).OrderBy(x => x).ToList();

        var parts = new List<string>();
        if (deliveries.Count > 0)
            parts.Add("entregar " + Describe(deliveries));
        if (pickups.Count > 0)
            parts.Add("recoger " + Describe(pickups));
        return string.Join(" y ", parts);
    }

    private static string Describe(List<int> ids)
    {
        if (ids.Count == 1)
            return $"paquete {ids[0]}";
        return $"paquetes {string.Join(", ", ids.Take(ids.Count - 1))} y {ids[^1]}";
    }

    private static double EdgeWeight(Graph<string> city, string from, string to)
    {
        double best = double.PositiveInfinity;
        foreach (var e in city.Neighbors(from))
            if (e.To == to && e.Weight < best)
                best = e.Weight;

        if (double.IsPositiveInfinity(best))
            throw new InvalidOperationException($"No existe una calle de {from} a {to}.");
        return best;
    }
}
