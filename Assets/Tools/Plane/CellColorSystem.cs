using Tools.Plane.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;

namespace Tools.Plane
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct CellColorSystem : ISystem
    {
        private EntityQuery _entityQuery;
        
        public void OnCreate(ref SystemState state)
        {
            _entityQuery = state.GetEntityQuery(ComponentType.ReadOnly<CellTag>());
            state.RequireForUpdate<CellTag>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var entities = _entityQuery.ToEntityArray(Allocator.Temp);
            foreach (var varıable in entities)
            {
                // // tekil renk değişimleri için
                // if (!state.EntityManager.HasComponent<URPMaterialPropertyBaseColor>(varıable)) 
                //     continue;
                // var color = new URPMaterialPropertyBaseColor
                // {
                //     Value = new float4(1f, 0.5f, 0f, 0.2f) // turuncu, %80 opak
                // };
                // state.EntityManager.SetComponentData(varıable, color);
                
                // herhangibir entitynin çocuklarına ulaşmak istiyorsan
                var buffer = state.EntityManager.GetBuffer<LinkedEntityGroup>(varıable);
                
                    for (int i = 1; i < buffer.Length; i++)
                    {
                        var childEntity = buffer[i].Value;
                        
                        if (!state.EntityManager.HasComponent<URPMaterialPropertyBaseColor>(childEntity))
                            continue;
                        
                        var color = new URPMaterialPropertyBaseColor
                        {
                            Value = new float4(1f, 0.5f, 0f, 0.0f) // turuncu, %80 opak
                        };
                 
                        state.EntityManager.SetComponentData(childEntity, color);
                    }
            }

            state.Enabled = false;
        }
    }
}