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
        
    }

    
}
