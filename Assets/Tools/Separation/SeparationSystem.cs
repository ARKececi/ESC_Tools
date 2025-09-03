using System;
using Tools.Grid;
using Tools.Grid.Components;
using Tools.Pool;
using Tools.Pool.Components;
using Tools.Separation.Jobs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using SystemInfo = UnityEngine.SystemInfo;

namespace Tools.Separation
{
    [UpdateInGroup(typeof(LateSimulationSystemGroup))]
    [CreateAfter(typeof(GridPopulationSystem))]

    [BurstCompile]
    public partial struct SeparationSystem : ISystem
    {
        private EntityQuery _query;
        private Entity _gridEntity;
        private NativeArray<int2> _neighborOffsets;
        private NativeArray<Setting> _settings;
        
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            state.RequireForUpdate<SpatialGridData>();
            
            _query = state.GetEntityQuery(
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<SeparationSetting>(),
                ComponentType.ReadOnly<ActiveTag>());
            _gridEntity = SystemAPI.GetSingletonEntity<SpatialGridData>();
            _neighborOffsets = new NativeArray<int2>(new int2[]
            {
                new int2(-1, -1), new int2(0, -1), new int2(1, -1),
                new int2(-1,  0), new int2(0,  0), new int2(1,  0),
                new int2(-1,  1), new int2(0,  1), new int2(1,  1)
            }, Allocator.Persistent);
            var query = state.GetEntityQuery(ComponentType.ReadOnly<Setting>());
            var entities = query.ToEntityArray(Allocator.Temp);
            var tempList = new NativeList<Setting>(Allocator.Temp);

            foreach (var entity in entities)
            {
                var setting = state.EntityManager.GetSharedComponentManaged<Setting>(entity);
                tempList.Add(setting);
            }
            _settings = new NativeArray<Setting>(tempList.Length, Allocator.Persistent);
            for (int i = 0; i < tempList.Length; i++)
                _settings[i] = tempList[i];
            tempList.Dispose();
            entities.Dispose();
        }

        public void OnDestroy(ref SystemState state)
        {
            _neighborOffsets.Dispose();
        }
        
        public void OnUpdate(ref SystemState state)
        {
            var grid = SystemAPI.GetComponent<SpatialGridData>(_gridEntity).Grid;
            var activeIndex = grid.GetValueArray(Allocator.TempJob);
            var entities = _query.ToEntityArray(Allocator.TempJob);
            var transforms = _query.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            var separationSetting = _query.ToComponentDataArray<SeparationSetting>(Allocator.TempJob);
            
            var corrected = new NativeArray<float3>(activeIndex.Length, Allocator.TempJob);
            
            var jobCalculate = new SeparationJob
            {
                ActiveIndex = activeIndex,
                Transforms = transforms,
                Settings = separationSetting,
                Corrected = corrected,
                Grid = grid,
                NeighborOffsets = _neighborOffsets
            };
            int batchCount = activeIndex.Length < 128 ? 1 : math.clamp(transforms.Length / SystemInfo.processorCount, 4, 64);
            var handle = jobCalculate.ScheduleParallel(activeIndex.Length, batchCount, state.Dependency);
            handle.Complete();

            // Geri yazım: sadece aktif entity’lere

            var ecb = SystemAPI
                .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged)
                .AsParallelWriter();

            
            var jobApply = new ApplyJob
            {
                ECB = ecb,
                ActiveIndex = activeIndex,
                Entities = entities,
                CorrectedPositions = corrected,
                
            };
            jobApply.Schedule(activeIndex.Length,batchCount,state.Dependency).Complete();
            
            activeIndex.Dispose();
            entities.Dispose();
            transforms.Dispose();
            corrected.Dispose();
            separationSetting.Dispose();
        }
    }
}