using System;
using System.Diagnostics;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine.Pool;

public partial struct VehicleMoveSystem : ISystem
{
    private BufferLookup<LanePoints> points;
    private BufferLookup<Lanes> roadConnections;
    private BufferLookup<NextLanes> nextLanes;
    private ComponentLookup<LaneComponent> connectionLookup;
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<VehicleComponent>();
        points = SystemAPI.GetBufferLookup<LanePoints>(true);
        connectionLookup = SystemAPI.GetComponentLookup<LaneComponent>(true);
        roadConnections = SystemAPI.GetBufferLookup<Lanes>(true);
        nextLanes = SystemAPI.GetBufferLookup<NextLanes>(true);
    }
    public void OnUpdate(ref SystemState state)
    {
        points.Update(ref state);
        connectionLookup.Update(ref state);
        roadConnections.Update(ref state);
        nextLanes.Update(ref state);

        var ecb = new EntityCommandBuffer(Allocator.Temp);
        float deltaTime = SystemAPI.Time.DeltaTime;

        foreach ((RefRW<LocalTransform> position,RefRO<VehicleStats> stats,RefRW<VehicleComponent> vehicle) in
        SystemAPI.Query<RefRW<LocalTransform>,RefRO<VehicleStats>,RefRW<VehicleComponent>>())
        {
            if(vehicle.ValueRO.CurrentLane == Entity.Null)
                continue;

            float distance = stats.ValueRO.Speed * deltaTime;
            int nextPointIndex = vehicle.ValueRO.PointIndex + 1;

            while(distance > 0f)
            {
                float3 nextPosition;
                nextPosition = points[vehicle.ValueRO.CurrentLane][nextPointIndex];
                
                float distanceToNext = math.distance(position.ValueRO.Position,nextPosition);
                if(distanceToNext > distance)
                {
                    position.ValueRW.Position += math.normalizesafe(nextPosition - position.ValueRO.Position) * distance;
                    break;
                }
                else
                {
                    distance -= distanceToNext;
                    position.ValueRW.Position = nextPosition;
                    if(points[vehicle.ValueRO.CurrentLane].Length <= nextPointIndex + 1)
                    {
                        var next = nextLanes[vehicle.ValueRO.CurrentLane];
                        if(next.Length == 0)
                        {
                            vehicle.ValueRW.CurrentLane = Entity.Null;   
                            continue;
                        }

                        var nextLane = next[0];
                        nextPointIndex = 0;
                        vehicle.ValueRW.CurrentLane = nextLane;

                        // var connection = connectionLookup[vehicle.ValueRO.CurrentLane];
                        // Entity nodeEntity = connection.nodeTo;
                        // nextPointIndex = 0;
                        
                        // var buffer = roadConnections[nodeEntity];
                        // var newConnection = buffer[UnityEngine.Random.Range(0,buffer.Length)];

                        // vehicle.ValueRW.CurrentLane =  newConnection.Lane;
                        // vehicle.ValueRW.directionA = connectionLookup[newConnection.Lane].nodeTo == nodeEntity;
                    }
                    else
                        nextPointIndex++;

                    nextPosition = points[vehicle.ValueRO.CurrentLane][nextPointIndex];
                    position.ValueRW.Rotation = quaternion.LookRotationSafe(math.normalizesafe(nextPosition -  position.ValueRW.Position), math.up());
                }
            }
            vehicle.ValueRW.PointIndex = nextPointIndex-1;
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

