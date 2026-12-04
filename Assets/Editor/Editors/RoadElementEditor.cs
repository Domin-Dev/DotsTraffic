using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization.Configuration;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

[CustomEditor(typeof(RoadElement))]
public class RoadElementEditor : Editor
{   
    private struct CurvePoints
    {
        public List<Vector3> Points; 
        public CurveType Type;
        public Color Color => roadEditorSettings.GetColor(Type);
        public CurvePoints(List<Vector3> points, CurveType type)
        {
            this.Points = points;
            this.Type = type;
        }

        public static implicit operator CurvePoints((List<Vector3> points, CurveType type) value)
        {
            return new CurvePoints(value.points,value.type);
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
    private Dictionary<ConnectionBase,List<CurvePoints>> graph = new (); 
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
            foreach(var p in i)
            {
                Handles.color = p.Color;
                Handles.DrawAAPolyLine(p.Points.ToArray());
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
        {
            Debug.Log("zmaina");
            RebuildGraph();
        }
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
    private void BuildCurve(Dictionary<ConnectionBase,List<CurvePoints>> prevPoints,ConnectionBase connection)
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
        List<CurvePoints> lanes = new ();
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
                lanes.Add((offsetList,offset.type));
                start += offset.leftOffset;
            }
            start += offset.rightOffset;
        }

        if(prevConnection != null)
        {        
            if(prevPoints.ContainsKey(prevConnection))
            {
                var value = prevPoints[prevConnection];
                for(int i = 0; i < value.Count; i++)
                {
                    var v = value[i];
                    int half = lanes[i].Points.Count / 2;    
                    v.Points.AddRange(lanes[i].Points.GetRange(0,half + 1));
                    BezierUtility.RemoveSelfIntersections(v.Points);
                }
            }
            else
            {
                List<CurvePoints> points = new ();
                foreach(var p in lanes)
                {  
                    int half = p.Points.Count / 2; 
                    points.Add((p.Points.GetRange(0,half),p.Type));
                }
                prevPoints.Add(prevConnection,points);
            }
        }
        else if(nextConnection == null)
        {
            prevPoints.Add(connection,lanes);
            return;
        }

        if(prevPoints.ContainsKey(connection))
        {
            var value = prevPoints[connection];
            if(prevConnection == null)
            {
                for(int i = 0; i < value.Count; i++)
                {
                    var v = value[i];
                    var l = lanes[i];
                    int half = l.Points.Count / 2;    
                    v.Points.InsertRange(0,l.Points);
                    BezierUtility.RemoveSelfIntersections(v.Points);
                }
            }
            else
            {
                for(int i = 0; i < value.Count; i++)
                {
                    var v = value[i];
                    var l = lanes[i];
                    int half = l.Points.Count / 2;    
                    v.Points.InsertRange(0,l.Points.GetRange(half-1,l.Points.Count - half));
                    BezierUtility.RemoveSelfIntersections(v.Points);
                }
            }
        }
        else
        { 
            List<CurvePoints> points = new ();
            
            if(nextConnection == null)
                foreach(var p in lanes)
                {  
                    int half = p.Points.Count / 2; 
                    points.Add((p.Points.GetRange(half,p.Points.Count - half),p.Type));
                }
            else if(prevConnection == null)
            {
                foreach(var p in lanes)
                {  
                    points.Add((p.Points,p.Type));
                }
            }
            else
            {
                foreach(var p in lanes)
                {  
                    int half = p.Points.Count / 2; 
                    points.Add((p.Points.GetRange(half-1,p.Points.Count - half),p.Type));
                }
            }

        
            prevPoints.Add(connection,points);
        }   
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
            Handles.color = roadEditorSettings.ConnectionPointColor;
            Handles.CubeHandleCap(0,worldPoint,Quaternion.identity,size,EventType.Repaint);
        }
        else
        {
            Handles.color = roadEditorSettings.SelectedConnectionPointColor;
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

        EditorGUI.BeginChangeCheck();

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