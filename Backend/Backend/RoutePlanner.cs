using System;
using System.Collections.Generic;

namespace Backend;

public class RoutePlanner
{
    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;

    private readonly Dictionary<string, ShortestPathResult<string>> _paths = new();

    public RoutePlanner(
        Graph<string> city,
        IReadOnlyList<Package> packages,
        string start)
    {
        _city = city;
        _packages = packages;
        _start = start;

        if (!_city.ContainsVertex(start))
            throw new ArgumentException($"Unknown starting location: {start}");

        foreach (var package in packages)
        {
            if (!_city.ContainsVertex(package.Pickup))
                throw new ArgumentException($"Unknown pickup location: {package.Pickup}");

            if (!_city.ContainsVertex(package.Delivery))
                throw new ArgumentException($"Unknown delivery location: {package.Delivery}");
        }
    }

    public List<Stop> Plan()
    {
        var random = new Random(12345);

        Console.WriteLine("Building initial route...");
        List<Stop> bestRoute = BuildInitialRoute(_packages);

        Console.WriteLine("Improving initial route...");
        bestRoute = ImproveByRelocatingPackages(bestRoute);

        double bestDistance = TotalDistance(bestRoute);

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Console.WriteLine($"Restart {attempt + 1}/20...");

            var shuffledPackages = new List<Package>(_packages);

            // Change the package order randomly.
            for (int i = shuffledPackages.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);

                var temp = shuffledPackages[i];
                shuffledPackages[i] = shuffledPackages[j];
                shuffledPackages[j] = temp;
            }

            Console.WriteLine("Building candidate...");
            List<Stop> candidate = BuildInitialRoute(shuffledPackages);

            Console.WriteLine("Improving candidate...");
            candidate = ImproveByRelocatingPackages(candidate);

            Console.WriteLine("Candidate improved.");

            double distance = TotalDistance(candidate);

            if (IsValid(candidate) && distance < bestDistance)
            {
                bestDistance = distance;
                bestRoute = candidate;
            }
        }

        return bestRoute;
    }

    private List<Stop> BuildInitialRoute(
        IReadOnlyList<Package> packages)
    {
        var route = new List<Stop>();
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();

        string current = _start;

        while (delivered.Count < packages.Count)
        {
            Stop? bestStop = null;
            double bestDistance = double.PositiveInfinity;

            foreach (var package in packages)
            {
                if (!picked.Contains(package.Id))
                {
                    double distance = DistanceBetween(
                        current, package.Pickup);

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestStop = new Stop(
                            package.Pickup,
                            StopKind.Pickup,
                            package.Id);
                    }
                }

                if (picked.Contains(package.Id)
                    && !delivered.Contains(package.Id))
                {
                    double distance = DistanceBetween(
                        current, package.Delivery);

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestStop = new Stop(
                            package.Delivery,
                            StopKind.Delivery,
                            package.Id);
                    }
                }
            }

            if (bestStop == null ||
                double.IsPositiveInfinity(bestDistance))
            {
                throw new InvalidOperationException(
                    "No valid route can reach all package tasks.");
            }

            Stop selected = bestStop.Value;
            route.Add(selected);

            if (selected.Kind == StopKind.Pickup)
                picked.Add(selected.PackageId);
            else
                delivered.Add(selected.PackageId);

            current = selected.Location;
        }

        return route;
    }


    private List<Stop> ImproveByRelocatingPackages(List<Stop> route)
    {
        bool improved = true;

        while (improved)
        {
            improved = false;

            foreach (var package in _packages)
            {
                double bestDistance = TotalDistance(route);
                List<Stop> bestRoute = route;

                // Remove the pickup and delivery of this package.
                var baseRoute = route
                    .FindAll(stop => stop.PackageId != package.Id);

                // Try every possible pickup position.
                for (int pickupIndex = 0;
                     pickupIndex <= baseRoute.Count;
                     pickupIndex++)
                {
                    var candidate = new List<Stop>(baseRoute);

                    candidate.Insert(
                        pickupIndex,
                        new Stop(package.Pickup, StopKind.Pickup, package.Id));

                    // Try every delivery position after the pickup.
                    for (int deliveryIndex = pickupIndex + 1;
                         deliveryIndex <= candidate.Count;
                         deliveryIndex++)
                    {
                        var newRoute = new List<Stop>(candidate);

                        newRoute.Insert(
                            deliveryIndex,
                            new Stop(package.Delivery, StopKind.Delivery, package.Id));

                        if (!IsValid(newRoute))
                            continue;

                        double distance = TotalDistance(newRoute);

                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestRoute = newRoute;
                        }
                    }
                }

                if (bestDistance < TotalDistance(route))
                {
                    route = bestRoute;
                    improved = true;
                }
            }
        }

        return route;
    }

    public double TotalDistance(List<Stop> route)
    {
        double total = 0;
        string current = _start;

        foreach (var stop in route)
        {
            total += DistanceBetween(current, stop.Location);
            current = stop.Location;
        }

        return total;
    }

    public bool IsValid(List<Stop> route)
    {
        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var stop in route)
        {
            Package? package = null;

            foreach (var item in _packages)
            {
                if (item.Id == stop.PackageId)
                {
                    package = item;
                    break;
                }
            }

            if (package == null)
                return false;

            if (stop.Kind == StopKind.Pickup)
            {
                if (picked.Contains(stop.PackageId)
                    || stop.Location != package.Value.Pickup)
                    return false;

                picked.Add(stop.PackageId);
            }
            else if (stop.Kind == StopKind.Delivery)
            {
                if (!picked.Contains(stop.PackageId)
                    || delivered.Contains(stop.PackageId)
                    || stop.Location != package.Value.Delivery)
                    return false;

                delivered.Add(stop.PackageId);
            }
            else
            {
                return false;
            }
        }

        return picked.Count == _packages.Count
            && delivered.Count == _packages.Count;
    }

    public List<string> PathBetween(string from, string to)
    {
        var result = GetPaths(from);
        var path = result.PathTo(from, to);

        if (path == null)
        {
            throw new InvalidOperationException(
                $"There is no path from {from} to {to}.");
        }

        return path;
    }

    public double DistanceBetween(string from, string to)
    {
        var result = GetPaths(from);

        if (!result.Reaches(to))
            return double.PositiveInfinity;

        return result.Distance[to];
    }

    private ShortestPathResult<string> GetPaths(string from)
    {
        if (!_paths.ContainsKey(from))
        {
            _paths[from] = ShortestPaths.Dijkstra(_city, from);
        }

        return _paths[from];
    }
}
