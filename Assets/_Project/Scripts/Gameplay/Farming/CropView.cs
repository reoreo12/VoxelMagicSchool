// 작물 하나의 모양. 상태에 맞는 모양(심은 씨앗 → 물 준 씨앗 → 다 자람)을 보여 주고, 자랄 때 짧게 커지는 연출을 한다.
// 씨앗에 FBX 모양(ItemModel)이 있으면 그것을 바닥 맞춤으로, 없으면 옛 새싹/다 자란 프리팹을 쓴다. 크기 연출은 바깥 그릇에만 건다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class CropView : MonoBehaviour
    {
        private const float GrowStartScale = 0.3f;

        private GameObject _visual;
        private float _growDuration;
        private float _growTimer;

        public void Show(FarmPlot plot, float growAnimationSeconds, bool animate, float soilHeight = 0f)
        {
            if (_visual != null) Destroy(_visual);
            _visual = Build(plot, soilHeight);
            if (_visual == null) return;

            _growDuration = growAnimationSeconds;
            _growTimer = animate && growAnimationSeconds > 0f ? growAnimationSeconds : 0f;
            ApplyGrowScale();
        }

        // 그릇(Visual) 아래에 모양을 둔다. 그릇 크기만 연출이 바꾸므로 모양 자체의 크기·회전은 그대로 남는다.
        private GameObject Build(FarmPlot plot, float soilHeight)
        {
            var model = ModelFor(plot);
            if (model != null)
            {
                var holder = new GameObject("Visual");
                holder.transform.SetParent(transform, false);
                holder.transform.localPosition = new Vector3(0f, soilHeight, 0f); // 흙 윗면 위에
                ItemModelPlacement.Create(model, holder.transform, "Model");
                return holder;
            }

            var prefab = plot.IsGrown ? plot.Seed.GrownPrefab : plot.Seed.SproutPrefab;
            if (prefab == null) return null;
            var visual = Instantiate(prefab, transform);
            visual.transform.localPosition = Vector3.zero;
            return visual;
        }

        // 다 자람 → 다 자란 모양, 물 줌 → 물 준 모양(없으면 심은 모양), 아니면 심은 모양. 해당 칸이 비면 null(옛 프리팹).
        private static ItemModel ModelFor(FarmPlot plot)
        {
            var seed = plot.Seed;
            if (plot.IsGrown) return seed.GrownModel.IsSet ? seed.GrownModel : null;
            if (plot.IsWatered && seed.WateredModel.IsSet) return seed.WateredModel;
            return seed.PlantedModel.IsSet ? seed.PlantedModel : null;
        }

        private void Update()
        {
            if (_growTimer <= 0f) return;
            _growTimer -= Time.deltaTime;
            ApplyGrowScale();
        }

        private void ApplyGrowScale()
        {
            if (_visual == null) return;
            float t = _growDuration > 0f ? 1f - Mathf.Clamp01(_growTimer / _growDuration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);
            _visual.transform.localScale = Vector3.one * Mathf.Lerp(GrowStartScale, 1f, eased);
        }
    }
}
