using System;
using System.Collections.Generic;
using System.Globalization;

namespace Backend;

public static class RoutePrinter
{
    public static void Print(
        RoutePlanner planner,
        List<Stop> route,
        string start)
    {
        string current = start;
        int stopNumber = 1;
        int index = 0;

        Console.WriteLine("\n--- DELIVERY ROUTE ---");
        Console.WriteLine($"Starting location: {start}");

        while (index < route.Count)
        {
            string location = route[index].Location;
            var tasks = new List<Stop>();

            // Group consecutive tasks at the same location.
            while (index < route.Count &&
                   route[index].Location == location)
            {
                tasks.Add(route[index]);
                index++;
            }

            double distance = planner.DistanceBetween(
                current, location);

            Console.WriteLine($"\nStop {stopNumber}: {location}");

            if (distance > 0)
            {
                List<string> path = planner.PathBetween(
                    current, location);

                Console.WriteLine(
                    $"From {current} to {location}: " +
                    $"{distance:F0} meters");

                Console.WriteLine(
                    $"Path: {string.Join(" -> ", path)}");
            }
            else
            {
                Console.WriteLine("Initial location (0 meters).");
            }

            // Show deliveries before pickups.
            foreach (var task in tasks)
            {
                if (task.Kind == StopKind.Delivery)
                {
                    Console.WriteLine(
                        $"Deliver package {task.PackageId}");
                }
            }

            foreach (var task in tasks)
            {
                if (task.Kind == StopKind.Pickup)
                {
                    Console.WriteLine(
                        $"Pick up package {task.PackageId}");
                }
            }

            current = location;
            stopNumber++;
        }

        double total = planner.TotalDistance(route);

        Console.WriteLine("\n----------------------------");
        Console.WriteLine(
            $"Total distance: {(total / 1000).ToString("F2", CultureInfo.InvariantCulture)} km");
    }
}
