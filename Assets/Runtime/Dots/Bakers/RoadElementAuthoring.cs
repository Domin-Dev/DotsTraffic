
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public class RoadElementAuthoring : MonoBehaviour
{
    public SpawnerSettings settings;
    public class Baker : Baker<RoadElement>
    {
        public override void Bake(RoadElement authoring)
        {    
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);    
            AddComponent(entity,new RoadElementComponent(authoring.Settings));

            Dictionary<RoadNode,Entity> nodeEntities = new ();
            Dictionary<ConnectionBase,List<Entity>> laneEntities = new ();
            Dictionary<ConnectionBase,Lane[]> graph = new ();

            int index = 0;
            authoring.rootNode.VisitNodes(node =>
            {
                Entity entity = CreateAdditionalEntity(TransformUsageFlags.Dynamic,false,$"RoadNode_{index}");
                AddComponent(entity, new RoadNodeComponent()
                {
                    Position = node.Position,
                    RoadElement = entity
                });
                AddComponent(entity,LocalTransform.FromPosition(node.Position));
                AddBuffer<Lanes>(entity);
                nodeEntities.Add(node,entity);
                index++;
            });

            index = 0;
            authoring.BuildGraph(graph,ConnectionDisplayMode.Lanes);
            foreach(var element in graph)
            {
                List<Entity> entities = new ();

                foreach(var lane in element.Value)
                {
                    Entity laneEntity = CreateAdditionalEntity(TransformUsageFlags.Dynamic,false,$"Lane_{index}");
                    entities.Add(laneEntity);
                    Entity nodeA = nodeEntities[element.Key.nodeA];
                    Entity nodeB = nodeEntities[element.Key.nodeB];

                    AddComponent(laneEntity, new LaneComponent()
                    {
                        nodeA = nodeA,
                        nodeB = nodeB
                    });         
                    
                    var buffer = AddBuffer<LanePoints>(laneEntity);
                    AddBuffer<LaneVehicles>(laneEntity);
                    AppendToBuffer(nodeA,new Lanes() { lane = laneEntity });
                    AppendToBuffer(nodeB,new Lanes() { lane = laneEntity });
                   
                    buffer.EnsureCapacity(lane.points.Length);
                    foreach(var point in lane.points)
                        buffer.Add(point);
                    
                    index++;
                }
                laneEntities.Add(element.Key,entities);
            }

            foreach(var element in graph)
            {
                var connectionLanes = laneEntities[element.Key];
                

                for(int i = 0; i < element.Value.Length; i++)
                {
                    var type = element.Value[i].type;
                    Entity left = i > 0 ? connectionLanes[i-1] : Entity.Null;
                    Entity right = i < element.Value.Length-1 ? connectionLanes[i+1] : Entity.Null;
                    Entity laneEntity = connectionLanes[i];
                   
                    if(type == CurveType.ForwardLane)
                    {
                        var temp = left;
                        left = right;
                        right = temp;
                    }

                    AddComponent(laneEntity,new AdjacentLanesComponent()
                    {
                       leftLane = left,
                       rightLane = right,
                    });
                    AddBuffer<NextLanes>(laneEntity);
                }
            }




            // authoring.rootNode.VisitEdges(connection =>
            // {

            //     foreach(var point in pointsA)
            //         AppendToBuffer(LaneEntity, new ConnectionPointsA() { Position = point});    
            //     foreach(var point in pointsB)
            //         AppendToBuffer(LaneEntity, new ConnectionPointsB() { Position = point});       
    
            // });
        }


    }
    public class RoadElementAuthoringBaker : Baker<RoadElementAuthoring>
    {
        public override void Bake(RoadElementAuthoring authoring)
        {
            if(authoring.settings != null)
            {
              //  Entity entity = GetEntity(TransformUsageFlags.Dynamic);  
              //  AddComponent(entity,new VehicleSpawner(){ count = authoring.settings.count});
               // AddComponent<SpawnNewVehicles>(entity);
            }
        }
    }
}