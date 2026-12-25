using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Where the explorer can stand, as a grid of small squares seen from above. Finds a short way around obstacles.
    public sealed class TrailMap
    {
        // Whole-number costs close to 1 and the square root of 2.
        const int Side = 5, Corner = 7;

        readonly Rect area;
        readonly float cell;
        readonly int columns;
        readonly int rows;
        readonly bool[] open;
        readonly int[] travel;
        readonly int[] previous;
        // Squares waiting to be visited, by cost. No step costs more than Corner, so the ring never overtakes itself.
        readonly Queue<int>[] waiting = new Queue<int>[Corner + 1];

        public TrailMap(Rect area, float cell, Func<Vector2, bool> clear)
        {
            this.area = area;
            this.cell = cell;
            columns = Mathf.Max(1, Mathf.CeilToInt(area.width / cell));
            rows = Mathf.Max(1, Mathf.CeilToInt(area.height / cell));
            open = new bool[columns * rows];
            travel = new int[open.Length];
            previous = new int[open.Length];
            for (var i = 0; i < waiting.Length; i++) waiting[i] = new Queue<int>();
            for (var i = 0; i < open.Length; i++) open[i] = clear(Center(i));
        }

        // Fills the route with the corners to walk to. The last one is the reachable place closest to the goal, or
        // the shortest walk to a suitable place near it. False when the explorer cannot move from here.
        public bool Route(Vector2 start, Vector2 goal, List<Vector2> route, float near = 0, Func<Vector2, bool> suits = null)
        {
            route.Clear();
            var first = Closest(start);
            if (first < 0) return false;
            Explore(first);

            var last = near > 0 ? Shortest(goal, near, suits) : -1;
            if (last < 0) last = Closest(goal, reached: true);
            for (var i = last; i != first; i = previous[i]) route.Add(Center(i));
            route.Add(Center(first));
            route.Reverse();
            // Stop exactly where the child tapped when that place is free.
            if (near <= 0 && Index(goal) == last) route[route.Count - 1] = goal;
            Straighten(start, route);
            return true;
        }

        Vector2 Center(int index) => area.min + new Vector2(index % columns + 0.5f, index / columns + 0.5f) * cell;

        int Index(Vector2 point)
        {
            var x = Mathf.FloorToInt((point.x - area.xMin) / cell);
            var y = Mathf.FloorToInt((point.y - area.yMin) / cell);
            return x < 0 || y < 0 || x >= columns || y >= rows ? -1 : y * columns + x;
        }

        bool Open(Vector2 point)
        {
            var index = Index(point);
            return index >= 0 && open[index];
        }

        int Closest(Vector2 point, bool reached = false)
        {
            var best = -1;
            var bestSquared = float.PositiveInfinity;
            for (var i = 0; i < open.Length; i++)
            {
                if (!open[i] || reached && travel[i] == int.MaxValue) continue;
                var squared = (Center(i) - point).sqrMagnitude;
                if (squared >= bestSquared) continue;
                best = i;
                bestSquared = squared;
            }
            return best;
        }

        int Shortest(Vector2 goal, float near, Func<Vector2, bool> suits)
        {
            var best = -1;
            for (var i = 0; i < open.Length; i++)
            {
                if (travel[i] == int.MaxValue || best >= 0 && travel[i] >= travel[best]) continue;
                var point = Center(i);
                if ((point - goal).sqrMagnitude <= near * near && (suits == null || suits(point))) best = i;
            }
            return best;
        }

        void Explore(int first)
        {
            Array.Fill(travel, int.MaxValue);
            travel[first] = 0;
            previous[first] = first;
            waiting[0].Enqueue(first);
            var left = 1;
            for (var cost = 0; left > 0; cost++)
            {
                var ring = waiting[cost % waiting.Length];
                while (ring.Count > 0)
                {
                    var here = ring.Dequeue();
                    left--;
                    if (travel[here] != cost) continue;
                    int x = here % columns, y = here / columns;
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0 || !Free(x + dx, y + dy)) continue;
                            // Never squeeze diagonally past a corner.
                            if (dx != 0 && dy != 0 && (!Free(x + dx, y) || !Free(x, y + dy))) continue;
                            var there = (y + dy) * columns + x + dx;
                            var next = cost + (dx == 0 || dy == 0 ? Side : Corner);
                            if (next >= travel[there]) continue;
                            travel[there] = next;
                            previous[there] = here;
                            waiting[next % waiting.Length].Enqueue(there);
                            left++;
                        }
                }
            }
        }

        bool Free(int x, int y) => x >= 0 && y >= 0 && x < columns && y < rows && open[y * columns + x];

        // Keeps only the corners, so the explorer walks naturally instead of along the grid.
        void Straighten(Vector2 start, List<Vector2> route)
        {
            // Standing in a tight spot, first step out to the closest free square.
            var from = Open(start) ? start : route[0];
            var kept = Open(start) ? 0 : 1;
            for (var i = kept; i < route.Count; i++)
            {
                if (i + 1 < route.Count && Straight(from, route[i + 1])) continue;
                from = route[i];
                route[kept++] = from;
            }
            route.RemoveRange(kept, route.Count - kept);
        }

        bool Straight(Vector2 from, Vector2 to)
        {
            var steps = Mathf.CeilToInt((to - from).magnitude / (cell * 0.25f));
            for (var i = 1; i <= steps; i++)
                if (!Open(Vector2.Lerp(from, to, (float)i / steps))) return false;
            return true;
        }
    }
}
