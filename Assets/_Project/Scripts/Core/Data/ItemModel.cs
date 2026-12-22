// 아이템의 3D 모양 한 벌(메시·머티리얼·크기·회전·묻힘). 물고기·작물·채집 재료가 같이 쓰는 데이터 묶음.
// Blender FBX는 Z가 위라 메시만 쓸 때 회전 X −90을 넣는다. 묻힘(sink)은 바닥에서 아래로 내리는 거리(m).
using System;
using UnityEngine;

namespace VoxelMagic.Core
{
    [Serializable]
    public sealed class ItemModel
    {
        [SerializeField] private Mesh _mesh;
        [SerializeField] private Material _material;
        [SerializeField] private Vector3 _scale = Vector3.one;
        [Tooltip("메시 회전 (Blender FBX는 Z가 위라 X -90)")]
        [SerializeField] private Vector3 _rotation = new Vector3(-90f, 0f, 0f);
        [Tooltip("바닥에 맞춘 뒤 이만큼 아래로 묻는다 (m)")]
        [SerializeField, Min(0f)] private float _sink;

        public ItemModel() { }

        public ItemModel(Mesh mesh, Material material, Vector3 scale, Quaternion rotation)
        {
            _mesh = mesh;
            _material = material;
            _scale = scale;
            _rotation = rotation.eulerAngles;
        }

        public Mesh Mesh => _mesh;
        public Material Material => _material;
        public Vector3 Scale => _scale;
        public Quaternion Rotation => Quaternion.Euler(_rotation);
        public float Sink => _sink;
        public bool IsSet => _mesh != null && _material != null;
    }
}
