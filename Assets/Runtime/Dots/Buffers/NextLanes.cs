using Unity.Entities;

[InternalBufferCapacity(5)]
public struct NextLanes : IBufferElementData
{
    public Entity lane;
}