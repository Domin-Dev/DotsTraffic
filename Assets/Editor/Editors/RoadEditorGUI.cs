
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class RoadEditorGUI
{
    private RoadEditorController controller;
    private bool openEditorSettings = false;
    private Editor roadEditorSettingsEditor;
    private RoadEditorSettings roadEditorSettings;

    public RoadEditorGUI(RoadEditorController controller,RoadEditorSettings roadEditorSettings)
    {
        this.controller = controller;
        this.roadEditorSettings = roadEditorSettings;
    }
    public void DrawInspector()
    {      
        DrawDisplaySettings();
        DrawProperties();     
        EditorGUILayout.Separator();
        EditorGUILayout.Separator();

        if(CustomEditorGUIUtility.SingleLineButton("Add Point",CustomEditorIcons.Add))
            controller.AddPoint();          
        DrawEditorSettings();
    }

    private void DrawVisibilitySettings()
    {
        float width = EditorGUIUtility.currentViewWidth / 3f;
        width -= GUI.skin.button.margin.horizontal * 2;
       
        EditorGUILayout.LabelField("Visibility");
        EditorGUI.BeginChangeCheck(); 
        EditorGUILayout.BeginHorizontal();
        var visibility = controller.Visibility;
        VisibilityToggle(ref visibility,Visibility.PositionHandle,"Position Handle",width);
        VisibilityToggle(ref visibility,Visibility.ConnectionHandles,"Connection Handles",width);
        VisibilityToggle(ref visibility,Visibility.NodeHandles,"Node Handles",width);
        EditorGUILayout.EndHorizontal();
       
        EditorGUILayout.BeginHorizontal();
        VisibilityToggle(ref visibility,Visibility.DirectionArrows,"Direction Arrows",width);
        VisibilityToggle(ref visibility,Visibility.Connections,"Connections",width);
        VisibilityToggle(ref visibility,Visibility.IntersectionHandles,"Intersection Handles",width);
        EditorGUILayout.EndHorizontal();

        if(EditorGUI.EndChangeCheck())
        {
            controller.Visibility = visibility;
            SceneView.RepaintAll();
        }
    }
    private void DrawConnectionDisplaySettings()
    {
        EditorGUILayout.LabelField("Connection Display Mode");
        EditorGUI.BeginChangeCheck();
        int connectionDisplayMode = GUILayout.Toolbar((int)controller.ConnectionDisplayMode,Enum.GetNames(typeof(ConnectionDisplayMode)));
        if(EditorGUI.EndChangeCheck())
        {
            controller.ConnectionDisplayMode = (ConnectionDisplayMode)connectionDisplayMode;
            controller.sceneGUIController.RebuildGraph();
            SceneView.RepaintAll();
        }
    }
    private void VisibilityToggle(ref Visibility flags,Visibility theFlag,string text,float width)
    {
        bool hasFlag = flags.HasFlag(theFlag);
        if(hasFlag != GUILayout.Toggle(hasFlag,text,GUI.skin.button,GUILayout.Width(width)))
            flags ^= theFlag;
    }
    private void DrawDisplaySettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(new GUIContent("Display Settings",CustomEditorIcons.Visibility),EditorStyles.boldLabel);

        DrawConnectionDisplaySettings();
        DrawVisibilitySettings();

        EditorGUILayout.EndVertical();
        EditorGUILayout.Separator();
    }
    private void DrawProperties()
    {
        EditorGUI.BeginChangeCheck();

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        DrawProperties("Road Element",controller.RoadConnectionSettings);
        if(CustomEditorGUIUtility.SingleLineButton("Apply to all connections",CustomEditorIcons.ProjectToSurface))
            controller.ApplyToAllConnections();        
        EditorGUILayout.EndVertical();
          
       if(controller.SomethingIsSelected)
           DrawSelectedObjects();
        
        if (EditorGUI.EndChangeCheck())
            controller.RoadChanged();
    }    
    private void DrawSelectedObjects()
    {  
        if(controller.TypeIsSelected<RoadConnection>())
            DrawConnectionSettings();
        else if(controller.TypeIsSelected<RoadIntersection>())
            DrawIntersectionSettings(controller.IntersectionSettingsController);

        EditorGUILayout.Separator();
        EditorGUILayout.Separator();
        
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(new GUIContent($"Selected Object{(controller.SelectedObjects.Count > 1 ? $"s ({controller.SelectedObjects.Count})" : "")}",CustomEditorIcons.Settings),EditorStyles.boldLabel);
     
        if(controller.TypeIsSelected<ConnectionBase>())
            DrawSelectedConnections();
        else if(controller.TypeIsSelected<RoadNode>())
            DrawSelectedNodes();
        else if(controller.TypeIsSelected<RoadIntersection>())
            DrawSelectedIntersections();

        EditorGUILayout.EndVertical();
    }
    private void DrawIntersectionSettings(IntersectionSettingsController settingsController)
    {
        EditorGUILayout.Separator();
        EditorGUILayout.Separator();

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(new GUIContent("Intersection Settings",CustomEditorIcons.Settings),EditorStyles.boldLabel);
        
        EditorGUI.BeginChangeCheck();
        bool mixedValue = CustomEditorGUIUtility.MixedValue(settingsController.GetIntersectionType(),out var result);
        var newValue = GUILayout.Toolbar(mixedValue ? 3 : (int)result,Enum.GetNames(typeof(IntersectionType)));
        if(EditorGUI.EndChangeCheck())
        {
            settingsController.SetIntersectionType((IntersectionType)newValue);
            
        }

        if(mixedValue)
        {
            EditorGUILayout.Separator();
            EditorGUILayout.LabelField("-");
            EditorGUILayout.Separator();
        }


        EditorGUILayout.EndVertical();
    }




    private void DrawProperties(string labelField,ConnectionSettingsController settingsController)
    {    
        if(settingsController.AreOverride)
            CustomEditorGUIUtility.ColorField(Color.green,() => 
            EditorGUILayout.LabelField(new GUIContent(labelField,CustomEditorIcons.Settings),EditorStyles.boldLabel));
        else
            EditorGUILayout.LabelField(new GUIContent(labelField,CustomEditorIcons.Settings),EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();

        if(settingsController.IsEmpty)
            EditorGUI.BeginDisabledGroup(true);

        if (CustomEditorGUIUtility.SingleLineButton("One-way",CustomEditorIcons.UpArrow))
            settingsController.ChangeToOneWayRoad();
        
        if (CustomEditorGUIUtility.SingleLineButton("Change Direction",CustomEditorIcons.ChangeDirection))
           settingsController.ChangeDirection();

        if(CustomEditorGUIUtility.SingleLineButton("Reset",CustomEditorIcons.Delete))
           settingsController.Reset();

     //   if (CustomEditorUtility.SingleLineButton("Project to Surface",CustomEditorIcons.ProjectToSurface))
       //     RecordAction(road,"Project to Surface",road.ProjectToSurface);
       
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(EditorGUIUtility.singleLineHeight);

       CustomEditorGUIUtility.ColorField(roadEditorSettings.ForwardLaneColor,() => CustomEditorGUIUtility.IntSlider(settingsController.GetForwardLaneCount(),
        "Forward Lane Count",settingsController.SetForwardLaneCount,0,10));    
        
        CustomEditorGUIUtility.ColorField(roadEditorSettings.BackwardLaneColor,() => CustomEditorGUIUtility.IntSlider(settingsController.GetBackwardLaneCount(),
        "Backward Lane Count",settingsController.SetBackwardLaneCount,0,10));
        

        CustomEditorGUIUtility.FloatField(settingsController.GetMedianStripWidth(),
        "Median Strip Width",settingsController.SetMedianStripWidth,0);     
        CustomEditorGUIUtility.FloatField(settingsController.GetLaneWidth(),
        "Lane Width",settingsController.SetLaneWidth,0.00001f);     
        CustomEditorGUIUtility.FloatField(settingsController.GetOffset(),
        "Offset",settingsController.SetOffset);      

        if(settingsController.IsEmpty)
            EditorGUI.EndDisabledGroup();

        EditorGUI.showMixedValue = false;
    }
    private void DrawConnectionSettings()
    {
        EditorGUILayout.Separator();
        EditorGUILayout.Separator();
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        var connectionController = controller.GetRoadConnectionController();
        bool mixedValue = connectionController.HaveMixedValue;
        EditorGUI.showMixedValue = mixedValue;

        EditorGUI.BeginChangeCheck();
        bool toggle = EditorGUILayout.ToggleLeft(new GUIContent("Override Road Element Settings"),connectionController.AreOverride);
        if(EditorGUI.EndChangeCheck())
            connectionController.ToggleOverride(toggle);

        EditorGUI.showMixedValue = false;
        DrawProperties("Selected Connection",connectionController.GetConnectionSettingsController());
        EditorGUILayout.EndVertical();
    }
    private void DrawEditorSettings()
    {
        EditorGUILayout.Separator();
        var check = new EditorGUI.ChangeCheckScope();
        openEditorSettings = EditorGUILayout.InspectorTitlebar(openEditorSettings, roadEditorSettings);
        
        if (openEditorSettings)
        {
            Editor.CreateCachedEditor(roadEditorSettings, null, ref roadEditorSettingsEditor);
            roadEditorSettingsEditor.OnInspectorGUI();
        }

        if(check.changed)
            controller.RepaintAll();
    }      
    private void DrawSelectedConnections()
    {
        var contentFrom = new GUIContent("from");
        float widthFrom = EditorStyles.textField.CalcSize(contentFrom).x;

        var contentTo = new GUIContent("to");
        float widthTo = EditorStyles.textField.CalcSize(contentTo).x;

        EditorGUILayout.LabelField(new GUIContent($"Connections:"));
        controller.VisitSelectedObjects((_,elements) =>
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(contentFrom,GUILayout.Width(widthFrom));
            if(GUILayout.Button(new GUIContent(elements[0])))
                return 0;

            EditorGUILayout.LabelField(contentTo,GUILayout.Width(widthTo));
            if(GUILayout.Button(new GUIContent(elements[1])))
                return 1;

            EditorGUILayout.EndHorizontal();
            return null;
        });   
    } 
    private void DrawSelectedNodes()
    {
        EditorGUILayout.LabelField(new GUIContent($"Nodes:"));
        controller.VisitSelectedObjects((node,elements) =>
        {
            EditorGUILayout.LabelField(new GUIContent($"{node} , Connections:"));
            for(int i = 0; i < elements.Length; i++)
                if(GUILayout.Button(new GUIContent(i + ". "+ elements[i].ToString())))
                    return i;    

            return null;
        });  
    }
    private void DrawSelectedIntersections()
    {
        EditorGUILayout.LabelField(new GUIContent($"Intersections:"));
        controller.VisitSelectedObjects((intersection,elements) =>
        {
            EditorGUILayout.LabelField(new GUIContent($"{intersection} , Nodes:"));
            for(int i = 0; i < elements.Length; i++)
                if(GUILayout.Button(new GUIContent(i + ". "+ elements[i].ToString())))
                    return i;    
            return null;
        });  
    }
}