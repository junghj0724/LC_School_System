using UnityEngine;
using System.Collections.Generic;

namespace LC.Navigation
{
    public static class WaypointNavigator
    {
        /// <summary>
        /// Finds the shortest path between start and end WaypointNode using Breadth-First Search (BFS).
        /// </summary>
        public static List<WaypointNode> FindPath(WaypointNode start, WaypointNode end)
        {
            if (start == null || end == null) return null;
            if (start == end) return new List<WaypointNode> { start };

            var queue = new Queue<WaypointNode>();
            var visited = new HashSet<WaypointNode>();
            var parentMap = new Dictionary<WaypointNode, WaypointNode>();

            queue.Enqueue(start);
            visited.Add(start);

            bool pathFound = false;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == end)
                {
                    pathFound = true;
                    break;
                }

                foreach (var neighbor in current.neighbors)
                {
                    if (neighbor != null && !visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        parentMap[neighbor] = current;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (!pathFound) return null;

            // Reconstruct path
            var path = new List<WaypointNode>();
            var curr = end;
            while (curr != start)
            {
                path.Add(curr);
                curr = parentMap[curr];
            }
            path.Add(start);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// Finds the closest WaypointNode in the scene to the given position.
        /// </summary>
        public static WaypointNode GetClosestNode(Vector3 position)
        {
            var nodes = Object.FindObjectsOfType<WaypointNode>();
            if (nodes == null || nodes.Length == 0) return null;

            WaypointNode closest = null;
            float minDist = float.MaxValue;
            foreach (var node in nodes)
            {
                if (node == null) continue;
                float dist = Vector3.Distance(position, node.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = node;
                }
            }
            return closest;
        }
    }
}
