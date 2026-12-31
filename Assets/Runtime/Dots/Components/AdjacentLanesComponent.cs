using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct AdjacentLanesComponent : IComponentData
{
    public Entity leftLane;
    public Entity rightLane;
}