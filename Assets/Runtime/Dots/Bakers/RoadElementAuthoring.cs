
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public class RoadElementAuthoring : MonoBehaviour
{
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
                        nodeFrom = nodeA,
                        nodeTo = nodeB
                    });         
                    
                    var buffer = AddBuffer<LanePoints>(laneEntity);
                    AddBuffer<LaneVehicles>(laneEntity);
                    AddBuffer<NextLanes>(laneEntity);
                    AppendToBuffer(nodeA,new Lanes() { Lane = laneEntity });
                    AppendToBuffer(nodeB,new Lanes() { Lane = laneEntity });
                   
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
                var nextlink = element.Key.nodeB.GetNextConnection(element.Key);

                for(int i = 0; i < element.Value.Length; i++)
                {
                    var lane = element.Value[i];
                    Entity left = i > 0 ? connectionLanes[i-1] : Entity.Null;
                    Entity right = i < element.Value.Length-1 ? connectionLanes[i+1] : Entity.Null;
                    Entity laneEntity = connectionLanes[i];
                   
                    if(lane.type == CurveType.ForwardLane)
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

                    if(lane.nextLane >= 0)
                    {
                        var next = laneEntities[nextlink][lane.nextLane];
                        if(lane.type == CurveType.ForwardLane)
                            AppendToBuffer(laneEntity,new NextLanes(){ Lane = next});
                        else if(lane.type == CurveType.BackwardLane)
                            AppendToBuffer(next, new NextLanes(){ Lane = laneEntity});
                    }
                }
            };
        }


    }
}