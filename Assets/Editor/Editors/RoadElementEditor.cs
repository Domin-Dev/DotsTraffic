using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.MemoryProfiler;
using UnityEditor.ShortcutManagement;
using UnityEngine;

[CustomEditor(typeof(RoadElement))]
public class RoadElementEditor : Editor
{   
    private class ConnectionPoints
    {

        public List<(List<Vector3> points,CurveType type)> Points = new ();

        public ConnectionPoints(){}
        public ConnectionPoints(ConnectionPoints connection, Func<List<Vector3>,List<Vector3>> selector)
        {
            foreach(var p in connection.Points)
                Points.Add((selector(p.points),p.type));
        }
        public void Add(List<Vector3> points,CurveType type)
        {
            Points.Add((points,type));   
        } 
        public void Connect(ConnectionPoints connection, Action<List<Vector3>,List<Vector3>> connectFromTo, Func<List<Vector3>,List<Vector3>> getRange)
        {      
            if(connection.Points.Count == 0) return; 

            int startIndex = 0;
            int startIndex2 = 0;
            int count = ReadNextType(startIndex,out int next, out CurveType type);
            int count2 = connection.ReadNextType(startIndex2,out int next2, out CurveType type2);
            List<(int index,(List<Vector3> points,CurveType type) value)> toAdd = new ();
            
            int k = 0;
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
                if(type == type2)
                {
                    int diff = count2 - count;

                    Debug.Log(" " + type);

                    if(type == CurveType.ForwardLane)
                    {
                        int min = math.min(count + oneWayValue2,count2 + oneWayValue);
                        for (int i = 0; i < min; i++)
                        {
                            Connect(getRange,connectFromTo,connection.Points[startIndex2 + i - oneWayValue],startIndex + i - oneWayValue2);
                        }    
                        Debug.Log(diff + " klllk " + oneWayValue + " " + oneWayValue2);

                        for (int i = 0; i < diff + oneWayValue - oneWayValue2; i++)
                        {
                           Debug.Log((startIndex2 + min)+ "kk" + startIndex + " " + (startIndex2 + min    + i));
                            var temp = connection.Points[startIndex2 + min + i - oneWayValue];
                            Points.Insert(startIndex,(getRange(temp.points),temp.type));
                        }
                    }
                    else
                    {   
                        for (int i = 1 ; i < math.min(count + oneWayValue2,count2 + oneWayValue) + 1; i++)
                        {
                            Connect(getRange,connectFromTo,connection.Points[startIndex2 + count2 - i + oneWayValue],startIndex + count - i + oneWayValue2);   
                        }

                        for (int i = 0; i < diff + oneWayValue + oneWayValue2; i++)
                        {
                            Debug.Log(i);
                            var temp = connection.Points[startIndex2 + i];
                            Points.Insert(startIndex,(getRange(temp.points),temp.type));
                        }
                    }
                    startIndex = next;
                    startIndex2 = next2;
                    count = ReadNextType(startIndex,out next, out type);
                    count2 = connection.ReadNextType(startIndex2,out next2, out type2);
                }
                else 
                {
                    if(type > type2)
                    {
                        Debug.Log("ne");
                        for (int i = 0; i < count2; i++)
                            toAdd.Add((startIndex,connection.Points[startIndex2 + i]));
                        startIndex2 = next2;
                        count2 = connection.ReadNextType(startIndex2,out next2, out type2);
                    } 
                    else      
                    {
                        startIndex = next;
                        count = ReadNextType(startIndex,out next, out type);
                        if(startIndex < 0)
                        {
                            for (int i = startIndex2; i < connection.Points.Count; i++)
                            {
                                var temp = connection.Points[i];
                                Points.Add((getRange(temp.points),temp.type));
                            }
                            break;
                        }
                    }
                }
                k++;
                if(k > 50)
                {
                    Debug.Log(startIndex + " kk "+ startIndex2 + " " + type + "  " + type2);
                    Debug.Log("k poand 50");
                    break;
                }
            }

            foreach(var item in toAdd)
                Points.Insert(item.index,(getRange(item.value.points),item.value.type));
        }
        private void Connect(Func<List<Vector3>,List<Vector3>> getRange,Action<List<Vector3>,List<Vector3>> connectFromTo,(List<Vector3> points,CurveType type) from,int indexTo)
        {
            var to = Points[indexTo];
            if(to.type != from.type && to.type == CurveType.MedianStrip)
            {
                to.type = from.type;
                Points[indexTo] = to;
            }
            connectFromTo(getRange(from.points),to.points);    
        }
        private int ReadNextType(int startIndex,out int nextStartIndex,out CurveType type)
        {
            nextStartIndex = -1;
            if(startIndex < 0 || startIndex >= Points.Count) 
            {
                type = default;
                return -1;
            }
            type = Points[startIndex].type;    
            int counter = 1;

            for(int i = startIndex + 1; i < Points.Count; i++)
            {
                if(type != Points[i].type)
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
            if(Points.Count == 0) return false;
            var type = Points[0].type;
            for(int i = 1; i < Points.Count; i++)
                if(type != Points[i].type) return false;
            return true;
        }
    }

    #region Events
    public static event Action<List<ISelectable>,Type> OnSelectionChanged;
    public static event Action<RoadElement> OnTargetChanged;
    #endregion

    #region Shows
    private static bool showPositionHandle = true;
    private static bool showConnectionHandles = true;
    private static bool showNodeHandles = true;
    #endregion

    #region Selected
    public static HandleMode selectedHandleMode { private set; get; } = HandleMode.Free;    
    private static ISelectable selected => selectedObjects[0];
    private static List<ISelectable> selectedObjects = new List<ISelectable>();
    private static Type selectedType;
    private static bool IsSelected => selectedObjects.Count > 0; 

    private static RoadElement road;
    #endregion
 
    #region EditorSettings
    private static bool openEditorSettings = false;
    private static Editor roadEditorSettingsEditor;
    public static RoadEditorSettings roadEditorSettings;
    #endregion

    #region Graph
    private Dictionary<ConnectionBase,ConnectionPoints> graph = new (); 
    private int dirtyCounter;
    private int transformDirtyCounter;

    #endregion
    private void OnEnable()
    {   
        road = (RoadElement)target;
        OnTargetChanged?.Invoke(road);
        roadEditorSettings = RoadEditorSettings.Load();

        EditorWindow.windowFocusChanged += FocusChanged;

        RoadPointTools.OnChangePosition += ChangePosition;
        RoadPointTools.OnChangeHandlePosition += ChangeHandle;
        RoadPointTools.OnChangeHandleMode += ChangeHandleMode; 

        RoadPointTools.OnClickDeleteButton += DeletePoints;
        RoadPointTools.OnClickDuplicateButton += DuplicatePoint;
        RoadPointTools.OnClickConnectButton += ConnectNodes;
        RoadPointTools.OnClickDisconnectButton += DisconnectNodes;

        Undo.undoRedoPerformed += UpdateSelection;

        dirtyCounter = EditorUtility.GetDirtyCount(target);
        transformDirtyCounter =  EditorUtility.GetDirtyCount(target.GameObject().transform);
        RebuildGraph();
    }
    private void OnDisable()
    {
        EditorWindow.windowFocusChanged -= FocusChanged;

        RoadPointTools.OnChangePosition -= ChangePosition;
        RoadPointTools.OnChangeHandlePosition -= ChangeHandle;
        RoadPointTools.OnChangeHandleMode -= ChangeHandleMode;

        RoadPointTools.OnClickDeleteButton -= DeletePoints;
        RoadPointTools.OnClickDuplicateButton -= DuplicatePoint;
        RoadPointTools.OnClickConnectButton -= ConnectNodes;
        RoadPointTools.OnClickDisconnectButton -= DisconnectNodes;

        Undo.undoRedoPerformed -= UpdateSelection;

        graph.Clear();
    }
    
    #region Scene GUI
    public void OnSceneGUI()
    { 
        if(Selection.count > 1) return;
        UpdateDirtyCounter();
        Events();

        Tools.hidden = !showPositionHandle;
        foreach(var i in graph.Values)
            foreach(var p in i.Points)
            {
                Handles.color = roadEditorSettings.GetColor(p.type);
                Handles.DrawAAPolyLine(p.points.ToArray());
            }

        if(showConnectionHandles)
            road.rootNode.VisitEdges((ConnectionBase connection) => { DrawConnectionHandlers(connection);});

        if(showNodeHandles) 
            road.rootNode.VisitNodes((RoadNode node) => {DrawNodeHandles(node);});
    }
    private void UpdateDirtyCounter()
    {
        int counter = EditorUtility.GetDirtyCount(target);
        int transformCounter = EditorUtility.GetDirtyCount(target.GameObject().transform);
        if(dirtyCounter != counter || transformDirtyCounter != transformCounter)
            RebuildGraph();
        dirtyCounter = counter;
        transformDirtyCounter = transformCounter;
    }
    private void FocusChanged()
    {
        if(EditorWindow.focusedWindow?.GetType().Name != "InspectorWindow")
            Deselect();       
    }
    private void Events()
    {
        Event e = Event.current;
        if(e != null && e.type == EventType.ExecuteCommand)
        {
            switch(e.commandName)
            {
                case "Cut":
                case "SoftDelete" : 
                    DeletePoints();
                    e.Use();
                    break;
                case "Paste":
                case "Duplicate" :
                    DuplicatePoint();
                    e.Use();
                    break;
            }
        }
    }
    private void BuildCurve(Dictionary<ConnectionBase,ConnectionPoints> prevPoints,ConnectionBase connection)
    {
        var node = connection.nodeA;
        var second = connection.nodeB;
        var prevConnection =  node.links.Count > 1 ? node.GetNextConnection(connection) : null;
        var nextConnection =  second.links.Count > 1 ? second.GetNextConnection(connection) : null;

        Vector3 startPoint = road.transform.TransformPoint(node.Position);
        Vector3 endPoint = road.transform.TransformPoint(second.Position);
        Vector3 startHandler = road.transform.TransformPoint(connection.GetWorldHandle(node));
        Vector3 endHandler = road.transform.TransformPoint(connection.GetWorldHandle(second));
        Vector3? prevStartHandler = prevConnection != null ? road.transform.TransformPoint(prevConnection.GetWorldHandle(node)) : null;
        Vector3? nextEndHandler = nextConnection != null ? road.transform.TransformPoint(nextConnection.GetWorldHandle(second)) : null;
        
        var roadConnection = connection as RoadConnection;
        if(roadConnection == null) return;
        ConnectionPoints connectionPoints = new ConnectionPoints();
        var settings = roadConnection.DefaultSettings ? road.settings : roadConnection.settings;
        if(settings == null) return;
        var offsets = settings.GetOffsets();
        float start = settings.StartOffset;
        foreach(var offset in offsets)
        {
            for(int i = 0; i < offset.count; i++)
            {
                var offsetList = BezierUtility.GetOffsetBezier(startPoint, startHandler, endHandler, endPoint,prevStartHandler,nextEndHandler,start, 20);
                BezierUtility.RemoveSelfIntersections(offsetList);
                connectionPoints.Add(offsetList,offset.type);
                start += offset.leftOffset;
            }
            start += offset.rightOffset;
        }

        if(prevConnection != null)
        {        
            if(prevPoints.ContainsKey(prevConnection))
            {
                prevPoints[prevConnection].Connect(connectionPoints,(from,to) =>
                {
                    to.AddRange(from);
                    BezierUtility.RemoveSelfIntersections(to);
                },(x) =>
                {
                    int half = x.Count / 2; 
                    return x.GetRange(0,half + 1);
                });
            }
            else
            {
                // prevPoints.Add(prevConnection,new ConnectionPoints(connectionPoints,(points) =>
                // {
                //     int half = points.Count / 2; 
                //     return points.GetRange(0,half);
                // }));
            }
        }
        else if(nextConnection == null)
        {
           // prevPoints.Add(connection,connectionPoints);
            return;
        }

        // if(prevPoints.ContainsKey(connection))
        // {
        //     var value = prevPoints[connection];
        //     if(prevConnection == null)
        //     {
        //         for(int i = 0; i < value.Count; i++)
        //         {
        //             var v = value[i];
        //             var l = lanes[i];
        //             int half = l.Points.Count / 2;    
        //             v.Points.InsertRange(0,l.Points);
        //             BezierUtility.RemoveSelfIntersections(v.Points);
        //         }
        //     }
        //     else
        //     {
        //         for(int i = 0; i < value.Count; i++)
        //         {
        //             var v = value[i];
        //             var l = lanes[i];
        //             int half = l.Points.Count / 2;    
        //             v.Points.InsertRange(0,l.Points.GetRange(half-1,l.Points.Count - half));
        //             BezierUtility.RemoveSelfIntersections(v.Points);
        //         }
        //     }
        // }
        // else
     //   { 
        //    List<ConnectionPoints> points = new ();
            
            // if(nextConnection == null)
            //     foreach(var p in lanes)
            //     {  
            //         int half = p.Points.Count / 2; 
            //         points.Add((p.Points.GetRange(half,p.Points.Count - half),p.Type));
            //     }
            // else if(prevConnection == null)
            // {
            //     foreach(var p in lanes)
            //     {  
            //         points.Add((p.Points,p.Type));
            //     }
            // }
            // else
            // {
            // {
            //     foreach(var p in lanes)
            //     {  
            //         int half = p.Points.Count / 2; 
            //         points.Add((p.Points.GetRange(half-1,p.Points.Count - half),p.Type));
            //     }
            // }

            prevPoints.Add(connection,new ConnectionPoints(connectionPoints,(points) =>
            {
                int half = points.Count / 2; 
                return points.GetRange(half-1,points.Count - half);
            }));
        
           // prevPoints.Add(connection,points);
        //}   
    }
    private void DrawNodeHandles(RoadNode roadPoint)
    {    
        Vector3 worldPoint = road.transform.TransformPoint(roadPoint.Position);
        float size = HandleUtility.GetHandleSize(worldPoint) * roadEditorSettings.RoadPointSize;

        if(selectedObjects.Contains(roadPoint))
        {
            Handles.color = roadEditorSettings.SelectedRoadPointColor;
            Handles.SphereHandleCap(0,worldPoint,Quaternion.identity,size,EventType.Repaint);
    
            EditorGUI.BeginChangeCheck();
            Vector3 newWorldPoint = road.transform.InverseTransformPoint(Handles.PositionHandle(worldPoint,Quaternion.identity)); 
            if (EditorGUI.EndChangeCheck()) ChangePosition(roadPoint,newWorldPoint);

            int index = 0;      
            foreach(ConnectionBase connection in roadPoint.links)
            {
                Vector3 handlePosition = road.transform.TransformPoint(roadPoint.Position + connection.GetLocalHandle(roadPoint));                
                Handles.color = roadEditorSettings.NextHandleColor(index);
                Handles.SphereHandleCap(0,handlePosition,Quaternion.identity,size * roadEditorSettings.handleSizeRelativeToRoadPoint,EventType.Repaint);
                Handles.DrawLine(worldPoint,handlePosition,5f);      
                
                EditorGUI.BeginChangeCheck();
                Vector3 newHandle = road.transform.InverseTransformPoint(Handles.PositionHandle(handlePosition,Quaternion.identity)); 
                if(EditorGUI.EndChangeCheck())
                    ChangeHandle(roadPoint,newHandle-newWorldPoint,index);         
                index++;
            }
        }
        else
        {
            Handles.color = roadEditorSettings.RoadPointColor;
            if (Handles.Button(worldPoint, Quaternion.identity, size,size, Handles.SphereHandleCap))
            {
                if(Event.current.control)
                    SelectMultipleObjects(roadPoint);
                else
                    SelectObject(roadPoint);
            }
        }
    }
    private void DrawConnectionHandlers(ConnectionBase connectionBase)
    {
        Vector3 worldPoint = connectionBase.Bezier(road,0.5f);
        float size = HandleUtility.GetHandleSize(worldPoint) * roadEditorSettings.ConnectionPointSize;


        if(selectedObjects.Contains(connectionBase))
        {
            Handles.color = roadEditorSettings.SelectedConnectionPointColor;
            Handles.CubeHandleCap(0,worldPoint,Quaternion.identity,size,EventType.Repaint);
        }
        else
        {
            var temp = connectionBase as RoadConnection;
            Handles.color = (temp != null && !temp.DefaultSettings) ? 
                roadEditorSettings.OverrideConnectionPointColor : 
                roadEditorSettings.ConnectionPointColor;
            if (Handles.Button(worldPoint, Quaternion.identity, size,size, Handles.CubeHandleCap))
            {
                if(Event.current.control)
                    SelectMultipleObjects(connectionBase);
                else
                    SelectObject(connectionBase);
            }
        }
        
    }
    private void RebuildGraph()
    {
        graph.Clear();
        road.rootNode.VisitEdges((ConnectionBase connection) => {BuildCurve(graph,connection); });
    }
    #endregion

    #region Inspector GUI
    public override void OnInspectorGUI()
    {      
        RoadElement road = (RoadElement)target;
        DrawEditorOptions();
        DrawProperties();

        if (CustomEditorUtility.SingleLineButton("Add Point",CustomEditorIcons.Add))
            RecordAction(road,"Add road point",road.AddPoint);
        DrawEditorSettings();

        UpdateDirtyCounter();
    }
    private void DrawProperties()
    {
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        DrawProperties("Road Element",road.settings);
        if(CustomEditorUtility.SingleLineButton("Apply to all connections",CustomEditorIcons.ProjectToSurface))
            RecordAction(road,"Apply to all connections",road.ApplyToAllConnections);
        EditorGUILayout.EndVertical();

        DrawConnectionSettings();

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RegisterCompleteObjectUndo(road,"Value Changed");
            EditorUtility.SetDirty(target);
        }

        serializedObject.ApplyModifiedProperties();
    }
    private void DrawConnectionSettings()
    {
        if(IsSelected && selectedType == typeof(RoadConnection))
        {
            EditorGUILayout.Separator();
            EditorGUILayout.Separator();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            var connections = selectedObjects.Cast<RoadConnection>();
            bool isNull = connections.First().settings == null;
            bool mixedValue = connections.Any(x => (x.settings == null) != isNull);
            EditorGUI.showMixedValue = mixedValue;

            EditorGUI.BeginChangeCheck();
            bool toggle = EditorGUILayout.ToggleLeft(new GUIContent("Override Road Element Settings"),!isNull);
            if(EditorGUI.EndChangeCheck())
            {
                if(toggle && !mixedValue)
                {
                    foreach(var item in connections)
                        if(item.settings == null) item.settings = new RoadConnectionSettings(road.settings);
                }
                else
                {
                    foreach(var item in connections)
                        item.settings = null;
                }
                EditorUtility.SetDirty(target);
            }

            EditorGUI.showMixedValue = false;
            DrawProperties("Selected Connection",connections.Where(x => x.settings != null).Select(x => x.settings).ToArray());
            EditorGUILayout.EndVertical();
        }
    }
    private void DrawProperties(string labelField,params RoadConnectionSettings[] connectionSettings)
    {
        EditorGUILayout.LabelField(labelField,EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();

        if(connectionSettings == null || connectionSettings.Length == 0)
        {
            EditorGUI.BeginDisabledGroup(true);
            connectionSettings = new []{road.settings};
        }

        if (CustomEditorUtility.SingleLineButton("One-way",CustomEditorIcons.UpArrow))
            RecordAction(road,"One-way",() => { foreach (var item in connectionSettings)item.ChangeToOneWayRoad();});
        
        if (CustomEditorUtility.SingleLineButton("Change Direction",CustomEditorIcons.ChangeDirection))
            RecordAction(road,"Change Direction",() => { foreach (var item in connectionSettings)item.ChangeDirection();});

     //   if (CustomEditorUtility.SingleLineButton("Project to Surface",CustomEditorIcons.ProjectToSurface))
       //     RecordAction(road,"Project to Surface",road.ProjectToSurface);
       
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(EditorGUIUtility.singleLineHeight);



        CustomEditorUtility.IntSlider(connectionSettings,
        "Forward Lane Count",(x,v) => x.ForwardLaneCount = v,(x) => x.ForwardLaneCount,0,10);
        CustomEditorUtility.IntSlider(connectionSettings,
        "Backward Lane Count",(x,v) => x.BackwardLaneCount = v,(x) => x.BackwardLaneCount,0,10);
        
        CustomEditorUtility.FloatField(connectionSettings,
        "Median Strip Width",(x,v) => x.MedianStripWidth = v,(x) => x.MedianStripWidth,0);        
        CustomEditorUtility.FloatField(connectionSettings,
        "Lane Width",(x,v) => x.LaneWidth = v,(x) => x.LaneWidth,0.00001f);

        EditorGUI.EndDisabledGroup();
        EditorGUI.showMixedValue = false;
    }
    private void DrawEditorSettings()
    {
        EditorGUILayout.Separator();
        var check = new EditorGUI.ChangeCheckScope();
        openEditorSettings = EditorGUILayout.InspectorTitlebar(openEditorSettings, roadEditorSettings);
        
        if (openEditorSettings)
        {
            CreateCachedEditor(roadEditorSettings, null, ref roadEditorSettingsEditor);
            roadEditorSettingsEditor.OnInspectorGUI();
        }

        if(check.changed)
        {
            SceneView.RepaintAll();
            EditorUtility.SetDirty(target);
        }
        
    }      
    private void DrawEditorOptions()
    {
        EditorGUILayout.BeginHorizontal();
        GUIStyle toggleButton = new GUIStyle(GUI.skin.button);

        EditorGUI.BeginChangeCheck();
        showPositionHandle = GUILayout.Toggle(showPositionHandle,"Show Position Handle",toggleButton);
        showConnectionHandles = GUILayout.Toggle(showConnectionHandles,"Show Connection Handles",toggleButton);
        showNodeHandles = GUILayout.Toggle(showNodeHandles,"Show Node Handles",toggleButton);
        if(EditorGUI.EndChangeCheck())
            SceneView.RepaintAll();

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Separator();
    }
    #endregion

    #region Selection
    private void SelectObject(ISelectable obj)
    {
        selectedObjects.Clear();
        selectedObjects.Add(obj);
        selectedType = obj.GetType();
        UpdateSelection();
        Repaint();
    }
    private void SelectMultipleObjects(ISelectable obj)
    {
        selectedHandleMode = HandleMode.Free;
        var newType = obj.GetType();
        if(newType != selectedType)
        {
            selectedObjects.Clear();
            selectedType = newType;
        }
        selectedObjects.Add(obj);
        UpdateSelection();
        Repaint();
    }
    private void Deselect()
    {
        selectedObjects.Clear();
        selectedType = null;
        UpdateSelection();
        EditorUtility.SetDirty(target);
    }
    private void UpdateSelection()
    {
        OnSelectionChanged?.Invoke(selectedObjects,selectedType);
    }
    #endregion

    #region Handles
    private void ChangeHandleMode(HandleMode handleMode)
    {
        selectedHandleMode = handleMode;
    }
    private void ChangeHandle(RoadNode node,Vector3 newPosition,int index)
    {
        RecordAction(road,"Move road point",() =>
        { 
            if(node != null)
            {
                node.links[index].SetLocalHandle(node,newPosition);
                for(int i = 0; i < node.links.Count; i++)
                {
                    if(i == index) continue;
                    var connection = node.links[i];
                    connection.SetLocalHandle(node,CalculateOppositeHandle(newPosition,connection.GetLocalHandle(node)));
                }
            }
        });
    }
    private Vector3 CalculateOppositeHandle(Vector3 changedHandle1,Vector3 currentHandle2)
    {
        switch(selectedHandleMode)
        {
            case HandleMode.Free:
                return currentHandle2;
            case HandleMode.Mirrored:
                return -changedHandle1;
            case HandleMode.Aligned:
                float length = currentHandle2.magnitude;
                return -math.normalizesafe(changedHandle1.normalized) * length;
        }
        return currentHandle2;
    }
    #endregion
    
    #region Actions
    private void ChangePosition(RoadNode roadPoint,Vector3 newPosition)
    {
        RecordAction(road,"Move road point",() =>
        { 
            if(roadPoint != null)
                roadPoint.Position = newPosition;
        });
    }
    private void ChangePosition(Vector3 newPosition)
    {
        if(IsSelected && selectedType == typeof(RoadNode))
            ChangePosition(selected as RoadNode,newPosition);
    }
    private void DeletePoints()
    {
        if(IsSelected && selectedType == typeof(RoadNode))
        {
            RecordAction(road,"Delete Points",() =>
            {
                foreach(var selected in selectedObjects)
                    road.DeletePoint(selected as RoadNode);
            });
            Deselect();
        }
    } 
    private void DuplicatePoint(RoadNode roadPoint)
    {
        RecordAction(road,"Duplicate Point",() => road.DuplicatePoint(roadPoint));
    }
    private void DuplicatePoint()
    {
        DuplicatePoint(selected as RoadNode);
    }
    private void RecordAction(RoadElement roadElement,string actionName, Action action)
    {
        Undo.RegisterCompleteObjectUndo(roadElement, actionName);
        action();
        EditorUtility.SetDirty(roadElement);
        UpdateSelection();
    }

    [Shortcut("TrafficTools/ConnectNodes",typeof(SceneView), KeyCode.Q, ShortcutModifiers.Control)]
    private static void ConnectNodes()
    {
        if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
            (selectedObjects[0] as RoadNode).ConnectRoad(selectedObjects[1] as RoadNode);
    }

    [Shortcut("TrafficTools/DisconnectNodes",typeof(SceneView), KeyCode.W, ShortcutModifiers.Control)]
    private static void DisconnectNodes()
    {
        if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
        {
            for (int i = 0; i < selectedObjects.Count; i++)
                for (int k = i + 1; k < selectedObjects.Count; k++)
                    (selectedObjects[i] as RoadNode).RemoveConnectionsWithNode(selectedObjects[k] as RoadNode);
        }
    }

    [Shortcut("TrafficTools/CreateIntersection",typeof(SceneView), KeyCode.E, ShortcutModifiers.Control)]
    private static void CreateIntersection()
    {
        if(selectedObjects.Count == 1 && selectedType == typeof(RoadNode))
            road.CreateIntersection(selectedObjects[0] as RoadNode);
    }
    #endregion
}