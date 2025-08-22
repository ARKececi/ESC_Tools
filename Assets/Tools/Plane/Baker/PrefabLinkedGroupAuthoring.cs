using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Plane
{
    [UpdateInGroup(typeof(TransformSystemGroup))]
    public class PrefabLinkedGroupAuthoring : MonoBehaviour
    {
        public class PrefabLinkedGroupBaker : Baker<PrefabLinkedGroupAuthoring>
        {
            public override void Bake(PrefabLinkedGroupAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Renderable);
                AddComponent<Prefab>(entity);
                var buffer = AddBuffer<LinkedEntityGroup>(entity);

                buffer.Add(new LinkedEntityGroup { Value = entity });

                AddChildrenRecursive(authoring.transform, buffer);
            }

            private void AddChildrenRecursive(Transform parent, DynamicBuffer<LinkedEntityGroup> buffer)
            {
                foreach (Transform child in parent)
                {
                    var childEntity = GetEntity(child.gameObject, TransformUsageFlags.Renderable);
                    buffer.Add(new LinkedEntityGroup { Value = childEntity });

                    
                    AddChildrenRecursive(child, buffer);
                }
            }
        }
    }
}