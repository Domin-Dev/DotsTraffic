
using System.Collections.Generic;
using Unity.Mathematics;
public static class ConnectionSettingsExtensions
{
    public static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetOffsets<T>(
        this RoadConnectionSettings settings,int ForwardLaneLimit = int.MaxValue,int BackwardLaneLimit = int.MaxValue) 
    where T : ConnectionBase
    { 
        if(settings.LaneCount == 0)
            return  new List<(float offset,int count,CurveType type,float rightOffset)>();

        if(typeof(T) == typeof(IntersectionConnection))
        {
            if(settings.IsOneWay)
                return new List<(float offset,int count,CurveType type,float rightOffset)>{
                    (settings.LaneWidth,math.min(settings.LaneCount + 1,math.min(ForwardLaneLimit,BackwardLaneLimit)),CurveType.IntersectionLane,0f)};      
            else            
                return new List<(float offset,int count,CurveType type,float rightOffset)>{
                    (settings.LaneWidth,math.min(settings.ForwardLaneCount,ForwardLaneLimit),CurveType.IntersectionLane,0f),
                    settings.MedianStripWidth == 0 ? 
                    (settings.LaneWidth,1,CurveType.MedianStrip,0f) :
                    (settings.MedianStripWidth,2,CurveType.MedianStrip,settings.LaneWidth-settings.MedianStripWidth),
                    (settings.LaneWidth,math.min(settings.BackwardLaneCount,BackwardLaneLimit),CurveType.IntersectionLane,0f)};
        }
        else
        {
            if(settings.IsOneWay)
                return new List<(float offset,int count,CurveType type,float rightOffset)>{
                    (settings.LaneWidth,math.min(settings.LaneCount + 1,math.min(ForwardLaneLimit,BackwardLaneLimit)),
                    settings.BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f)};      
            else            
                return new List<(float offset,int count,CurveType type,float rightOffset)>{
                    (settings.LaneWidth,math.min(settings.ForwardLaneCount,ForwardLaneLimit),CurveType.ForwardLane,0f),
                    settings.MedianStripWidth == 0 ? 
                    (settings.LaneWidth,1,CurveType.MedianStrip,0f) :
                    (settings.MedianStripWidth,2,CurveType.MedianStrip,settings.LaneWidth-settings.MedianStripWidth),
                    (settings.LaneWidth,math.min(settings.BackwardLaneCount,BackwardLaneLimit),CurveType.BackwardLane,0f)};
        }
    }
}