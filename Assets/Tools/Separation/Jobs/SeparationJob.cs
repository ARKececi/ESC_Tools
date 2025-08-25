using Tools.Pool.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Separation.Jobs
{
    [BurstCompile]
    public struct SeparationJob : IJobFor
    {
        [ReadOnly] public NativeArray<LocalTransform> Transforms;
        [ReadOnly] public NativeArray<SeparationSetting> Settings;
        [ReadOnly] public NativeArray<int> ActiveIndex;
        public NativeArray<float3> Corrected;
        [ReadOnly] public NativeParallelMultiHashMap<int2, int> Grid;
        [ReadOnly] public NativeArray<int2> NeighborOffsets;

        public void Execute(int index)
        {
            int entityIndex = ActiveIndex[index];

            if (Settings[entityIndex].IsBuild)
            {
                Corrected[index] = Transforms[entityIndex].Position;
                return;
            }

            float3 pos = Transforms[entityIndex].Position;
            int2 cell = new int2((int)(pos.x * 0.5f), (int)(pos.z * 0.5f));

            float3 correction = float3.zero;

            for (int i = 0; i < NeighborOffsets.Length; i++)
            {
                int localDensity = 0;
                int2 neighbor = cell + NeighborOffsets[i];
                var iter = Grid.GetValuesForKey(neighbor);
                while (iter.MoveNext())
                {
                    int other = iter.Current;
                    if (other < 0 || other >= Transforms.Length)
                        continue;

                    if (other == entityIndex) continue;
                    localDensity++;

                    float3 otherPos = Transforms[other].Position;
                    float3 delta = pos - otherPos;
                    float distSq = math.lengthsq(delta);
                    if (distSq < 1e-6f) continue;

                    float minDis = Settings[other].Size;

                    if (distSq < minDis)
                    {
                        bool otherIsBuild = Settings[other].IsBuild;
                        float falloff = math.saturate((minDis - distSq) / minDis);
                        float densityFactor = math.saturate((localDensity - 1) / 10f);
                        float baseStrength = otherIsBuild ? 0.2f : 0.1f + densityFactor * 0.1f;
                        float boost = 1f / (1f + densityFactor * 1.5f); // yerine math.exp(...)
                        float strength = baseStrength + densityFactor * 0.4f + boost * 0.1f;
                        float finalStrength = math.min(strength * falloff, 0.5f);
                        float3 dir = math.normalize(delta);

                        correction = math.mad(dir, finalStrength, correction);
                    }
                }
            }
            Corrected[index] = pos + correction;
        }
    }
}