using Unity.Entities;

[InternalBufferCapacity(5)]
public struct NextLanes : IBufferElementData
{
    public Entity Lane;

    public static implicit operator Entity(NextLanes e) { return e.Lane; }
    public static implicit operator NextLanes(Entity e) { return new NextLanes { Lane = e }; }
}