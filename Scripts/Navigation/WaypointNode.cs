using UnityEngine;
using System.Collections.Generic;

namespace LC.Navigation
{
    public class WaypointNode : MonoBehaviour
    {
        [Header("Connected Nodes")]
        public List<WaypointNode> neighbors = new List<WaypointNode>();

        private void OnDrawGizmos()
        {
            // Draw a sphere at the node's position
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position, 0.2f);

            // Draw lines connecting to neighboring nodes
            if (neighbors == null) return;

            foreach (var neighbor in neighbors)
            {
                if (neighbor != null)
                {
                    // Check if the connection is bidirectional
                    bool isBidirectional = neighbor.neighbors.Contains(this);
                    
                    if (isBidirectional)
                    {
                        Gizmos.color = Color.green;
                        Gizmos.DrawLine(transform.position, neighbor.transform.position);
                    }
                    else
                    {
                        // Draw yellow line for one-way path (with a small offset to visually separate it)
                        Gizmos.color = Color.yellow;
                        Vector3 dir = (neighbor.transform.position - transform.position).normalized;
                        Vector3 right = Vector3.Cross(dir, Vector3.forward).normalized;
                        Gizmos.DrawLine(transform.position + right * 0.05f, neighbor.transform.position + right * 0.05f);
                        
                        // Draw a simple arrowhead pointing to the neighbor
                        Vector3 midPoint = Vector3.Lerp(transform.position, neighbor.transform.position, 0.5f);
                        Vector3 arrowLeft = Quaternion.Euler(0, 0, 150) * dir * 0.3f;
                        Vector3 arrowRight = Quaternion.Euler(0, 0, -150) * dir * 0.3f;
                        Gizmos.DrawLine(midPoint, midPoint + arrowLeft);
                        Gizmos.DrawLine(midPoint, midPoint + arrowRight);
                    }
                }
            }
        }
    }
}
