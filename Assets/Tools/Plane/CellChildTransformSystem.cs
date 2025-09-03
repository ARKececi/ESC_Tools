using Tools.Plane.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

namespace Tools.Plane
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct CellChildTransformSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            var query = SystemAPI.QueryBuilder()
                .WithAll<CellTag, LinkedEntityGroup>()
                .Build();

            var entities = query.ToEntityArray(Allocator.Temp);

            foreach (var parent in entities)
            {
                var parentTransform = SystemAPI.GetComponent<LocalTransform>(parent);
                var buffer = SystemAPI.GetBuffer<LinkedEntityGroup>(parent);

                for (int i = 1; i < buffer.Length; i++)
                {
                    var child = buffer[i].Value;
                    if (!SystemAPI.HasComponent<LocalTransform>(child)) continue;

                    var childLocal = SystemAPI.GetComponent<LocalTransform>(child);
                    var childWorld = LocalTransform.FromPositionRotationScale(
                        parentTransform.Position + childLocal.Position,
                        parentTransform.Rotation,
                        childLocal.Scale
                    );

                    SystemAPI.SetComponent(child, childWorld);
                }
            }

            entities.Dispose();
            if(query.CalculateEntityCount() != 0)state.Enabled = false; // Sadece bir kez çalışsın
        }
    }
}