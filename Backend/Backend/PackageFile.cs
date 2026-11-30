using System;
using System.Collections.Generic;
using System.IO;

namespace Backend;

public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string> city)
    {
        var pickups = new Dictionary<int, string>();
        var deliveries = new Dictionary<int, string>();

        int lineNumber = 0;

        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;

            string cleanLine = line.Trim();

            if (cleanLine.Length == 0 || cleanLine.StartsWith("#"))
                continue;

            string[] parts = cleanLine.Split(',');

            if (parts.Length != 3)
            {
                throw new FormatException(
                    $"Line {lineNumber}: expected 3 fields.");
            }

            string location = parts[0].Trim();
            string action = parts[1].Trim();
            string packageText = parts[2].Trim();

            if (!city.ContainsVertex(location))
            {
                throw new FormatException(
                    $"Line {lineNumber}: unknown location {location}.");
            }

            if (!int.TryParse(packageText, out int packageId) || packageId < 1 || packageId > 30)
            {
                throw new FormatException(
                    $"Line {lineNumber}: package ID must be between 1 and 30.");
            }

            if (action.Equals("Pickup", StringComparison.OrdinalIgnoreCase))
            {
                if (pickups.ContainsKey(packageId))
                {
                    throw new FormatException(
                        $"Line {lineNumber}: duplicate pickup for package {packageId}.");
                }

                pickups.Add(packageId, location);
            }
            else if (action.Equals("Delivery", StringComparison.OrdinalIgnoreCase))
            {
                if (deliveries.ContainsKey(packageId))
                {
                    throw new FormatException(
                        $"Line {lineNumber}: duplicate delivery for package {packageId}.");
                }

                deliveries.Add(packageId, location);
            }
            else
            {
                throw new FormatException(
                    $"Line {lineNumber}: action must be Pickup or Delivery.");
            }
        }

        var packages = new List<Package>();

        foreach (var item in pickups)
        {
            int packageId = item.Key;

            if (!deliveries.ContainsKey(packageId))
            {
                throw new FormatException(
                    $"Package {packageId} is missing its delivery.");
            }

            packages.Add(new Package(
                packageId,
                item.Value,
                deliveries[packageId]));
        }

        foreach (var item in deliveries)
        {
            if (!pickups.ContainsKey(item.Key))
            {
                throw new FormatException(
                    $"Package {item.Key} is missing its pickup.");
            }
        }

        return packages;
    }
}
