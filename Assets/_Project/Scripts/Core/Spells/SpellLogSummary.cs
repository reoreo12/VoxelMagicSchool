// 시전 기록 묶음을 최종 보고용 숫자로 요약한다 (주문별 성공률, 실패 이유, 받아쓰기 시간, 첫 시전 시간, 마이크).
using System.Collections.Generic;
using System.Text;

namespace VoxelMagic.Core
{
    public sealed class SpellLogSummary
    {
        public sealed class SpellRow
        {
            public string Spell;
            public int Attempts;
            public int Successes;
            public float Rate => Attempts > 0 ? (float)Successes / Attempts : 0f;
        }

        private readonly List<SpellRow> _rows = new List<SpellRow>();
        private readonly Dictionary<string, int> _failures = new Dictionary<string, int>();
        private readonly HashSet<string> _mics = new HashSet<string>();

        public IReadOnlyList<SpellRow> Rows => _rows;
        public IReadOnlyDictionary<string, int> Failures => _failures;
        public IEnumerable<string> Mics => _mics;
        public int Total { get; private set; }
        public int VoiceAttempts { get; private set; }
        public int VoiceSuccesses { get; private set; }
        /// <summary>받아쓰기 ms (음성, 값이 있는 시도만). 없으면 -1</summary>
        public double AverageTranscribeMs { get; private set; } = -1;
        public double MaxTranscribeMs { get; private set; } = -1;
        /// <summary>이번 실행 첫 받아쓰기 ms (voiceIndex 1). 없으면 -1</summary>
        public double FirstTranscribeMs { get; private set; } = -1;
        /// <summary>첫 시전을 뺀 나머지 평균 (예열 비교용). 없으면 -1</summary>
        public double LaterAverageTranscribeMs { get; private set; } = -1;

        /// <summary>시도를 요약한다. 취소(Cancelled)는 시도로 세지 않는다.</summary>
        public static SpellLogSummary From(IEnumerable<SpellAttemptRecord> records)
        {
            var summary = new SpellLogSummary();
            var byId = new Dictionary<string, SpellRow>();
            double sum = 0, laterSum = 0;
            int count = 0, laterCount = 0;
            foreach (var r in records)
            {
                if (r == null || r.outcome == SpellCastOutcome.Cancelled.ToString()) continue;
                summary.Total++;
                string key = string.IsNullOrEmpty(r.spell) ? "(없음)" : r.spell;
                if (!byId.TryGetValue(key, out var row))
                {
                    row = new SpellRow { Spell = key };
                    byId.Add(key, row);
                    summary._rows.Add(row);
                }
                row.Attempts++;
                if (r.IsSuccess) row.Successes++;
                else summary._failures[r.outcome] = summary._failures.TryGetValue(r.outcome, out int n) ? n + 1 : 1;

                if (!r.IsVoice) continue;
                summary.VoiceAttempts++;
                if (r.IsSuccess) summary.VoiceSuccesses++;
                if (!string.IsNullOrEmpty(r.mic)) summary._mics.Add(r.mic);
                if (r.transcribeMs < 0) continue;
                sum += r.transcribeMs; count++;
                if (r.transcribeMs > summary.MaxTranscribeMs) summary.MaxTranscribeMs = r.transcribeMs;
                if (r.voiceIndex == 1) summary.FirstTranscribeMs = r.transcribeMs;
                else { laterSum += r.transcribeMs; laterCount++; }
            }
            if (count > 0) summary.AverageTranscribeMs = sum / count;
            if (laterCount > 0) summary.LaterAverageTranscribeMs = laterSum / laterCount;
            return summary;
        }

        public string ToReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"시도 {Total}번 (음성 {VoiceAttempts}번, 그중 성공 {VoiceSuccesses}번)");
            foreach (var row in _rows)
                sb.AppendLine($"  {row.Spell}: {row.Successes}/{row.Attempts} 성공 ({row.Rate * 100f:0}%)");
            if (_failures.Count > 0)
            {
                sb.Append("실패 이유:");
                foreach (var pair in _failures) sb.Append($" {pair.Key} {pair.Value}");
                sb.AppendLine();
            }
            if (AverageTranscribeMs >= 0)
                sb.AppendLine($"받아쓰기 평균 {AverageTranscribeMs:0} ms, 최대 {MaxTranscribeMs:0} ms");
            if (FirstTranscribeMs >= 0)
                sb.AppendLine($"첫 시전 {FirstTranscribeMs:0} ms / 나머지 평균 {(LaterAverageTranscribeMs >= 0 ? LaterAverageTranscribeMs.ToString("0") : "-")} ms");
            if (_mics.Count > 0) sb.AppendLine("마이크: " + string.Join(", ", _mics));
            return sb.ToString();
        }
    }
}
