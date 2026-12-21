using UnityEngine;

[System.Serializable]
public class IntersectionConnection : ConnectionBase
{   
    [SerializeReference] public RoadIntersection intersection;
    public IntersectionConnection(RoadIntersection intersection,RoadNode nodeA,RoadNode nodeB) : base(nodeA,nodeB)
    {
        this.intersection = intersection;
        intersection.Add(nodeA);
        intersection.Add(nodeB);
    }
    public IntersectionConnection(RoadIntersection intersection,RoadNode nodeA, RoadNode nodeB, Vector3 handleA, Vector3 handleB) : base(nodeA,nodeB,handleA,handleB)
    {
        this.intersection = intersection;
        intersection.Add(nodeA);
        intersection.Add(nodeB);
    }
}