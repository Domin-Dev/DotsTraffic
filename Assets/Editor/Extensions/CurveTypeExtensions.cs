

public static class CurveTypeExtensions
{
    public static bool Compare(this CurveType curveType1,CurveType curveType2)
    {
        if(curveType1 == curveType2)
            return true;

        return (curveType1 == CurveType.IntersectionLane && curveType2.IsConnectionLane()) ||
         (curveType2 == CurveType.IntersectionLane && curveType1.IsConnectionLane()); 
    }    
    public static bool Greater(this CurveType curveType1,CurveType curveType2)
    {
        if(curveType1 == CurveType.IntersectionLane || curveType2 == CurveType.IntersectionLane)
            return false;

        return curveType1 > curveType2;
    }

    private static bool IsConnectionLane(this CurveType curveType)
    {
        return curveType == CurveType.ForwardLane || curveType == CurveType.BackwardLane;
    }
}