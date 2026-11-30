using System.Globalization;
using System.Text;
using Backend;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; // always print 31.27 and not 31,27
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

string cityPath, packagesPath, start;

if (args.Length >= 3)
{
    cityPath = args[0];
    packagesPath = args[1];
    start = args[2];
}
else if (args.Length == 0)
{
    Console.Write("Ruta de city.txt: ");
    cityPath = (Console.ReadLine() ?? "").Trim().Trim('"');
    Console.Write("Ruta de packages.txt: ");
    packagesPath = (Console.ReadLine() ?? "").Trim().Trim('"');
    Console.Write("Posición inicial: ");
    start = (Console.ReadLine() ?? "").Trim();
}
else
{
    Console.Error.WriteLine("Uso: dotnet run -- <city.txt> <packages.txt> <posición inicial>");
    return 1;
}

try
{
    var map = CityFile.Load(ResolvePath(cityPath));
    if (!map.Graph.ContainsVertex(start))
        throw new InvalidOperationException($"La posición inicial '{start}' no existe en el mapa.");

    var packages = PackageFile.Load(ResolvePath(packagesPath), map.Graph);

    // The constructor also checks that every point can reach every other point
    var planner = new RoutePlanner(map.Graph, packages, start);
    var route = planner.Plan();

    if (!planner.IsValid(route))
        throw new InvalidOperationException("La ruta generada no es válida.");

    double printed = RoutePrinter.Print(start, map, packages, route, planner);

    if (Math.Abs(printed - planner.TotalDistance(route)) > 1e-6)
        throw new InvalidOperationException("El total impreso no coincide con la suma de los tramos.");

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

// A relative path is looked up in the current folder first and then next to the executable
static string ResolvePath(string path)
{
    if (File.Exists(path))
        return path;
    string alt = Path.Combine(AppContext.BaseDirectory, path);
    return File.Exists(alt) ? alt : path;
}
