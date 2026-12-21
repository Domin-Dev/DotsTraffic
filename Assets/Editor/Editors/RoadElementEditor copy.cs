// using System;
// using System.Collections.Generic;
// using System.Linq;
// using Unity.Mathematics;
// using Unity.VisualScripting;
// using UnityEditor;
// using UnityEditor.ShortcutManagement;
// using UnityEngine;



// //[CustomEditor(typeof(RoadElement))]
// public class RoadElementEditork : Editor
// {   
//     private struct CurvePoints
//     {
//         public List<Vector3> points;
//         public CurveType type;
//         public int JoinPoint;

//         public CurvePoints(List<Vector3> points,CurveType type, int joinPoint = 0)
//         {
//             this.points = points;
//             this.type = type;
//             this.JoinPoint = joinPoint;   
//         }
//         public static implicit operator CurvePoints((List<Vector3> points,CurveType type) value)
//         {
//             return new CurvePoints(value.points,value.type);
//         }        
//         public static implicit operator CurvePoints((List<Vector3> points,CurveType type,int joinPoint) value)
//         {
//             return new CurvePoints(value.points,value.type,value.joinPoint);
//         }
//     }
//     private class ConnectionCuvers
//     {
//         public List<CurvePoints> cuvers = new ();
//         public ConnectionCuvers(){}
//         public ConnectionCuvers(ConnectionCuvers connection, Func<List<Vector3>,List<Vector3>> selector)
//         {
//             foreach(var p in connection.cuvers)
//                 cuvers.Add((selector(p.points),p.type));
//         }
//         public void Add(List<Vector3> points,CurveType type)
//         {
//             cuvers.Add((points,type));   
//         } 
//         public void Connect(ConnectionCuvers connection, Action<List<Vector3>,List<Vector3>> connectFromTo)
//         {      
//             if(connection.cuvers.Count == 0) return; 

//             int startIndex = 0;
//             int startIndex2 = 0;
//             int count = ReadNextType(startIndex,out int next, out CurveType type);
//             int count2 = connection.ReadNextType(startIndex2,out int next2, out CurveType type2);
//             List<(int index,CurvePoints points)> toAdd = new ();
            
//             bool oneWay = IsOneWay();
//             bool oneWay2 = connection.IsOneWay();
//             bool anyOneWay = oneWay || oneWay2;

//             int oneWayValue = oneWay ? 1 : 0;
//             int oneWayValue2 = oneWay2 ? 1 : 0;
//             if(oneWay && oneWay2)
//             {
//                 oneWayValue = 0;
//                 oneWayValue2 = 0;
//             }

//             while(startIndex2 >= 0)
//             {
//                 if(type.Compare(type2))
//                 {
//                     int diff = count2 - count;
//                     if(type == CurveType.BackwardLane || type2 == CurveType.BackwardLane)
//                     {
//                         int min = math.min(count + oneWayValue2,count2 + oneWayValue);
//                         for (int i = 0; i < min; i++)
//                             Connect(connectFromTo,connection.cuvers[startIndex2 + i - oneWayValue],startIndex + i - oneWayValue2);  

//                         for (int i = 0; i < diff + oneWayValue - oneWayValue2; i++)
//                         {
//                             var temp = connection.cuvers[startIndex2 + min + i - oneWayValue];
//                             cuvers.Insert(startIndex,(temp.points,temp.type));
//                         }
//                     }
//                     else
//                     {   
//                         for (int i = 1 ; i < math.min(count + oneWayValue2,count2 + oneWayValue) + 1; i++)
//                             Connect(connectFromTo,connection.cuvers[startIndex2 + count2 - i + oneWayValue],startIndex + count - i + oneWayValue2);   

//                         for (int i = 0; i < diff + oneWayValue - oneWayValue2; i++)
//                         {
//                             var temp = connection.cuvers[startIndex2 + i ];
//                             cuvers.Insert(startIndex,(temp.points,temp.type));
//                         }
//                     }
//                     startIndex = next;
//                     startIndex2 = next2;
//                     count = ReadNextType(startIndex,out next, out type);
//                     count2 = connection.ReadNextType(startIndex2,out next2, out type2);
//                 }
//                 else 
//                 {
//                     if(type.Greater(type2))
//                     {
//                         for (int i = 0; i < count2; i++)
//                             toAdd.Add((startIndex,connection.cuvers[startIndex2 + i]));
//                         startIndex2 = next2;
//                         count2 = connection.ReadNextType(startIndex2,out next2, out type2);
//                     } 
//                     else      
//                     {
//                         startIndex = next;
//                         count = ReadNextType(startIndex,out next, out type);
//                         if(startIndex < 0)
//                         {
//                             for (int i = startIndex2; i < connection.cuvers.Count; i++)
//                             {
//                                 var temp = connection.cuvers[i];
//                                 cuvers.Add((temp.points,temp.type));
//                             }
//                             break;
//                         }
//                     }
//                 }
//             }

//             foreach(var item in toAdd)
//                 cuvers.Insert(item.index,(item.points.points,item.points.type));
//         } 
//         public void ReverseCuvers() => cuvers.Reverse();  
//         public void ReversePoints()
//         {
//             for(int i = 0; i < cuvers.Count; i++)
//                 cuvers[i].points.Reverse();
//         }
        
//         public void GetRangeIndexes(int[] rangeIndexes)
//         {
//             for(int i = 0; i < cuvers.Count; i++)
//             {
//                 var value = cuvers[i];
//                 var newIndex = value.JoinPoint;
//                 if(newIndex >= 0)
//                 {
//                     var index = rangeIndexes[i];
//                     if(newIndex <= index)
//                         rangeIndexes[i] = newIndex;
//                 }
//             }
//         }
//         public int[] GetRangeIndexes()
//         {
//             int[] indexes = new int[cuvers.Count];
//             for(int i = 0; i < indexes.Length; i++)
//                 indexes[i] = cuvers[i].points.Count;
//             return indexes;
//         }
//         public void Split(int[] rangeIndexes, bool firstHalf = false)
//         {
//             if(firstHalf)
//             {
//                 for(int i = 0; i < cuvers.Count; i++)
//                 {
//                     int index = rangeIndexes[i]-1;
//                     if(cuvers[i].points.Count > rangeIndexes[i]-1)
//                         cuvers[i].points.RemoveRange(cuvers[i].points.Count-index,index); 
//                 }
//             }
//             else
//             {
//                 for(int i = 0; i < cuvers.Count; i++)
//                 {
//                     if(cuvers[i].points.Count > rangeIndexes[i]-1)
//                         cuvers[i].points.RemoveRange(0,rangeIndexes[i]-1); 
//                 }
//             }
//         }
//         public void ApplyRangeIndexes(int[] rangeIndexes,bool firstHalf = false)
//         {
//             int max = int.MinValue;
//             for(int i = 0; i< rangeIndexes.Length; i++)
//             {
//                 int value = cuvers[i].points.Count - rangeIndexes[i];
//                 Debug.Log("min " + value + " " + cuvers[i].points.Count  + " " + rangeIndexes[i]);
//                 if(value > max)
//                     max = value;
//             }


//             if(firstHalf)
//             {
//                 for(int i = 0; i < rangeIndexes.Length; i++)            
//                 {
//                     var point = cuvers[i];
//                     point.points.RemoveRange(0,max);
//                     rangeIndexes[i] = point.points.Count;
//                 } 
//             }
//             else
//             {
//                 for(int i = 0; i < rangeIndexes.Length; i++)            
//                 {
//                     var point = cuvers[i];
//                     point.points.RemoveRange(point.points.Count - max,max);
//                     rangeIndexes[i] = point.points.Count;
//                 }                  
//             }
//         }
//         private void Connect(Action<List<Vector3>,List<Vector3>> connectFromTo,CurvePoints from,int indexTo)
//         {
//             var to = cuvers[indexTo];
//             if(to.type != from.type && to.type == CurveType.MedianStrip)
//                 to.type = from.type;
//             int joinPoint = from.points.Count;
//             connectFromTo(from.points,to.points);   
            
//             if(BezierUtility.RemoveSelfIntersections(to.points,out int cutStart,out int cutEnd))
//             {
//                 if(BezierUtility.RemoveSelfIntersections(to.points, out int cutStart2,out  int cutEnd2))
//                     cutStart = cutStart2;
//             }
            
//             if(cutStart >= 0)
//                 joinPoint = joinPoint - (math.min(joinPoint,cutEnd) -cutStart) + 1;
//             to.JoinPoint = joinPoint;

//             cuvers[indexTo] = to;
//         }
//         private int ReadNextType(int startIndex,out int nextStartIndex,out CurveType type)
//         {
//             nextStartIndex = -1;
//             if(startIndex < 0 || startIndex >= cuvers.Count) 
//             {
//                 type = default;
//                 return -1;
//             }
//             type = cuvers[startIndex].type;    
//             int counter = 1;

//             for(int i = startIndex + 1; i < cuvers.Count; i++)
//             {
//                 if(type != cuvers[i].type)
//                 {
//                     nextStartIndex = i;
//                     break;
//                 }
//                 counter++;
//             }
//             return counter;
//         }
//         private bool IsOneWay()
//         {
//             if(cuvers.Count == 0) return false;
//             var type = cuvers[0].type;
//             for(int i = 1; i < cuvers.Count; i++)
//                 if(type != cuvers[i].type) return false;
//             return true;
//         }
//     }

//     #region Events
//     public static event Action<List<ISelectable>,Type> OnSelectionChanged;
//     public static event Action<RoadElement> OnTargetChanged;
//     #endregion

//     #region Shows
//     private static Visibility visibility = Visibility.All;
//     #endregion

//     #region Selected
//     public static HandleMode selectedHandleMode { private set; get; } = HandleMode.Free;    
//     private static ISelectable selected => selectedObjects[0];
//     private static List<ISelectable> selectedObjects = new List<ISelectable>();
//     private static Type selectedType;
//     private static bool SomethingIsSelected => selectedObjects.Count > 0; 
//     private static RoadElement road;
//     #endregion
 
//     #region EditorSettings
//     private static bool openEditorSettings = false;
//     private static Editor roadEditorSettingsEditor;
//     public static RoadEditorSettings roadEditorSettings;

//     #endregion

//     #region Graph
//     private Dictionary<ConnectionBase,ConnectionCuvers> graph = new (); 
//     private int dirtyCounter;
//     private int transformDirtyCounter;
    
//     #endregion
    
//     private RoadElementEditorGUI editorGUI;
//     private RoadElementEditorController editorController;

//     private void OnEnable()
//     {   
//         road = (RoadElement)target;
//         editorController = new RoadElementEditorController(road);
//         editorGUI = new RoadElementEditorGUI(editorController);



//         OnTargetChanged?.Invoke(road);
//         roadEditorSettings = RoadEditorSettings.Load();

//         EditorWindow.windowFocusChanged += FocusChanged;

//         RoadPointTools.OnChangePosition += ChangePosition;
//         RoadPointTools.OnChangeHandlePosition += ChangeHandle;
//         RoadPointTools.OnChangeHandleMode += ChangeHandleMode; 

//         RoadPointTools.OnClickDeleteButton += DeletePoints;
//         RoadPointTools.OnClickDuplicateButton += DuplicatePoint;
//         RoadPointTools.OnClickConnectButton += ConnectNodes;
//         RoadPointTools.OnClickDisconnectButton += DisconnectNodes;

//         Undo.undoRedoPerformed += UpdateSelection;

//         dirtyCounter = EditorUtility.GetDirtyCount(target);
//         transformDirtyCounter =  EditorUtility.GetDirtyCount(target.GameObject().transform);
//         RebuildGraph();
//     }
//     private void OnDisable()
//     {
//         EditorWindow.windowFocusChanged -= FocusChanged;

//         RoadPointTools.OnChangePosition -= ChangePosition;
//         RoadPointTools.OnChangeHandlePosition -= ChangeHandle;
//         RoadPointTools.OnChangeHandleMode -= ChangeHandleMode;

//         RoadPointTools.OnClickDeleteButton -= DeletePoints;
//         RoadPointTools.OnClickDuplicateButton -= DuplicatePoint;
//         RoadPointTools.OnClickConnectButton -= ConnectNodes;
//         RoadPointTools.OnClickDisconnectButton -= DisconnectNodes;

//         Undo.undoRedoPerformed -= UpdateSelection;

//         graph.Clear();
//     }
    
//     #region Scene GUI
//     public void OnSceneGUI()
//     { 
//         if(Selection.count > 1) return;
//         UpdateDirtyCounter();
//         Events();

//         Tools.hidden = !editorController.Visibility.HasFlag(Visibility.PositionHandle);

//         // if(showConnections)
//         //     foreach(var i in graph)
//         //     {
//         //         bool IsSelected = selectedObjects.Contains(i.Key);
//         //        // if(!IsSelected) continue;
//         //         foreach(var p in i.Value.cuvers)
//         //         {
//         //             Handles.color = roadEditorSettings.GetColor(p.type,IsSelected);
//         //             Handles.DrawAAPolyLine(p.points.ToArray());
//         //         }
//         //     }

//         // if(showDirectionArrows) 
//         //     road.rootNode.VisitNodes((RoadNode node) => { DrawDirectionArrows(node);});
            
//         // if(showConnectionHandles)
//         //     road.rootNode.VisitEdges((ConnectionBase connection) => { DrawConnectionHandlers(connection);});

//         // if(showNodeHandles) 
//         //     road.rootNode.VisitNodes((RoadNode node) => { if(road.rootNode != node) DrawNodeHandles(node);});        
            
//         // if(showIntersectionHandles)
//         // {
//         //     List<RoadIntersection> intersections = new List<RoadIntersection>();
//         //     road.rootNode.VisitEdges((IntersectionConnection connection) => 
//         //     { 
//         //         if(connection.intersection != null && !intersections.Contains(connection.intersection)) 
//         //         {
//         //             DrawIntersectionConnection(connection.intersection);
//         //             intersections.Add(connection.intersection);
//         //         }
//         //     });
//         // }
//     }
//     private void UpdateDirtyCounter()
//     {
//         int counter = EditorUtility.GetDirtyCount(target);
//         int transformCounter = EditorUtility.GetDirtyCount(target.GameObject().transform);
//         if(dirtyCounter != counter || transformDirtyCounter != transformCounter)
//             RebuildGraph();
//         dirtyCounter = counter;
//         transformDirtyCounter = transformCounter;
//     }
//     private void FocusChanged()
//     {
//         if(EditorWindow.focusedWindow?.GetType().Name != "InspectorWindow")
//             Deselect();       
//     }
//     private void Events()
//     {
//         Event e = Event.current;
//         if(e != null && e.type == EventType.ExecuteCommand)
//         {
//             switch(e.commandName)
//             {
//                 case "Cut":
//                 case "SoftDelete" : 
//                     DeletePoints();
//                     e.Use();
//                     break;
//                 case "Paste":
//                 case "Duplicate" :
//                     DuplicatePoint();
//                     e.Use();
//                     break;
//             }
//         }
//     }
//     private bool TryGetConnectionPoints<T>(ConnectionBase connection,out ConnectionCuvers connectionPoints,out ConnectionBase prevConnection, out ConnectionBase nextConnection, float range = 1f,float startOffset = 0f) where T : ConnectionBase
//     {
//         connectionPoints = default;
//         prevConnection = default;
//         nextConnection = default;

//         if(!(connection is T))
//             return false;

//         RoadConnection roadConnection = connection as RoadConnection;
//         RoadConnectionSettings settings = roadConnection == null ? road.settings : roadConnection.GetSettings(road); 
//         if(settings == null) return false;
 
//         var node = connection.nodeA;
//         var second = connection.nodeB;
//         prevConnection = node.links.Count == 2 ? node.GetNextConnection(connection) : null;
//         nextConnection = second.links.Count == 2 ? second.GetNextConnection(connection) : null;

//         bool differentSettings = prevConnection != null && prevConnection is RoadConnection c && !settings.Equals(c.GetSettings(road));

//         Vector3 startPoint = road.transform.TransformPoint(node.Position) + (differentSettings ? connection.GetLocalHandle(node).normalized : default);
//         Vector3 endPoint = road.transform.TransformPoint(second.Position) + (differentSettings ? connection.GetLocalHandle(second).normalized : default);
//         Vector3 startHandler = road.transform.TransformPoint(connection.GetWorldHandle(node));
//         Vector3 endHandler = road.transform.TransformPoint(connection.GetWorldHandle(second)); 
        
//         Vector3? prevStartHandler = default,nextEndHandler = default;
//         if(prevConnection != null)
//             prevStartHandler = road.transform.TransformPoint(prevConnection.GetWorldHandle(node));

//         if(nextConnection != null)
//             nextEndHandler = road.transform.TransformPoint(nextConnection.GetWorldHandle(second));

//         var offsets = settings.GetOffsets<T>(
//             // nextMain == null ? int.MaxValue : nextMain.GetSettings(road).ForwardLaneCount,
//             // prevMain == null ? int.MaxValue : prevMain.GetSettings(road).BackwardLaneCount
//             );
//         float start = settings.StartOffset + settings.Offset;
//         connectionPoints = new ConnectionCuvers();

//         foreach(var offset in offsets)
//         {
//             for(int i = 0; i < offset.count; i++)
//             {
//                 var offsetList = BezierUtility.GetOffsetBezier(startPoint, startHandler, endHandler, endPoint,prevStartHandler,nextEndHandler,start, 25,range,startOffset);
//                 BezierUtility.RemoveSelfIntersections(offsetList);
//                 connectionPoints.Add(offsetList,offset.type);
//                 start += offset.leftOffset;
//             }
//             start += offset.rightOffset;
//         }
//         return true;
//     }
//     private void BuildCurve(Dictionary<ConnectionBase,ConnectionCuvers> prevPoints,ConnectionBase connection)
//     {        
//         if(!TryGetConnectionPoints<RoadConnection>(connection,out var connectionPoints,out var prevConnection,out var nextConnection))
//             return;
    
//         bool firstHalf = false, secondHalf = false;
        

//         if(prevConnection != null)
//         {        
//             if(prevPoints.ContainsKey(prevConnection))
//             {
//                 prevPoints[prevConnection].Connect(new ConnectionCuvers(connectionPoints,GetFirstHalf),AddPoints);
//             }
//             else
//                 prevPoints.Add(prevConnection,new ConnectionCuvers(connectionPoints,GetFirstHalf));
//         }

//         if(prevPoints.ContainsKey(connection))
//         {
//             if(prevConnection == null)
//             {           
//                 prevPoints[connection].Connect(connectionPoints,InsertPoints);
//                 firstHalf = secondHalf = true;
//             }
//             else
//             {
//                 connectionPoints = new ConnectionCuvers(connectionPoints,GetSecondHalf);
//                 prevPoints[connection].Connect(connectionPoints,InsertPoints);
//                 secondHalf = true;
//             }
//         }
//         else 
//         {
//             if(prevConnection == null)
//             {
//                 prevPoints.Add(connection,connectionPoints);
//                 firstHalf = secondHalf = true; 
//             }
//             else
//             { 
//                 connectionPoints = new ConnectionCuvers(connectionPoints,GetSecondHalf);
//                 prevPoints.Add(connection,connectionPoints);
//                 secondHalf = true;
//             }
//         }  

//         List<(ConnectionCuvers points,ConnectionBase connection)> connectionCuvers = new ();
//         if(connection.nodeB.links.Count > 2)
//         {
//             int[] indexes = connectionPoints.GetRangeIndexes();
        
//             foreach(var item in connection.nodeB.links)
//             {
//                 if(!(item is IntersectionConnection))
//                     continue;

//                 bool first = item.IsNodeA(connection.nodeB);
//                 if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0 : 0.5f))
//                     continue;

//                 connectionCuvers.Add((points,item));

//                 if(!first)
//                 {
//                     points.ReverseCuvers();
//                     points.ReversePoints();
//                 }
                              
//                 points.Connect(connectionPoints,InsertPoints);
//                 points.GetRangeIndexes(indexes);  
//             }

//             connectionPoints.ApplyRangeIndexes(indexes,false);
//             foreach(var item in connectionCuvers)
//             {
//                 item.points.Split(indexes,false);  
//                 bool IsNodeA = item.connection.IsNodeA(connection.nodeB);
//                 if(!IsNodeA)
//                 {
//                     item.points.ReverseCuvers();
//                     item.points.ReversePoints();                
//                 }

//                 if(prevPoints.ContainsKey(item.connection))
//                 {
//                     if(IsNodeA)
//                     {
//                         prevPoints[item.connection].Connect(item.points,InsertPoints);
//                     }
//                     else
//                     {
//                       //  item.points.ReverseCuvers();
//                         prevPoints[item.connection].Connect(item.points,AddPoints);
//                     }
//                 }
//                 else
//                 {
//                                  //         item.points.ReverseCuvers();
//                     prevPoints.Add(item.connection,item.points);
//                 }
//             }  
//         }

        
//         connectionCuvers.Clear();

//         if(connection.nodeA.links.Count > 2)
//         {
//             int[] indexes = connectionPoints.GetRangeIndexes();
//             connectionPoints.ReversePoints();

//             foreach(var item in connection.nodeA.links)
//             {
//                 if(!(item is IntersectionConnection))
//                     continue;


//                 bool first = item.IsNodeB(connection.nodeA);
    

//                 Debug.Log(item);

//                 if(!TryGetConnectionPoints<IntersectionConnection>(item,out var points,out var prev,out var next,0.5f,first ? 0.5f : 0))
//                     continue;


//                 connectionCuvers.Add((points,item));

//                 if(first)
//                     points.ReversePoints();
//                 else
//                     points.ReverseCuvers();
                    
                
//                 points.Connect(connectionPoints,InsertPoints);
//                 points.GetRangeIndexes(indexes);  

//             }

//             connectionPoints.ApplyRangeIndexes(indexes);
//             foreach(var item in connectionCuvers)
//             {
//                 item.points.Split(indexes);  
//                 bool IsNodeB = item.connection.IsNodeB(connection.nodeA);
//                 if(IsNodeB)
//                     item.points.ReversePoints();
//                 else
//                     item.points.ReverseCuvers();

//                 if(prevPoints.ContainsKey(item.connection))
//                 {
//                     if(item.connection.IsNodeA(connection.nodeA))
//                         prevPoints[item.connection].Connect(item.points,InsertPoints);
//                     else
//                         prevPoints[item.connection].Connect(item.points,AddPoints);
//                 }
//                 else
//                 {
//                     prevPoints.Add(item.connection,item.points);
//                 }
//             }

//             connectionPoints.ReversePoints();
//         }
//     }
//     private List<Vector3> GetFirstHalf(List<Vector3> x)
//     {
//         int half = x.Count / 2; 
//         return x.GetRange(0,half + 1);
//     }
//     private List<Vector3> GetSecondHalf(List<Vector3> x)
//     {
//         int half = x.Count / 2;  
//         return x.GetRange(half,x.Count - half);
//     }
//     private void InsertPoints(List<Vector3> from,List<Vector3> to)
//     {
//         to.InsertRange(0,from);
//     }    
//     private void InsertReversedPoints(List<Vector3> from,List<Vector3> to)
//     {
//         from.Reverse();
//         to.InsertRange(0,from);
//         from.Reverse();
//     }
//     private void AddPoints(List<Vector3> from,List<Vector3> to)
//     {
//         to.AddRange(from);
//     }    
//     private void AddReversedPoints(List<Vector3> from,List<Vector3> to)
//     {
//         from.Reverse();
//         to.AddRange(from);
//         from.Reverse();
//     }
   
//     public void DrawNodeHandles(RoadNode node)
//     {    
//         Vector3 worldPoint = road.transform.TransformPoint(node.Position);
//         bool isSelected = IsSelected(node);
//         if(HandleButton(isSelected,worldPoint,roadEditorSettings.roadPointStyle,out float pointSize))
//             HandleButtonAction(node);
//         else if(isSelected)
//         {
//             EditorGUI.BeginChangeCheck();
//             Vector3 newWorldPoint = road.transform.InverseTransformPoint(Handles.PositionHandle(worldPoint,Quaternion.identity)); 
//             if (EditorGUI.EndChangeCheck()) ChangePosition(node,newWorldPoint);

//             int index = 0;      
//             foreach(ConnectionBase connection in node.links)
//             {
//                 Vector3 handlePosition = road.transform.TransformPoint(node.Position + connection.GetLocalHandle(node));                
//                 Handles.color = roadEditorSettings.NextHandleColor(index);
//                 Handles.SphereHandleCap(0,handlePosition,Quaternion.identity,pointSize * roadEditorSettings.handleSizeRelativeToRoadPoint,EventType.Repaint);
//                 Handles.DrawLine(worldPoint,handlePosition,5f);      
                
//                 EditorGUI.BeginChangeCheck();
//                 Vector3 newHandle = road.transform.InverseTransformPoint(Handles.PositionHandle(handlePosition,Quaternion.identity)); 
//                 if(EditorGUI.EndChangeCheck())
//                     ChangeHandle(node,newHandle-newWorldPoint,index);         
//                 index++;
//             }
//         }
//     }   
//     public void DrawDirectionArrows(RoadNode node)
//     {
//         Vector3 worldPoint = road.transform.TransformPoint(node.Position);
//         float handleSize = HandleUtility.GetHandleSize(worldPoint);
//         float arrowSize = handleSize * roadEditorSettings.DirectionArrowSize;
//         node.GetRoadConnectionsAB(out var A,out var B);
//         bool Forward = false, Backward = false;

//         if(A != null)
//         {
//             var settings = A.GetSettings(road);
//             var h = A.GetLocalHandle(node);
//             Vector3 dir = Vector3.Cross(h,Vector3.up).normalized;
//             float startPoint = settings.Width * 0.5f + settings.LaneWidth * roadEditorSettings.DirectionArrowOffset;;
//             if(settings.ForwardLaneCount > 0)
//             {
//                 Handles.color = roadEditorSettings.ForwardLaneColor;
//                 Handles.ArrowHandleCap(0,worldPoint - dir * startPoint + dir * settings.Offset,Quaternion.LookRotation(h),arrowSize,EventType.Repaint);
//                 Forward = true;
//             }
//             if(settings.BackwardLaneCount > 0)
//             {
//                 Handles.color = roadEditorSettings.BackwardLaneColor;
//                 Handles.ArrowHandleCap(0,worldPoint + dir * startPoint + dir * settings.Offset,Quaternion.LookRotation(-h),arrowSize,EventType.Repaint);
//                 Backward = true;
//             }
//         }

//         if(B != null && (!Forward || !Backward))
//         {
//             var settings = B.GetSettings(road);
//             var h = B.GetLocalHandle(node);
//             Vector3 dir = Vector3.Cross(h,Vector3.up).normalized;
//             float startPoint = settings.Width * 0.5f + settings.LaneWidth * roadEditorSettings.DirectionArrowOffset;;
//             if(!Forward && settings.ForwardLaneCount > 0)
//             {
//                 Handles.color = roadEditorSettings.ForwardLaneColor;
//                 Handles.ArrowHandleCap(0,worldPoint + dir * startPoint - dir * settings.Offset,Quaternion.LookRotation(-h),arrowSize,EventType.Repaint);
//             }
//             if(!Backward && settings.BackwardLaneCount > 0)
//             {
//                 Handles.color = roadEditorSettings.BackwardLaneColor;
//                 Handles.ArrowHandleCap(0,worldPoint - dir * startPoint - dir * settings.Offset,Quaternion.LookRotation(h),arrowSize,EventType.Repaint);
//             }
//         }
//     }
//     public void DrawConnectionHandlers(ConnectionBase connectionBase)
//     {
//         Vector3 worldPoint = connectionBase.Bezier(road,0.5f);
//         var temp = connectionBase as RoadConnection;
//         var style = (temp != null && !temp.DefaultSettings) ? 
//                 roadEditorSettings.OverrideConnectionPointStyle : 
//                 roadEditorSettings.ConnectionPointStyle;
//         if(HandleButton(IsSelected(connectionBase),worldPoint,style))
//             HandleButtonAction(connectionBase);
//     }
//     public void DrawIntersectionConnection(RoadIntersection roadIntersection)
//     {        
//         Vector3 worldPoint = road.transform.TransformPoint(roadIntersection.GetPosition());
//         if(HandleButton(IsSelected(roadIntersection),worldPoint,roadEditorSettings.IntersectionPointStyle))
//             HandleButtonAction(roadIntersection);
//     }
//     private static bool HandleButton(bool selected,Vector3 worldPoint,in HandleStyle style,out float size)
//     {
//         Quaternion quaternion = Quaternion.LookRotation(Vector3.up);
//         if(selected)
//         {
//             size = HandleUtility.GetHandleSize(worldPoint) * style.SelectedSize;
//             Handles.color = style.SelectedColor;
//             style.HandleType.GetCapFunction()(0,worldPoint,quaternion,size,EventType.Repaint);
//         }
//         else
//         {
//             size = HandleUtility.GetHandleSize(worldPoint) * style.NormalSize;
//             Handles.color = style.NormalColor;
//             if(Handles.Button(worldPoint,quaternion, size,size,style.HandleType.GetCapFunction()))
//                 return true;  
//         }    
//         return false;
//     }
//     private static bool HandleButton(bool selected,Vector3 worldPoint,in HandleStyle style)
//     {
//         return HandleButton(selected,worldPoint,style,out _);
//     }



//     private void RebuildGraph()
//     {
//         graph.Clear();
//         road.rootNode.VisitEdges((ConnectionBase connection) => {BuildCurve(graph,connection); });
//     }
    
//     #endregion

//     #region Inspector GUI
//     public override void OnInspectorGUI()
//     {     
//         serializedObject.Update();
//         editorGUI.DrawInspector(); 

//         // DrawProperties();

//         // EditorGUILayout.Separator();
//         // EditorGUILayout.Separator();

//         // if (CustomEditorUtility.SingleLineButton("Add Point",CustomEditorIcons.Add))
//         //     RecordAction(road,"Add road point",road.AddPoint);
//         // DrawEditorSettings();
        
//         serializedObject.ApplyModifiedProperties();
//         UpdateDirtyCounter();
//     }
//     private void DrawProperties()
//     {
//         serializedObject.Update();
//         EditorGUI.BeginChangeCheck();

//         bool connectionSettings = SomethingIsSelected && selectedType == typeof(RoadConnection);
//         var connections = connectionSettings ? selectedObjects.Cast<RoadConnection>() : null;
//         bool isNull = connectionSettings ? connections.First().settings == null : true;

//         EditorGUILayout.BeginVertical(EditorStyles.helpBox);
//         DrawProperties("Road Element",isNull,road.settings);
//         if(CustomEditorUtility.SingleLineButton("Apply to all connections",CustomEditorIcons.ProjectToSurface))
//             RecordAction(road,"Apply to all connections",road.ApplyToAllConnections);        
//         EditorGUILayout.EndVertical();
          
//         if(SomethingIsSelected)
//         {
//             if(connectionSettings)
//                 DrawConnectionSettings(connections,isNull);
//             DrawSelectedObjects();
//         }
        
//         if (EditorGUI.EndChangeCheck())
//         {
//             Undo.RegisterCompleteObjectUndo(road,"Value Changed");
//             EditorUtility.SetDirty(target);
//         }

//         serializedObject.ApplyModifiedProperties();
//     }
//     private void DrawConnectionSettings(IEnumerable<RoadConnection> connections,bool isNull)
//     {
//         EditorGUILayout.Separator();
//         EditorGUILayout.Separator();
//         EditorGUILayout.BeginVertical(EditorStyles.helpBox);

//         bool mixedValue = connections.Any(x => (x.settings == null) != isNull);
//         EditorGUI.showMixedValue = mixedValue;

//         EditorGUI.BeginChangeCheck();
//         bool toggle = EditorGUILayout.ToggleLeft(new GUIContent("Override Road Element Settings"),!isNull);
//         if(EditorGUI.EndChangeCheck())
//         {
//             if(toggle && !mixedValue)
//             {
//                 foreach(var item in connections)
//                     if(item.settings == null) item.settings = new RoadConnectionSettings(road.settings);
//             }
//             else
//             {
//                 foreach(var item in connections)
//                     item.settings = null;
//             }
//             EditorUtility.SetDirty(target);
//         }

//         EditorGUI.showMixedValue = false;
//         DrawProperties("Selected Connection",toggle,connections.Where(x => x.settings != null).Select(x => x.settings).ToArray());
//         EditorGUILayout.EndVertical();
//     }
//     private void DrawProperties(string labelField,bool active,params RoadConnectionSettings[] connectionSettings)
//     {    
//         if(active)
//             CustomEditorUtility.ColorField(Color.green,() => 
//             EditorGUILayout.LabelField(new GUIContent(labelField,CustomEditorIcons.Settings),EditorStyles.boldLabel));
//         else
//             EditorGUILayout.LabelField(new GUIContent(labelField,CustomEditorIcons.Settings),EditorStyles.boldLabel);
//         EditorGUILayout.BeginHorizontal();

//         if(connectionSettings == null || connectionSettings.Length == 0)
//         {
//             EditorGUI.BeginDisabledGroup(true);
//             connectionSettings = new []{road.settings};
//         }

//         if (CustomEditorUtility.SingleLineButton("One-way",CustomEditorIcons.UpArrow))
//             RecordAction(road,"One-way",() => { foreach (var item in connectionSettings)item.ChangeToOneWayRoad();});
        
//         if (CustomEditorUtility.SingleLineButton("Change Direction",CustomEditorIcons.ChangeDirection))
//             RecordAction(road,"Change Direction",() => { foreach (var item in connectionSettings)item.ChangeDirection();});

//         if(CustomEditorUtility.SingleLineButton("Reset",CustomEditorIcons.Delete))
//             RecordAction(road,"Reset",() => { foreach (var item in connectionSettings) item.Reset();});

//      //   if (CustomEditorUtility.SingleLineButton("Project to Surface",CustomEditorIcons.ProjectToSurface))
//        //     RecordAction(road,"Project to Surface",road.ProjectToSurface);
       
//         EditorGUILayout.EndHorizontal();
//         EditorGUILayout.Space(EditorGUIUtility.singleLineHeight);

//         CustomEditorUtility.ColorField(roadEditorSettings.ForwardLaneColor,() => CustomEditorUtility.IntSlider(connectionSettings,
//         "Forward Lane Count",(x,v) => x.ForwardLaneCount = v,(x) => x.ForwardLaneCount,0,10));
//         CustomEditorUtility.ColorField(roadEditorSettings.BackwardLaneColor,() => CustomEditorUtility.IntSlider(connectionSettings,
//         "Backward Lane Count",(x,v) => x.BackwardLaneCount = v,(x) => x.BackwardLaneCount,0,10));
        
//         CustomEditorUtility.FloatField(connectionSettings,
//         "Median Strip Width",(x,v) => x.MedianStripWidth = v,(x) => x.MedianStripWidth,0);        
//         CustomEditorUtility.FloatField(connectionSettings,
//         "Lane Width",(x,v) => x.LaneWidth = v,(x) => x.LaneWidth,0.00001f);        
//         CustomEditorUtility.FloatField(connectionSettings,
//         "Offset",(x,v) => x.Offset = v,(x) => x.Offset);

//         EditorGUI.EndDisabledGroup();
//         EditorGUI.showMixedValue = false;
//     }
//     private void DrawEditorSettings()
//     {
//         EditorGUILayout.Separator();
//         var check = new EditorGUI.ChangeCheckScope();
//         openEditorSettings = EditorGUILayout.InspectorTitlebar(openEditorSettings, roadEditorSettings);
        
//         if (openEditorSettings)
//         {
//             CreateCachedEditor(roadEditorSettings, null, ref roadEditorSettingsEditor);
//             roadEditorSettingsEditor.OnInspectorGUI();
//         }

//         if(check.changed)
//         {
//             SceneView.RepaintAll();
//             EditorUtility.SetDirty(target);
//         }
        
//     }      

//     private void DrawSelectedObjects()
//     {  
//         EditorGUILayout.Separator();
//         EditorGUILayout.Separator();
        
//         EditorGUILayout.BeginVertical(EditorStyles.helpBox);
//         EditorGUILayout.LabelField(new GUIContent($"Selected Object{(selectedObjects.Count > 1 ? $"s ({selectedObjects.Count})" : "")}",CustomEditorIcons.Settings),EditorStyles.boldLabel);
//         if(selectedObjects[0] as ConnectionBase != null)
//             DrawSelectedConnections();
//         else if(selectedObjects[0] as RoadNode != null)
//             DrawSelectedNodes();
        
//         EditorGUILayout.EndVertical();
//     }
//     private void DrawSelectedConnections()
//     {
//         EditorGUILayout.LabelField(new GUIContent($"Connections:"));
//         ISelectable newObject = null;
//         foreach(var i in selectedObjects.Cast<ConnectionBase>())
//         {
//             EditorGUILayout.BeginHorizontal();

//             var content = new GUIContent("from");
//             float width = EditorStyles.textField.CalcSize(content).x;
//             EditorGUILayout.LabelField(content,GUILayout.Width(width));
            
//             if(GUILayout.Button(new GUIContent(i.nodeA.ToString())))
//             {
//                 newObject = i.nodeA;
//                 break;
//             }     

//             content = new GUIContent("to");
//             width = EditorStyles.textField.CalcSize(content).x;
//             EditorGUILayout.LabelField(content,GUILayout.Width(width));             

//             if(GUILayout.Button(new GUIContent(i.nodeB.ToString())))
//             {
//                 newObject = i.nodeB;
//                 break;
//             }  
            
//             EditorGUILayout.EndHorizontal();
//         }

//         if(newObject != null)
//             SelectObject(newObject);     
//     }     
//     private void DrawSelectedNodes()
//     {
//         EditorGUILayout.LabelField(new GUIContent($"Nodes:"));
//         ISelectable newObject = null;
//         foreach(var node in selectedObjects.Cast<RoadNode>())
//         {
//             EditorGUILayout.LabelField(new GUIContent($"{node.ToString()} , Connections:"));
//             foreach(var i in node.links)
//             {
//                 if(GUILayout.Button(new GUIContent(i.ToString())))
//                 {
//                     newObject = i;
//                     break;
//                 }     
//             }
//             if(newObject != null) break;
//         }
//         if(newObject != null)
//             SelectObject(newObject); 
//     }
    
    
//     #endregion

//     #region Selection
//     public static bool IsSelected(ISelectable obj)
//     {
//         return selectedObjects.Contains(obj);
//     } 
//     private void HandleButtonAction(ISelectable obj)
//     {
//         if(Event.current.control)
//             SelectMultipleObjects(obj);
//         else
//             SelectObject(obj);
//     }
//     private void SelectObject(ISelectable obj)
//     {
//         selectedObjects.Clear();
//         selectedObjects.Add(obj);
//         selectedType = obj.GetType();
//         UpdateSelection();
//         Repaint();
//     }
//     private void SelectMultipleObjects(ISelectable obj)
//     {
//         selectedHandleMode = HandleMode.Free;
//         var newType = obj.GetType();
//         if(newType != selectedType)
//         {
//             selectedObjects.Clear();
//             selectedType = newType;
//         }
//         if(!selectedObjects.Contains(obj))
//             selectedObjects.Add(obj);
//         UpdateSelection();
//         Repaint();
//     }
//     private static void Deselect()
//     {
//         selectedObjects.Clear();
//         selectedType = null;
//         UpdateSelection();
//         EditorUtility.SetDirty(road);
//     }
//     private static void UpdateSelection()
//     {
//         OnSelectionChanged?.Invoke(selectedObjects,selectedType);
//     }
//     #endregion

//     #region Handles
//     private void ChangeHandleMode(HandleMode handleMode)
//     {
//         selectedHandleMode = handleMode;
//     }
//     private void ChangeHandle(RoadNode node,Vector3 newPosition,int index)
//     {
//         RecordAction(road,"Move road point",() =>
//         { 
//             if(node != null)
//             {
//                 node.links[index].SetLocalHandle(node,newPosition);
//                 for(int i = 0; i < node.links.Count; i++)
//                 {
//                     if(i == index) continue;
//                     var connection = node.links[i];
//                     connection.SetLocalHandle(node,CalculateOppositeHandle(newPosition,connection.GetLocalHandle(node)));
//                 }
//             }
//         });
//     }
//     private Vector3 CalculateOppositeHandle(Vector3 changedHandle1,Vector3 currentHandle2)
//     {
//         switch(selectedHandleMode)
//         {
//             case HandleMode.Free:
//                 return currentHandle2;
//             case HandleMode.Mirrored:
//                 return -changedHandle1;
//             case HandleMode.Aligned:
//                 float length = currentHandle2.magnitude;
//                 return -math.normalizesafe(changedHandle1.normalized) * length;
//         }
//         return currentHandle2;
//     }
//     #endregion
    
//     #region Actions
//     public static void ChangePosition(RoadNode roadPoint,Vector3 newPosition)
//     {
//         RecordAction(road,"Move road point",() =>
//         { 
//             if(roadPoint != null)
//                 roadPoint.Position = newPosition;
//         });
//     }
//     private void ChangePosition(Vector3 newPosition)
//     {
//         if(SomethingIsSelected && selectedType == typeof(RoadNode))
//             ChangePosition(selected as RoadNode,newPosition);
//     }
//     private void DeletePoints()
//     {
//         if(SomethingIsSelected && selectedType == typeof(RoadNode))
//         {
//             RecordAction(road,"Delete Points",() =>
//             {
//                 foreach(var selected in selectedObjects)
//                     road.DeletePoint(selected as RoadNode);
//             });
//             Deselect();
//         }
//     } 
//     private void DuplicatePoint(RoadNode roadPoint)
//     {
//         RecordAction(road,"Duplicate Point",() => road.DuplicatePoint(roadPoint));
//     }
//     private void DuplicatePoint()
//     {
//         DuplicatePoint(selected as RoadNode);
//     }
//     private static void RecordAction(RoadElement roadElement,string actionName, Action action)
//     {
//         Undo.RegisterCompleteObjectUndo(roadElement, actionName);
//         action();
//         EditorUtility.SetDirty(roadElement);
//         UpdateSelection();
//     }

//     [Shortcut("TrafficTools/ConnectNodes",typeof(SceneView), KeyCode.Q, ShortcutModifiers.Control)]
//     private static void ConnectNodes()
//     {
//         if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
//             (selectedObjects[0] as RoadNode).ConnectRoad(selectedObjects[1] as RoadNode);
//     }

//     [Shortcut("TrafficTools/DisconnectNodes",typeof(SceneView), KeyCode.W, ShortcutModifiers.Control)]
//     private static void DisconnectNodes()
//     {
//         if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
//         {
//             for (int i = 0; i < selectedObjects.Count; i++)
//                 for (int k = i + 1; k < selectedObjects.Count; k++)
//                     (selectedObjects[i] as RoadNode).RemoveConnectionsWithNode(selectedObjects[k] as RoadNode);
//         }
//     }

//     [Shortcut("TrafficTools/CreateIntersection",typeof(SceneView), KeyCode.E, ShortcutModifiers.Control)]
//     private static void CreateIntersection()
//     {
//         Debug.Log("dzia" + selectedObjects.Count   +" " +(selectedType == typeof(RoadNode)));
//         RecordAction(road,"CreateIntersection", () =>{
//             if(selectedObjects.Count == 1 && selectedType == typeof(RoadNode))
//             {
//                 road.CreateIntersection(selectedObjects[0] as RoadNode);
//                 Deselect();
//             }
//         });
//     }
//     #endregion
// }