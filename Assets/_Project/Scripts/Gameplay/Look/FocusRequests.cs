// 초점 흐림의 초점 요청 목록 (DESIGN_LOOKDEV 4-1): 크리처 대화·과외가 "이 대상 쪽으로 초점"을 넣고, 가장 최근 요청이 이긴다.
// 요청마다 "아직 유효한지" 검사를 받아 두어, 대화가 어떤 길로 끝나든 따로 빼지 않아도 저절로 빠진다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public static class FocusRequests
    {
        private readonly struct Request
        {
            public Request(object owner, Transform subject, Func<bool> isAlive)
            {
                Owner = owner;
                Subject = subject;
                IsAlive = isAlive;
            }

            public object Owner { get; }
            public Transform Subject { get; }
            public Func<bool> IsAlive { get; }
        }

        private static readonly List<Request> Requests = new List<Request>();

        /// <summary>요청을 넣는다. 같은 주인의 이전 요청은 바뀐다. isAlive가 false를 돌려주면 빠진다.</summary>
        public static void Push(object owner, Transform subject, Func<bool> isAlive)
        {
            if (owner == null || subject == null) return;
            Remove(owner);
            Requests.Add(new Request(owner, subject, isAlive));
        }

        public static void Remove(object owner) => Requests.RemoveAll(r => ReferenceEquals(r.Owner, owner));

        /// <summary>지금 이기는 요청의 대상. 끝난 요청은 여기서 정리한다.</summary>
        public static bool TryGetSubject(out Transform subject)
        {
            for (int i = Requests.Count - 1; i >= 0; i--)
            {
                var r = Requests[i];
                bool ownerGone = r.Owner is UnityEngine.Object unityOwner && unityOwner == null; // 파괴된 컴포넌트
                bool alive = r.Subject != null && !ownerGone && (r.IsAlive == null || r.IsAlive());
                if (alive)
                {
                    subject = r.Subject;
                    return true;
                }
                Requests.RemoveAt(i);
            }
            subject = null;
            return false;
        }

        // 도메인 리로드 없이 플레이에 들어가도 지난 플레이의 요청이 남지 않게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Requests.Clear();
    }
}
