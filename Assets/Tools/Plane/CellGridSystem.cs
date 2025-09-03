using Tools.Plane.Baker;
using Tools.Plane.Components;
using Tools.Plane.Jobs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Plane
{
    public partial struct CellGridSystem : ISystem
    {
        private NativeParallelHashMap<float3, int> _cellMap;

        public void OnCreate(ref SystemState state)
        {
            _cellMap = new NativeParallelHashMap<float3, int>(100000, Allocator.Persistent);
        }

        public void OnUpdate(ref SystemState state)
        {
            var ecbSystem = state.World.GetExistingSystemManaged<EndSimulationEntityCommandBufferSystem>();
            var ecb = ecbSystem.CreateCommandBuffer().AsParallelWriter();

            var queryref = SystemAPI.QueryBuilder()
                .WithAll<CellPrefabReference>()
                .Build();

            var job = new CellSpawnJob
            {
                EntityType = state.GetEntityTypeHandle(),
                PrefabRefType = state.GetComponentTypeHandle<CellPrefabReference>(true),
                ECB = ecb,
                CellMap = _cellMap.AsParallelWriter(),
                GridSize = 100,
                CellSize = 1f
            };

            state.Dependency = job.ScheduleParallel(queryref, state.Dependency);
            state.Dependency.Complete();
            ecbSystem.AddJobHandleForProducer(state.Dependency);
            
            
            var entity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponent<CellLookupMap>(entity);
            state.EntityManager.SetComponentData(entity, new CellLookupMap(){Map = _cellMap});


            // 🔁 Child pozisyonlarını eşle
            var cellQuery = SystemAPI.QueryBuilder()
                .WithAll<CellTag, LinkedEntityGroup>()
                .Build();

            var entities = cellQuery.ToEntityArray(Allocator.Temp);

            foreach (var parent in entities)
            {
                var parentTransform = SystemAPI.GetComponent<LocalTransform>(parent);
                var buffer = SystemAPI.GetBuffer<LinkedEntityGroup>(parent);

                for (int i = 1; i < buffer.Length; i++) // i = 0 parent, i > 0 child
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
            state.Enabled = false;

        }

        public void OnDestroy(ref SystemState state)
        {
            if (_cellMap.IsCreated)
                _cellMap.Dispose();
        }
    }
}