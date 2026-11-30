using System.Globalization;

namespace Backend;

public static class PackageFile
{
    /// <summary>Loads the tasks file, validates it and groups the two tasks of each package.</summary>
    public static List<Package> Load(string path, Graph<string> city)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(
                $"No se encontró el archivo de paquetes '{path}'. Carpeta actual: {Directory.GetCurrentDirectory()}");

        string name = Path.GetFileName(path);
        var pickups = new Dictionary<int, string>();
        var deliveries = new Dictionary<int, string>();
        int lineNum = 0;

        foreach (var raw in File.ReadLines(path))
        {
            lineNum++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
                throw new FormatException(
                    $"{name}, línea {lineNum}: se esperaban 3 campos (ubicación,acción,paquete) y hay {parts.Length}: '{line}'.");

            string loc = parts[0];
            if (loc.Length == 0)
                throw new FormatException($"{name}, línea {lineNum}: la ubicación está vacía.");
            if (!city.ContainsVertex(loc))
                throw new FormatException($"{name}, línea {lineNum}: la ubicación '{loc}' no existe en el mapa.");

            string action = parts[1].ToLowerInvariant();
            if (action != "pickup" && action != "delivery")
                throw new FormatException($"{name}, línea {lineNum}: la acción debe ser Pickup o Delivery y se leyó '{parts[1]}'.");

            if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int id) || id <= 0)
                throw new FormatException($"{name}, línea {lineNum}: el número de paquete debe ser un entero mayor que 0 y se leyó '{parts[2]}'.");

            if (action == "pickup")
            {
                if (!pickups.TryAdd(id, loc))
                    throw new FormatException($"{name}, línea {lineNum}: el paquete {id} ya tiene una recogida (Pickup).");
            }
            else
            {
                if (!deliveries.TryAdd(id, loc))
                    throw new FormatException($"{name}, línea {lineNum}: el paquete {id} ya tiene una entrega (Delivery).");
            }
        }

        var ids = new SortedSet<int>(pickups.Keys);
        ids.UnionWith(deliveries.Keys);
        if (ids.Count == 0)
            throw new FormatException($"{name}: no contiene ningún paquete.");

        var packages = new List<Package>();
        foreach (int id in ids)
        {
            if (!pickups.TryGetValue(id, out var pickup))
                throw new FormatException($"{name}: al paquete {id} le falta la recogida (Pickup).");
            if (!deliveries.TryGetValue(id, out var delivery))
                throw new FormatException($"{name}: al paquete {id} le falta la entrega (Delivery).");
            packages.Add(new Package(id, pickup, delivery));
        }

        return packages;
    }
}
