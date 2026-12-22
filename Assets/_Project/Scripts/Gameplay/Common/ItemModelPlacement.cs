// 아이템 3D 모양(ItemModel)을 부모 아래에 바닥 맞춤으로 놓는 공용 도우미. 채집 재료·밭 작물이 같이 쓴다.
// 회전·크기를 적용한 메시 경계 상자의 가장 낮은 곳이 부모 원점(지면)에 닿게 올리고, 묻힘(sink)만큼 내린다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public static class ItemModelPlacement
    {
        /// <summary>부모 아래에 메시·공용 머티리얼 한 벌을 바닥 맞춤으로 만든다. 모양이 없으면 null.</summary>
        public static GameObject Create(ItemModel model, Transform parent, string name)
        {
            if (model == null || !model.IsSet) return null;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = model.Mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = model.Material; // 공용 머티리얼 그대로(SRP Batcher 묶음 유지)
            Place(go.transform, model.Mesh, model.Scale, model.Rotation, model.Sink);
            return go;
        }

        /// <summary>메시를 담은 트랜스폼의 크기·회전을 넣고, 바닥이 부모 원점에 닿게 높이를 맞춘다.</summary>
        public static void Place(Transform target, Mesh mesh, Vector3 scale, Quaternion rotation, float sink = 0f)
        {
            target.localScale = scale;
            target.localRotation = rotation;
            float bottom = mesh != null ? LowestY(mesh.bounds, scale, rotation) : -scale.y * 0.5f;
            target.localPosition = new Vector3(0f, -bottom - sink, 0f);
        }

        /// <summary>회전·크기를 적용한 메시 경계 상자의 가장 낮은 y (로컬 기준).</summary>
        public static float LowestY(Bounds bounds, Vector3 scale, Quaternion rotation)
        {
            float lowest = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                float y = (rotation * Vector3.Scale(corner, scale)).y;
                if (y < lowest) lowest = y;
            }
            return lowest;
        }
    }
}
