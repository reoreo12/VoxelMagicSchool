// 시전 기록 메뉴: 가장 최근 jsonl(또는 전체)을 읽어 주문별 성공률·받아쓰기 시간을 콘솔에 요약하고, 기록 폴더를 연다. 최종 보고 숫자의 출처.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    public static class SpellLogMenu
    {
        private const string MenuRoot = "VoxelMagic/주문/";

        [MenuItem(MenuRoot + "기록 요약 (가장 최근 파일)")]
        public static void SummarizeLatestMenu() => Debug.Log(SummarizeLatest());

        [MenuItem(MenuRoot + "기록 요약 (모든 파일)")]
        public static void SummarizeAllMenu() => Debug.Log(Summarize(LogFiles()));

        [MenuItem(MenuRoot + "기록 폴더 열기")]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(SpellAttemptLogger.Folder);
            EditorUtility.RevealInFinder(SpellAttemptLogger.Folder);
        }

        public static string SummarizeLatest() => Summarize(LogFiles().Take(1).ToList());

        /// <summary>파일들을 읽어 요약 글을 돌려준다 (최근 파일이 앞).</summary>
        public static string Summarize(IReadOnlyList<string> files)
        {
            if (files.Count == 0) return $"[주문 기록] 기록 파일이 없습니다: {SpellAttemptLogger.Folder}";
            var records = new List<SpellAttemptRecord>();
            foreach (var file in files) records.AddRange(Read(file));
            string names = string.Join(", ", files.Select(Path.GetFileName));
            return $"[주문 기록] {names}\n" + SpellLogSummary.From(records).ToReport();
        }

        public static IEnumerable<SpellAttemptRecord> Read(string file)
        {
            foreach (var line in File.ReadAllLines(file))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                SpellAttemptRecord record = null;
                try { record = JsonUtility.FromJson<SpellAttemptRecord>(line); }
                catch (System.ArgumentException) { }
                if (record != null) yield return record;
            }
        }

        private static List<string> LogFiles()
        {
            if (!Directory.Exists(SpellAttemptLogger.Folder)) return new List<string>();
            return Directory.GetFiles(SpellAttemptLogger.Folder, "spell_*.jsonl")
                .OrderByDescending(File.GetLastWriteTimeUtc).ToList();
        }
    }
}
