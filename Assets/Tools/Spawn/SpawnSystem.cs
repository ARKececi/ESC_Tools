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
        private ComponentTypeHandle<SeparationSetting> _separationSettingHandle;

        private Entity _bufferEntity;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SignalSpawn>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

            _bufferEntity = state.EntityManager.CreateEntity();
            var buffer = state.EntityManager.AddBuffer<SignalSpawn>(_bufferEntity);
            
            buffer.Add(new SignalSpawn
            {
                TotalCount = 1000,
                TypeId = EntityType.NpcSphere,
                Position = new float3(0f, 0f, 0f),
                TotalTime = 1,
                Timer = 0,
                SpawnIndex = 0
            });

            _poolQuery = state.GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<PrefabType>(),
                    ComponentType.ReadWrite<LocalTransform>(),
                    ComponentType.ReadOnly<SeparationSetting>(),
                },
                Options = EntityQueryOptions.IncludeDisabledEntities
            });

            _entityHandle = state.GetEntityTypeHandle();
            _activeTagHandle = state.GetComponentTypeHandle<ActiveTag>();
            _prefabTypeHandle = state.GetSharedComponentTypeHandle<PrefabType>();
            _separationSettingHandle = state.GetComponentTypeHandle<SeparationSetting>();
        }

        public void OnUpdate(ref SystemState state)
        {
            _entityHandle.Update(ref state);
            _activeTagHandle.Update(ref state);
            _prefabTypeHandle.Update(ref state);
            _separationSettingHandle.Update(ref state);

            var deltaTime = SystemAPI.Time.DeltaTime;
            var buffer = SystemAPI.GetBuffer<SignalSpawn>(_bufferEntity);

            var ecb = SystemAPI
                .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged)
                .AsParallelWriter();

            var typeNeeds = new NativeHashMap<int, int>(buffer.Length, Allocator.Temp);
            for (int i = 0; i < buffer.Length; i++)
            {
                var typeId = (int)buffer[i].TypeId;
                if (typeNeeds.TryGetValue(typeId, out var count))
                    typeNeeds[typeId] = count + buffer[i].TotalCount;
                else
                    typeNeeds.Add(typeId, buffer[i].TotalCount);
            }

            var poolMap = new NativeHashMap<int, NativeList<Entity>>(typeNeeds.Count, Allocator.Temp);
            foreach (var kvp in typeNeeds)
                poolMap.Add(kvp.Key, new NativeList<Entity>(kvp.Value, Allocator.Temp));

            var chunks = _poolQuery.ToArchetypeChunkArray(Allocator.Temp);
            var typeSettings = new NativeHashMap<int, SeparationSetting>(typeNeeds.Count, Allocator.Temp);

            foreach (var chunk in chunks)
            {
                var entities = chunk.GetNativeArray(_entityHandle);
                var enabledMask = chunk.GetEnabledMask(ref _activeTagHandle);
                var prefabType = chunk.GetSharedComponentManaged(_prefabTypeHandle, state.EntityManager);
                var settings = chunk.GetNativeArray(_separationSettingHandle);

                int typeId = (int)prefabType.TypeId;
                if (!poolMap.ContainsKey(typeId)) continue;

                var list = poolMap[typeId];
                if (!typeSettings.ContainsKey(typeId) && settings.Length > 0)
                    typeSettings.Add(typeId, settings[0]);

                for (int e = 0; e < chunk.Count && list.Length < typeNeeds[typeId]; e++)
                {
                    if (!enabledMask[e])
                        list.Add(entities[e]);
                }
            }

            var typeOffsets = new NativeHashMap<int, int>(typeNeeds.Count, Allocator.Temp);
            foreach (var kvp in typeNeeds)
                typeOffsets.Add(kvp.Key, 0);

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

                int typeId = (int)request.TypeId;
                var list = poolMap[typeId];
                int offset = typeOffsets[typeId];

                if (offset + spawnCount > list.Length)
                {
                    buffer[i] = request;
                    continue;
                }

                var setting = typeSettings[typeId];
                var spawnPositions = new NativeArray<float3>(spawnCount, Allocator.TempJob);

                for (int j = 0; j < spawnCount; j++)
                {
                    if (setting.IsBuild)
                    {
                        spawnPositions[j] = request.Position;
                    }
                    else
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

            foreach (var kvp in poolMap)
                kvp.Value.Dispose();

            typeNeeds.Dispose();
            poolMap.Dispose();
            typeOffsets.Dispose();
            typeSettings.Dispose();
            chunks.Dispose();
        }
    }
}