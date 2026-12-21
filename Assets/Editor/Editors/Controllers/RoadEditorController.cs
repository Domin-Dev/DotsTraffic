using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;


public class RoadEditorController
{
    public static event Action<List<ISelectable>,Type> OnSelectionChanged;
    public static event Action<RoadElement> OnTargetChanged;
    
    public Visibility Visibility = Visibility.All;
    public HandleMode selectedHandleMode { private set; get; } = HandleMode.Free;    
    public ISelectable Selected => selectedObjects[0];
    public IReadOnlyList<ISelectable> SelectedObjects => selectedObjects;
    public Type SelectedType {private set; get;}
    public bool SomethingIsSelected => selectedObjects.Count > 0; 
    public ConnectionSettingsController RoadElementConnectionSettings => new ConnectionSettingsController(this,road,!ConnectionSettingsAreOverride(out _),road.settings);
    public RoadSceneGUIController sceneGUIController {private set; get;}

    private RoadElement road;
    private List<ISelectable> selectedObjects = new List<ISelectable>();
    private int dirtyCounter;
    private int transformDirtyCounter;
    

    public RoadEditorController(RoadElement roadElement)
    {
        this.road = roadElement;
        this.sceneGUIController = new RoadSceneGUIController(road,this);

        EditorWindow.windowFocusChanged += FocusChanged;
        Undo.undoRedoPerformed += UpdateSelection;
        OnTargetChanged?.Invoke(road);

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
    public bool TypeIsSelected<T>() => SelectedType is T; 
    public RoadConnectionController GetRoadConnectionController()
    {
        bool areOverride = ConnectionSettingsAreOverride(out var connections);
        return new RoadConnectionController(this,road,connections,areOverride);
    }
    public void RecordAction(RoadElement roadElement,string actionName, Action action)
    {
        Undo.RegisterCompleteObjectUndo(roadElement, actionName);
        action();
        EditorUtility.SetDirty(roadElement);
        UpdateSelection();
    }
    public void RepaintAll()
    {
        SceneView.RepaintAll();
        EditorUtility.SetDirty(road);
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
    
    
    
    public bool IsSelected(ISelectable obj)
    {
        return selectedObjects.Contains(obj);
    } 
    private void HandleButtonAction(ISelectable obj)
    {
        if(Event.current.control)
            SelectMultipleObjects(obj);
        else
            SelectObject(obj);
    }
    private void SelectObject(ISelectable obj)
    {
        selectedObjects.Clear();
        selectedObjects.Add(obj);
        SelectedType = obj.GetType();
        UpdateSelection();
       // Repaint();
       RepaintAll();
    }
    private void SelectMultipleObjects(ISelectable obj)
    {
        selectedHandleMode = HandleMode.Free;
        var newType = obj.GetType();
        if(newType != SelectedType)
        {
            selectedObjects.Clear();
            SelectedType = newType;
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
        SelectedType = null;
        UpdateSelection();
        EditorUtility.SetDirty(road);
    }

    
    private void Events()
    {
        // Event e = Event.current;
        // if(e != null && e.type == EventType.ExecuteCommand)
        // {
        //     switch(e.commandName)
        //     {
        //         case "Cut":
        //         case "SoftDelete" : 
        //             DeletePoints();
        //             e.Use();
        //             break;
        //         case "Paste":
        //         case "Duplicate" :
        //             DuplicatePoint();
        //             e.Use();
        //             break;
        //     }
        // }
    }

    private void FocusChanged()
    {
        if(EditorWindow.focusedWindow?.GetType().Name != "InspectorWindow")
            Deselect();       
    }
    







    private void UpdateSelection()
    {
        OnSelectionChanged?.Invoke(selectedObjects,SelectedType);
    }
    private bool ConnectionSettingsAreOverride(out IEnumerable<RoadConnection> connections)
    {
        bool roadConnectionIsSelected = SomethingIsSelected && SelectedType == typeof(RoadConnection);
        connections = roadConnectionIsSelected ? selectedObjects.Cast<RoadConnection>() : null;
        return roadConnectionIsSelected ? connections.First().settings != null : false;
    }
}