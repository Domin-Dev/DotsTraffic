using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[InternalBufferCapacity(50)]
public struct LanePoints : IBufferElementData
{
    public float3 point;
    
    public static implicit operator float3(LanePoints e) { return e.point; }
    public static implicit operator LanePoints(float3 e) { return new LanePoints { point = e }; }
    public static implicit operator LanePoints(Vector3 e) { return new LanePoints { point = e }; }
}