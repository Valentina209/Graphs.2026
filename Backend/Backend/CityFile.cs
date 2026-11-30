using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Backend;

public static class CityFile
{
    public static Graph<string> Load(string path)
    {
        var graph = new Graph<string>(directed: true);
        var locations = new HashSet<string>(StringComparer.Ordinal);
        var streets = new HashSet<string>(StringComparer.Ordinal);

        // Create the 100 locations: A, B, ..., Z, AA, ..., CV.
        for (int i = 1; i <= 100; i++)
        {
            string location = ToLocationName(i);
            locations.Add(location);
            graph.AddVertex(location);
        }

        int lineNumber = 0;

        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;

            string cleanLine = line.Trim();

            if (cleanLine.Length == 0 || cleanLine.StartsWith("#"))
                continue;

            string[] parts = cleanLine.Split(',');

            if (parts.Length != 4)
            {
                throw new FormatException(
                    $"Line {lineNumber}: expected 4 fields.");
            }

            string from = parts[0].Trim();
            string to = parts[1].Trim();
            string distanceText = parts[2].Trim();
            string direction = parts[3].Trim();

            if (!locations.Contains(from) || !locations.Contains(to))
            {
                throw new FormatException(
                    $"Line {lineNumber}: unknown location.");
            }

            if (!double.TryParse(
                distanceText,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double distance) || distance <= 0)
            {
                throw new FormatException(
                    $"Line {lineNumber}: distance must be a positive number.");
            }

            bool twoWay = direction.Equals(
                "TwoWay", StringComparison.OrdinalIgnoreCase);

            bool oneWay = direction.Equals(
                "OneWay", StringComparison.OrdinalIgnoreCase);

            if (!twoWay && !oneWay)
            {
                throw new FormatException(
                    $"Line {lineNumber}: direction must be TwoWay or OneWay.");
            }

            // A street is considered the same in both directions.
            string first = string.CompareOrdinal(from, to) <= 0 ? from : to;
            string second = string.CompareOrdinal(from, to) <= 0 ? to : from;
            string street = first + "|" + second;

            if (!streets.Add(street))
            {
                throw new FormatException(
                    $"Line {lineNumber}: duplicate street {from},{to}.");
            }

            graph.AddEdge(from, to, distance);

            if (twoWay)
            {
                graph.AddEdge(to, from, distance);
            }
        }

        return graph;
    }

    private static string ToLocationName(int number)
    {
        string name = "";

        while (number > 0)
        {
            number--;
            name = (char)('A' + number % 26) + name;
            number /= 26;
        }

        return name;
    }
}
