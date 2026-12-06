using UnityEngine;

[System.Serializable]
public class RoadConnectionSettings
{
    [Range(0,20)]
    public int ForwardLaneCount = 1;
    [Range(0,20)]
    public int BackwardLaneCount = 1;
    [Min(0)]
    public float MedianStripWidth = 0.1f;
    [Min(0.0001f)]
    public float LaneWidth = 0.5f;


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
    }
    public RoadConnectionSettings(float MedianStripWidth = 1f,float LaneWidth = 0.5f, int ForwardLaneCount = 1,int BackwardLaneCount = 1)
    {
        this.ForwardLaneCount = ForwardLaneCount;
        this.BackwardLaneCount = BackwardLaneCount;
        this.MedianStripWidth = MedianStripWidth;
        this.LaneWidth = LaneWidth;
    }
    public override bool Equals(object obj)
    {
        return obj is RoadConnectionSettings s && (s == this || (
        ForwardLaneCount == s.ForwardLaneCount && 
        BackwardLaneCount == s.BackwardLaneCount && 
        MedianStripWidth == s.MedianStripWidth &&
        LaneWidth == s.LaneWidth));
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
}