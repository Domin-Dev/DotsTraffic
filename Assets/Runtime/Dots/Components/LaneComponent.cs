using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct LaneComponent : IComponentData
{
    public Entity nodeA;
    public Entity nodeB;
}