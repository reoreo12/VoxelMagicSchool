// 시간대를 씬에 쓰는 담당 (바깥 씬만): 방향광(해·달)의 각도·색·세기·그림자, 주변광 3색, 하늘 반사, 거리 안개, 높이 안개 값, 카메라 배경색.
// 각도는 끊어 바뀐 새 값으로 짧게 돌아간다. 치트로 끄면 씬에 원래 있던 값으로 되돌린다 (플레이를 멈추면 씬 값은 Unity가 되돌림).
using UnityEngine;
using UnityEngine.Rendering;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(LookRig))]
    public sealed class SkyDriver : MonoBehaviour
    {
        private static readonly int HeightFogId = Shader.PropertyToID("_VMHeightFog");
        private static readonly int HeightFogColorId = Shader.PropertyToID("_VMHeightFogColor");

        [SerializeField, Tooltip("비우면 RenderSettings.sun 또는 씬의 첫 방향광")] private Light _sun;
        [SerializeField, Tooltip("비우면 쿼터뷰 카메라 또는 Main Camera")] private Camera _camera;

        private LookRig _rig;
        private Snapshot _original;
        private bool _applied;
        private Quaternion _turnFrom;
        private Quaternion _turnTo;
        private float _turnTime = -1f;

        private void Awake()
        {
            _rig = GetComponent<LookRig>();
            if (_sun == null) _sun = RenderSettings.sun != null ? RenderSettings.sun : FindDirectional();
            if (_camera == null)
            {
                var quarter = FindFirstObjectByType<QuarterViewCamera>();
                _camera = quarter != null ? quarter.GetComponent<Camera>() : Camera.main;
            }
            _original = Snapshot.Take(_sun, _camera);
        }

        private void OnEnable() => _rig.SkyUpdated += Apply;

        private void OnDisable()
        {
            _rig.SkyUpdated -= Apply;
            Restore();
        }

        private void Apply()
        {
            if (_rig.Kind != LookSceneKind.Outdoor || !_rig.Settings.FollowTime)
            {
                Restore();
                return;
            }
            var sky = _rig.Sky;
            ApplyLight(sky);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky.AmbientSky;
            RenderSettings.ambientEquatorColor = sky.AmbientEquator;
            RenderSettings.ambientGroundColor = sky.AmbientGround;
            RenderSettings.reflectionIntensity = sky.ReflectionIntensity;

            bool fog = _rig.Settings.Fog;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = sky.FogColor;
            RenderSettings.fogDensity = sky.FogDensity;

            var config = _rig.Config;
            Shader.SetGlobalVector(HeightFogId, new Vector4(_rig.HeightFogTop, config.HeightFogThickness, config.HeightFogDensity, config.HeightFogOpacity * sky.HeightFogAmount));
            Shader.SetGlobalColor(HeightFogColorId, sky.FogColor);

            if (_camera != null && _rig.Config.BackgroundFromFog)
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = fog ? sky.FogColor : sky.AmbientSky;
            }
            _applied = true;
        }

        private void ApplyLight(SkyState sky)
        {
            if (_sun == null) return;
            var target = Quaternion.Euler(sky.LightPitch, sky.LightYaw, 0f);
            float seconds = _rig.Config.LightTurnSeconds;
            if (!_applied || seconds <= 0f)
            {
                _sun.transform.rotation = _turnTo = target;
                _turnTime = -1f;
            }
            else
            {
                if (Quaternion.Angle(target, _turnTo) > 0.01f)
                {
                    _turnFrom = _sun.transform.rotation;
                    _turnTo = target;
                    _turnTime = 0f;
                }
                if (_turnTime >= 0f)
                {
                    _turnTime += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_turnTime / seconds));
                    _sun.transform.rotation = Quaternion.Slerp(_turnFrom, _turnTo, k);
                    if (k >= 1f) _turnTime = -1f;
                }
            }
            _sun.color = sky.LightColor;
            _sun.intensity = sky.LightIntensity;
            _sun.shadowStrength = sky.ShadowStrength;
        }

        private void Restore()
        {
            if (!_applied) return;
            _original.Restore(_sun, _camera);
            _applied = false;
        }

        private static Light FindDirectional()
        {
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return light;
            return null;
        }

        // 시간대를 끌 때 되돌릴 씬 원래 값.
        private struct Snapshot
        {
            private Quaternion _sunRotation;
            private Color _sunColor;
            private float _sunIntensity;
            private float _shadowStrength;
            private AmbientMode _ambientMode;
            private Color _ambientSky, _ambientEquator, _ambientGround, _ambientLight;
            private SphericalHarmonicsL2 _ambientProbe;
            private float _reflectionIntensity;
            private bool _fog;
            private FogMode _fogMode;
            private Color _fogColor;
            private float _fogDensity;
            private CameraClearFlags _clearFlags;
            private Color _background;

            public static Snapshot Take(Light sun, Camera camera)
            {
                var s = new Snapshot
                {
                    _ambientMode = RenderSettings.ambientMode,
                    _ambientSky = RenderSettings.ambientSkyColor,
                    _ambientEquator = RenderSettings.ambientEquatorColor,
                    _ambientGround = RenderSettings.ambientGroundColor,
                    _ambientLight = RenderSettings.ambientLight,
                    _ambientProbe = RenderSettings.ambientProbe,
                    _reflectionIntensity = RenderSettings.reflectionIntensity,
                    _fog = RenderSettings.fog,
                    _fogMode = RenderSettings.fogMode,
                    _fogColor = RenderSettings.fogColor,
                    _fogDensity = RenderSettings.fogDensity,
                };
                if (sun != null)
                {
                    s._sunRotation = sun.transform.rotation;
                    s._sunColor = sun.color;
                    s._sunIntensity = sun.intensity;
                    s._shadowStrength = sun.shadowStrength;
                }
                if (camera != null)
                {
                    s._clearFlags = camera.clearFlags;
                    s._background = camera.backgroundColor;
                }
                return s;
            }

            public void Restore(Light sun, Camera camera)
            {
                RenderSettings.ambientMode = _ambientMode;
                RenderSettings.ambientSkyColor = _ambientSky;
                RenderSettings.ambientEquatorColor = _ambientEquator;
                RenderSettings.ambientGroundColor = _ambientGround;
                RenderSettings.ambientLight = _ambientLight;
                RenderSettings.ambientProbe = _ambientProbe;
                RenderSettings.reflectionIntensity = _reflectionIntensity;
                RenderSettings.fog = _fog;
                RenderSettings.fogMode = _fogMode;
                RenderSettings.fogColor = _fogColor;
                RenderSettings.fogDensity = _fogDensity;
                if (sun != null)
                {
                    sun.transform.rotation = _sunRotation;
                    sun.color = _sunColor;
                    sun.intensity = _sunIntensity;
                    sun.shadowStrength = _shadowStrength;
                }
                if (camera != null)
                {
                    camera.clearFlags = _clearFlags;
                    camera.backgroundColor = _background;
                }
            }
        }
    }
}
