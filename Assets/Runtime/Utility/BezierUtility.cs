
using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public static class BezierUtility
{
    public const float epsilon = 0.0001f;
    public const float epsilonSqr = epsilon * epsilon;
    public static Vector3 Bezier(this ConnectionBase connectionBase, RoadElement road, float t)
    {
        Vector3 startPoint = road.transform.TransformPoint(connectionBase.nodeA.Position);
        Vector3 endPoint = road.transform.TransformPoint(connectionBase.nodeB.Position);
        Vector3 startHandler = road.transform.TransformPoint(connectionBase.WorldHandleA);
        Vector3 endHandler = road.transform.TransformPoint(connectionBase.WorldHandleB);
        return Bezier(startPoint, startHandler, endHandler, endPoint, t);
    }
    public static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return u*u*u*p0 + 3f*u*u*t*p1 + 3f*u*t*t*p2+ t*t*t*p3;
    }
    public static Vector3 Tangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return 3f*u*u*(p1 - p0) + 6f*u*t*(p2 - p1) + 3f*t*t*(p3 - p2);
    }   
    public static float EstimateBezierLength(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int samples = 10)
    {
        float length = 0f;
        Vector3 previous = p0;

        for (int i = 1; i <= samples; i++)
        {
            float t = i / (float)samples;
            Vector3 current = BezierUtility.Bezier(p0, p1, p2, p3, t);
            length += Vector3.Distance(previous, current);
            previous = current;
        }
        return length;
    }
    public static Vector3 GetSpaceUp(this RoadSpace space)
    {
        return space switch
        {
            RoadSpace.XZ => Vector3.up,      
            RoadSpace.XY  => Vector3.forward,
            RoadSpace.YZ  => Vector3.right,  
            RoadSpace.XYZ     => Vector3.up,    
            _ => Vector3.up
        };
    }
    public static List<Vector3> GetOffsetBezier( Vector3 startPoint, Vector3 startHandler, Vector3 endHandler, Vector3 endPoint,
    Vector3? prevStartHandler, Vector3? nextEndHandler, float offset, int segments = 40, float range = 1f, float startOffset = 0f)
    {
        List<Vector3> rawOffsetPoints = new List<Vector3>();
        range = math.clamp(range,0,1f);
    
        float segmentsRange = (int)(range * segments);
        float segmentOffset = range * 1f /(float)segmentsRange;
        int start = (int)Math.Ceiling(startOffset / segmentOffset);
        segmentsRange = math.min(segments,start + segmentsRange);
        float t = 0;

        for (int i = start; i <= segmentsRange; i++) 
        {
            t = i * segmentOffset;

            Vector3 pos = Bezier(startPoint, startHandler, endHandler, endPoint, t);
            Vector3 tangent = Tangent(startPoint, startHandler, endHandler, endPoint, t).normalized;

            if (i == 0 && prevStartHandler.HasValue)
            {
                Vector3 prevTangent = (startPoint - prevStartHandler.Value).normalized;
                tangent = (prevTangent + tangent) * 0.5f;
            }
            else if (i == segmentsRange && nextEndHandler.HasValue && range == 1f)
            {
                Vector3 nextTangent = (nextEndHandler.Value - endPoint).normalized;
                tangent = (tangent + nextTangent) * 0.5f;
            }

            Vector3 offsetDirection = math.normalizesafe(math.cross(tangent.normalized, Vector3.up));
            rawOffsetPoints.Add(pos + offsetDirection * offset);
        }
        return rawOffsetPoints;
    }  
    public static bool RemoveSelfIntersections(List<Vector3> points)
    {
        return RemoveSelfIntersections(points,out _, out _);
    }
    public static bool RemoveSelfIntersections(List<Vector3> points,out int cutStart, out int cutEnd)
    {
        int count = points.Count;
        cutEnd = cutStart = -1;    
        Vector3 intersectionPoint = Vector3.zero;

        for (int i = 0; i < count - 2; i++)
        {
            for (int j = i + 2; j < count - 1; j++)
            {
                if (TryGetLineIntersection(points[i], points[i + 1], points[j], points[j + 1], out Vector3 intersect))
                {
                    cutStart = i;
                    cutEnd = j;
                    intersectionPoint = intersect;
                    break;
                }
            }
            if (cutStart != -1) break;
        }

        if (cutStart != -1)
        {
            points.RemoveRange(cutStart + 1,cutEnd - cutStart + 1);
            points.Insert(cutStart + 1,intersectionPoint);
            return true;
        }
        return false;
    }
    public static bool TryGetLineIntersection(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, out Vector3 intersection)
    {
        intersection = Vector3.zero;

        float d = (p1.x - p0.x) * (p3.z - p2.z) - (p1.z - p0.z) * (p3.x - p2.x);
        if (Mathf.Abs(d) < epsilon) return false;
        float u = ((p2.x - p0.x) * (p3.z - p2.z) - (p2.z - p0.z) * (p3.x - p2.x)) / d;
        float v = ((p2.x - p0.x) * (p1.z - p0.z) - (p2.z - p0.z) * (p1.x - p0.x)) / d;

        if (u >= 0 && u <= 1 && v >= 0 && v <= 1)
        {
            intersection = new Vector3(p0.x + u * (p1.x - p0.x), p0.y, p0.z + u * (p1.z - p0.z));
            return true;
        }
        return false;
    }
}