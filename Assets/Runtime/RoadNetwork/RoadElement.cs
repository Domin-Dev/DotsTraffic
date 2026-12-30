using System.Linq;
using UnityEngine;

public class RoadElement : MonoBehaviour
{    
    public RoadConnectionSettings settings;
    [HideInInspector] [SerializeReference] public RoadNode rootNode = new RoadNode(Vector3.right,Vector3.left);
    public RoadElement()
    {
        settings = new RoadConnectionSettings();
    }
    public void ApplyToAllConnections()
    {
        rootNode.VisitEdges(x =>
        {
            var connection = x as RoadConnection;
            if(connection != null)
                connection.settings = null;
        });
    }
    public void ProjectToSurface()  
    {
        if(transform.parent.TryGetComponent<SubSceneGenerator>(out var generator))
        {
            rootNode.VisitNodes(node =>
            {
                Ray ray = new Ray(transform.TransformPoint(node.Position + Vector3.up),Vector3.down);
                if (Physics.Raycast(ray, out RaycastHit hit,10000f,(int)generator.surfaceLayer))
                    node.Position = transform.InverseTransformPoint(hit.point);
            });
        }
    }
    public void DuplicatePoint(RoadNode roadNode)
    {
        if(roadNode == null) return;
        if(roadNode.links.Count <= 1)
        {
            var link = roadNode.GetRoadConnection();
            Vector3 localHandle = link == null ? Vector3.right : link.GetLocalHandle(roadNode);
            RoadNode node = new RoadNode(roadNode.Position - localHandle * 2f);

            if(link == null || link.IsNodeB(roadNode))
                roadNode.ConnectRoad(roadNode,node,-localHandle,localHandle,link == null ? null : link.settings);  
            else
                roadNode.ConnectRoad(node,roadNode,localHandle,-localHandle,link == null ? null : link.settings);  
        }
        else if(roadNode.MainConnectionsCount == 0)
        {
            Vector3 localHandle = roadNode.GetAverageVector();
            if(localHandle.sqrMagnitude < BezierUtility.epsilonSqr)
                localHandle = Vector3.right;
            RoadNode node = new RoadNode(roadNode.Position - localHandle * 2f);       
            roadNode.ConnectRoad(roadNode,node,-localHandle,localHandle);  
        }
    }  
    public void DeletePoint(RoadNode roadPoint)
    {
        if(roadPoint == rootNode && roadPoint.links.Count > 0)
            rootNode = roadPoint.links[0].GetSecond(roadPoint);
        roadPoint.SwitchConnections(roadPoint.links.Count > 0 ? roadPoint.links[0].GetSecond(roadPoint) : null);
    }
    public void AddPoint()
    {
        rootNode.VisitFirstLeaf(node => DuplicatePoint(node));
    }
    // public void CreateIntersection(RoadNode node)
    // {
    //     if(node.TryGetRoadConnectionsAB(out RoadConnection connectionA, out RoadConnection connectionB))
    //     {           
    //         var handleA = connectionA.GetLocalHandle(node);
    //         var handleB = connectionB.GetLocalHandle(node);
    //         RoadNode roadNodeA = new RoadNode(node.Position + handleA.normalized * 2);
    //         RoadNode roadNodeB = new RoadNode(node.Position + handleB.normalized * 2);
    //         var connectionNodeA = connectionA.GetSecond(node);
    //         var connectionNodeB = connectionB.GetSecond(node);

    //         if(node == rootNode)
    //             rootNode = roadNodeA;

    //         connectionNodeA.RemoveConnectionsWithNode(node);
    //         connectionNodeA.ConnectRoad(roadNodeA,connectionNodeA,handleA,connectionA.GetLocalHandle(connectionNodeA));
    //         connectionNodeB.RemoveConnectionsWithNode(node);
    //         connectionNodeB.ConnectRoad(connectionNodeB,roadNodeB,connectionB.GetLocalHandle(connectionNodeB),handleB);

    //         RoadNode roadNode = new RoadNode((roadNodeA.Position + roadNodeB.Position) / 2f + Vector3.Cross(Vector3.up,roadNodeA.Position - roadNodeB.Position));

    //         roadNodeA.Connect(new IntersectionConnection(roadNodeA,roadNodeB));
    //         roadNodeA.Connect(new IntersectionConnection(roadNodeA,roadNode));
    //         roadNodeB.Connect(new IntersectionConnection(roadNodeB,roadNode));
    //     }
    // }        
    public void CreateIntersection(RoadNode node)
    {
        if(node.TryGetRoadConnectionsAB(out RoadConnection connectionA, out RoadConnection connectionB))
        {           
            var handleA = connectionA.GetLocalHandle(node);
            var handleB = connectionB.GetLocalHandle(node);
            var normalizedHandleA = handleA.normalized;
            var normalizedHandleB = handleB.normalized;

            RoadNode roadNodeA = new RoadNode(node.Position + normalizedHandleA * 2);
            RoadNode roadNodeB = new RoadNode(node.Position + normalizedHandleB * 2);
            var connectionNodeA = connectionA.GetSecond(node);
            var connectionNodeB = connectionB.GetSecond(node);

            if(node == rootNode)
                rootNode = roadNodeA;

            connectionNodeA.RemoveConnectionsWithNode(node);
            connectionNodeA.ConnectRoad(roadNodeA,connectionNodeA,handleA,connectionA.GetLocalHandle(connectionNodeA));
            connectionNodeB.RemoveConnectionsWithNode(node);
            connectionNodeB.ConnectRoad(connectionNodeB,roadNodeB,connectionB.GetLocalHandle(connectionNodeB),handleB);

            var cross = Vector3.Cross(Vector3.up,roadNodeA.Position - roadNodeB.Position).normalized;
            RoadNode roadNode = new RoadNode((roadNodeA.Position + roadNodeB.Position) / 2f + cross * 2);
            cross = -cross;

            var intersection = new RoadIntersection();
            roadNodeA.Connect(new IntersectionConnection(intersection,roadNodeA,roadNodeB,normalizedHandleB,normalizedHandleA));
            roadNodeA.Connect(new IntersectionConnection(intersection,roadNodeA,roadNode,normalizedHandleB,cross));
            roadNodeB.Connect(new IntersectionConnection(intersection,roadNodeB,roadNode,normalizedHandleA,cross));
        }
    }    
}

