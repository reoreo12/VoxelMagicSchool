// 가려짐 A 대상 표시: 이 물체(자식 MeshRenderer 포함)가 카메라와 플레이어 사이에 오면 도트로 비운다 (DESIGN_LOOKDEV 5-2).
// 이름 앞부분 목록(LookConfig)에 맞는 나무·바위는 이것 없이도 대상이 된다. 새 물체를 대상으로 넣을 때 붙인다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DitherOccluder : MonoBehaviour
    {
    }
}
