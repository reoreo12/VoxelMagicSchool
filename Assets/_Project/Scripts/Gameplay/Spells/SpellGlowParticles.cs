// 마법진 빛 알갱이 (바닥 마법진의 솟는 복셀·불꽃 공용): 코드로 만든 파티클 시스템 하나에 위치·속도·색·크기를 정해 하나씩 뿜는다.
// 알갱이는 작은 정육면체(복셀)이고, 수명 동안 작아지며 사라진다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class SpellGlowParticles
    {
        private readonly ParticleSystem _system;

        public SpellGlowParticles(Transform parent, string name, Material material, float gravity, int maxParticles = 4000)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            _system = go.AddComponent<ParticleSystem>();
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            var emission = _system.emission;
            emission.enabled = false;
            var shape = _system.shape;
            shape.enabled = false;

            var size = _system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var color = _system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _system.Play();
        }

        public bool IsAlive => _system != null;

        public void Emit(Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            if (_system == null) return;
            if (!_system.isPlaying) _system.Play();
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = lifetime,
                startColor = color,
                applyShapeToPosition = false
            };
            _system.Emit(p, 1);
        }

        /// <summary>획(0~1 점들)을 따라 간격마다 점을 고른다. toWorld로 옮긴 뒤 간격을 잰다.</summary>
        public static void Sample(System.Collections.Generic.IReadOnlyList<Vector2> stroke, System.Func<Vector2, Vector3> toWorld,
            float spacing, System.Collections.Generic.List<Vector3> into)
        {
            if (stroke == null || stroke.Count == 0) return;
            Vector3 prev = toWorld(stroke[0]);
            into.Add(prev);
            float carry = 0f;
            for (int i = 1; i < stroke.Count; i++)
            {
                Vector3 next = toWorld(stroke[i]);
                float length = Vector3.Distance(prev, next);
                float d = spacing - carry;
                while (d <= length)
                {
                    into.Add(Vector3.Lerp(prev, next, d / length));
                    d += spacing;
                }
                carry = length - (d - spacing);
                prev = next;
            }
        }
    }
}
