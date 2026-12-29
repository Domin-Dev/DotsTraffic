

public static class CurveTypeExtensions
{
    public static bool Compare(this CurveType curveType1,CurveType curveType2)
    {
        if(curveType1 == curveType2)
            return true;

        return (curveType1.IsIntersectionLane() && curveType2.IsConnectionLane()) ||
         (curveType2.IsIntersectionLane() && curveType1.IsConnectionLane()); 
    }    
    public static bool Greater(this CurveType curveType1,CurveType curveType2)
    {
        if(curveType1.IsIntersectionLane() || curveType2.IsIntersectionLane())
            return false;

        return curveType1 > curveType2;
    }
    private static bool IsConnectionLane(this CurveType curveType)
    {
        return curveType == CurveType.ForwardLane || curveType == CurveType.BackwardLane;
    }  
    private static bool IsIntersectionLane(this CurveType curveType)
    {
        return curveType == CurveType.IntersectionLaneA || curveType == CurveType.IntersectionLaneB;
    }
}