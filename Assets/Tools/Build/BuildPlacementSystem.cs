using Tools.Build.Components;
using Tools.Pool.Components;
using Tools.Spawn.Buffer;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Build
{
    public partial struct BuildPlacementSystem : ISystem
    {
        private Entity _signalEntity;
        private LocalTransform _cachedTransform;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SignalBuild>();

            _signalEntity = state.EntityManager.CreateEntity();

            state.EntityManager.AddComponentData(_signalEntity, new SignalBuild
            {
                Entity = Entity.Null,
                IsValid = false
            });
        }

        public void OnUpdate(ref SystemState state)
        {
            ref var build = ref SystemAPI.GetComponentRW<SignalBuild>(_signalEntity).ValueRW;

            if (build.Entity == Entity.Null || !state.EntityManager.Exists(build.Entity)) return;

            // İlk kez geçerli hale geldiyse → bileşeni çek ve cache'le
            if (!build.IsValid)
            {
                var transformLookup = state.GetComponentLookup<LocalTransform>(isReadOnly: true);
                _cachedTransform = transformLookup[build.Entity];

                build.IsValid = true;
            }

            // Mouse pozisyonunu al
            float3 mouseWorldPos = GetMouseWorldPosition();
            float3 followPos = mouseWorldPos + new float3(0, 1f, 0);

            // Pozisyonu güncelle (cache üzerinden)
            _cachedTransform.Position = followPos;
            SystemAPI.SetComponent(build.Entity, _cachedTransform);

            // Sol tık → sahneye yerleştir
            if (Input.GetMouseButtonDown(0))
            {
                _cachedTransform.Position = float3.zero;
                SystemAPI.SetComponent(build.Entity, _cachedTransform);
                SystemAPI.SetComponent(build.Entity, new ActiveTag { Active = true });

                build.Entity = Entity.Null;
                build.IsValid = false;
            }

            // Sağ tık → geri gönder
            if (Input.GetMouseButtonDown(1))
            {
                // Pozisyonu değiştirme yerine sadece despawn listesine ekle
                var despawnSignal = SystemAPI.GetSingletonRW<SignalDeSpawn>().ValueRW.EntityList;
                despawnSignal.Add(build.Entity);

                // Build sinyalini sıfırla
                build.Entity = Entity.Null;
                build.IsValid = false;

            }

        }

        private float3 GetMouseWorldPosition()
        {
            if (Camera.main != null)
            {
                var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit, 100f))
                {
                    return hit.point;
                }
            }

            return float3.zero;
        }
    }
}