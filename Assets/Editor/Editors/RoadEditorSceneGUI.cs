using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class RoadEditorSceneGUI
{
    private RoadEditorController controller;
    private RoadEditorSettings roadEditorSettings;
    private RoadSceneGUIController roadSceneGUIController;
    public RoadEditorSceneGUI(RoadEditorController controller,RoadEditorSettings roadEditorSettings)
    {
        this.controller = controller;
        this.roadEditorSettings = roadEditorSettings;
        this.roadSceneGUIController = controller.sceneGUIController;
    }
    public void DrawSceneGUI()
    {
        Tools.hidden = !controller.Visibility.HasFlag(Visibility.PositionHandle);

        if(controller.Visibility.HasFlag(Visibility.Connections)) DrawRoadGraph();
        if(controller.Visibility.HasFlag(Visibility.DirectionArrows)) DrawDirectionArrows();
        if(controller.Visibility.HasFlag(Visibility.NodeHandles)) DrawNodeHandles();
        if(controller.Visibility.HasFlag(Visibility.ConnectionHandles)) DrawConnectionHandles();
        if(controller.Visibility.HasFlag(Visibility.IntersectionHandles)) DrawIntersectionHandles();
    }
    private void DrawRoadGraph()
    {
        roadSceneGUIController.VisitGraph((isSelected,curve) =>
        {
            Handles.color = roadEditorSettings.GetColor(curve.type,isSelected);
            Handles.DrawAAPolyLine(curve.points.ToArray());
        });
    }
    private void DrawDirectionArrows()
    {
        roadSceneGUIController.VisitArrowPoints((worldPosition, arrows) =>
        {
            float handleSize = HandleUtility.GetHandleSize(worldPosition);
            float arrowSize = handleSize * roadEditorSettings.DirectionArrowSize;

            foreach(var i in arrows)
            {
                Handles.color = i.forward ? roadEditorSettings.ForwardLaneColor : roadEditorSettings.BackwardLaneColor;
                Handles.ArrowHandleCap(0,i.position,i.quaternion,arrowSize,EventType.Repaint);
            }
        });
    }
    private void DrawNodeHandles()
    {
        Vector3 worldPosition = Vector3.zero;
        float pointSize = 1f;

        roadSceneGUIController.VisitNodeHandles((worldPoint,isSelected) =>
        {
            worldPosition = worldPoint;
            return HandleButton(isSelected,worldPoint,roadEditorSettings.roadNodeStyle,out pointSize); 
        },
        (Vector3 pos) =>
        {
            EditorGUI.BeginChangeCheck();
            Vector3 newPos = Handles.PositionHandle(pos,Quaternion.identity);
            if (EditorGUI.EndChangeCheck()) 
                return newPos;
            else 
                return null;
        },(Vector3 pos,int index) =>
        {
            Handles.color = roadEditorSettings.NextHandleColor(index);
            Handles.SphereHandleCap(0,pos,Quaternion.identity,pointSize * roadEditorSettings.handleSizeRelativeToRoadPoint,EventType.Repaint);    
            Handles.DrawLine(worldPosition,pos,5f);      
                
            EditorGUI.BeginChangeCheck();
            Vector3 newHandle = Handles.PositionHandle(pos,Quaternion.identity); 
            if(EditorGUI.EndChangeCheck())
                return newHandle;
            else
                return null;       
        });
    }
    private void DrawConnectionHandles()
    {
        roadSceneGUIController.VisitConnectionHandles((worldPoint,isSelected,overideSettings) =>
        {
            return HandleButton(isSelected,worldPoint,overideSettings 
            ? roadEditorSettings.OverrideConnectionPointStyle :  roadEditorSettings.ConnectionPointStyle);
        });
    }
    private void DrawIntersectionHandles()
    {
        roadSceneGUIController.VisitIntersectionHandles((worldPoint,isSelected) =>
        {
            return HandleButton(isSelected,worldPoint,roadEditorSettings.IntersectionPointStyle);
        });
    }
    private static bool HandleButton(bool selected,Vector3 worldPoint,in HandleStyle style,out float size)
    {
        Quaternion quaternion = Quaternion.LookRotation(Vector3.up);
        if(selected)
        {
            size = HandleUtility.GetHandleSize(worldPoint) * style.SelectedSize;
            Handles.color = style.SelectedColor;
            style.HandleType.GetCapFunction()(0,worldPoint,quaternion,size,EventType.Repaint);
        }
        else
        {
            size = HandleUtility.GetHandleSize(worldPoint) * style.NormalSize;
            Handles.color = style.NormalColor;
            if(Handles.Button(worldPoint,quaternion, size,size,style.HandleType.GetCapFunction()))
                return true;  
        }    
        return false;
    }
    private static bool HandleButton(bool selected,Vector3 worldPoint,in HandleStyle style)
    {
        return HandleButton(selected,worldPoint,style,out _);
    }
}
