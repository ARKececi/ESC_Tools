using Tools.Plane.Baker;
using Tools.Plane.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Plane.Jobs
{
    [BurstCompile]
    public struct CellSpawnJob : IJobChunk
    {
        [ReadOnly] public EntityTypeHandle EntityType;
        [ReadOnly] public ComponentTypeHandle<CellPrefabReference> PrefabRefType;

        public EntityCommandBuffer.ParallelWriter ECB;
        public NativeParallelHashMap<float3, int>.ParallelWriter CellMap;

        public int GridSize;
        public float CellSize;

        public void Execute(in ArchetypeChunk chunk, int chunkIndex, bool useEnabledMask, in v128 enabledMask)
        {
            var entities = chunk.GetNativeArray(EntityType);
            var prefabRefs = chunk.GetNativeArray(PrefabRefType);

            for (int i = 0; i < chunk.Count; i++)
            {
                var prefab = prefabRefs[i].Value;
                int halfSize = GridSize / 2;
                int counter = 0;

                for (int x = -halfSize; x <= halfSize; x++)
                {
                    for (int y = -halfSize; y <= halfSize; y++)
                    {
                        float3 pos = new float3(x * CellSize, 0f, y * CellSize);

                        var instance = ECB.Instantiate(chunkIndex, prefab);

                        ECB.SetComponent(chunkIndex, instance, LocalTransform.FromPositionRotationScale(
                            pos, quaternion.identity, CellSize));

                        ECB.AddComponent(chunkIndex, instance, new CellTag());

                        CellMap.TryAdd(pos, counter++);
                    }
                }
            }
        }
    }
}