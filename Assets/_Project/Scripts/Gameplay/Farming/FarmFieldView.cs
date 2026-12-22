// FarmGrid 이벤트를 받아 작물 모양(CropView)을 만들고, 바꾸고, 지운다. 격자는 씬을 넘어 유지되므로 연결할 때 이미 심긴 작물을 먼저 그린다.
// 흙 속 작물을 뽑으면 뽑힌 모양을 정해진 시간(실제 초) 보여 준 뒤 FarmService.FinishPull로 수확을 끝낸다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class FarmFieldView : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private FarmField _field;
        [SerializeField] private Transform _cropRoot;

        private readonly Dictionary<FarmPlot, CropView> _views = new Dictionary<FarmPlot, CropView>();
        private FarmGrid _grid;
        private float _growSeconds;
        private float _soilHeight;
        private FarmService _farm;
        private FarmConfig _config;
        private float _pullTimer = -1f;

        public void Bind(GameContext context)
        {
            _grid = context.FarmGrid;
            _farm = context.Farm;
            _config = context.FarmConfig;
            _growSeconds = _config.GrowAnimationSeconds;
            _soilHeight = _config.SoilSurfaceHeight;
            _grid.PlotAdded += OnPlotAdded;
            _grid.PlotChanged += OnPlotChanged;
            _grid.PlotRemoved += OnPlotRemoved;
            _farm.PullStarted += OnPullStarted;
            foreach (var plot in _grid.Plots) AddView(plot, animate: false);
        }

        private void OnDestroy()
        {
            if (_farm != null)
            {
                _farm.PullStarted -= OnPullStarted;
                _farm.FinishPull(); // 뽑는 중에 씬이 내려가면 바로 끝내 입력이 막힌 채 남지 않게
            }
            if (_grid == null) return;
            _grid.PlotAdded -= OnPlotAdded;
            _grid.PlotChanged -= OnPlotChanged;
            _grid.PlotRemoved -= OnPlotRemoved;
        }

        private void OnPullStarted(FarmPlot plot)
        {
            if (this == null) { OnDestroy(); return; }
            if (_views.TryGetValue(plot, out var view))
                view.ShowReveal(plot, _soilHeight, _config.PullPopStartScale, _config.PullPopSeconds);
            _pullTimer = _config.PullRevealSeconds;
        }

        private void Update()
        {
            if (_pullTimer < 0f) return;
            _pullTimer -= Time.unscaledDeltaTime;
            if (_pullTimer > 0f) return;
            _pullTimer = -1f;
            _farm.FinishPull(); // 인벤토리에 넣고 칸을 비움 → PlotRemoved로 모양도 사라짐
        }

        private void OnPlotAdded(FarmPlot plot)
        {
            if (this == null) { OnDestroy(); return; } // 꺼진 채 씬이 내려간 구독자 정리 (격자는 씬을 넘어 유지)
            AddView(plot, animate: true);
        }

        private void AddView(FarmPlot plot, bool animate)
        {
            if (_views.ContainsKey(plot)) return;
            var go = new GameObject($"Crop_{plot.Seed.Id}_{plot.Id}");
            go.transform.SetParent(_cropRoot, false);
            go.transform.position = _field.AreaCenter(plot.Origin, plot.Size);
            go.transform.rotation = Quaternion.Euler(0f, FarmPlacement.Yaw(plot.Facing), 0f); // 심은 방향으로 모양을 돌림
            var view = go.AddComponent<CropView>();
            view.Show(plot, _growSeconds, animate, _soilHeight);
            _views.Add(plot, view);
        }

        private void OnPlotChanged(FarmPlot plot)
        {
            if (this == null) { OnDestroy(); return; }
            if (_views.TryGetValue(plot, out var view)) view.Show(plot, _growSeconds, animate: plot.IsGrown, _soilHeight);
        }

        private void OnPlotRemoved(FarmPlot plot)
        {
            if (this == null) { OnDestroy(); return; }
            if (!_views.TryGetValue(plot, out var view)) return;
            _views.Remove(plot);
            Destroy(view.gameObject);
        }
    }
}
