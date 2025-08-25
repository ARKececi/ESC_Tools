using System;
using Tools.Pool;
using Tools.Pool.Components;
using Tools.Pool.enums;
using Tools.Spawn.Buffer;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Spawn
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(PoolSystem))]

    public partial struct SpawnSystem : ISystem
    {
        private EntityQuery _poolQuery;
        private EntityTypeHandle _entityHandle;
        private ComponentTypeHandle<ActiveTag> _activeTagHandle;
        private SharedComponentTypeHandle<PrefabType> _prefabTypeHandle;

        private Entity _bufferEntity;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SignalSpawn>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

            var entity = state.EntityManager.CreateEntity();
            var buffer = state.EntityManager.AddBuffer<SignalSpawn>(entity);

            buffer.Add(new SignalSpawn
            {
                TotalCount = 10000,
                TypeId = EntityType.NpcSphere,
                Position = new float3(20, 0f, 0f),
                TotalTime = 1,
                Timer = 0,
                SpawnIndex = 0
            });
            
            buffer.Add(new SignalSpawn
            {
                TotalCount = 10000,
                TypeId = EntityType.NpcSphere,
                Position = new float3(0f, 0f, 0f),
                TotalTime = 1,
                Timer = 0,
                SpawnIndex = 0
            });
            
            buffer.Add(new SignalSpawn
            {
                TotalCount = 1000,
                TypeId = EntityType.BuildCube,
                Position = new float3(-20f, 0f, 0f),
                TotalTime = 10,
                Timer = 0,
                SpawnIndex = 0
            });

            _bufferEntity = entity;

            _poolQuery = state.GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<PrefabType>(),
                    ComponentType.ReadWrite<LocalTransform>(),
                },
                Options = EntityQueryOptions.IncludeDisabledEntities
            });


            _entityHandle = state.GetEntityTypeHandle();
            _activeTagHandle = state.GetComponentTypeHandle<ActiveTag>();
            _prefabTypeHandle = state.GetSharedComponentTypeHandle<PrefabType>();
        }

        [Obsolete("Obsolete")]
        public void OnUpdate(ref SystemState state)
        {
            _entityHandle.Update(ref state);
            _activeTagHandle.Update(ref state);
            _prefabTypeHandle.Update(ref state);

            var deltaTime = SystemAPI.Time.DeltaTime;
            var buffer = SystemAPI.GetBuffer<SignalSpawn>(_bufferEntity);
            
            var ecb = SystemAPI
                .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged)
                .AsParallelWriter();
                    
            // 1. İstekleri birleştir: TypeId → toplam ihtiyaç
            var typeNeeds = new NativeHashMap<int, int>(buffer.Length, Allocator.Temp);
            for (int i = 0; i < buffer.Length; i++)
            {
                var typeId = (int)buffer[i].TypeId;
                if (typeNeeds.TryGetValue(typeId, out var count))
                    typeNeeds[typeId] = count + buffer[i].TotalCount;
                else
                    typeNeeds.Add(typeId, buffer[i].TotalCount);
            }

            // 2. Havuz: TypeId → Entity listesi
            var poolMap = new NativeHashMap<int, NativeList<Entity>>(typeNeeds.Count, Allocator.Temp);
            foreach (var kvp in typeNeeds)
            {
                poolMap.Add(kvp.Key, new NativeList<Entity>(kvp.Value, Allocator.Temp));
            }

            // 3. Chunk traversal (tek sefer)
            var chunks = _poolQuery.ToArchetypeChunkArray(Allocator.Temp);
            foreach (var chunk in chunks)
            {
                var entities = chunk.GetNativeArray(_entityHandle);
                var enabledMask = chunk.GetEnabledMask(ref _activeTagHandle);
                var prefabType = chunk.GetSharedComponentManaged(_prefabTypeHandle, state.EntityManager);

                int typeId = (int)prefabType.TypeId;
                if (!poolMap.ContainsKey(typeId))
                    continue;
                
                var list = poolMap[typeId];
                
                for (int e = 0; e < chunk.Count && list.Length < typeNeeds[typeId]; e++)
                {
                    if (!enabledMask[e])
                        list.Add(entities[e]);

                }
            }
            chunks.Dispose();

            // 4. Index hesaplama: TypeId → [startIndex, count] listesi
            var typeOffsets = new NativeHashMap<int, int>(typeNeeds.Count, Allocator.Temp);
            foreach (var kvp in typeNeeds)
                typeOffsets.Add(kvp.Key, 0);

            // 5. Işınlama
            for (int i = 0; i < buffer.Length; i++)
            {
                var request = buffer[i];
                request.Timer += deltaTime;

                float interval = request.TotalTime / request.TotalCount;
                int maxSpawn = request.TotalCount - request.SpawnIndex;
                int possibleSpawn = interval == 0f ? maxSpawn : (int)(request.Timer / interval);
                int spawnCount = math.min(possibleSpawn, maxSpawn);
                request.Timer -= spawnCount * interval;

                if (spawnCount == 0)
                {
                    buffer[i] = request;
                    continue;
                }

                var spawnPositions = new NativeArray<float3>(spawnCount, Allocator.TempJob);
                for (int j = 0; j < spawnCount; j++)
                {
                    int spawnIndex = request.SpawnIndex + j;
                    float angle = spawnIndex * 10f;
                    float radius = 1.5f + UnityEngine.Random.Range(0f, 0.75f);
                    float rad = math.radians(angle);

                    spawnPositions[j] = request.Position + new float3(
                        math.cos(rad) * radius,
                        0f,
                        math.sin(rad) * radius
                    );
                }

                // 6. Havuzdan index bazlı çekim
                int typeId = (int)request.TypeId;
                int offset = typeOffsets[typeId];
                var list = poolMap[typeId];

                if (offset + spawnCount > list.Length)
                {
                    buffer[i] = request;
                    spawnPositions.Dispose();
                    continue;
                }

                var pooledEntities = new NativeArray<Entity>(spawnCount, Allocator.TempJob);
                for (int j = 0; j < spawnCount; j++)
                    pooledEntities[j] = list[offset + j];

                typeOffsets[typeId] = offset + spawnCount;

                var job = new SpawnJob
                {
                    PooledEntities = pooledEntities,
                    SpawnPositions = spawnPositions,
                    ECB = ecb
                };

                int batchCount = math.max(1, spawnCount / SystemInfo.processorCount);
                state.Dependency = job.ScheduleParallel(spawnCount, batchCount, state.Dependency);
                state.Dependency.Complete();

                request.SpawnIndex += spawnCount;
                buffer[i] = request;

                if (request.SpawnIndex >= request.TotalCount)
                {
                    buffer.RemoveAt(i);
                    i--;
                }

                spawnPositions.Dispose(state.Dependency);
                pooledEntities.Dispose(state.Dependency);
            }

            // 7. Cleanup
            foreach (var kvp in poolMap)
                kvp.Value.Dispose();

            typeNeeds.Dispose();
            poolMap.Dispose();
            typeOffsets.Dispose();
        }
    }
}