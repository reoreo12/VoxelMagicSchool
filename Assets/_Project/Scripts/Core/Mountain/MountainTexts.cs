// 뒷산 화면 문구 모음 (채집·포획).
namespace VoxelMagic.Core
{
    public static class MountainTexts
    {
        public const string Pick = "줍기";

        public const string AfterSchool = "방과후";
        public const string Night = "밤";
        public static string TimeName(TimeOfDay time) => time == TimeOfDay.Night ? Night : AfterSchool;

        public const string Capture = "포획";
        public const string CapturedFormat = "{0} 포획!";
        public const string Missed = "놓쳤다";
        public const string Drawing = "마법진을 그리는 중…";
    }
}
