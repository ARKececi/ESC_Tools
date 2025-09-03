using Tools.Pool.Components;
using Tools.Pool.Jobs;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Tools.Pool
{
    public partial struct PoolSystem : ISystem
    {
        private EntityQuery _poolInitQuery;
        private BufferTypeHandle<SignalsPool> _spawnBufferType;
        private EntityTypeHandle _entityType;


        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SignalsPool>();
            
            _poolInitQuery = state.GetEntityQuery(ComponentType.ReadOnly<SignalsPool>());
            _spawnBufferType = state.GetBufferTypeHandle<SignalsPool>(true);
            _entityType = state.GetEntityTypeHandle();
        }
        
        public void OnUpdate(ref SystemState state)
        {
            _spawnBufferType.Update(ref state);
            _entityType.Update(ref state);
            
            var ecb = new EntityCommandBuffer(Allocator.TempJob);
            var ecbParallel = ecb.AsParallelWriter(); // ✅ güvenli paralel yazıcı

            var job = new PoolJob
            {
                ECB             = ecbParallel,
                EntityType      = _entityType,
                SpawnBufferType = _spawnBufferType
            };

            state.Dependency = job.ScheduleParallel(_poolInitQuery, state.Dependency);
            state.Dependency.Complete();

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}