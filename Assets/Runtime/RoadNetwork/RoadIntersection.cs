using System.Collections.Generic;
using UnityEngine;

public class RoadIntersection : ISelectable
{
    private List<RoadNode> nodes = new List<RoadNode>();
    public void Add(RoadNode node)
    {
        if(!nodes.Contains(node))
            nodes.Add(node);
    }
    public ISelectable GetElement(int index)
    {
        if(index >= 0 && index < nodes.Count)
            return nodes[index];
        return null;
    }
    public Vector3 GetPosition()
    {
        if(nodes.Count == 0) return Vector3.zero;
        Vector3 result = Vector3.zero;
        foreach(var node in nodes)
            result += node.Position; 
        return result/nodes.Count;
    }
}
