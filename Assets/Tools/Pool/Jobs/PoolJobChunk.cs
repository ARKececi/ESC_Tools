using System;
using Tools.Grid.Components;
using Tools.Pool.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Tools.Pool.Jobs
{
    [BurstCompile]
    public struct PoolJob : IJobChunk
    {
        [ReadOnly] public BufferTypeHandle<SignalsPool> SpawnBufferType;
        [ReadOnly] public EntityTypeHandle EntityType;

        public EntityCommandBuffer.ParallelWriter ECB;
        
        [Obsolete("Obsolete")]
        public void Execute(
            in ArchetypeChunk chunk,
            int chunkIndex,
            bool useEnabledMask,
            in v128 enabledMask)
        {
            var buffers  = chunk.GetBufferAccessor(SpawnBufferType);
            var entities = chunk.GetNativeArray(EntityType);

            for (int i = 0; i < chunk.Count; i++)
            {
                var buffer       = buffers[i];
                var sourceEntity = entities[i];
                if (buffer.IsEmpty) continue;

                for (int b = 0; b < buffer.Length; b++)
                {
                    var entry = buffer[b];

                    var settingEntity = ECB.CreateEntity(chunkIndex);
                    ECB.AddSharedComponent(chunkIndex, settingEntity, new Setting()
                    {
                        Type = entry.TypeId,
                        Size = entry.Size,
                    });
                    
                    for (int count = 0; count < entry.Count; count++)
                    {
                        var pooled = ECB.Instantiate(chunkIndex,entry.Prefab);
                        
                        ECB.AddComponent(chunkIndex, pooled,ComponentType.ReadWrite<ActiveTag>());
                        ECB.SetComponentEnabled<ActiveTag>(chunkIndex, pooled, false); // disable olarak başlat

                        
                        // 🔧 Type işaretlemesi artık SharedComponent olarak yapılıyor
                        ECB.AddSharedComponent(chunkIndex,pooled, new PrefabType()
                        {
                            TypeId = entry.TypeId,
                        });
                        ECB.AddComponent(chunkIndex,pooled,ComponentType.ReadOnly<SeparationSetting>());
                        ECB.SetComponent(chunkIndex,pooled, new SeparationSetting()
                        {
                            IsBuild = entry.Build,
                            Size = entry.Size
                        });
                        // ECB.RemoveComponent<PhysicsVelocity>(chunkIndex, pooled);
                        // ECB.RemoveComponent<PhysicsMass>(chunkIndex, pooled);
                        // ECB.RemoveComponent<PhysicsCollider>(chunkIndex, pooled);

                        ECB.SetComponent(chunkIndex,pooled, new LocalTransform
                        {
                            Position = new float3(-999f, -999f, -999f),
                            Rotation = quaternion.identity,
                            Scale    = 1f
                        });
                    }
                }

                // SpawnEntry buffer'ını kaldırmak istersen:
                ECB.RemoveComponent<SignalsPool>(chunkIndex,sourceEntity);
            }
        }
    }
}