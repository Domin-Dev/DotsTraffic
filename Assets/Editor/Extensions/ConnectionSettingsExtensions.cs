
using System.Collections.Generic;
using UnityEngine;

public static class ConnectionSettingsExtensions
{
    public static List<(float offset,Color color)> GetOffsets(this RoadConnectionSettings settings)
    {
        List<(float offset,Color color)> list = new List<(float offset, Color color)>();
        if(settings.IsOneWay)
        {
            int count = settings.LaneCount + 1;
            float start = -settings.Width / 2f;
            Color color = settings.BackwardLaneCount > 0 ?
                RoadElementEditor.roadEditorSettings.BackwardLaneColor :
                RoadElementEditor.roadEditorSettings.ForwardLaneColor;
            for(int i = 0; i < count; i++)
            {
                list.Add((start, color));
                start += settings.LaneWidth;
            }
        }        
        else 
        {            
            float start = -settings.Width / 2f;
            for(int i = 0; i < settings.BackwardLaneCount; i++)
            {
                
                list.Add((start,RoadElementEditor.roadEditorSettings.BackwardLaneColor));
                start += settings.LaneWidth;
            }
            for(int i = 0; i < (settings.MedianStripWidth == 0 ? 1 : 2); i++)
            {
                list.Add((start,RoadElementEditor.roadEditorSettings.MedianStripColor));
                if(i == 0) start += settings.MedianStripWidth;
            }         
            for(int i = 0; i < settings.ForwardLaneCount; i++)
            {
                start += settings.LaneWidth;
                list.Add((start,RoadElementEditor.roadEditorSettings.ForwardLaneColor));
            }
        }
        return list;
    }
}