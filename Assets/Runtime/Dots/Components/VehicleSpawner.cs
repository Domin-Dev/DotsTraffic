using Unity.Entities;
using Unity.Mathematics;

public struct VehicleSpawner : IComponentData
{
    public int count;
    public Random random;
}
public struct SpawnNewVehicles : IComponentData, IEnableableComponent {} 