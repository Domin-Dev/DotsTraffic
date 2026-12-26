


using System;
using System.Collections.Generic;
using System.Text;
using Unity.Mathematics;
using UnityEngine;

public class RoadSceneGUIController
{
    public struct CurvePoints
    {
        public List<Vector3> points;
        public CurveType type;
        public int JoinPoint;
        public int nextConnection;

        public CurvePoints(List<Vector3> points,CurveType type, int joinPoint = 0,int nextConnection = -1)
        {
            this.points = points;
            this.type = type;
            this.JoinPoint = joinPoint;   
            this.nextConnection = nextConnection;
        }

        public static implicit operator CurvePoints((List<Vector3> points,CurveType type) value)
        {
            return new CurvePoints(value.points,value.type);
        }        
        public static implicit operator CurvePoints((List<Vector3> points,CurveType type,int joinPoint) value)
        {
            return new CurvePoints(value.points,value.type,value.joinPoint);
        }
    }
    private class ConnectionCuvers
    {
        public List<CurvePoints> curves = new ();
        public ConnectionCuvers(){}
        public ConnectionCuvers(ConnectionCuvers connection, Func<List<Vector3>,List<Vector3>> selector)
        {
            foreach(var p in connection.curves)
                curves.Add((selector(p.points),p.type));
        }
        public void Add(List<Vector3> points,CurveType type)
        {
            curves.Add((points,type));   
        } 
        public void Connect(ConnectionCuvers connection, Action<List<Vector3>,List<Vector3>> connectFromTo)
        {      
            if(connection.curves.Count == 0) return; 

            int startIndex = 0;
            int startIndex2 = 0;
            int count = ReadNextType(startIndex,out int next, out CurveType type);
            int count2 = connection.ReadNextType(startIndex2,out int next2, out CurveType type2);
            List<(int index,CurvePoints points)> toAdd = new ();
            
            bool oneWay = IsOneWay();
            bool oneWay2 = connection.IsOneWay();
            bool anyOneWay = oneWay || oneWay2;

            int oneWayValue = oneWay ? 1 : 0;
            int oneWayValue2 = oneWay2 ? 1 : 0;
            if(oneWay && oneWay2)
            {
                oneWayValue = 0;
                oneWayValue2 = 0;
            }

            while(startIndex2 >= 0)
            {
                if(type.Compare(type2))
                {
                    int diff = count2 - count;
                    if(type == CurveType.BackwardLane || type2 == CurveType.BackwardLane)
                    {
                        int min = math.min(count + oneWayValue2,count2 + oneWayValue);
                        for (int i = 0; i < min; i++)
                            Connect(connectFromTo,connection,startIndex2 + i - oneWayValue,startIndex + i - oneWayValue2);  

                        int start = startIndex + min - oneWayValue2;
                        for (int i = 0; i < diff + oneWayValue - oneWayValue2; i++)
                        {
                            var temp = connection.curves[startIndex2 + min + i - oneWayValue];
                            curves.Insert(start,(temp.points,temp.type));
                        }
                    }
                    else
                    {   
                        for (int i = 1 ; i < math.min(count + oneWayValue2,count2 + oneWayValue) + 1; i++)
                            Connect(connectFromTo,connection,startIndex2 + count2 - i + oneWayValue,startIndex + count - i + oneWayValue2);   

                        for (int i = 0; i < diff + oneWayValue - oneWayValue2; i++)
                        {
                            var temp = connection.curves[startIndex2 + i ];
                            curves.Insert(startIndex,(temp.points,temp.type));
                        }
                    }
                    startIndex = next;
                    startIndex2 = next2;
                    count = ReadNextType(startIndex,out next, out type);
                    count2 = connection.ReadNextType(startIndex2,out next2, out type2);
                }
                else 
                {
                    if(type.Greater(type2))
                    {
                        for (int i = 0; i < count2; i++)
                            toAdd.Add((startIndex,connection.curves[startIndex2 + i]));
                        startIndex2 = next2;
                        count2 = connection.ReadNextType(startIndex2,out next2, out type2);
                    } 
                    else      
                    {
                        startIndex = next;
                        count = ReadNextType(startIndex,out next, out type);
                        if(startIndex < 0)
                        {
                            for (int i = startIndex2; i < connection.curves.Count; i++)
                            {
                                var temp = connection.curves[i];
                                curves.Add((temp.points,temp.type));
                            }
                            break;
                        }
                    }
                }
            }

            foreach(var item in toAdd)
                curves.Insert(item.index,(item.points.points,item.points.type));
        } 
        public void ReverseCuvers() => curves.Reverse();  
        public void ReversePoints()
        {
            for(int i = 0; i < curves.Count; i++)
                curves[i].points.Reverse();
        }
        public void GetRangeIndexes(int[] rangeIndexes)
        {
            for(int i = 0; i < curves.Count; i++)
            {
                var value = curves[i];
                var newIndex = value.JoinPoint;
                if(newIndex >= 0)
                {
                    var index = rangeIndexes[i];
                    if(newIndex <= index)
                        rangeIndexes[i] = newIndex;
                }
            }
        }
        public int[] GetRangeIndexes()
        {
            int[] indexes = new int[curves.Count];
            for(int i = 0; i < indexes.Length; i++)
                indexes[i] = curves[i].points.Count;
            return indexes;
        }
        public bool JoinPointsAreZeros()
        {
            foreach(var element in curves)
                if(element.JoinPoint != 0)
                    return false;
            return true; 
        }
        public void Split(int[] rangeIndexes, bool firstHalf = false)
        {
            if(firstHalf)
            {
                for(int i = 0; i < curves.Count; i++)
                {
                    int index = rangeIndexes[i]-1;
                    if(curves[i].points.Count > rangeIndexes[i]-1)
                        curves[i].points.RemoveRange(curves[i].points.Count-index,index); 
                }
            }
            else
            {
                for(int i = 0; i < curves.Count; i++)
                {
                    if(curves[i].points.Count > rangeIndexes[i]-1)
                         curves[i].points.RemoveRange(0,rangeIndexes[i]-1); 
                }
            }
        }
        public void ApplyRangeIndexes(int[] rangeIndexes,bool firstHalf = false)
        {
            int max = int.MinValue;
            for(int i = 0; i< rangeIndexes.Length; i++)
            {
                int value = curves[i].points.Count - rangeIndexes[i];
                if(value > max)
                    max = value;
            }


            if(firstHalf)
            {
                for(int i = 0; i < rangeIndexes.Length; i++)            
                {
                    var point = curves[i];
                    point.points.RemoveRange(0,max);
                    rangeIndexes[i] = point.points.Count;
                } 
            }
            else
            {
                for(int i = 0; i < rangeIndexes.Length; i++)            
                {
                    var point = curves[i];
                    point.points.RemoveRange(point.points.Count - max,max);
                    rangeIndexes[i] = point.points.Count;
                }                  
            }
        }
        private void Connect(Action<List<Vector3>,List<Vector3>> connectFromTo,ConnectionCuvers fromCuvers,int indexFrom,int indexTo)
        {
            var from = fromCuvers.curves[indexFrom];

            var to = curves[indexTo];
            if(to.type != from.type && to.type == CurveType.MedianStrip)
                to.type = from.type;
            int joinPoint = from.points.Count;
                        Debug.Log(" join " + joinPoint);
            connectFromTo(from.points,to.points);   
            
            if(BezierUtility.RemoveSelfIntersections(to.points,out int cutStart,out int cutEnd))
            {
                if(BezierUtility.RemoveSelfIntersections(to.points, out int cutStart2,out  int cutEnd2))
                    cutStart = cutStart2;
            }
            
            if(cutStart >= 0)
                joinPoint = joinPoint - (math.min(joinPoint,cutEnd) -cutStart) + 1;
            
            to.JoinPoint = joinPoint;
            to.nextConnection = indexFrom;
            Debug.Log(" join " + to.JoinPoint);
            curves[indexTo] = to;
        }
        private int ReadNextType(int startIndex,out int nextStartIndex,out CurveType type)
        {
            nextStartIndex = -1;
            if(startIndex < 0 || startIndex >= curves.Count) 
            {
                type = default;
                return -1;
            }
            type = curves[startIndex].type;    
            int counter = 1;

            for(int i = startIndex + 1; i < curves.Count; i++)
            {
                if(type != curves[i].type)
                {
                    nextStartIndex = i;
                    break;
                }
                counter++;
            }
            return counter;
        }
        private bool IsOneWay()
        {
            if(curves.Count == 0) return false;
            var type = curves[0].type;
            for(int i = 1; i < curves.Count; i++)
                if(type != curves[i].type) return false;
            return true;
        }
    }

    private RoadEditorController controller;
    private RoadElement road;
    private Dictionary<ConnectionBase,ConnectionCuvers> graph = new (); 

    public RoadSceneGUIController( RoadElement road,RoadEditorController controller)
    {
        this.road = road;
        this.controller = controller;
        RebuildGraph();
    }
    
    public void RebuildGraph()
    {
        graph.Clear();
        road.rootNode.VisitEdges((ConnectionBase connection) => {BuildCurve(graph,connection); });
        ConnectGraph(graph);
    }
    public void VisitGraph(Action<bool,CurvePoints> func)
    {
        foreach(var i in graph)
        {
            bool isSelected = controller.IsSelected(i.Key);
            foreach(var p in i.Value.curves)
                func(isSelected,p);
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
    private bool TryGetConnectionPoints<T>(ConnectionBase connection,out ConnectionCuvers connectionPoints,out ConnectionBase prevConnection, out ConnectionBase nextConnection, float range = 1f,float startOffset = 0f) where T : ConnectionBase
    {
        connectionPoints = default;
        prevConnection = default;
        nextConnection = default;

        if(!(connection is T))
            return false;

        RoadConnection roadConnection = connection as RoadConnection;
        RoadConnectionSettings settings = roadConnection == null ? road.settings : roadConnection.GetSettings(road); 
        if(settings == null) return false;
 
        var node = connection.nodeA;
        var second = connection.nodeB;
        prevConnection = node.links.Count == 2 ? node.GetNextConnection(connection) : null;
        nextConnection = second.links.Count == 2 ? second.GetNextConnection(connection) : null;

        bool differentSettings = prevConnection != null && prevConnection is RoadConnection c && !settings.Equals(c.GetSettings(road));

        Vector3 startPoint = road.transform.TransformPoint(node.Position) + (differentSettings ? connection.GetLocalHandle(node).normalized : default);
        Vector3 endPoint = road.transform.TransformPoint(second.Position) + (differentSettings ? connection.GetLocalHandle(second).normalized : default);
        Vector3 startHandler = road.transform.TransformPoint(connection.GetWorldHandle(node));
        Vector3 endHandler = road.transform.TransformPoint(connection.GetWorldHandle(second)); 
        
        Vector3? prevStartHandler = default,nextEndHandler = default;
        if(prevConnection != null)
            prevStartHandler = road.transform.TransformPoint(prevConnection.GetWorldHandle(node));

        if(nextConnection != null)
            nextEndHandler = road.transform.TransformPoint(nextConnection.GetWorldHandle(second));

        var offsets = settings.GetOffsets<T>(
            // nextMain == null ? int.MaxValue : nextMain.GetSettings(road).ForwardLaneCount,
            // prevMain == null ? int.MaxValue : prevMain.GetSettings(road).BackwardLaneCount
            );
        float start = settings.StartOffset + settings.Offset;
        connectionPoints = new ConnectionCuvers();

        foreach(var offset in offsets)
        {
            for(int i = 0; i < offset.count; i++)
            {
                var offsetList = BezierUtility.GetOffsetBezier(startPoint, startHandler, endHandler, endPoint,prevStartHandler,nextEndHandler,start, 30,range,startOffset);
                BezierUtility.RemoveSelfIntersections(offsetList);
                connectionPoints.Add(offsetList,offset.type);
                start += offset.leftOffset;
            }
            start += offset.rightOffset;
        }
        return true;
    }
    private void BuildCurve(Dictionary<ConnectionBase,ConnectionCuvers> prevPoints,ConnectionBase connection)
    {        
        if(!TryGetConnectionPoints<RoadConnection>(connection,out var connectionPoints,out var prevConnection,out var nextConnection))
            return;
    
        bool firstHalf = false, secondHalf = false;
        

        if(prevConnection != null)
        {        
            if(prevPoints.ContainsKey(prevConnection))
            {
                /////////////
                prevPoints[prevConnection].Connect(new ConnectionCuvers(connectionPoints,GetFirstHalf),AddPoints);
            }
            else
                prevPoints.Add(prevConnection,new ConnectionCuvers(connectionPoints,GetFirstHalf));
        }

        if(prevPoints.ContainsKey(connection))
        {
            if(prevConnection == null)
            {           
                prevPoints[connection].Connect(connectionPoints,InsertPoints);
                firstHalf = secondHalf = true;
            }
            else
            {
                connectionPoints = new ConnectionCuvers(connectionPoints,GetSecondHalf);
                prevPoints[connection].Connect(connectionPoints,InsertPoints);
                secondHalf = true;
            }
        }
        else 
        {
            if(prevConnection == null)
            {
                prevPoints.Add(connection,connectionPoints);
                firstHalf = secondHalf = true; 
            }
            else
            { 
                connectionPoints = new ConnectionCuvers(connectionPoints,GetSecondHalf);
                prevPoints.Add(connection,connectionPoints);
                secondHalf = true;
            }
        }  

        
        List<(ConnectionCuvers points,ConnectionBase connection)> connectionCuvers = new ();
        if(connection.nodeB.links.Count > 2)
        {
            int[] indexes = connectionPoints.GetRangeIndexes();
        
            foreach(var item in connection.nodeB.links)
            {
                if(!(item is IntersectionConnection))
                    continue;

                bool first = item.IsNodeA(connection.nodeB);
                if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0 : 0.5f))
                    continue;

                connectionCuvers.Add((points,item));

                if(!first)
                {
                    points.ReverseCuvers();
                    points.ReversePoints();
                }
                              
                points.Connect(connectionPoints,InsertPoints);
                points.GetRangeIndexes(indexes);  
            }

            connectionPoints.ApplyRangeIndexes(indexes,false);
            foreach(var item in connectionCuvers)
            {
                item.points.Split(indexes,false);  
                bool IsNodeA = item.connection.IsNodeA(connection.nodeB);
                if(!IsNodeA)
                {
                    item.points.ReverseCuvers();
                    item.points.ReversePoints();                
                }

                if(prevPoints.ContainsKey(item.connection))
                {
                    if(IsNodeA)
                        prevPoints[item.connection].Connect(item.points,InsertPoints);
                    else
                        prevPoints[item.connection].Connect(item.points,AddPoints);
                }
                else
                    prevPoints.Add(item.connection,item.points);
            }  
        }
        
        connectionCuvers.Clear();

        if(connection.nodeA.links.Count > 2)
        {
            int[] indexes = connectionPoints.GetRangeIndexes();
            connectionPoints.ReversePoints();

            foreach(var item in connection.nodeA.links)
            {
                if(!(item is IntersectionConnection))
                    continue;


                bool first = item.IsNodeB(connection.nodeA);
    
                if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0.5f : 0))
                    continue;


                connectionCuvers.Add((points,item));

                if(first)
                    points.ReversePoints();
                else
                    points.ReverseCuvers();
                    
                
                points.Connect(connectionPoints,InsertPoints);
                points.GetRangeIndexes(indexes);  

            }

            connectionPoints.ApplyRangeIndexes(indexes);
            foreach(var item in connectionCuvers)
            {
                item.points.Split(indexes);  
                bool IsNodeB = item.connection.IsNodeB(connection.nodeA);
                if(IsNodeB)
                    item.points.ReversePoints();
                else
                    item.points.ReverseCuvers();

                if(prevPoints.ContainsKey(item.connection))
                {
                    if(item.connection.IsNodeA(connection.nodeA))
                        prevPoints[item.connection].Connect(item.points,InsertPoints);
                    else
                        prevPoints[item.connection].Connect(item.points,AddPoints);
                }
                else
                    prevPoints.Add(item.connection,item.points);
            }

            connectionPoints.ReversePoints();
        }
    }
    private void ConnectGraph(Dictionary<ConnectionBase,ConnectionCuvers> graph)
    {       
        foreach(var item in graph)
        {
            if(!(item.Key is RoadConnection roadConnection) || item.Value.JoinPointsAreZeros()) 
                continue;
            if(roadConnection.nodeB.TryGetSecondMainConnection(roadConnection,out var next))
            {  
                bool hasPrev = roadConnection.nodeA.TryGetSecondMainConnection(roadConnection,out _);
                var nextCurves = graph[next];



            //    StringBuilder sb = new StringBuilder();
            //     foreach(var i in item.Value.curves)
            //        sb.Append($"  [{i.JoinPoint}, {i.points.Count} |||  {i.nextConnection}]");


            //    Debug.Log(item.Key +" points " + sb.ToString()); 

                for(int i = 0; i < item.Value.curves.Count; i++)
                {
                    var curve = item.Value.curves[i];
                    if(curve.nextConnection < 0 || curve.nextConnection >= nextCurves.curves.Count) continue;

                    int count;
                    int joinPoint = curve.JoinPoint;
                    if(hasPrev)
                        count = joinPoint;
                    else
                        count = curve.points.Count - joinPoint;

                    Debug.Log(i  + " count " + curve.nextConnection);
                

                    nextCurves.curves[curve.nextConnection].points.InsertRange(0,curve.points.GetRange(curve.points.Count - count,count));
                    curve.points.RemoveRange(curve.points.Count - count,count);
                }
            }
        }
    }

    private List<Vector3> GetFirstHalf(List<Vector3> x)
    {
        int half = x.Count / 2; 
        return x.GetRange(0,half + 1);
    }
    private List<Vector3> GetSecondHalf(List<Vector3> x)
    {
        int half = x.Count / 2;  
        return x.GetRange(half,x.Count - half);
    }
    private void InsertPoints(List<Vector3> from,List<Vector3> to)
    {
        to.InsertRange(0,from);
    }    
    private void AddPoints(List<Vector3> from,List<Vector3> to)
    {
        to.AddRange(from);
    }    
}