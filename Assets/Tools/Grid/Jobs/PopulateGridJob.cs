using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Grid.Jobs
{
    [BurstCompile]
    public struct PopulateGridJob : IJobFor
    {
        [ReadOnly] public NativeArray<LocalTransform> Transforms;
        public NativeParallelMultiHashMap<int2, int>.ParallelWriter Grid;

        public void Execute(int index)
        {
            float3 pos = Transforms[index].Position;
            int2 cell = new int2((int)(pos.x * 0.5f), (int)(pos.z * 0.5f));
            Grid.Add(cell, index); // index tüm entity sırasına göre
        }
    }
}