using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Entities.UniversalDelegates;
using Unity.Mathematics;
using UnityEngine;

public class RoadElement : MonoBehaviour
{    
    #region Graph Build Objects
    private struct CurvePoints
    {
        public List<Vector3> points;
        public CurveType type;
        public int JoinPoint;
        public bool isCore;
        public int nextLane;

        public CurvePoints(List<Vector3> points,CurveType type, int joinPoint = 0,bool isCore = false)
        {
            this.points = points;
            this.type = type;
            this.JoinPoint = joinPoint;  
            this.isCore = isCore;
            this.nextLane = -1;
        }
        public CurvePoints(CurvePoints curve)
        {
            this.points = curve.points;
            this.type = curve.type;
            this.JoinPoint = 0;  
            this.isCore = curve.isCore;
            this.nextLane = -1;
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
                    int min = math.min(count ,count2);

                    if(type == CurveType.BackwardLane || type2 == CurveType.BackwardLane)
                    {
                        for (int i = 0; i < min; i++)
                            Connect(mode,connection,startIndex2 + i,startIndex + i);  

                        startIndex += min;
                        startIndex2 += min;
                        for (int i = 0; i < diff; i++)
                        {
                            var temp = connection.curves[startIndex2 + i];
                            curves.Insert(startIndex + i,temp);
                        }
                    }
                    else
                    {   
                        for (int i = 1 ; i < min + 1; i++)
                            Connect(mode,connection,startIndex2 + count2 - i ,startIndex + count - i);   

                        for (int i = 0; i < diff; i++)
                        {
                            var temp = connection.curves[startIndex2 + i ];
                            curves.Insert(startIndex + i,temp);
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
                        if(startIndex < 0)
                        {
                            for (int i = startIndex2; i < connection.curves.Count; i++)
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

            int joinPoint = from.points.Count;
            Connect(mode,from.points,to.points); 

            if(BezierUtility.RemoveSelfIntersections(to.points,out int cutStart,out int cutEnd))
            {
                if(BezierUtility.RemoveSelfIntersections(to.points, out int cutStart2,out  int cutEnd2))
                    cutStart = cutStart2;
            }
            
            if(cutStart >= 0)
                joinPoint = joinPoint - (math.min(joinPoint,cutEnd) -cutStart) + 1;
            
            to.JoinPoint = joinPoint;// EntireConnection ? to.points.Count - joinPoint : joinPoint;
            to.isCore = true;         
            curves[indexTo] = to;
        }
        private void Connect(ConnectionMode mode,List<Vector3> from,List<Vector3> to)
        {
            switch(mode)
            {
                case ConnectionMode.Add : 
                    if(to.Last() == from.First())
                        from.RemoveAt(0);
                    to.AddRange(from);
                    break;
                case ConnectionMode.Insert : 
                    if(from.Last() == to.First())
                        to.RemoveAt(0);
                    to.InsertRange(0,from);
                    break;
            }
        }
        private bool IsOneWay()
        {
            if(curves.Count == 0) return false;
            var type = curves[0].type;
            for(int i = 1; i < curves.Count; i++)
                if(type != curves[i].type) return false;
            return true;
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
    }
    #endregion 

    public RoadConnectionSettings Settings;
    [HideInInspector] [SerializeReference] public RoadNode rootNode = new RoadNode(Vector3.right,Vector3.left);
    public RoadElement()
    {
        Settings = new RoadConnectionSettings();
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
                if (Physics.Raycast(ray, out RaycastHit hit,10000f,(int)generator.SurfaceLayer))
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
                roadNode.ConnectRoad(roadNode,node,-localHandle,localHandle,link == null ? null : link.settings?.Clone());  
            else
                roadNode.ConnectRoad(node,roadNode,localHandle,-localHandle,link == null ? null : link.settings?.Clone());  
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

    #region Build Graph
    public void BuildGraph(Dictionary<ConnectionBase,Lane[]> graph,ConnectionDisplayMode mode)
    {
        if(graph == null) return;      
        Dictionary<ConnectionBase,ConnectionCurves> tempGraph = new (); 
        rootNode.VisitEdges((ConnectionBase connection) => {BuildCurve(tempGraph,connection,mode);});
        ConnectGraph(tempGraph);
        graph.Clear();
        foreach(var element in tempGraph)
        {
            var lanes = element.Value.curves;
            Lane[] lanePoints = new Lane [lanes.Count];
            for(int i = 0; i < lanes.Count; i++)
            {
                var lane = lanes[i];
                lanePoints[i] = new Lane(lane.points.ToArray(),lane.type,lane.nextLane);
            }
            graph.Add(element.Key,lanePoints);
        }
    }
    private bool TryGetConnectionPoints<T>(ConnectionBase connection,out ConnectionCurves connectionPoints,out ConnectionBase prevConnection, out ConnectionBase nextConnection, float range = 1f,float startOffset = 0f, ConnectionDisplayMode mode = ConnectionDisplayMode.Outlines) where T : ConnectionBase
    {
        connectionPoints = default;
        prevConnection = default;
        nextConnection = default;

        if(!(connection is T))
            return false;

        RoadConnection roadConnection = connection as RoadConnection;
        RoadConnectionSettings settings = roadConnection == null ? Settings : roadConnection.GetSettings(this); 
        if(settings == null) return false;
 
        var node = connection.nodeA;
        var second = connection.nodeB;
        prevConnection = node.links.Count == 2 ? node.GetNextConnection(connection) : null;
        nextConnection = second.links.Count == 2 ? second.GetNextConnection(connection) : null;

        bool differentSettings =  prevConnection != null && prevConnection is RoadConnection c && !settings.Equals(c.GetSettings(this));
        bool differentSettings2 =  nextConnection != null && nextConnection is RoadConnection n && !settings.Equals(n.GetSettings(this));
    
        Vector3 startPoint = transform.TransformPoint(node.Position) + (differentSettings ? connection.GetLocalHandle(node).normalized : Vector3.zero);
        Vector3 endPoint = transform.TransformPoint(second.Position) + (differentSettings2 ? connection.GetLocalHandle(second).normalized : Vector3.zero);
        Vector3 startHandler = transform.TransformPoint(connection.GetWorldHandle(node));
        Vector3 endHandler = transform.TransformPoint(connection.GetWorldHandle(second)); 
        
        Vector3? prevStartHandler = default,nextEndHandler = default;
        if(prevConnection != null)
            prevStartHandler = transform.TransformPoint(prevConnection.GetWorldHandle(node));

        if(nextConnection != null)
            nextEndHandler = transform.TransformPoint(nextConnection.GetWorldHandle(second));

        var offsets = settings.GetConnectionLanes<T>(mode);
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
    private void BuildCurve(Dictionary<ConnectionBase,ConnectionCurves> prevPoints,ConnectionBase connection,ConnectionDisplayMode mode = ConnectionDisplayMode.Outlines)
    {        
        if(!TryGetConnectionPoints<RoadConnection>(connection,out var connectionPoints,out var prevConnection,out var nextConnection,mode: mode))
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
                if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0 : 0.5f,mode: mode))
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
    
                if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0.5f : 0,mode: mode))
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
                    
                

                Debug.Log("points "+ points.curves.Count);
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
            if(!(item.Key is RoadConnection roadConnection)) 
                continue;

            if(roadConnection.nodeB.TryGetSecondMainConnection(roadConnection,out var next))
            {  
                var nextCurves = graph[next];
                bool settingsAreEqual = next.CompareSettings(Settings,roadConnection);

                int index = 0,index2 = 0;
                int count = item.Value.ReadNextType(index,out var nextIndex,out var type);
                int count2 = nextCurves.ReadNextType(index2,out var nextIndex2,out var type2);
                while(index2 >= 0)
                {   
                    if(type.Compare(type2))
                    {
                        float min = math.min(count,count2);
                        if(type == CurveType.ForwardLane || type2 == CurveType.ForwardLane)
                        {
                            for (int i = 1 ; i < min + 1; i++)
                                Connect(settingsAreEqual,index + count - i,index2 + count2 - i,item.Value,nextCurves);  
                        }                       
                        else 
                        {
                            for (int i = 0; i < min; i++)
                                Connect(settingsAreEqual,index+i,index2+i,item.Value,nextCurves);  
                        } 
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
                            if(index < 0)
                                break;
                        }
                    }
                }
            }
        }
    }
    private void Connect(bool settingsAreEqual,int indexFrom,int indexTo,in ConnectionCurves from,in ConnectionCurves to)
    {
        if(indexTo >= to.curves.Count) return;
        var curve = from.curves[indexFrom];
        int count;
        int joinPoint = curve.JoinPoint;
        count =  curve.isCore ? joinPoint : curve.points.Count;

        int toMove = math.min(count,curve.points.Count);
        int toRemove = math.max(count - 1,0);

        Debug.Log(curve.isCore +  " " +indexFrom + " " + indexTo + $"{count}   ---  {curve.JoinPoint}  ||  { curve.points.Count}");
        to.curves[indexTo].points.InsertRange(0,curve.points.GetRange(curve.points.Count - toMove,toMove));
        curve.points.RemoveRange(curve.points.Count - toRemove,toRemove);
        
        if(toMove > 0)
            curve.nextLane = indexTo;
        from.curves[indexFrom] = curve;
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
    
    #endregion
}

