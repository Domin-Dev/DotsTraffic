using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[InternalBufferCapacity(50)]
public struct LanePoints : IBufferElementData
{
    public float3 Point;
    
    public static implicit operator float3(LanePoints e) { return e.Point; }
    public static implicit operator LanePoints(float3 e) { return new LanePoints { Point = e }; }
    public static implicit operator LanePoints(Vector3 e) { return new LanePoints { Point = e }; }
}