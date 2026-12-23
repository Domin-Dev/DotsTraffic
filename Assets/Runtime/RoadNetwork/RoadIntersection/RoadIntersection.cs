using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RoadIntersection : ISelectable
{
    [SerializeReference] private List<RoadNode> nodes = new List<RoadNode>();
    [SerializeReference] public IntersectionTypeBase intersectionTypeBase = new UncontrolledIntersection();
    public IntersectionType intersectionType = IntersectionType.Uncontrolled;
    
    public void Add(RoadNode node)
    {
        if(!nodes.Contains(node))
            nodes.Add(node);
    }
    public override string ToString()
    {
        return $"Intersection {GetPosition()}";
    }
    public ISelectable GetElement(int index)
    {
        if(index >= 0 && index < nodes.Count)
            return nodes[index];
        return null;
    }
    public string[] GetElements()
    {
        return nodes.Select(x => x.ToString()).ToArray();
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
