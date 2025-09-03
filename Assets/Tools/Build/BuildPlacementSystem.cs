using Tools.Build.Components;
using Tools.Build.Jobs;
using Tools.Plane.Components;
using Tools.Pool.Components;
using Tools.Pool.enums;
using Tools.Spawn.Buffer;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;

namespace Tools.Build
{
    [BurstCompile]
    public partial struct BuildPlacementSystem : ISystem
    {
        private EntityQuery _cellQuery;
        private NativeList<Entity> _paintedCells;
        private NativeList<int> _currentIndices;
        private float3 _sumPosition;

        private int _size;  

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<CellLookupMap>();
            state.RequireForUpdate<SignalBuild>();
            _cellQuery = state.GetEntityQuery(ComponentType.ReadOnly<CellTag>(), ComponentType.ReadOnly<LocalTransform>());

            var entity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(entity, new SignalBuild
            {
                IsValid = true,
                Type = (int)EntityType.BuildCube
            });

            _paintedCells = new NativeList<Entity>(Allocator.Persistent);
            _currentIndices = new NativeList<int>(Allocator.Persistent);
        }

        public void OnDestroy(ref SystemState state)
        {
            if (_paintedCells.IsCreated) _paintedCells.Dispose();
            if (_currentIndices.IsCreated) _currentIndices.Dispose();
        }

        public void OnUpdate(ref SystemState state)
        {
            var build = SystemAPI.GetSingleton<SignalBuild>();
            if (!build.IsValid) return;

            if (!build.First)
            {
                ClosePaintedCells(ref state, true);
                _size = GetSizeForType(build.Type, ref state);

                var buildRW = SystemAPI.GetSingletonRW<SignalBuild>();
                buildRW.ValueRW.First = true; // <- kalıcı olarak yaz
            }


            // 1) currentIndices snapshot
            var prevArray = new NativeArray<int>(_currentIndices.Length, Allocator.Temp);
            for (int i = 0; i < _currentIndices.Length; i++)
                prevArray[i] = _currentIndices[i];

            // 2) currentIndices sıfırla
            _currentIndices.Clear();

            float3 mouseWorldPos = GetMouseWorldPosition();
            if (mouseWorldPos.Equals(float3.zero))
            {
                prevArray.Dispose();
                return;
            }

            int2 center = new int2((int)math.floor(mouseWorldPos.x), (int)math.floor(mouseWorldPos.z));

            // 3) currentIndices doldur
            var cellMapEntity = SystemAPI.GetSingletonEntity<CellLookupMap>();
            var cellMap = SystemAPI.GetComponent<CellLookupMap>(cellMapEntity).Map;
            _sumPosition = float3.zero;
            for (int x = 0; x < _size; x++)
            for (int y = 0; y < _size; y++)
            {
                float3 pos = new float3(center.x + x, 0f, center.y + y);
                _sumPosition += pos;
                if (cellMap.TryGetValue(pos, out var index))
                    _currentIndices.Add(index);
            }
            _currentIndices.Sort();
            prevArray.Sort();
            int cellCount = _currentIndices.Length; // veya _size * _size
            float3 centerWorldPos = cellCount > 0 ? _sumPosition / cellCount : float3.zero;
            // 4) Karşılaştırma
            if (prevArray.Length == _currentIndices.Length)
            {
                bool identical = true;
                for (int i = 0; i < _currentIndices.Length; i++)
                {
                    if (prevArray[i] != _currentIndices[i])
                    {
                        identical = false;
                        // 5) Boyama işlemleri
                        ResetPaintedCells(ref state);
                        break;
                    }
                }
                if (identical)
                {
                    prevArray.Dispose();
                    MouseControl(ref state,centerWorldPos,ref build);
                    return;
                }
            }
            prevArray.Dispose();
            var chunks = _cellQuery.ToArchetypeChunkArray(Allocator.Temp);
            var entityType = state.GetEntityTypeHandle();
            var linkedLookup = state.GetBufferLookup<LinkedEntityGroup>(true);

            int ptr = 0;
            var currentIndexList = new NativeArray<int>(_currentIndices.Length,Allocator.Temp);
            for (int i = 0; i < _currentIndices.Length; i++) { currentIndexList[i] = _currentIndices[i]; }
            for (int c = 0; c < chunks.Length && ptr < currentIndexList.Length; c++)
            {
                var entities = chunks[c].GetNativeArray(entityType);
                int count = entities.Length;

                while (ptr < currentIndexList.Length && currentIndexList[ptr] < count)
                {
                    int localIndex = currentIndexList[ptr];
                    var entity = entities[localIndex];
                    _paintedCells.Add(entity);
                    var buffer = linkedLookup[entity];
                    if (buffer.Length > 1)
                    {
                        var child = buffer[1].Value;
                        if (state.EntityManager.HasComponent<URPMaterialPropertyBaseColor>(child))
                        {
                            var current = state.EntityManager.GetComponentData<URPMaterialPropertyBaseColor>(child);
                            var target = new float4(0f, 1f, 0f, 0.5f);
                            if (!math.all(current.Value == target))
                            {
                                current.Value = target;
                                state.EntityManager.SetComponentData(child, current);
                            }
                        }
                    }
                    ptr++;
                }

                // Bu chunk'ta olmayan index'ler için global index'i düş
                for (int p = ptr; p < currentIndexList.Length; p++)
                    currentIndexList[p] -= count;
            }
            currentIndexList.Dispose();
            chunks.Dispose();
        }

        private void MouseControl(ref SystemState state, float3 centerWorldPos, ref SignalBuild build )
        {
            if (Input.GetMouseButtonDown(0))
            {
                ResetPaintedCells(ref state);
                ClosePaintedCells(ref state, false);

                var query = state.GetEntityQuery(ComponentType.ReadWrite<SignalSpawn>());
                if (!query.IsEmpty)
                {
                    var spawnEntity = query.GetSingletonEntity();
                    var buffer = state.EntityManager.GetBuffer<SignalSpawn>(spawnEntity);
                    buffer.Add(new SignalSpawn
                    {
                        Position = centerWorldPos,
                        TotalCount = 1,
                        TotalTime = 0,
                        TypeId = (EntityType)build.Type
                    });
                }

                var buildRW = SystemAPI.GetSingletonRW<SignalBuild>();
                buildRW.ValueRW.IsValid = false;
                buildRW.ValueRW.First = false;
            }

            if (Input.GetMouseButtonDown(1))
            {
                ClosePaintedCells(ref state, false);

                var buildRW = SystemAPI.GetSingletonRW<SignalBuild>();
                buildRW.ValueRW.IsValid = false;
                buildRW.ValueRW.First = false;
            }
        }

        private void ResetPaintedCells(ref SystemState state)
        {
            var linkedLookup = state.GetBufferLookup<LinkedEntityGroup>(true);

            for (int i = 0; i < _paintedCells.Length; i++)
            {
                var cell = _paintedCells[i];
                var buffer = linkedLookup[cell];

                var child = buffer[1].Value;

                var color = new URPMaterialPropertyBaseColor
                {
                    Value = new float4(0,0,0, 0f)
                };
                state.EntityManager.SetComponentData(child, color);
            }
            _paintedCells.Clear();
        }

        private void ClosePaintedCells(ref SystemState state, bool isOpen)
        {
            var allCells = state.GetEntityQuery(ComponentType.ReadOnly<CellTag>()).ToEntityArray(Allocator.Temp);

            foreach (var cell in allCells)
            {
                var buffer = state.EntityManager.GetBuffer<LinkedEntityGroup>(cell);

                for (int i = 1; i < buffer.Length; i++)
                {
                    var child = buffer[i].Value;
                    if (!state.EntityManager.HasComponent<URPMaterialPropertyBaseColor>(child)) continue;

                    var color = state.EntityManager.GetComponentData<URPMaterialPropertyBaseColor>(child);
                    if (i == 1)
                        color.Value.w = 0f;
                    else if (i == 2)
                        color.Value.w = isOpen ? 1f : 0f;

                    state.EntityManager.SetComponentData(child, color);
                }
            }

            allCells.Dispose();
        }

        private int GetSizeForType(int type, ref SystemState state)
        {
            var query = state.GetEntityQuery(ComponentType.ReadOnly<Setting>());
            var entities = query.ToEntityArray(Allocator.Temp);

            foreach (var entity in entities)
            {
                var shared = state.EntityManager.GetSharedComponentManaged<Setting>(entity);
                if (shared.Type == (EntityType)type)
                {
                    entities.Dispose();
                    return (int)shared.Size;
                }
            }

            entities.Dispose();
            return 1;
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