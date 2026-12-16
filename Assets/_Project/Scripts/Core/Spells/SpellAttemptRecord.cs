// 시전 기록 한 줄 (jsonl, JsonUtility 직렬화 전용이라 필드를 공개). 실제 테스트 보고(성공률·받아쓰기 시간)의 원자료.
// 음성 받아쓰기 정보(ms·마이크)는 음성 시도일 때만 채운다. 녹음 소리는 담지 않는다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    [Serializable]
    public sealed class SpellCandidateRecord
    {
        public string id;
        public float score;
    }

    [Serializable]
    public sealed class SpellAttemptRecord
    {
        /// <summary>실제 시각 (ISO 8601)</summary>
        public string time;
        public string scene;
        public int gameDay;
        /// <summary>게임 시각 "HH:mm" (시계가 없으면 빈 칸)</summary>
        public string gameTime;
        public string input;
        public string transcript;
        public string spell;
        public float similarity;
        public string outcome;
        public List<SpellCandidateRecord> candidates = new List<SpellCandidateRecord>();
        /// <summary>이번 실행에서 몇 번째 받아쓰기인지 (1 = 첫 시전, 예열 확인용). 음성이 아니면 0</summary>
        public int voiceIndex;
        public double transcribeMs = -1;
        public double totalLatencyMs = -1;
        public double audioSec = -1;
        public string mic;
        public string sttError;
        // 마법진 (마법진 C5): 누가 열었는지·그린 시간·획 수·가장 비슷한 도안과 점수(전체·원·안쪽, 나누지 않았으면 -1)
        public string circleCause;
        public float drawSeconds = -1f;
        public int strokeCount = -1;
        public string circleTemplate;
        public float circleScore = -1f;
        public float circleRingScore = -1f;
        public float circleInnerScore = -1f;

        public bool IsVoice => input == SpellInputKind.Voice.ToString();
        public bool IsSuccess => outcome == SpellCastOutcome.Success.ToString();

        /// <summary>판정 결과로 기록을 만든다. 받아쓰기 정보는 SetVoice로 덧붙인다.</summary>
        public static SpellAttemptRecord From(SpellAttempt attempt, DateTime now, string scene, int gameDay, string gameTime, int maxCandidates)
        {
            var record = new SpellAttemptRecord
            {
                time = now.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                scene = scene ?? string.Empty,
                gameDay = gameDay,
                gameTime = gameTime ?? string.Empty,
                input = attempt.Input.ToString(),
                transcript = attempt.Transcript,
                spell = attempt.Best != null ? attempt.Best.Id : string.Empty,
                similarity = attempt.Similarity,
                outcome = attempt.Outcome.ToString(),
                mic = string.Empty,
                sttError = string.Empty,
            };
            var sorted = new List<SpellCandidate>(attempt.Candidates);
            sorted.Sort((a, b) => b.Similarity.CompareTo(a.Similarity));
            for (int i = 0; i < sorted.Count && i < maxCandidates; i++)
                if (sorted[i].Spell != null)
                    record.candidates.Add(new SpellCandidateRecord { id = sorted[i].Spell.Id, score = sorted[i].Similarity });
            return record;
        }

        public void SetCircle(string cause, float drawSec, int strokes, string template, float score, float ring, float inner)
        {
            circleCause = cause ?? string.Empty;
            drawSeconds = drawSec;
            strokeCount = strokes;
            circleTemplate = template ?? string.Empty;
            circleScore = score;
            circleRingScore = ring;
            circleInnerScore = inner;
        }

        public void SetVoice(int index, double transcribe, double totalLatency, double audio, string micName, string error)
        {
            voiceIndex = index;
            transcribeMs = transcribe;
            totalLatencyMs = totalLatency;
            audioSec = audio;
            mic = micName ?? string.Empty;
            sttError = error ?? string.Empty;
        }
    }
}
