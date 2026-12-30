
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public static class ConnectionSettingsExtensions
{
    private static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetLaneOutlines<T>(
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

    private static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetLanes<T>(
        this RoadConnectionSettings settings) 
    where T : ConnectionBase
    { 
        var list = new List<(float offset,int count,CurveType type,float rightOffset)>();    
        if(settings.LaneCount == 0)
            return list;
            

        float offset = settings.MedianStripWidth;
        list.Add((0f,0,default,settings.LaneWidth * 0.5f));        
        if(typeof(T) == typeof(IntersectionConnection))
        {
            if(settings.IsOneWay)
                list.Add((settings.LaneWidth,settings.LaneCount,CurveType.IntersectionLaneA,0f));      
            else
            {
                list.Add((settings.LaneWidth,settings.ForwardLaneCount,CurveType.IntersectionLaneA,offset));
                list.Add((settings.LaneWidth,settings.BackwardLaneCount,CurveType.IntersectionLaneB,0f));
            }      
        }
        else
        {
            if(settings.IsOneWay)
                list.Add((settings.LaneWidth,settings.LaneCount, 
                    settings.BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f));      
            else
            {
                list.Add((settings.LaneWidth,settings.ForwardLaneCount,CurveType.ForwardLane,offset));
                list.Add((settings.LaneWidth,settings.BackwardLaneCount,CurveType.BackwardLane,0f));
            }
        }
        return list;
    }

    public static List<(float leftOffset,int count,CurveType type,float rightOffset)> GetConnectionLanes<T>(this RoadConnectionSettings settings, ConnectionDisplayMode mode) 
    where T : ConnectionBase
    {
        return mode switch
        {
            ConnectionDisplayMode.Outlines => settings.GetLaneOutlines<T>(),
            ConnectionDisplayMode.Lanes => settings.GetLanes<T>(),   
            _ => default
        };
    }
}