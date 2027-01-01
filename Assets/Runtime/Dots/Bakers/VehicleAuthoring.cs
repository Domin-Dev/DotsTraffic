using Unity.Entities;
using UnityEngine;

public class VehicleAuthoring : MonoBehaviour
{
    public float Speed;
    public float MaxSpeed;

    [SerializeField] private AnimationCurve accelerationCurve; 
    public class Baker : Baker<VehicleAuthoring>
    {
        public override void Bake(VehicleAuthoring authoring)
        {    
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);    
            AddComponent(entity, new VehicleComponent());
            AddComponent(entity, new VehicleStats()
            {
                Speed = authoring.Speed
            });
        }
    }
}