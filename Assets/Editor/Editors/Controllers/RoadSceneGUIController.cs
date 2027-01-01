


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Entities.UniversalDelegates;
using Unity.Mathematics;
using UnityEngine;

public class RoadSceneGUIController
{
    private RoadEditorController controller;
    private RoadElement road;
    private Dictionary<ConnectionBase,Lane[]> graph = new (); 

    public RoadSceneGUIController( RoadElement road,RoadEditorController controller)
    {
        this.road = road;
        this.controller = controller;
        RebuildGraph();
    }
    public void RebuildGraph()
    {
       road.BuildGraph(graph,controller.ConnectionDisplayMode);
    }
    public void VisitGraph(Action<bool,Lane> func)
    {
        foreach(var i in graph)
        {
            bool isSelected = controller.IsSelected(i.Key);
            int k = 0;
            foreach(var p in i.Value)
            {
                //i//f(k == 0)
                   // Debug.Log("uwaga "+ p.nextLane); 
                func(isSelected,p);
                k++;
            }
        }
    }
    public void VisitArrowPoints(Action<Vector3,(Vector3 position,Quaternion quaternion,bool forward)[]> drawArrows)
    {
        road.rootNode.VisitNodes(node => drawArrows(road.transform.TransformPoint(node.Position),GetDirectionArrows(node)));
    }  
    public void VisitConnectionHandles(Func<Vector3,bool,bool,bool> drawHandle)
    {
        road.rootNode.VisitEdges((ConnectionBase connection) =>
        {
            Vector3 worldPoint = connection.Bezier(road,0.5f);
            var temp = connection as RoadConnection;
            if(drawHandle(worldPoint,controller.IsSelected(connection),temp != null && !temp.DefaultSettings))
                controller.HandleButtonAction(connection);
        });
    }
    public void VisitNodeHandles(
        Func<Vector3,bool,bool> drawNode,
        Func<Vector3,Vector3?> drawNodeHandle,
        Func<Vector3,int,Vector3?> drawConnectionHandle)
    {
        road.rootNode.VisitNodes((RoadNode node) =>
        {  
           //if(node == road.rootNode )
            // return;

            Vector3 worldPoint = road.transform.TransformPoint(node.Position);
            bool isSelected = controller.IsSelected(node);
            if(drawNode(worldPoint,isSelected))
                 controller.HandleButtonAction(node);
            else if(isSelected)
            {
                var result = drawNodeHandle(worldPoint);
                if(result != null)
                {
                    worldPoint = road.transform.InverseTransformPoint(result.Value); 
                    controller.ChangePosition(node,worldPoint);
                }
                else
                    worldPoint = road.transform.InverseTransformPoint(worldPoint); 

                int index = 0;      
                foreach(ConnectionBase connection in node.links)
                {
                    Vector3 handlePosition = road.transform.TransformPoint(node.Position + connection.GetLocalHandle(node));
                    var newHandlePos = drawConnectionHandle(handlePosition,index);
                    if(newHandlePos != null)
                    {
                        newHandlePos = road.transform.InverseTransformPoint(newHandlePos.Value); 
                        controller.ChangeHandle(node,newHandlePos.Value-worldPoint,index);
                    }                    
                    index++;
                }
            } 
        });
    }
    public void VisitIntersectionHandles(Func<Vector3,bool,bool> drawHandle)
    {
        List<RoadIntersection> intersections = new List<RoadIntersection>();
        road.rootNode.VisitEdges((IntersectionConnection connection) => 
        { 
            if(connection.intersection != null && !intersections.Contains(connection.intersection)) 
            {
                var intersection = connection.intersection;
                Vector3 worldPoint = road.transform.TransformPoint(intersection.GetPosition());
                if(drawHandle(worldPoint,controller.IsSelected(intersection)))
                    controller.HandleButtonAction(intersection);
                intersections.Add(intersection);
            }
        });
    }
    private (Vector3 position,Quaternion quaternion,bool forward)[] GetDirectionArrows(RoadNode node)
    {
        Vector3 worldPoint = road.transform.TransformPoint(node.Position);
        node.GetRoadConnectionsAB(out var A,out var B);
        bool Forward = false, Backward = false;
        List<(Vector3 position,Quaternion quaternion,bool forward)> values = new (2);

        if(A != null)
        {
            var settings = A.GetSettings(road);
            var h = A.GetLocalHandle(node);
            Vector3 dir = Vector3.Cross(h,Vector3.up).normalized;
            float startPoint = settings.Width * 0.5f + settings.LaneWidth * RoadEditor.RoadEditorSettings.DirectionArrowOffset;
            if(settings.ForwardLaneCount > 0)
            {
                values.Add((worldPoint - dir * startPoint + dir * settings.Offset,Quaternion.LookRotation(h),true));
                Forward = true;
            }
            if(settings.BackwardLaneCount > 0)
            {
                values.Add((worldPoint + dir * startPoint + dir * settings.Offset,Quaternion.LookRotation(-h),false));
                Backward = true;
            }
        }

        if(B != null && (!Forward || !Backward))
        {
            var settings = B.GetSettings(road);
            var h = B.GetLocalHandle(node);
            Vector3 dir = Vector3.Cross(h,Vector3.up).normalized;
            float startPoint = settings.Width * 0.5f + settings.LaneWidth * RoadEditor.RoadEditorSettings.DirectionArrowOffset;;
            if(!Forward && settings.ForwardLaneCount > 0)
                values.Add((worldPoint + dir * startPoint - dir * settings.Offset,Quaternion.LookRotation(-h),true));        
            if(!Backward && settings.BackwardLaneCount > 0)
                values.Add((worldPoint - dir * startPoint - dir * settings.Offset,Quaternion.LookRotation(h),false));
        }
        return values.ToArray();
    }
}