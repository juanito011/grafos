using System.Globalization;

namespace Backend;

public static class CityFile
{
    /// <summary>
    /// Loads and validates the city file. A TwoWay street adds two edges, a OneWay street adds one.
    /// Throws FormatException with the line number when a line is malformed.
    /// </summary>
    public static CityMap Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(
                $"No se encontró el archivo del mapa '{path}'. Carpeta actual: {Directory.GetCurrentDirectory()}");

        string name = Path.GetFileName(path);
        var graph = new Graph<string>(directed: true);
        var seenStreets = new HashSet<(string, string)>();
        int streets = 0;
        int oneWay = 0;
        int lineNum = 0;

        foreach (var raw in File.ReadLines(path))
        {
            lineNum++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 4)
                throw new FormatException(
                    $"{name}, línea {lineNum}: se esperaban 4 campos (desde,hasta,distancia,sentido) y hay {parts.Length}: '{line}'.");

            string from = parts[0];
            string to = parts[1];
            if (from.Length == 0 || to.Length == 0)
                throw new FormatException($"{name}, línea {lineNum}: el nombre de una ubicación está vacío.");
            if (from == to)
                throw new FormatException($"{name}, línea {lineNum}: la calle une la ubicación '{from}' consigo misma.");

            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double dist)
                || !double.IsFinite(dist) || dist <= 0)
                throw new FormatException($"{name}, línea {lineNum}: la distancia debe ser un número positivo y se leyó '{parts[2]}'.");

            string dir = parts[3].ToLowerInvariant();
            if (dir != "twoway" && dir != "oneway")
                throw new FormatException($"{name}, línea {lineNum}: el sentido debe ser TwoWay u OneWay y se leyó '{parts[3]}'.");

            // A,B and B,A are the same street
            (string, string) key = string.CompareOrdinal(from, to) < 0 ? (from, to) : (to, from);
            if (!seenStreets.Add(key))
                throw new FormatException($"{name}, línea {lineNum}: la calle entre '{from}' y '{to}' aparece más de una vez.");

            streets++;
            if (dir == "twoway")
            {
                graph.AddEdge(from, to, dist);
                graph.AddEdge(to, from, dist);
            }
            else
            {
                graph.AddEdge(from, to, dist);
                oneWay++;
            }
        }

        if (graph.VertexCount == 0)
            throw new FormatException($"{name}: el mapa no contiene ninguna calle.");

        return new CityMap(graph, streets, oneWay);
    }
}
