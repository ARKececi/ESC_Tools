using Tools.Spawn.Buffer;
using Tools.Spawn.Jobs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Tools.Spawn
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct DespawnSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            state.RequireForUpdate<SignalDeSpawn>();
            var entity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(entity, new SignalDeSpawn
            {
                EntityList = new NativeList<Entity>(Allocator.Persistent)
            });

        }
        
        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            if (SystemAPI.TryGetSingletonRW<SignalDeSpawn>(out var signal))
            {
                if (signal.ValueRW.EntityList.IsCreated)
                    signal.ValueRW.EntityList.Dispose();
            }
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var signal = SystemAPI.GetSingletonRW<SignalDeSpawn>();
            // Eğer despawn edilecek entity yoksa çık
            if (signal.ValueRW.EntityList.Length == 0)
                return;

            // HashSet'e dönüştür (Burst uyumlu, hızlı Contains için)
            var entitySet = new NativeParallelHashSet<Entity>(signal.ValueRW.EntityList.Length, Allocator.TempJob);
            for (int i = 0; i < signal.ValueRW.EntityList.Length; i++)
                entitySet.Add(signal.ValueRW.EntityList[i]);

            // ECB sistemini al
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            // Job'u tanımla
            var job = new DespawnJob
            {
                EntitySet = entitySet,
                ECB = ecb
            };

            // Job'u çalıştır
            state.Dependency = job.Schedule(state.Dependency);
            state.Dependency.Complete();
            // Listeyi temizle (bir sonraki frame için)
            signal.ValueRW.EntityList.Clear();

            // HashSet'i dispose et
            entitySet.Dispose();
        }
    }
}