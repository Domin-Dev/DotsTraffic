using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

public class RoadEditorController
{
    public static event Action<SelectionController> OnSelectionChanged;
    private static Visibility visibility = Visibility.All;
    public static ConnectionDisplayMode connectionDisplayMode {private set; get; } = ConnectionDisplayMode.Outlines;
    
    public Visibility Visibility { get => visibility; set => visibility = value;}
    public ConnectionDisplayMode ConnectionDisplayMode  { get => connectionDisplayMode; set => connectionDisplayMode = value;}

    public HandleMode selectedHandleMode { private set; get; } = HandleMode.Free;    
    public ISelectable Selected => selectedObjects[0];
    public IReadOnlyList<ISelectable> SelectedObjects => selectedObjects;

    public bool SomethingIsSelected => selectedObjects.Count > 0; 
    public ConnectionSettingsController RoadConnectionSettings => new ConnectionSettingsController(this,road,!ConnectionSettingsAreOverride(out _),road.Settings);
    public RoadSceneGUIController sceneGUIController {private set; get;}
    public IntersectionSettingsController IntersectionSettingsController 
    {
        get
        {
            if(TypeIsSelected<RoadIntersection>())
                return new IntersectionSettingsController(this,road,selectedObjects.Cast<RoadIntersection>().ToArray());
            return null;
        }
    }


    private RoadElement road;
    private Type selectedType;
    private List<ISelectable> selectedObjects = new List<ISelectable>();
    private int dirtyCounter;
    private int transformDirtyCounter;
    
    public RoadEditorController(RoadElement roadElement)
    {
        this.road = roadElement;
        this.sceneGUIController = new RoadSceneGUIController(road,this);

        EditorWindow.windowFocusChanged += FocusChanged;
        Undo.undoRedoPerformed += UpdateSelection;
        UpdateSelection();

        dirtyCounter = EditorUtility.GetDirtyCount(road);
        transformDirtyCounter =  EditorUtility.GetDirtyCount(road.gameObject.transform);
    }    
    ~RoadEditorController()
    {
        EditorWindow.windowFocusChanged -= FocusChanged;
        Undo.undoRedoPerformed -= UpdateSelection;
    }
    
    public void SceneUpdate()
    {
        UpdateDirtyCounter();
        Events();
    }    
    public void InspectorUpdate()
    {
        UpdateDirtyCounter();
    }
    public void ApplyToAllConnections()
    {
        RecordAction(road,"Apply to all connections",road.ApplyToAllConnections);   
    }
    public void RoadChanged()
    {
        Undo.RegisterCompleteObjectUndo(road,"Value Changed");
        EditorUtility.SetDirty(road);
    }
    public void AddPoint()
    {
        RecordAction(road,"Add road point",road.AddPoint);
    }
    public bool TypeIsSelected<T>()
    {
        return SomethingIsSelected && selectedObjects.All(x => x is T); 
    }
    public RoadConnectionController GetRoadConnectionController()
    {
        bool areOverride = ConnectionSettingsAreOverride(out var connections);
        return new RoadConnectionController(this,road,connections,areOverride);
    }
    public void RecordAction(RoadElement roadElement,string actionName, Action action,bool updateSelection = true)
    {
        Undo.RegisterCompleteObjectUndo(roadElement, actionName);
        action();
        EditorUtility.SetDirty(roadElement);
        if(updateSelection) 
            UpdateSelection();
    }
    public void RepaintAll()
    {
        SceneView.RepaintAll();
        EditorUtility.SetDirty(road);
    }
    public bool IsSelected(ISelectable obj)
    {
        return selectedObjects.Contains(obj);
    } 
    public void HandleButtonAction(ISelectable obj)
    {
        if(Event.current.control)
            SelectMultipleObjects(obj);
        else
            SelectObject(obj);
    }
    public void ChangeHandle(RoadNode node,Vector3 newPosition,int index)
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
        },false);
    }    
    public void ChangeHandle(Vector3 newPosition,int index)
    {
        ChangeHandle((RoadNode)Selected,newPosition,index);
    }
    public void ChangePosition(RoadNode roadPoint,Vector3 newPosition)
    {
        RecordAction(road,"Move road point",() =>
        { 
            if(roadPoint != null)
                roadPoint.Position = newPosition;
        });
    }
    public void ChangePosition(Vector3 newPosition)
    {
        if(SomethingIsSelected && selectedType == typeof(RoadNode))
            ChangePosition(Selected as RoadNode,newPosition);
    }
    public void ConnectNodes()
    {
        if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
            RecordAction(road,"Connect Nodes",() => (selectedObjects[0] as RoadNode).ConnectRoad(selectedObjects[1] as RoadNode));  
    }
    public void DisconnectNodes()
    {
        if(selectedType == typeof(RoadNode) && selectedObjects.Count > 1)
        {
            for (int i = 0; i < selectedObjects.Count; i++)
                for (int k = i + 1; k < selectedObjects.Count; k++)
                    (selectedObjects[i] as RoadNode).RemoveConnectionsWithNode(selectedObjects[k] as RoadNode);
        }
    }
    public void CreateIntersection()
    {
        RecordAction(road,"CreateIntersection", () =>{
            if(selectedObjects.Count == 1 && selectedType == typeof(RoadNode))
            {
                road.CreateIntersection(selectedObjects[0] as RoadNode);
                Deselect();
            }
        });
    }
    public void ChangeHandleMode(HandleMode handleMode,bool updateSelection = true)
    {
        selectedHandleMode = handleMode;
        if(updateSelection) UpdateSelection();
    }
    public void DeletePoints()
    {
        if(SomethingIsSelected && selectedType == typeof(RoadNode))
        {
            RecordAction(road,"Delete Points",() =>
            {
                foreach(var selected in selectedObjects)
                    road.DeletePoint(selected as RoadNode);
            });
            Deselect();
        }
    }  
    public void DuplicatePoint()
    {
        DuplicatePoint(Selected as RoadNode);
    }
    public void VisitSelectedObjects(Func<string,string[],int?> drawObject)
    {
        ISelectable newObject = null;
        foreach(var i in selectedObjects)
        {
            int? result = drawObject(i.ToString(),i.GetElements());
            if(result != null)
            {
               newObject = i.GetElement(result.Value);
               if(newObject != null) 
               break;
            }
        }
        if(newObject != null)
            SelectObject(newObject);    
    }


    private void UpdateDirtyCounter()
    {
        int counter = EditorUtility.GetDirtyCount(road);
        int transformCounter = EditorUtility.GetDirtyCount(road.gameObject.transform);

        if(dirtyCounter != counter || transformDirtyCounter != transformCounter)
            sceneGUIController.RebuildGraph();
        dirtyCounter = counter;
        transformDirtyCounter = transformCounter;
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
    private void FocusChanged()
    {
      //  if(EditorWindow.focusedWindow?.GetType().Name != "InspectorWindow" && road != null)
       //     Deselect();       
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
    private void DuplicatePoint(RoadNode roadPoint)
    {
        RecordAction(road,"Duplicate Point",() => road.DuplicatePoint(roadPoint));
    }
    private void SelectObject(ISelectable obj)
    {
        selectedObjects.Clear();
        selectedObjects.Add(obj);
        selectedType = obj.GetType();
        UpdateSelection();
       // Repaint();
        RepaintAll();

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
        if(!selectedObjects.Contains(obj))
            selectedObjects.Add(obj);
        UpdateSelection();
       // Repaint();
       RepaintAll();
    }
    private void Deselect()
    {
        selectedObjects.Clear();
        selectedType = null;
        UpdateSelection();
        EditorUtility.SetDirty(road);
    }
    private void UpdateSelection()
    {
        OnSelectionChanged?.Invoke(new SelectionController(this,selectedObjects));
    }
    private bool ConnectionSettingsAreOverride(out IEnumerable<RoadConnection> connections)
    {
        bool roadConnectionIsSelected = SomethingIsSelected && selectedType == typeof(RoadConnection);
        connections = roadConnectionIsSelected ? selectedObjects.Cast<RoadConnection>() : null;
        return roadConnectionIsSelected ? connections.First().settings != null : false;
    }
}