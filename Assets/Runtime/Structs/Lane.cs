using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct Lane
{
    public Vector3[] points;
    public CurveType type;
    public int nextLane;
    public Lane(Vector3[] points,CurveType type,int nextLane)
    {
        this.points = points;
        this.type = type;
        this.nextLane = nextLane;
    }
}
