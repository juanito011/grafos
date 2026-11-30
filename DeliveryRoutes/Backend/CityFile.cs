namespace Backend;

public static class CityFile
{
    public static Graph<string> Load(string path)
    {
        var graph = new Graph<string>(directed: true);
        var seenStreets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int lineNum = 0;

        foreach (var raw in File.ReadLines(path))
        {
            lineNum++;
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length != 4)
                throw new FormatException($"Line {lineNum}: expected 4 fields (from,to,distance,direction), got {parts.Length}.");

            var from = parts[0];
            var to = parts[1];
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
                throw new FormatException($"Line {lineNum}: empty location name.");

            if (!double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double dist) || dist <= 0)
                throw new FormatException($"Line {lineNum}: distance must be a positive number, got '{parts[2]}'.");

            var dir = parts[3].ToLowerInvariant();
            if (dir != "twoway" && dir != "oneway")
                throw new FormatException($"Line {lineNum}: direction must be TwoWay or OneWay, got '{parts[3]}'.");

            // Same street check: treat A,B and B,A as same undirected street
            var key1 = $"{from}|{to}";
            var key2 = $"{to}|{from}";
            if (seenStreets.Contains(key1) || seenStreets.Contains(key2))
                throw new FormatException($"Line {lineNum}: street between {from} and {to} appears more than once.");
            seenStreets.Add(key1);

            if (dir == "twoway")
            {
                graph.AddEdge(from, to, dist);
                graph.AddEdge(to, from, dist);
            }
            else
            {
                graph.AddEdge(from, to, dist);
            }
        }

        return graph;
    }
}