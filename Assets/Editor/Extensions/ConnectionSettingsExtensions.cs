
using System.Collections.Generic;
using UnityEngine;

public static class ConnectionSettingsExtensions
{
    public static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetOffsets(this RoadConnectionSettings settings)
    {
        if(settings.LaneCount == 0)
            return  new List<(float offset,int count,CurveType type,float rightOffset)>();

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
    }
}