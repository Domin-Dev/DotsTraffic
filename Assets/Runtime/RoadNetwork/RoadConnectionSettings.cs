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

    public float ForwardRoadwayWidth => ForwardLaneCount * LaneWidth;
    public float BackwardRoadwayWidth => BackwardLaneCount * LaneWidth;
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
}