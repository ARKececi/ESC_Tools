using System;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tools.Plane.Baker
{
    public class CellSetup : MonoBehaviour
    {
        public GameObject prefabObject; // çubuk prefab'ı
    }

    public class CellPrefabBaker : Baker<CellSetup>
    {
        [Obsolete("Obsolete")]
        public override void Bake(CellSetup authoring)
        {
            var prefabEntity = GetEntity(authoring.prefabObject, TransformUsageFlags.Renderable);

            AddComponent(new CellPrefabReference
            {
                Value = prefabEntity
            });
        }
    }

    public struct CellPrefabReference : IComponentData
    {
        public Entity Value;
    }
}