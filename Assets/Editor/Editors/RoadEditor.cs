using UnityEditor;

[CustomEditor(typeof(RoadElement))]
public class RoadEditor : Editor
{   
    public static RoadEditorSettings RoadEditorSettings;
    public static RoadEditorController editorController;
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
    }
    private void OnDisable()
    {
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
}