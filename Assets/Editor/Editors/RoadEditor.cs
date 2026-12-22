using Onigwrap;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

[CustomEditor(typeof(RoadElement))]
public class RoadEditor : Editor
{   
    public static RoadEditorSettings RoadEditorSettings;
    public static RoadEditorController editorController;
    public static bool isOpen {private set; get;} = false;
    private RoadEditorGUI editorGUI;
    private RoadEditorSceneGUI editorSceneGUI;
    private RoadElement road;

    private void OnEnable()
    {   
        road = (RoadElement)target;
        RoadEditorSettings = RoadEditorSettings.Load();
        editorController = new RoadEditorController(road);
        editorGUI = new RoadEditorGUI(editorController,RoadEditorSettings);
        editorSceneGUI = new RoadEditorSceneGUI(editorController,RoadEditorSettings);
        isOpen = true;
    }
    private void OnDisable()
    {
        isOpen = false;
        editorController = null;
        editorGUI = null;
        editorSceneGUI = null;
    }
    public void OnSceneGUI()
    { 
        if(Selection.count > 1) return;
        editorController.SceneUpdate();
        editorSceneGUI.DrawSceneGUI();
    }

    public override void OnInspectorGUI()
    {     
        serializedObject.Update();
        editorGUI.DrawInspector();         
        serializedObject.ApplyModifiedProperties();
        editorController.InspectorUpdate();
    }



    [Shortcut("TrafficTools/ConnectNodes",typeof(SceneView), KeyCode.Q, ShortcutModifiers.Control)]
    private static void ConnectNodes()
    {
        if(isOpen)
            editorController.ConnectNodes();
    }
    [Shortcut("TrafficTools/DisconnectNodes",typeof(SceneView), KeyCode.W, ShortcutModifiers.Control)]
    private static void DisconnectNodes()
    {
        if(isOpen)
            editorController.DisconnectNodes();
    }
    [Shortcut("TrafficTools/CreateIntersection",typeof(SceneView), KeyCode.E, ShortcutModifiers.Control)]
    private static void CreateIntersection()
    {
        if(isOpen)
            editorController.CreateIntersection();
    }

    [Shortcut("TrafficTools/ChangeHandleModeToFree",typeof(SceneView), KeyCode.Q, ShortcutModifiers.Alt)]
    private static void ChangeHandleModeToFree()
    {
        if(isOpen)
            editorController.ChangeHandleMode(HandleMode.Free);
    }    
    [Shortcut("TrafficTools/ChangeHandleModeToAligned",typeof(SceneView), KeyCode.W, ShortcutModifiers.Alt)]
    private static void ChangeHandleModeToAligned()
    {
        if(isOpen)
            editorController.ChangeHandleMode(HandleMode.Aligned);
    }
   
    [Shortcut("TrafficTools/ChangeHandleModeToMirrored",typeof(SceneView), KeyCode.E, ShortcutModifiers.Alt)]
    private static void ChangeHandleModeToMirrored()
    {
        if(isOpen)
            editorController.ChangeHandleMode(HandleMode.Mirrored);
    }

}