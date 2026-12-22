// 3D 모양이 있는 아이템. 획득 창·아이콘 굽기는 아이템 종류를 몰라도 이 창구로 모양을 얻는다.
using UnityEngine;

namespace VoxelMagic.Core
{
    public interface IHasItemModel
    {
        /// <summary>획득 창·아이콘에 쓸 모양. 비어 있으면(IsSet false) 모양 없음.</summary>
        ItemModel DisplayModel { get; }

        /// <summary>모양 대신 통째로 쓸 프리팹(예: 산삼 뿌리까지 있는 FBX). 없으면 null.</summary>
        GameObject DisplayPrefab { get; }
    }
}
