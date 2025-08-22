using Tools.Pool.enums;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tools.Pool.Data
{
    [CreateAssetMenu(fileName = "PoolData", menuName = "Data/PoolData", order = 0)]
    public class SoPoolData : ScriptableObject
    {
        public SerializedDictionary<EntityType,PoolSetting> Prefabs;
    }
}