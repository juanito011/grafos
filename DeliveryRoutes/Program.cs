using Backend;

string cityPath, packagesPath, start;

if (args.Length >= 3)
{
    cityPath = args[0];
    packagesPath = args[1];
    start = args[2];
}
else
{
    Console.Write("Ruta de city.txt: ");
    cityPath = Console.ReadLine()!.Trim();
    Console.Write("Ruta de packages.txt: ");
    packagesPath = Console.ReadLine()!.Trim();
    Console.Write("Posición inicial: ");
    start = Console.ReadLine()!.Trim();
}

try
{
    var city = CityFile.Load(cityPath);
    if (!city.ContainsVertex(start))
        throw new Exception($"La posición inicial '{start}' no existe en el mapa.");

    var packages = PackageFile.Load(packagesPath, city);

    var planner = new RoutePlanner(city, packages, start);
    var route = planner.Plan();

    if (!planner.IsValid(route))
        throw new Exception("La ruta generada no es válida.");

    RoutePrinter.Print(start, city, packages, route, planner);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Environment.Exit(1);
}
