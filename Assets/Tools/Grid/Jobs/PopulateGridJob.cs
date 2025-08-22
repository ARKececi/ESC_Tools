using Tools.Grid.Utility;
using Tools.Pool.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Grid.Jobs
{
    [BurstCompile]
    public struct PopulateGridJob : IJobFor
    {
        [ReadOnly] public NativeArray<LocalTransform> Transforms;
        [ReadOnly] public NativeArray<ActiveTag>  ActiveTags;
        public NativeParallelMultiHashMap<int2, int>.ParallelWriter Grid;

        public void Execute(int index)
        {
            if(!ActiveTags[index].Active) return;
            float3 pos = Transforms[index].Position;
            // yoğunluk için kullanılıyor 0.5f
            int2 cell = new int2((int)(pos.x * 0.5f), (int)(pos.z * 0.5f));
            Grid.Add(cell, index); // index tüm entity sırasına göre
        }
    }
}