namespace Backend;

public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string> city)
    {
        var pickups = new Dictionary<int, string>();
        var deliveries = new Dictionary<int, string>();
        int lineNum = 0;

        foreach (var raw in File.ReadLines(path))
        {
            lineNum++;
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
                throw new FormatException($"Line {lineNum}: expected 3 fields (location,action,package), got {parts.Length}.");

            var loc = parts[0];
            if (string.IsNullOrEmpty(loc))
                throw new FormatException($"Line {lineNum}: empty location.");

            if (!city.ContainsVertex(loc))
                throw new FormatException($"Line {lineNum}: location '{loc}' does not exist in the map.");

            var action = parts[1].ToLowerInvariant();
            if (action != "pickup" && action != "delivery")
                throw new FormatException($"Line {lineNum}: action must be Pickup or Delivery, got '{parts[1]}'.");

            if (!int.TryParse(parts[2], out int pkgId) || pkgId <= 0)
                throw new FormatException($"Line {lineNum}: package id must be a positive integer, got '{parts[2]}'.");

            if (action == "pickup")
            {
                if (pickups.ContainsKey(pkgId))
                    throw new FormatException($"Line {lineNum}: package {pkgId} already has a pickup.");
                pickups[pkgId] = loc;
            }
            else
            {
                if (deliveries.ContainsKey(pkgId))
                    throw new FormatException($"Line {lineNum}: package {pkgId} already has a delivery.");
                deliveries[pkgId] = loc;
            }
        }

        var packages = new List<Package>();
        var allIds = new HashSet<int>(pickups.Keys);
        allIds.UnionWith(deliveries.Keys);

        foreach (var id in allIds.OrderBy(x => x))
        {
            if (!pickups.ContainsKey(id))
                throw new FormatException($"Package {id} is missing its Pickup.");
            if (!deliveries.ContainsKey(id))
                throw new FormatException($"Package {id} is missing its Delivery.");
            packages.Add(new Package(id, pickups[id], deliveries[id]));
        }

        return packages;
    }
}