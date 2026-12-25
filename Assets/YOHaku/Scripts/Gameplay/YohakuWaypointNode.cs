using System.Collections.Generic;
using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuWaypointNode : MonoBehaviour
    {
        [SerializeField] private List<YohakuWaypointNode> neighbors = new List<YohakuWaypointNode>();
        public IReadOnlyList<YohakuWaypointNode> Neighbors => neighbors;

        public void Connect(YohakuWaypointNode other)
        {
            if (other == null || other == this || neighbors.Contains(other)) return;
            neighbors.Add(other);
        }
    }
}