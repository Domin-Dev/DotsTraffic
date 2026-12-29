
using System.Collections.Generic;
using Unity.Mathematics;
public static class ConnectionSettingsExtensions
{
    public static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetOffsets<T>(
        this RoadConnectionSettings settings) 
    where T : ConnectionBase
    { 
        var list = new List<(float offset,int count,CurveType type,float rightOffset)>();    
        if(settings.LaneCount == 0)
            return list;

        float offset = settings.MedianStripWidth-settings.LaneWidth;
        if(typeof(T) == typeof(IntersectionConnection))
        {
            if(settings.IsOneWay)
                list.Add((settings.LaneWidth,settings.LaneCount + 1,CurveType.IntersectionLaneA,0f));      
            else
            {
                list.Add((settings.LaneWidth,settings.ForwardLaneCount + 1,CurveType.IntersectionLaneA,offset));
                list.Add((settings.LaneWidth,settings.BackwardLaneCount+ 1,CurveType.IntersectionLaneB,0f));
            }      
        }
        else
        {
            if(settings.IsOneWay)
                list.Add((settings.LaneWidth,settings.LaneCount + 1, 
                    settings.BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f));      
            else
            {
                list.Add((settings.LaneWidth,settings.ForwardLaneCount + 1,CurveType.ForwardLane,offset));
                list.Add((settings.LaneWidth,settings.BackwardLaneCount+ 1,CurveType.BackwardLane,0f));
            }
        }

        return list;
    }
}