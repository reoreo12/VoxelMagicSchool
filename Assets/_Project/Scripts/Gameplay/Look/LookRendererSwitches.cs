// 렌더러 기능 켜고 끄기 (SSAO·높이 안개): 촬영 모드 토글과 씬 종류에 맞춰 PC_Renderer의 기능을 실행 중에만 바꾸고,
// 씬을 떠나거나 플레이를 멈추면 처음 상태로 되돌린다 (렌더러 에셋은 플레이를 멈춰도 되돌아가지 않으므로).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(LookRig))]
    public sealed class LookRendererSwitches : MonoBehaviour
    {
        [SerializeField, Tooltip("PC_Renderer의 SSAO 기능 이름")] private string _ssaoFeature = "ScreenSpaceAmbientOcclusion";
        [SerializeField, Tooltip("PC_Renderer의 높이 안개 기능 이름")] private string _heightFogFeature = "HeightFog";

        private readonly Dictionary<ScriptableRendererFeature, bool> _original = new Dictionary<ScriptableRendererFeature, bool>();
        private LookRig _rig;

        private void Awake() => _rig = GetComponent<LookRig>();

        private void OnEnable()
        {
            _rig.Settings.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            _rig.Settings.Changed -= Apply;
            foreach (var pair in _original)
                if (pair.Key != null) pair.Key.SetActive(pair.Value);
            _original.Clear();
        }

        private void Apply()
        {
            var settings = _rig.Settings;
            bool outdoor = _rig.Kind == LookSceneKind.Outdoor;
            Set(_ssaoFeature, settings.Ssao && _rig.Kind != LookSceneKind.Corridor2D);
            Set(_heightFogFeature, settings.HeightFog && settings.FollowTime && outdoor);
        }

        private void Set(string featureName, bool active)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)) return;
            foreach (var data in asset.rendererDataList)
            {
                if (data == null) continue;
                foreach (var feature in data.rendererFeatures)
                {
                    if (feature == null || feature.name != featureName) continue;
                    if (!_original.ContainsKey(feature)) _original[feature] = feature.isActive;
                    feature.SetActive(active);
                }
            }
        }
    }
}
