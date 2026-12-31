using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RoadConnectionSettings : IConnectionSettings
{
    [Range(0,20)]
    public int ForwardLaneCount;
    [Range(0,20)]
    public int BackwardLaneCount;
    [Min(0)]
    public float MedianStripWidth;
    [Min(0.0001f)]
    public float LaneWidth;    
    public float Offset;

    public float Width => (IsOneWay ? 0 : MedianStripWidth)  + LaneWidth * LaneCount;
    public bool IsOneWay => (ForwardLaneCount == 0 || BackwardLaneCount == 0) && LaneCount > 0;
    public int LaneCount => ForwardLaneCount + BackwardLaneCount;
    public float StartOffset => -Width / 2f;
 
    public RoadConnectionSettings(RoadConnectionSettings settings)
    {
        this.ForwardLaneCount = settings.ForwardLaneCount;
        this.BackwardLaneCount = settings.BackwardLaneCount;
        this.MedianStripWidth = settings.MedianStripWidth;
        this.LaneWidth = settings.LaneWidth;
        this.Offset = settings.Offset;
    }
    public RoadConnectionSettings(float MedianStripWidth = 1f,float LaneWidth = 0.5f, int ForwardLaneCount = 1,int BackwardLaneCount = 1, float Offset = 0f)
    {
        Reset(MedianStripWidth,LaneWidth,ForwardLaneCount,BackwardLaneCount,Offset);
    }
    public override bool Equals(object obj)
    {
        return obj is RoadConnectionSettings s && (s == this || (
        ForwardLaneCount == s.ForwardLaneCount && 
        BackwardLaneCount == s.BackwardLaneCount && 
        MedianStripWidth == s.MedianStripWidth &&
        LaneWidth == s.LaneWidth && 
        Offset == s.Offset));
    }
    public void ChangeToOneWayRoad()
    {
        ForwardLaneCount += BackwardLaneCount;
        BackwardLaneCount = 0;
        MedianStripWidth = 0;
    }
    public void ChangeDirection()
    {
        int temp = BackwardLaneCount;;
        BackwardLaneCount = ForwardLaneCount;
        ForwardLaneCount = temp;
    }
    public void Reset(float MedianStripWidth = 1f,float LaneWidth = 0.5f, int ForwardLaneCount = 1,int BackwardLaneCount = 1,float Offset = 0)
    {
        this.ForwardLaneCount = ForwardLaneCount;
        this.BackwardLaneCount = BackwardLaneCount;
        this.MedianStripWidth = MedianStripWidth;
        this.LaneWidth = LaneWidth;
        this.Offset = Offset;
    }
    public RoadConnectionSettings Clone()
    {
        return new RoadConnectionSettings(this);
    }
    
    #region GetConnectionLanes
    public List<(float leftOffset,int count,CurveType type,float rightOffset)> GetConnectionLanes<T>(ConnectionDisplayMode mode) 
    where T : ConnectionBase
    {
        return mode switch
        {
            ConnectionDisplayMode.Outlines => GetLaneOutlines<T>(),
            ConnectionDisplayMode.Lanes => GetLanes<T>(),   
            _ => default
        };
    }
    private List<(float leftOffset,int count,CurveType type,float rightOffset)> GetLaneOutlines<T>() 
    where T : ConnectionBase
    { 
        var list = new List<(float offset,int count,CurveType type,float rightOffset)>();    
        if(LaneCount == 0)
            return list;

        float offset = MedianStripWidth-LaneWidth;
        if(typeof(T) == typeof(IntersectionConnection))
        {
            if(IsOneWay)
                list.Add((LaneWidth,LaneCount + 1,CurveType.IntersectionLaneA,0f));      
            else
            {
                list.Add((LaneWidth,ForwardLaneCount + 1,CurveType.IntersectionLaneA,offset));
                list.Add((LaneWidth,BackwardLaneCount+ 1,CurveType.IntersectionLaneB,0f));
            }      
        }
        else
        {
            if(IsOneWay)
                list.Add((LaneWidth,LaneCount + 1, 
                    BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f));      
            else
            {
                list.Add((LaneWidth,ForwardLaneCount + 1,CurveType.ForwardLane,offset));
                list.Add((LaneWidth,BackwardLaneCount+ 1,CurveType.BackwardLane,0f));
            }
        }
        return list;
    }
    private List<(float leftOffset,int count,CurveType type,float rightOffset)> GetLanes<T>() 
    where T : ConnectionBase
    { 
        var list = new List<(float offset,int count,CurveType type,float rightOffset)>();    
        if(LaneCount == 0)
            return list;
            
        float offset = MedianStripWidth;
        list.Add((0f,0,default,LaneWidth * 0.5f));        
        if(typeof(T) == typeof(IntersectionConnection))
        {
            if(IsOneWay)
                list.Add((LaneWidth,LaneCount,CurveType.IntersectionLaneA,0f));      
            else
            {
                list.Add((LaneWidth,ForwardLaneCount,CurveType.IntersectionLaneA,offset));
                list.Add((LaneWidth,BackwardLaneCount,CurveType.IntersectionLaneB,0f));
            }      
        }
        else
        {
            if(IsOneWay)
                list.Add((LaneWidth,LaneCount, 
                    BackwardLaneCount > 0 ? CurveType.BackwardLane : CurveType.ForwardLane,0f));      
            else
            {
                list.Add((LaneWidth,ForwardLaneCount,CurveType.ForwardLane,offset));
                list.Add((LaneWidth,BackwardLaneCount,CurveType.BackwardLane,0f));
            }
        }
        return list;
    } 
    #endregion
}