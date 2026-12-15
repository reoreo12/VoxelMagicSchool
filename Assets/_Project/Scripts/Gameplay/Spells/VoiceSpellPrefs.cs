// 음성 주문 기기 설정(음성 켬/끔·마이크 장치·누르기 방식)을 PlayerPrefs에 저장한다. 세이브 슬롯과 무관한 이 컴퓨터의 설정.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class VoiceSpellPrefs
    {
        private const string EnabledKey = "VoiceSpell.Enabled";
        private const string DeviceKey = "VoiceSpell.Device";
        private const string ModeKey = "VoiceSpell.Mode";

        public bool Enabled { get; private set; } = true;
        public string Device { get; private set; } = "";
        public PushToTalkMode Mode { get; private set; } = PushToTalkMode.Hold;

        public static VoiceSpellPrefs Load()
        {
            return new VoiceSpellPrefs
            {
                Enabled = PlayerPrefs.GetInt(EnabledKey, 1) != 0,
                Device = PlayerPrefs.GetString(DeviceKey, ""),
                Mode = (PushToTalkMode)PlayerPrefs.GetInt(ModeKey, (int)PushToTalkMode.Hold)
            };
        }

        public void SetEnabled(bool enabled) { Enabled = enabled; PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0); PlayerPrefs.Save(); }
        public void SetDevice(string device) { Device = device ?? ""; PlayerPrefs.SetString(DeviceKey, Device); PlayerPrefs.Save(); }
        public void SetMode(PushToTalkMode mode) { Mode = mode; PlayerPrefs.SetInt(ModeKey, (int)mode); PlayerPrefs.Save(); }
    }
}
