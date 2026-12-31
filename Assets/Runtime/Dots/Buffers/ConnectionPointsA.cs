using Unity.Entities;
using Unity.Mathematics;



[InternalBufferCapacity(8)]
public struct ConnectionPointsA : IBufferElementData
{
    public float3 Position;
}