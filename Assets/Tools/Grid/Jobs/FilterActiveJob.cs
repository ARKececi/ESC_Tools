using System;
using Tools.Pool.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Grid.Jobs
{
    [BurstCompile]
    public struct FilterActiveJob : IJobChunk
    {
        public NativeList<float3> ActivePositions;
        [ReadOnly] public ComponentTypeHandle<LocalTransform> positions;

        [Obsolete("Obsolete")]
        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var transforms = chunk.GetNativeArray(positions);
            for (int i = 0; i < chunk.Count; i++)
            {
                ActivePositions.Add(transforms[i].Position);
            }
        }
    }
}