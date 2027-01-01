using Unity.Entities;
public struct LaneComponent : IComponentData
{
    public Entity nodeFrom;
    public Entity nodeTo;
}