using Unity.Entities;
using UnityEngine;

public class VehicleSettingsAuthoring : MonoBehaviour
{
    public VehiclesSettings settings; 
    public class Baker : Baker<VehicleSettingsAuthoring>
    {
        public override void Bake(VehicleSettingsAuthoring authoring)
        {    
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);    
            var buffer = AddBuffer<VehicleReferences>(entity);
            buffer.EnsureCapacity(authoring.settings.vehicles.Length);
            foreach(var vehicle in authoring.settings.vehicles)
            {
                if(vehicle == null) continue;

                buffer.Add(new VehicleReferences() 
                {
                    VehicleEntity = GetEntity(vehicle.gameObject, TransformUsageFlags.Dynamic)
                });
            }
        }
    }
}
