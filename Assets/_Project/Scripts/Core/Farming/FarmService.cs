// 텃밭 칸과 선택한 아이템으로 할 수 있는 행동(심기/물 주기/뽑기)을 판단하고 실행한다.
// 안내 문구 판단과 실행 규칙을 여기 모아, Gameplay는 플레이어 앞 칸 계산만 하면 되게 한다.
// 흙 속에서 자라는 작물(뽑기 모양이 있는 씨앗)은 뽑기가 바로 끝나지 않고 "뽑는 중"을 거친다 → Gameplay가 시간이 지나면 FinishPull.
using System;
using UnityEngine;

namespace VoxelMagic.Core
{
    public enum FarmActionType
    {
        None,
        Plant,
        Water,
        Harvest
    }

    public readonly struct FarmAction
    {
        public static readonly FarmAction None = default;

        public FarmActionType Type { get; }
        public bool CanExecute { get; }
        public string Label { get; }
        public string BlockedReason { get; }
        /// <summary>심기: 심을 위치와 크기. 그 외: 대상 작물이 차지한 영역.</summary>
        public Vector2Int Origin { get; }
        public Vector2Int Size { get; }
        public SeedDefinition Seed { get; }
        public FarmPlot Plot { get; }
        /// <summary>심기: 심을 방향 (모양을 이 방향으로 돌림).</summary>
        public FarmFacing Facing { get; }

        public FarmAction(FarmActionType type, bool canExecute, string label, string blockedReason,
            Vector2Int origin, Vector2Int size, SeedDefinition seed, FarmPlot plot, FarmFacing facing = FarmFacing.Up)
        {
            Facing = facing;
            Type = type;
            CanExecute = canExecute;
            Label = label;
            BlockedReason = blockedReason;
            Origin = origin;
            Size = size;
            Seed = seed;
            Plot = plot;
        }
    }

    public sealed class FarmService
    {
        private readonly Inventory _inventory;
        private readonly IRandom _random;
        private readonly GameMessages _messages;
        private FarmPlot _pendingWater;

        /// <summary>물 주기 동작 시작 (애니메이션 재생). 물은 ApplyPendingWater 때 들어간다.</summary>
        public event Action<FarmPlot> WateringStarted;
        public event Action WateringFinished;

        /// <summary>켜면 물 주기가 바로 끝나지 않고 동작(애니메이션)을 거친다. 끄면 예전처럼 즉시 (애니메이션 없는 씬).</summary>
        public bool UseWateringAction { get; set; }
        /// <summary>물 주기 동작 중 (이동·다른 상호작용 막기).</summary>
        public bool IsWatering { get; private set; }

        /// <summary>뽑는 중 시작: 잎 대신 뽑힌 모양을 잠깐 보여 줄 때. 끝나면 PullFinished(이미 인벤토리에 들어간 뒤).</summary>
        public event Action<FarmPlot> PullStarted;
        public event Action<FarmPlot> PullFinished;
        /// <summary>뽑는 중 (이동·다른 상호작용 막기).</summary>
        public bool IsPulling => _pulling != null;
        private FarmPlot _pulling;

        public FarmService(FarmGrid grid, Inventory inventory, IRandom random, GameMessages messages)
        {
            Grid = grid;
            _inventory = inventory;
            _random = random;
            _messages = messages;
        }

        public FarmGrid Grid { get; }

        /// <summary>물 주기 동작 중 물이 들어가는 순간 (애니메이션 이벤트). 한 번만 들어간다.</summary>
        public void ApplyPendingWater()
        {
            if (_pendingWater == null) return;
            Grid.Water(_pendingWater);
            _pendingWater = null;
        }

        /// <summary>물 주기 동작이 끝남. 이벤트를 못 받았어도 물은 이때 들어간다.</summary>
        public void FinishWatering()
        {
            if (!IsWatering) return;
            ApplyPendingWater();
            IsWatering = false;
            WateringFinished?.Invoke();
        }

        /// <summary>그 칸을 대상으로 한 행동 (심기는 그 칸을 시작 칸으로, 돌리지 않음).</summary>
        public FarmAction Resolve(Vector2Int cell, ItemDefinition selected)
            => Resolve(cell, cell, selected, FarmFacing.Up, true, anchorAtCell: true);

        /// <summary>
        /// 플레이어 앞 칸(cell)을 대상으로 한 행동. 심기는 바라보는 방향(facing)으로 모양을 돌리고, 앞 칸에서 그 방향으로 펼친다
        /// (옆으로 넓으면 lateralPositive 쪽으로). 물 주기·뽑기는 앞 칸에 있는 작물 전체가 대상.
        /// </summary>
        public FarmAction Resolve(Vector2Int cell, ItemDefinition selected, FarmFacing facing, bool lateralPositive)
            => Resolve(cell, cell, selected, facing, lateralPositive, anchorAtCell: false);

        /// <summary>
        /// 심기는 앞 칸(cell) 기준, 물 주기·수확은 cropCell(바라보는 쪽에서 찾은 작물 칸)에 있는 작물 기준.
        /// </summary>
        public FarmAction Resolve(Vector2Int cell, Vector2Int cropCell, ItemDefinition selected, FarmFacing facing, bool lateralPositive)
            => Resolve(cell, cropCell, selected, facing, lateralPositive, anchorAtCell: false);

        private FarmAction Resolve(Vector2Int cell, Vector2Int cropCell, ItemDefinition selected, FarmFacing facing, bool lateralPositive, bool anchorAtCell)
        {
            var plot = Grid.GetPlotAt(cropCell);

            if (plot != null && plot.IsGrown)
            {
                bool hasRoom = _inventory.CanAdd(plot.Seed.Produce, 1);
                return new FarmAction(FarmActionType.Harvest, hasRoom, GameTexts.Harvest,
                    hasRoom ? null : GameTexts.InventoryFull, plot.Origin, plot.Size, plot.Seed, plot);
            }

            if (selected is SeedDefinition seed)
            {
                var size = FarmPlacement.RotatedSize(seed.Footprint, facing);
                var origin = anchorAtCell ? cell : FarmPlacement.Origin(cell, size, facing, lateralPositive);
                var result = Grid.CanPlace(origin, size);
                string reason = result switch
                {
                    PlacementResult.OutOfBounds => GameTexts.NotEnoughCells,
                    PlacementResult.Occupied => GameTexts.AlreadyPlanted,
                    _ => null
                };
                return new FarmAction(FarmActionType.Plant, result == PlacementResult.Ok, GameTexts.Plant,
                    reason, origin, size, seed, null, facing);
            }

            if (plot != null)
            {
                bool hasWand = ToolDefinition.IsWand(selected);
                string reason = !hasWand ? GameTexts.NeedWandToWater : plot.IsWatered ? GameTexts.AlreadyWatered : null;
                return new FarmAction(FarmActionType.Water, reason == null, GameTexts.Water,
                    reason, plot.Origin, plot.Size, plot.Seed, plot);
            }

            return FarmAction.None;
        }

        public bool Execute(in FarmAction action)
        {
            if (!action.CanExecute) return false;

            switch (action.Type)
            {
                case FarmActionType.Plant:
                    if (Grid.CanPlace(action.Origin, action.Size) != PlacementResult.Ok) return false;
                    if (!_inventory.TryRemove(action.Seed, 1)) return false;
                    return Grid.TryPlant(action.Seed, action.Origin, action.Facing, out _);

                case FarmActionType.Water:
                    if (!UseWateringAction) return Grid.Water(action.Plot);
                    if (IsWatering) return false;
                    _pendingWater = action.Plot;
                    IsWatering = true;
                    WateringStarted?.Invoke(action.Plot);
                    return true;

                case FarmActionType.Harvest:
                    if (IsPulling) return false;
                    if (action.Plot.Seed.RevealModel.IsSet)
                    {
                        if (!_inventory.CanAdd(action.Plot.Seed.Produce, 1)) return false;
                        _pulling = action.Plot; // 작물은 다 자란 채 칸에 남는다(이때 저장돼도 다시 뽑을 수 있게)
                        PullStarted?.Invoke(action.Plot);
                        return true;
                    }
                    return CompleteHarvest(action.Plot);

                default:
                    return false;
            }
        }

        /// <summary>뽑는 중을 끝낸다: 인벤토리에 넣고 칸을 비운 뒤 획득 창. 뽑는 중이 아니면 아무것도 안 한다.</summary>
        public void FinishPull()
        {
            if (_pulling == null) return;
            var plot = _pulling;
            _pulling = null;
            CompleteHarvest(plot);
            PullFinished?.Invoke(plot);
        }

        private bool CompleteHarvest(FarmPlot plot)
        {
            var produce = plot.Seed.Produce;
            if (!_inventory.TryAdd(produce, 1))
            {
                _messages.ShowToast(GameTexts.InventoryFull);
                return false;
            }
            float size = produce.SizeRangeCm.Roll(_random);
            Grid.Remove(plot);
            _messages.ShowAcquired(new AcquiredInfo(produce, size));
            return true;
        }
    }
}
