// 주문 쪽 작은 인터페이스 모음: 음성 유사도 다리(IPhraseSimilarity), 느려질 수 있는 대상(ISlowable), UI가 부르는 음성 설정(IVoiceSettingsPort).
// Core는 VoiceSTT를 모르므로 Gameplay가 이 인터페이스들을 구현해 끼워 넣는다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public interface IPhraseSimilarity
    {
        /// <summary>받아쓴 글자와 목표 글자의 유사도 0~1.</summary>
        float Similarity(string recognized, string target);
    }

    public interface ISlowable
    {
        /// <summary>속도 배율 (1 = 원래대로).</summary>
        void SetSpeedMultiplier(float multiplier);
    }

    public interface IVoiceSettingsPort
    {
        bool IsVoiceEnabled { get; }
        /// <summary>엔진을 불러와 예열까지 끝났는지.</summary>
        bool IsReady { get; }
        bool IsMicrophoneAvailable { get; }
        IReadOnlyList<string> Devices { get; }
        string CurrentDevice { get; }
        PushToTalkMode Mode { get; }

        /// <summary>설정이나 상태(준비·마이크)가 바뀔 때.</summary>
        event Action Changed;

        void SetVoiceEnabled(bool enabled);
        void SetDevice(string device);
        void SetMode(PushToTalkMode mode);
        void RefreshDevices();
    }

    /// <summary>받아쓴 글자로 음성 판정 후보를 만든다. 모든 음성 주문과 비교한다 (안 배운 주문도 알아들어야 NotLearned로 실패시킨다).</summary>
    public static class VoiceSpellCandidates
    {
        public static List<SpellCandidate> Build(IEnumerable<SpellDefinition> voiceSpells, string transcript, IPhraseSimilarity similarity)
        {
            var list = new List<SpellCandidate>();
            if (voiceSpells == null || similarity == null || string.IsNullOrWhiteSpace(transcript)) return list;
            foreach (var spell in voiceSpells)
                if (spell != null && spell.EverydayCastable)
                    list.Add(new SpellCandidate(spell, similarity.Similarity(transcript, spell.Phrase)));
            return list;
        }
    }
}
