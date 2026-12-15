// 복도의 도트 렌더링 상태(PixelRenderState, P 키·치트 탭이 바꿈)를 카메라의 PixelRenderView에 적용한다. 화면 패널은 치트 탭으로 옮김(2026-12-15).
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    [RequireComponent(typeof(PixelRenderView))]
    public sealed class PixelRenderLink : MonoBehaviour, ISideScrollBinder
    {
        private PixelRenderView _view;
        private PixelRenderState _state;

        public void Bind(SideScrollContext context)
        {
            _view = GetComponent<PixelRenderView>();
            _state = context.PixelRender;
            _state.Changed += Apply;
        }

        // 뷰의 Awake가 끝난 뒤 처음 상태를 적용한다.
        private void Start()
        {
            if (_state != null) Apply();
        }

        private void OnDestroy()
        {
            if (_state != null) _state.Changed -= Apply;
        }

        private void Apply()
        {
            _view.SetPixelSize(_state.Size);
            _view.SetOn(_state.IsOn);
        }
    }
}
