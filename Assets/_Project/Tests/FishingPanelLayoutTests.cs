// 낚시 패널 위치·눈금 계산 검사 (UI_SPEC 15장): 좌우 고르기, 캐릭터와 겹치지 않기, 화면 안으로 밀어 넣기, 정수 px.
using NUnit.Framework;
using UnityEngine;
using VoxelMagic.UI;

namespace VoxelMagic.Tests
{
    public sealed class FishingPanelLayoutTests
    {
        private static readonly Vector2 Screen = new Vector2(960f, 540f);
        private const int Bottom = 62;
        private readonly FishingValues _values = new FishingValues();

        private Vector2 Panel(Vector2 character, float halfWidth, bool right) =>
            FishingPanelLayout.PanelPosition(character, halfWidth, right, Screen, _values, Bottom);

        [Test]
        public void 찌가_캐릭터_오른쪽이면_왼쪽에_둔다()
        {
            Assert.IsFalse(FishingPanelLayout.PlaceOnRight(480f, 600f));
            Assert.IsTrue(FishingPanelLayout.PlaceOnRight(480f, 300f));
            Assert.IsTrue(FishingPanelLayout.PlaceOnRight(480f, 480f));
        }

        [Test]
        public void 패널은_캐릭터_옆_36px_세로_가운데에_놓인다()
        {
            Assert.AreEqual(new Vector2(516f, 172f), Panel(new Vector2(480f, 270f), 20f, true));
            Assert.AreEqual(new Vector2(480f - 36f - 58f, 172f), Panel(new Vector2(480f, 270f), 20f, false));
        }

        [Test]
        public void 카메라를_당겨_캐릭터가_크면_그만큼_더_벌린다()
        {
            Assert.AreEqual(480f + 75f, Panel(new Vector2(480f, 270f), 67f, true).x);
        }

        [Test]
        public void 화면_가장자리에서는_안내판까지_화면_안에_들어온다()
        {
            var right = Panel(new Vector2(950f, 530f), 20f, true);
            Assert.LessOrEqual(right.x + _values.HintSize.x, Screen.x - 8f);
            Assert.LessOrEqual(right.y + 196f + 4f + 36f, Screen.y - 8f);

            var left = Panel(new Vector2(10f, 0f), 20f, false);
            Assert.GreaterOrEqual(left.x + FishingPanelLayout.HintOffsetX(false, _values), 8f);
            Assert.AreEqual(Bottom, left.y);
        }

        [Test]
        public void 잡기_바는_움직여도_높이가_같고_물_칸을_벗어나지_않는다()
        {
            for (float center = 0.125f; center <= 0.875f; center += 0.01f)
            {
                var bar = FishingPanelLayout.CatchBar(center, 0.25f, 172);
                Assert.AreEqual(43, bar.y);
                Assert.That(bar.x, Is.InRange(0, 172 - 43));
            }
        }

        [Test]
        public void 물고기_그림은_물_칸_안에서_멈춘다()
        {
            Assert.AreEqual(0, FishingPanelLayout.FishBottom(0f, 14, 172));
            Assert.AreEqual(158, FishingPanelLayout.FishBottom(1f, 14, 172));
            Assert.AreEqual(79, FishingPanelLayout.FishBottom(0.5f, 14, 172));
        }

        [Test]
        public void 느낌표는_0에서_4px_사이를_튄다()
        {
            Assert.AreEqual(0, FishingPanelLayout.Bounce(0f, 0.3f, 4));
            Assert.AreEqual(4, FishingPanelLayout.Bounce(0.15f, 0.3f, 4));
            Assert.AreEqual(0, FishingPanelLayout.Bounce(0.3f, 0.3f, 4));
        }
    }
}
