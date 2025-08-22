using Tools.Plane.Baker;
using Tools.Plane.Components;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Plane
{
    public partial struct GridRenderSystem : ISystem
    {
        private EntityQuery _cellQuery;

        public void OnCreate(ref SystemState state)
        {
            _cellQuery = state.GetEntityQuery(ComponentType.ReadOnly<CellTag>());
        }

        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingleton<CellPrefabReference>(out var prefabRef))
                return;

            var prefab = prefabRef.Value;

            int gridSize = 100;
            float cellSize = 1f;
            int halfSize = gridSize / 2;

            var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);

            for (int x = -halfSize; x <= halfSize; x++)
            {
                for (int y = -halfSize; y <= halfSize; y++)
                {
                    float3 pos = new float3(x * cellSize, 0f, y * cellSize);

                    var instance = ecb.Instantiate(prefab);

                    var transform = LocalTransform.FromPositionRotationScale(pos, quaternion.identity, cellSize);
                    ecb.SetComponent(instance, transform);
                    ecb.AddComponent(instance, new CellTag());
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();

            // 🔁 Playback sonrası alt nesneleri eşle
            var entities = _cellQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var entity in entities)
            {
                var parentTransform = SystemAPI.GetComponent<LocalTransform>(entity);
                var buffer = state.EntityManager.GetBuffer<LinkedEntityGroup>(entity);

                for (int i = 1; i < buffer.Length; i++)
                {
                    var child = buffer[i].Value;

                    if (!state.EntityManager.HasComponent<LocalTransform>(child))
                        continue;

                    var childTransform = state.EntityManager.GetComponentData<LocalTransform>(child);

                    var newTransform = LocalTransform.FromPositionRotationScale(
                        parentTransform.Position + childTransform.Position,
                        parentTransform.Rotation,
                        childTransform.Scale
                    );

                    state.EntityManager.SetComponentData(child, newTransform);
                    
                }
            }

            state.Enabled = false;
        }
    }
}