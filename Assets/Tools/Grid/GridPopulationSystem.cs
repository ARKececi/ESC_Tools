using Tools.Grid.Components;
using Tools.Grid.Jobs;
using Tools.Pool.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Grid
{
    public partial struct GridPopulationSystem : ISystem
    {
        private EntityQuery _entityQuery;
        NativeParallelMultiHashMap<int2, int> _spatialGrid;
        Entity _gridEntity;

        public void OnCreate(ref SystemState state)
        {
            _entityQuery = state.GetEntityQuery(
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<ActiveTag>()
            );

            int capacity = math.max(_entityQuery.CalculateEntityCount() * 2, 100000);
            _spatialGrid = new NativeParallelMultiHashMap<int2, int>(capacity, Allocator.Persistent);

            _gridEntity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(_gridEntity, new SpatialGridData());
        }

        public void OnDestroy(ref SystemState state)
        {
            if (_spatialGrid.IsCreated) _spatialGrid.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _spatialGrid.Clear();
            
            var transforms = _entityQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            var activeTags = _entityQuery.ToComponentDataArray<ActiveTag>(Allocator.TempJob);
            // var activeTransforms = new NativeList<int>(Allocator.TempJob);
            //
            // for (int i = 0; i < activeTags.Length; i++)
            // {
            //     if (activeTags[i].Active)
            //     {
            //         activeTransforms.Add(i);
            //     }
            // }
            
            var jobPopulation = new PopulateGridJob
            {
                Transforms = transforms,
                ActiveTags = activeTags,
                Grid = _spatialGrid.AsParallelWriter()
            };

            int batchCount = transforms.Length < 128 ? 1 : math.clamp(transforms.Length / SystemInfo.processorCount, 4, 64);
            var handle = jobPopulation.ScheduleParallel(transforms.Length, batchCount, state.Dependency);
            handle.Complete();

            state.EntityManager.SetComponentData(_gridEntity, new SpatialGridData
            {
                Grid = _spatialGrid
            });

            
            transforms.Dispose();
            activeTags.Dispose();
        }

    }
}