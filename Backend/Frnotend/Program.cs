using System;
using Backend;

try
{
    string cityFile;
    string packageFile;
    string start;

    if (args.Length >= 3)
    {
        cityFile = args[0];
        packageFile = args[1];
        start = args[2];
    }
    else
    {
        Console.Write("Enter city file path: ");
        cityFile = Console.ReadLine() ?? "";

        Console.Write("Enter packages file path: ");
        packageFile = Console.ReadLine() ?? "";

        Console.Write("Enter starting location: ");
        start = Console.ReadLine() ?? "";
    }

    start = start.Trim();

    // Load the city graph.
    Graph<string> city = CityFile.Load(cityFile);

    // Load the packages.
    var packages = PackageFile.Load(packageFile, city);

    // Plan the delivery route.
    var planner = new RoutePlanner(city, packages, start);

    Console.WriteLine("Calculating route...");

    var route = planner.Plan();

    Console.WriteLine("Route calculated!");

    // Display the route.
    RoutePrinter.Print(planner, route, start);
}
catch (Exception ex)
{
    Console.WriteLine($"\nError: {ex.Message}");
}

Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();
