
using System.Collections.Generic;
using UnityEngine;

public static class ConnectionSettingsExtensions
{
    public static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetOffsets(this RoadConnectionSettings settings)
    {
        Debug.Log(settings == null);
        if(settings.IsOneWay)
            return new List<(float offset,int count,CurveType type,float rightOffset)>{
                (settings.LaneWidth,settings.LaneCount + 1,
                settings.BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f)};      
        else            
            return new List<(float offset,int count,CurveType type,float rightOffset)>{
                (settings.LaneWidth,settings.BackwardLaneCount,CurveType.BackwardLane,0f),
                 settings.MedianStripWidth == 0 ? 
                (settings.LaneWidth,1,CurveType.MedianStrip,0f) :
                (settings.MedianStripWidth,2,CurveType.MedianStrip,settings.LaneWidth-settings.MedianStripWidth),
                (settings.LaneWidth,settings.ForwardLaneCount,CurveType.ForwardLane,0f)};

        //         List<(float offset,CurveType type)> list = new ();
        // if(settings.IsOneWay)
        // {
        //     int count = settings.LaneCount + 1;
        //     float start = -settings.Width / 2f;
        //     var type = settings.BackwardLaneCount > 0 ?
        //         CurveType.BackwardLane : CurveType.ForwardLane;
        //     for(int i = 0; i < count; i++)
        //     {
        //         list.Add((start, type));
        //         start += settings.LaneWidth;
        //     }
        // }        
        // else 
        // {            
        //     float start = -settings.Width / 2f;
        //     for(int i = 0; i < settings.BackwardLaneCount; i++)
        //     {
                
        //         list.Add((start,CurveType.BackwardLane));
        //         start += settings.LaneWidth;
        //     }
        //     for(int i = 0; i < (settings.MedianStripWidth == 0 ? 1 : 2); i++)
        //     {
        //         list.Add((start,CurveType.MedianStrip));
        //         if(i == 0) start += settings.MedianStripWidth;
        //     }         
        //     for(int i = 0; i < settings.ForwardLaneCount; i++)
        //     {
        //         start += settings.LaneWidth;
        //         list.Add((start,CurveType.ForwardLane));
        //     }
        // }
        // return list;
    }
}