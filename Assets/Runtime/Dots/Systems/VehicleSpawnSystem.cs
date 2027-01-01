using System;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct VehicleSpawnSystem : ISystem
{    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        EntityQueryBuilder entityQueryBuilder = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<VehicleSpawner,SpawnNewVehicles>();
        state.RequireForUpdate(state.GetEntityQuery(entityQueryBuilder));
        state.RequireForUpdate<VehicleReferences>();
        entityQueryBuilder.Dispose();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var prefabs = SystemAPI.GetSingletonBuffer<VehicleReferences>();
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach ((RefRW<VehicleSpawner> spawner, EnabledRefRW<SpawnNewVehicles> spawnNewVehicles) in
        SystemAPI.Query<RefRW<VehicleSpawner>,EnabledRefRW<SpawnNewVehicles>>())
        {
            int counter = spawner.ValueRO.count;
            foreach ((RefRO<LaneComponent> connection,DynamicBuffer<LaneVehicles> vehicles,DynamicBuffer<LanePoints> points,Entity laneEntity) in
            SystemAPI.Query<RefRO<LaneComponent>,DynamicBuffer<LaneVehicles>,DynamicBuffer<LanePoints>>().WithEntityAccess())
            {
                if(points.Length < 2) continue;
                Entity entity = ecb.Instantiate(prefabs[spawner.ValueRW.random.NextInt(0,prefabs.Length)].VehicleEntity);
                float3 startPosition = points[0];
                float3 nextPosition = points[1];

                float3 direction = math.normalizesafe(nextPosition - startPosition);
                quaternion rotation = quaternion.LookRotationSafe( direction, math.up());
                ecb.SetComponent(entity,LocalTransform.FromPositionRotation(points[0],rotation));       
                ecb.SetComponent(entity,new VehicleComponent()
                {
                    PointIndex = 0,
                    CurrentLane = laneEntity,
                    directionA = true,
                });

                vehicles.Add(new LaneVehicles(){ Entity = entity });
                counter--;
                if(counter <= 0)
                    break;
            }
            spawnNewVehicles.ValueRW = false;
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}