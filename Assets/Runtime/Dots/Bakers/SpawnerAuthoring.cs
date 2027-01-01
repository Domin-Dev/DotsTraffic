using System;
using Unity.Entities;
using UnityEngine;

public class SpawnerAuthoring : MonoBehaviour
{
    public SpawnerSettings settings; 
    public class SpawnerAuthoringBaker : Baker<SpawnerAuthoring>
    {
        public override void Bake(SpawnerAuthoring authoring)
        {
            if(authoring.settings != null)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);  
                AddComponent(entity,new VehicleSpawner()
                { 
                    count = authoring.settings.count,
                    random = new Unity.Mathematics.Random(((uint)DateTime.Now.Ticks) + 1)
                });
                AddComponent<SpawnNewVehicles>(entity);
            }
        }
    }
}