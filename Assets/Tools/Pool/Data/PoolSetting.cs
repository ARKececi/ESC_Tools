using System;
using UnityEngine;

namespace Tools.Pool.Data
{
    [Serializable]
    public struct PoolSetting
    {
        public GameObject  Prefab;
        public float Size;
        public bool Build;
        public int Count;
    }
}