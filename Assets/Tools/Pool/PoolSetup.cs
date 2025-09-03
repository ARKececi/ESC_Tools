using Tools.Pool.Components;
using Tools.Pool.Data;
using Unity.Entities;
using UnityEngine;

namespace Tools.Pool
{
    public class PoolSetup : MonoBehaviour
    {
        public SoPoolData  soPoolData;
        private class SetupBaker : Baker<PoolSetup>
        {
            public override void Bake(PoolSetup authoring)
            {
                var entityBuffer = GetEntity(TransformUsageFlags.None); // Mono'dan gelen
                var bufferSignal = AddBuffer<SignalsPool>(entityBuffer);
                
                foreach (var varıable in authoring.soPoolData.Prefabs.Keys)
                {
                    var entity = GetEntity(authoring.soPoolData.Prefabs[varıable].Prefab, TransformUsageFlags.Dynamic);

                    bufferSignal.Add(new SignalsPool()
                    {
                        Prefab = entity,
                        TypeId = varıable,
                        Size = authoring.soPoolData.Prefabs[varıable].Size,
                        Build = authoring.soPoolData.Prefabs[varıable].Build,
                        Count = authoring.soPoolData.Prefabs[varıable].Count
                    });
                }
            }
        }
    }
}