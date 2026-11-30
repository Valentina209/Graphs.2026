using System;
using System.Collections.Generic;

namespace Backend;

/// <summary>
/// Result of a single-source shortest path run.
/// Stores the distance and parent of every reachable vertex.
/// </summary>
public record ShortestPathResult<T>(
    Dictionary<T, double> Distance,
    Dictionary<T, T> Parent) where T : notnull
{
    public bool Reaches(T target) => Distance.ContainsKey(target);

    public List<T>? PathTo(T start, T target)
    {
        if (!Parent.ContainsKey(target))
            return null;

        var path = new List<T>();

        for (T vertex = target; !vertex.Equals(start); vertex = Parent[vertex])
        {
            path.Add(vertex);
        }

        path.Add(start);
        path.Reverse();

        return path;
    }
}

public static class ShortestPaths
{
    /// <summary>
    /// Dijkstra: finds the shortest distance from start
    /// to every reachable vertex when weights are non-negative.
    /// </summary>
    public static ShortestPathResult<T> Dijkstra<T>(
        Graph<T> graph, T start) where T : notnull
    {
        var distance = new Dictionary<T, double> { [start] = 0 };
        var parent = new Dictionary<T, T> { [start] = start };

        var done = new HashSet<T>();
        var queue = new PriorityQueue<T, double>();

        queue.Enqueue(start, 0);

        while (queue.Count > 0)
        {
            T current = queue.Dequeue();

            if (!done.Add(current))
                continue;

            foreach (var edge in graph.EdgesFrom(current))
            {
                if (edge.Weight < 0)
                    throw new InvalidOperationException(
                        "Dijkstra does not support negative weights.");

                double candidate = distance[current] + edge.Weight;

                if (!distance.TryGetValue(edge.To, out double best)
                    || candidate < best)
                {
                    distance[edge.To] = candidate;
                    parent[edge.To] = current;

                    queue.Enqueue(edge.To, candidate);
                }
            }
        }

        return new ShortestPathResult<T>(distance, parent);
    }
}
