


using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Entities.UniversalDelegates;
using Unity.Mathematics;
using UnityEngine;

public class RoadSceneGUIController
{
    public struct CurvePoints
    {
        public List<Vector3> points;
        public CurveType type;
        public int JoinPoint;
        public bool isCore;


        public CurvePoints(List<Vector3> points,CurveType type, int joinPoint = 0,bool isCore = false)
        {
            this.points = points;
            this.type = type;
            this.JoinPoint = joinPoint;  
            this.isCore = isCore;
        }
        public CurvePoints(CurvePoints curve)
        {
            this.points = curve.points;
            this.type = curve.type;
            this.JoinPoint = 0;  
            this.isCore = curve.isCore;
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
    private enum ConnectionMode
    {
        Insert,
        Add,
    } 
    private class ConnectionCurves
    {
        public List<CurvePoints> curves = new ();
        public bool EntireConnection = false;

        public ConnectionCurves(){}
        public ConnectionCurves(ConnectionCurves connection, Func<List<Vector3>,List<Vector3>> selector)
        {
            for(int i = 0; i < connection.curves.Count; i++)
            {
                var p = connection.curves[i];
                var temp = new CurvePoints(p);
                temp.points = selector(p.points);
                curves.Add(temp);
            }
        }
        public void Add(List<Vector3> points,CurveType type)
        {
            curves.Add(new CurvePoints(points,type));   
        } 
        public void Connect(ConnectionCurves connection,ConnectionMode mode)
        {      
            if(connection.curves.Count == 0) return; 

            int startIndex = 0;
            int startIndex2 = 0;
            int count = ReadNextType(startIndex,out int next, out CurveType type);
            int count2 = connection.ReadNextType(startIndex2,out int next2, out CurveType type2);
            List<(int index,CurvePoints points)> toAdd = new ();
            
            bool oneWay = IsOneWay();
            bool oneWay2 = connection.IsOneWay();

            Debug.Log(" mode" + mode  + " " + connection.curves.Count + "  " + curves.Count);


            while(startIndex2 >= 0)
            {
                if(type.Compare(type2))
                {
                    int diff = count2 - count;
                    if(type == CurveType.BackwardLane || type2 == CurveType.BackwardLane)
                    {
                        int min = math.min(count ,count2);
                        for (int i = 0; i < min; i++)
                            Connect(mode,connection,startIndex2 + i,startIndex + i);  

                        int start = startIndex + min;
                        for (int i = 0; i < diff; i++)
                        {
                            var temp = connection.curves[startIndex2 + min + i];
                            Debug.Log("test");
                            curves.Insert(start,temp);
                        }
                    }
                    else
                    {   
                        for (int i = 1 ; i < math.min(count ,count2 ) + 1; i++)
                            Connect(mode,connection,startIndex2 + count2 - i ,startIndex + count - i);   

                        for (int i = 0; i < diff; i++)
                        {
                            var temp = connection.curves[startIndex2 + i ];
                            curves.Insert(startIndex,temp);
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
                            toAdd.Add((startIndex+i,connection.curves[startIndex2 + i]));
                        startIndex2 = next2;
                        count2 = connection.ReadNextType(startIndex2,out next2, out type2);
                    } 
                    else      
                    {
                        startIndex = next;
                        count = ReadNextType(startIndex,out next, out type);
                        Debug.Log(type + " " + type2);
                        if(startIndex < 0)
                        {
                            for (int i = startIndex2 + (type2 == CurveType.MedianStrip && oneWay ? 0 : 0); i < connection.curves.Count; i++)
                            {
                                var temp = connection.curves[i];
                                curves.Add(temp);
                            }
                            break;
                        }
                    }
                }
            }

            foreach(var item in toAdd)
            {
                curves.Insert(item.index,item.points);
            }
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
        public void SetCore()
        {
            for(int i = 0; i < curves.Count; i++)
            {
                var temp = curves[i];
                temp.isCore = true;
                curves[i] = temp;
            }
        }
        public bool CoreIsOneWay(out CurveType curveType)
        {       
            var value = curves.Where(x => x.isCore);
            if(value.Count() > 0)
            {
                curveType = value.First().type;

                foreach(var i in value)
                {
                    if(i.type != curveType)
                    {
                        curveType = CurveType.None;
                        return false;
                    }
                }
                return true;
            }
            curveType = CurveType.None;
            return false;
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
        private void Connect(ConnectionMode mode,ConnectionCurves fromCuvers,int indexFrom,int indexTo)
        {
            var from = fromCuvers.curves[indexFrom];

            var to = curves[indexTo];
            if(to.type != from.type && to.type == CurveType.MedianStrip)
                to.type = from.type;


            int joinPoint = from.points.Count;
            int cutStart = -1;
            int cutEnd =-1;
            Connect(mode,from.points,to.points);   
            
            
            if(BezierUtility.RemoveSelfIntersections(to.points,out cutStart,out cutEnd))
            {
                if(BezierUtility.RemoveSelfIntersections(to.points, out int cutStart2,out  int cutEnd2))
                    cutStart = cutStart2;
            }
            

            if(cutStart >= 0)
            {
                joinPoint = joinPoint - (math.min(joinPoint,cutEnd) -cutStart) + 1;
                Debug.Log("mode  cut : " + joinPoint + " " + cutEnd + " " + cutStart);    
            }

            to.JoinPoint = EntireConnection ? to.points.Count - joinPoint : joinPoint;
            to.isCore = true;
           
            Debug.Log(to.points.Count +" join " + EntireConnection + " " + joinPoint + " " + to.JoinPoint);
            curves[indexTo] = to;
        }
        private void Connect(ConnectionMode mode,List<Vector3> from,List<Vector3> to)
        {
            switch(mode)
            {
                case ConnectionMode.Add : 
                    if(to.Last() == from.First())
                    {
                        Debug.Log("cut " + " removeat");
                        from.RemoveAt(0);
                    }
                    
                    to.AddRange(from);
                    break;
                case ConnectionMode.Insert : 
                    if(from.Last() == to.First())
                    {
                        Debug.Log("cut " + " removeat");
                        to.RemoveAt(0);
                    }

                    to.InsertRange(0,from);
                    break;
            }
        }

        



        public int ReadNextType(int startIndex,out int nextStartIndex,out CurveType type)
        {
            nextStartIndex = -1;
            if(startIndex < 0 || startIndex >= curves.Count) 
            {
                type = CurveType.None;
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
        public int ReadNextTypeIgnoreMedianStrip(int startIndex,out int nextStartIndex,out CurveType type)
        {
            int count = ReadNextType(startIndex,out nextStartIndex,out type);
            if(type == CurveType.ForwardLane)
            {
                int count2 = ReadNextType(nextStartIndex,out var nextStartIndex2,out var type2);
                if(type2 == CurveType.MedianStrip)
                {
                    nextStartIndex = nextStartIndex2;
                    count += count2;
                }
            }
            return count;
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
    private Dictionary<ConnectionBase,ConnectionCurves> graph = new (); 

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
            int k = 0;
            foreach(var p in i.Value.curves)
            {
              //  if(k == 0)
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
         //   if(node == road.rootNode )
           //  return;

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
    private bool TryGetConnectionPoints<T>(ConnectionBase connection,out ConnectionCurves connectionPoints,out ConnectionBase prevConnection, out ConnectionBase nextConnection, float range = 1f,float startOffset = 0f) where T : ConnectionBase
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

        bool differentSettings =  prevConnection != null && prevConnection is RoadConnection c && !settings.Equals(c.GetSettings(road));
        bool differentSettings2 =  nextConnection != null && nextConnection is RoadConnection n && !settings.Equals(n.GetSettings(road));
    
        Vector3 startPoint = road.transform.TransformPoint(node.Position) + (differentSettings ? connection.GetLocalHandle(node).normalized : Vector3.zero);
        Vector3 endPoint = road.transform.TransformPoint(second.Position) + (differentSettings2 ? connection.GetLocalHandle(second).normalized : Vector3.zero);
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
        connectionPoints = new ConnectionCurves();

        foreach(var offset in offsets)
        {
            for(int i = 0; i < offset.count; i++)
            {
                var offsetList = BezierUtility.GetOffsetBezier(startPoint, startHandler, endHandler, endPoint,prevStartHandler,nextEndHandler,start,30,range,startOffset);
                BezierUtility.RemoveSelfIntersections(offsetList);
                connectionPoints.Add(offsetList,offset.type);
                start += offset.leftOffset;
            }
            start += offset.rightOffset;
        }
        return true;
    }
    private void BuildCurve(Dictionary<ConnectionBase,ConnectionCurves> prevPoints,ConnectionBase connection)
    {        
        if(!TryGetConnectionPoints<RoadConnection>(connection,out var connectionPoints,out var prevConnection,out var nextConnection))
            return;
    
        bool firstHalf = false, secondHalf = false;

        if(prevConnection != null)
        {     
               
            if(prevPoints.ContainsKey(prevConnection))
            {
                ////
                Debug.Log(connection);  
                prevPoints[prevConnection].Connect(new ConnectionCurves(connectionPoints,GetFirstHalf),ConnectionMode.Add);
            }
            else
            {
                                     Debug.Log(connection);  
                prevPoints.Add(prevConnection,new ConnectionCurves(connectionPoints,GetFirstHalf));
            }
        }

        connectionPoints.SetCore();
        if(prevPoints.ContainsKey(connection))
        {
                               

            if(prevConnection == null)
            {    
                Debug.Log(connection);  
                prevPoints[connection].EntireConnection = true;
                prevPoints[connection].Connect(connectionPoints,ConnectionMode.Insert);
                firstHalf = secondHalf = true;
            }
            else
            {
                Debug.Log(connection);  
                connectionPoints = new ConnectionCurves(connectionPoints,GetSecondHalf);
                prevPoints[connection].Connect(connectionPoints,ConnectionMode.Insert);
                secondHalf = true;
            }
        }
        else 
        {
            
            if(prevConnection == null)
            {
                Debug.Log(connection);  
                //connectionPoints.EntireConnection = true;
                prevPoints.Add(connection,connectionPoints);
                firstHalf = secondHalf = true; 
            }
            else
            { 
                                     Debug.Log(connection);  
                connectionPoints = new ConnectionCurves(connectionPoints,GetSecondHalf);    
                prevPoints.Add(connection,connectionPoints);
                secondHalf = true;
            }
        }  

        
        List<(ConnectionCurves points,ConnectionBase connection)> connectionCuvers = new ();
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
                              
                points.Connect(connectionPoints,ConnectionMode.Insert);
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
                        prevPoints[item.connection].Connect(item.points,ConnectionMode.Insert);
                    else
                        prevPoints[item.connection].Connect(item.points,ConnectionMode.Add);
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


                foreach(var i in points.curves)
                {
                    Debug.Log("test   " + i.type);
                }

                Debug.Log("points "+ points.curves.Count + " "  + indexes.Length);
                connectionCuvers.Add((points,item));

                if(first)
                    points.ReversePoints();
                else
                    points.ReverseCuvers();
                    
                
                points.Connect(connectionPoints,ConnectionMode.Insert);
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
                        prevPoints[item.connection].Connect(item.points,ConnectionMode.Insert);
                    else
                        prevPoints[item.connection].Connect(item.points,ConnectionMode.Add);
                }
                else
                    prevPoints.Add(item.connection,item.points);
            }

            connectionPoints.ReversePoints();
        }
    }
    private void ConnectGraph(Dictionary<ConnectionBase,ConnectionCurves> graph)
    {       
        foreach(var item in graph)
        {
            if(!(item.Key is RoadConnection roadConnection) || item.Value.JoinPointsAreZeros()) 
                continue;
            if(roadConnection.nodeB.TryGetSecondMainConnection(roadConnection,out var next))
            {  
                bool hasPrev = roadConnection.nodeA.TryGetSecondMainConnection(roadConnection,out _);
                var nextCurves = graph[next];

                StringBuilder sb = new StringBuilder();
                foreach(var i in item.Value.curves)
                   sb.Append($"  [{i.isCore} - {i.JoinPoint}, {i.points.Count} ||| ]");


                Debug.Log(item.Key +" points " + sb.ToString()); 

                int index = 0,index2 = 0;
                int count = item.Value.ReadNextType(index,out var nextIndex,out var type);
                int count2 = nextCurves.ReadNextType(index2,out var nextIndex2,out var type2);
                
                item.Value.CoreIsOneWay(out var oneWayType);
                nextCurves.CoreIsOneWay(out var oneWayType2);


                while(index2 >= 0)
                {   
                    Debug.Log(type + " count " + count + " " + count2);    

                    int oneWay = oneWayType == type && count != item.Value.curves.Count ? 1 : 0;
                    int oneWay2 = oneWayType2 == type2 && count2 != nextCurves.curves.Count  ? 1 : 0;  

                    if(type.Compare(type2))
                    {
                        int diff = count2 - count;
                        
                        if(type == CurveType.ForwardLane || type2 == CurveType.ForwardLane)
                        {
                            float min = math.min(count,count2);

                            Debug.Log(min);
                            for (int i = 1 ; i < min + 1; i++)
                                Connect(hasPrev,index + count - i,index2 + count2 - i,item.Value,nextCurves);  
                        }                       
                        else 
                        {
                            int min = math.min(count,count2);
                            for (int i = 0; i < min; i++)
                                Connect(hasPrev,index+i,index2+i,item.Value,nextCurves);  
                        } 

                        // if(type == CurveType.ForwardLane || type2 == CurveType.ForwardLane)
                        // {
                        //     count2++;
                        //     for (int i = 1 ; i < math.min(count,count2 ) + 1; i++)
                        //        // Connect(hasPrev,index + count -i - 1 , index2 + count2 -i,item.Value,nextCurves);  
                        //         Connect(hasPrev,index + count -i , index2 + count2 -i,item.Value,nextCurves);  
 
                        // } 
                        // else if(type == CurveType.MedianStrip)
                        // {
                        //     Debug.Log("dzia");
                        //     int min = math.min(count,count2);
                        //     for (int i = 0; i < min; i++)
                        //         Connect(hasPrev,index+i,index2-1+i,item.Value,nextCurves);  
                        // } 
                       // /EntireConnection ? to.points.Count - joinPoint :/ else 
                        // {

                        //     Debug.Log("dzia");
                        //     int min = math.min(count,count2+oneWay);
                        //     for (int i = 0; i < min; i++)
                        //         Connect(hasPrev,index+i,index2+i-oneWay,item.Value,nextCurves);  
                        // }

                        index = nextIndex;
                        index2 = nextIndex2;
                        count = item.Value.ReadNextType(index,out nextIndex, out type);
                        count2 = nextCurves.ReadNextType(index2,out nextIndex2, out type2);
                    }
                    else
                    {
                        if(type.Greater(type2))
                        {
                            index2 = nextIndex2;
                            count2 = nextCurves.ReadNextType(index2,out nextIndex2, out type2);
                        } 
                        else      
                        {
                            index = nextIndex;
                            count = item.Value.ReadNextType(index,out nextIndex, out type);
                        }
                    }
                }
            }
        }
    }

    private void Connect(bool hasPrev,int indexFrom,int indexTo,in ConnectionCurves from,in ConnectionCurves to)
    {
        Debug.Log(indexTo + " "+ to.curves.Count +" [[[[]]]]" + indexFrom);
        if(indexTo >= to.curves.Count) return;
        
        var curveTo = to.curves[indexTo];
        //if(!curveTo.isCore) return;

        var curve = from.curves[indexFrom];

 
        int count;
        int joinPoint = curve.JoinPoint;
       // if(hasPrev)
        count =  curve.isCore ? joinPoint : curve.points.Count;
      //  else
        //    count = curve.points.Count - joinPoint - 1;

        int toMove = math.min(count,curve.points.Count);

                Debug.Log(curve.isCore +  " " +indexFrom + " " + indexTo + $"{count}   ---  {curve.JoinPoint}  ||  { curve.points.Count}");

       to.curves[indexTo].points.InsertRange(0,curve.points.GetRange(curve.points.Count - toMove,toMove));
       count = math.max(count-1,0);
      from.curves[indexFrom].points.RemoveRange(curve.points.Count - count,count);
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