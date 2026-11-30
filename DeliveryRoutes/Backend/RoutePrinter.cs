namespace Backend;

public static class RoutePrinter
{
    public static void Print(string start, Graph<string> city, IReadOnlyList<Package> packages, List<Stop> route, RoutePlanner planner)
    {
        Console.WriteLine($"Posición inicial: {start}");
        Console.WriteLine($"Paquetes: {packages.Count}   Ubicaciones: {city.VertexCount}   Calles: {city.EdgeCount}");
        Console.WriteLine();

        // Group consecutive stops at same location
        var grouped = new List<(string Loc, List<(StopKind Kind, int Id)> Actions)>();
        foreach (var s in route)
        {
            if (grouped.Count > 0 && grouped[^1].Loc == s.Location)
                grouped[^1].Actions.Add((s.Kind, s.PackageId));
            else
                grouped.Add((s.Location, new List<(StopKind, int)> { (s.Kind, s.PackageId) }));
        }

        // Sort actions: deliveries first, then pickups (by id)
        foreach (var g in grouped)
        {
            g.Actions.Sort((a, b) =>
            {
                if (a.Kind != b.Kind) return a.Kind == StopKind.Delivery ? -1 : 1;
                return a.Id.CompareTo(b.Id);
            });
        }

        string prev = start;
        double totalMeters = 0;
        int step = 1;
        int idx = 0;

        // Zero-distance start if needed
        if (grouped.Count > 0 && grouped[0].Loc == start)
        {
            Console.WriteLine($"{step,2}. En {start}: {FormatActions(grouped[0].Actions)}.");
            step++;
            idx = 1;
        }

        for (; idx < grouped.Count; idx++)
        {
            var (loc, actions) = grouped[idx];
            var path = planner.PathBetween(prev, loc);
            double meters = 0;
            for (int k = 0; k < path.Count - 1; k++)
                meters += GetEdgeWeight(city, path[k], path[k + 1]);

            totalMeters += meters;
            Console.WriteLine($"{step,2}. Ir de {prev} a {loc} ({meters:0} m): {FormatActions(actions)}.");
            Console.WriteLine($"      Camino: {string.Join(" -> ", path)}");
            step++;
            prev = loc;
        }

        Console.WriteLine();
        Console.WriteLine("Todos los paquetes fueron recogidos y entregados.");
        Console.WriteLine($"Recorrido total: {totalMeters / 1000.0:F2} km");
    }

    private static string FormatActions(List<(StopKind Kind, int Id)> actions)
    {
        var deliveries = actions.Where(a => a.Kind == StopKind.Delivery).Select(a => a.Id).ToList();
        var pickups = actions.Where(a => a.Kind == StopKind.Pickup).Select(a => a.Id).ToList();
        var parts = new List<string>();
        if (deliveries.Count == 1) parts.Add($"entregar paquete {deliveries[0]}");
        else if (deliveries.Count > 1) parts.Add($"entregar paquetes {string.Join(", ", deliveries.Take(deliveries.Count - 1))} y {deliveries[^1]}");
        if (pickups.Count == 1) parts.Add($"recoger paquete {pickups[0]}");
        else if (pickups.Count > 1) parts.Add($"recoger paquetes {string.Join(", ", pickups.Take(pickups.Count - 1))} y {pickups[^1]}");
        return string.Join(" y ", parts);
    }

    private static double GetEdgeWeight(Graph<string> city, string from, string to)
    {
        foreach (var (n, w) in city.Neighbors(from))
            if (n == to) return w;
        throw new InvalidOperationException($"No edge from {from} to {to}");
    }
}