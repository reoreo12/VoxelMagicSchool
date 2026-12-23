// 테마 안의 HUD·화면 값 묶음: 퀵슬롯·상태 바·점수·시간대·의뢰 목록·알림·툴팁·책. 숫자는 임시값이며 사용자 피드백으로 조정한다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.UI
{
    [Serializable]
    public sealed class QuickSlotValues
    {
        [SerializeField, Min(1), Tooltip("퀵슬롯 칸 수 (7-1, 5칸)")] private int _slotCount = 5;
        [SerializeField, Tooltip("슬롯 칸 크기 (밝은 칸 9-slice, 원본 30×32)")] private Vector2Int _slotSize = new Vector2Int(30, 32);
        [SerializeField, Tooltip("슬롯 사이 간격")] private int _slotGap = 2;
        [SerializeField, Tooltip("바 안쪽 평평한 곳에서 슬롯까지 여백(위아래 같게, 7-1 공식의 m)")] private int _innerMargin = 2;
        [SerializeField, Tooltip("바 테두리 두께 (어두운 칸: 위·좌·우 4, 아래 6)")] private int _borderSide = 4;
        [SerializeField] private int _borderBottom = 6;
        [SerializeField, Tooltip("화면 아래에서 바까지")] private int _bottomMargin = 8;
        [SerializeField, Tooltip("아이템 아이콘 크기(px, 16×16 도트)")] private int _iconSize = 16;
        [SerializeField, Tooltip("칸 그림의 갈색 테두리 두께 (x 오른쪽, y 아래). 개수 숫자 여백을 이 안쪽에서 잰다")] private Vector2Int _slotFrame = new Vector2Int(2, 4);
        [SerializeField, Min(0), Tooltip("개수 숫자(외곽선 포함)와 테두리 사이 여백. 오른쪽·아래 같게")] private int _countMargin = 1;
        [SerializeField, Tooltip("선택 프레임을 슬롯 바깥으로 내미는 정도")] private int _selectionOutset = 2;
        [SerializeField, Tooltip("칸에 마우스를 올렸을 때 아이템 이름 툴팁 위치: 칸 위 끝 가운데에서 (x +오른쪽, y = 칸 위로 띄우는 거리)")] private Vector2Int _tooltipOffset = new Vector2Int(0, 6);
        [SerializeField, Tooltip("선택 프레임이 다음 칸으로 옮겨 가는 시간(초, 시간 정지와 무관)")] private float _selectionMoveSeconds = 0.08f;
        [SerializeField] private Sprite _selectionTopLeft;
        [SerializeField] private Sprite _selectionTopRight;
        [SerializeField] private Sprite _selectionBottomLeft;
        [SerializeField] private Sprite _selectionBottomRight;

        public int SlotCount => Mathf.Max(1, _slotCount);
        public Vector2Int SlotSize => _slotSize;
        public int SlotGap => _slotGap;
        public int InnerMargin => _innerMargin;
        public int BorderSide => _borderSide;
        public int BorderBottom => _borderBottom;
        public int BottomMargin => _bottomMargin;
        public int IconSize => _iconSize;
        public Vector2Int SlotFrame => _slotFrame;
        public int CountMargin => _countMargin;
        public int SelectionOutset => _selectionOutset;
        public Vector2Int TooltipOffset => _tooltipOffset;
        public float SelectionMoveSeconds => _selectionMoveSeconds;
        public Sprite SelectionTopLeft => _selectionTopLeft;
        public Sprite SelectionTopRight => _selectionTopRight;
        public Sprite SelectionBottomLeft => _selectionBottomLeft;
        public Sprite SelectionBottomRight => _selectionBottomRight;

        /// <summary>바 크기 = 7-1 공식: 가로 n×w + (n−1)×g + 2×(테두리+m), 세로 위 테두리 + m + h + m + 아래 테두리.</summary>
        public Vector2Int BarSize => new Vector2Int(
            SlotCount * _slotSize.x + (SlotCount - 1) * _slotGap + 2 * (_borderSide + _innerMargin),
            _borderSide + _innerMargin * 2 + _slotSize.y + _borderBottom);

        /// <summary>i번째 슬롯의 바 왼쪽 위 기준 위치.</summary>
        public Vector2Int SlotOffset(int index) => new Vector2Int(
            _borderSide + _innerMargin + index * (_slotSize.x + _slotGap),
            _borderSide + _innerMargin);

        public void SetSelectionSprites(Sprite topLeft, Sprite topRight, Sprite bottomLeft, Sprite bottomRight)
        {
            if (_selectionTopLeft == null) _selectionTopLeft = topLeft;
            if (_selectionTopRight == null) _selectionTopRight = topRight;
            if (_selectionBottomLeft == null) _selectionBottomLeft = bottomLeft;
            if (_selectionBottomRight == null) _selectionBottomRight = bottomRight;
        }
    }

    [Serializable]
    public sealed class StatusBarValues
    {
        [SerializeField, Tooltip("화면 오른쪽·아래 끝에서 바 프레임까지 (같은 값, 13장). 바 사이 간격보다 커야 한다")] private int _margin = 8;
        [SerializeField, Min(0.5f), Tooltip("바 묶음 확대 배수 (0.5 단위). 정수 배가 가장 선명하고, x.5는 1080p·4K에서만 고르게 보인다")] private float _scale = 1.5f;
        [SerializeField, Min(0.5f), Tooltip("아이콘 확대 배수 (바와 따로). 정수·0.5 단위가 아니면 도트 폭이 조금 고르지 않다. 아이콘 크기는 정수 px로 반올림")]
        private float _iconScale = 1.5f;
        [SerializeField, Tooltip("바 프레임 높이 (7-2 예시 80, 가로 16 고정)")] private int _barHeight = 80;
        [SerializeField, Tooltip("기력 바와 마력 바 프레임 사이 (확대 전 px). 아이콘이 겹치지 않을 만큼은 둔다")] private int _barGap = 4;
        [SerializeField, Tooltip("바와 위 아이콘 사이 (7-2)")] private int _iconGap = 2;
        [SerializeField, Tooltip("프레임 안쪽 여백 (채움은 사방 5px 안쪽)")] private int _fillInset = 5;
        [SerializeField, Min(0), Tooltip("프레임 그림 바깥에 더 그린 외곽선 두께(px). 프레임 높이·채움 여백에 자동으로 더한다. 원본 v2 = 0")] private int _outlinePx;
        [SerializeField] private Sprite _manaFill;
        [SerializeField] private Sprite _staminaFill;
        [SerializeField] private Sprite _manaCap;
        [SerializeField] private Sprite _staminaCap;
        [SerializeField] private Sprite _manaIcon;
        [SerializeField] private Sprite _staminaIcon;

        public int Margin => _margin;
        public float Scale => Mathf.Max(0.5f, Mathf.Round(_scale * 2f) / 2f);
        public float IconScale => Mathf.Max(0.5f, _iconScale);
        public int OutlinePx => Mathf.Max(0, _outlinePx);
        /// <summary>바깥 외곽선까지 포함한 프레임 높이.</summary>
        public int BarHeight => Mathf.Max(20, _barHeight) + OutlinePx * 2;
        public int BarGap => _barGap;
        public int IconGap => _iconGap;
        /// <summary>외곽선 바깥 끝에서 채움까지.</summary>
        public int FillInset => _fillInset + OutlinePx;
        public Sprite ManaFill => _manaFill;
        public Sprite StaminaFill => _staminaFill;
        public Sprite ManaCap => _manaCap;
        public Sprite StaminaCap => _staminaCap;
        public Sprite ManaIcon => _manaIcon;
        public Sprite StaminaIcon => _staminaIcon;

        public void SetSprites(Sprite manaFill, Sprite staminaFill, Sprite manaCap, Sprite staminaCap, Sprite manaIcon, Sprite staminaIcon)
        {
            if (_manaFill == null) _manaFill = manaFill;
            if (_staminaFill == null) _staminaFill = staminaFill;
            if (_manaCap == null) _manaCap = manaCap;
            if (_staminaCap == null) _staminaCap = staminaCap;
            if (_manaIcon == null) _manaIcon = manaIcon;
            if (_staminaIcon == null) _staminaIcon = staminaIcon;
        }
    }

    [Serializable]
    public sealed class ScoreValues
    {
        [SerializeField, Tooltip("화면 위에서 점수 줄까지")] private int _topMargin = 8;
        [SerializeField, Tooltip("필기 묶음과 실기 묶음 사이")] private int _groupGap = 24;
        [SerializeField, Tooltip("글자(필기 예상 점수)와 숫자 사이 (가로)")] private int _labelGap = 4;
        [SerializeField, Tooltip("필기 묶음 미세 조정 (x +오른쪽, y +아래, px). 자동 배치 위에 더한다")] private ScoreGroupOffsets _writtenOffsets = new ScoreGroupOffsets();
        [SerializeField, Tooltip("실기 묶음 미세 조정 (x +오른쪽, y +아래, px). 자동 배치 위에 더한다")] private ScoreGroupOffsets _practicalOffsets = new ScoreGroupOffsets();
        [SerializeField, Min(1), Tooltip("숫자·밑줄 확대 배수 (정수 배)")] private int _numberScale = 2;
        [SerializeField, Tooltip("숫자 칸 간격(피치). 칸 폭 11, 간격 −2 → 9 (9-2)")] private int _digitPitch = 9;
        [SerializeField, Tooltip("미리 만들어 두는 자릿수 (9-2, 최대 4자리)")] private int _maxDigits = 4;
        [SerializeField, Min(0), Tooltip("숫자·밑줄 그림의 외곽선 두께(px). 외곽선 v2 = 1. 밑줄을 그만큼 위로 올려 원래 자리와 맞춘다")] private int _outlinePx;
        [SerializeField, Tooltip("v2 숫자 0~9 (9-2: 숫자는 항상 v2)")] private Sprite[] _digits = new Sprite[10];
        [SerializeField, Tooltip("필기 밑줄 v1: score_underline_1~4")] private Sprite[] _writtenUnderlines = new Sprite[4];
        [SerializeField, Tooltip("실기 밑줄 v2: score_underline_1~4")] private Sprite[] _practicalUnderlines = new Sprite[4];
        [Header("맨 바깥 검은 선 (비우면 없음)")]
        [SerializeField, Tooltip("숫자 0~9 뒤에 까는 검은 모양. 숫자 그림보다 사방으로 같은 만큼 크다. 이웃 숫자를 가리지 않게 모든 숫자보다 뒤에 그린다")] private Sprite[] _digitLines = new Sprite[0];
        [SerializeField, Tooltip("필기 밑줄 뒤 검은 모양 1~4")] private Sprite[] _writtenUnderlineLines = new Sprite[0];
        [SerializeField, Tooltip("실기 밑줄 뒤 검은 모양 1~4")] private Sprite[] _practicalUnderlineLines = new Sprite[0];

        public int TopMargin => _topMargin;
        public int GroupGap => _groupGap;
        public int LabelGap => _labelGap;
        public ScoreGroupOffsets Offsets(bool written) => (written ? _writtenOffsets : _practicalOffsets) ?? ScoreGroupOffsets.None;
        public int NumberScale => Mathf.Max(1, _numberScale);
        public int DigitPitch => _digitPitch;
        public int MaxDigits => Mathf.Max(1, _maxDigits);
        public int OutlinePx => Mathf.Max(0, _outlinePx);
        public Sprite Digit(int value) => _digits != null && value >= 0 && value < _digits.Length ? _digits[value] : null;

        /// <summary>자릿수에 맞는 밑줄(9-2): 1~2자리 → 2번, 3자리 → 3번, 4자리 → 4번(1번은 쓰지 않음).</summary>
        public Sprite Underline(bool written, int digitCount) => UnderlineOf(written ? _writtenUnderlines : _practicalUnderlines, digitCount);

        /// <summary>숫자·밑줄 뒤에 까는 검은 선 그림. 없으면 null.</summary>
        public Sprite DigitLine(int value) => _digitLines != null && value >= 0 && value < _digitLines.Length ? _digitLines[value] : null;
        public Sprite UnderlineLine(bool written, int digitCount) => UnderlineOf(written ? _writtenUnderlineLines : _practicalUnderlineLines, digitCount);

        private static Sprite UnderlineOf(Sprite[] set, int digitCount)
        {
            int index = Mathf.Clamp(Mathf.Max(2, digitCount), 2, 4) - 1;
            return set != null && index < set.Length ? set[index] : null;
        }

        public void SetSprites(Sprite[] digits, Sprite[] written, Sprite[] practical)
        {
            _digits = digits;
            _writtenUnderlines = written;
            _practicalUnderlines = practical;
        }

        /// <summary>맨 바깥 검은 선 그림을 바꾼다. 빈 배열이면 선 없음.</summary>
        public void SetLineSprites(Sprite[] digits, Sprite[] written, Sprite[] practical)
        {
            _digitLines = digits;
            _writtenUnderlineLines = written;
            _practicalUnderlineLines = practical;
        }
    }

    /// <summary>의뢰 드롭다운 목록 패널(UI_SPEC 10-2~10-4, 13장). 가로는 의뢰 바와 같고 세로만 항목에 맞춰 바뀐다.</summary>
    [System.Serializable]
    public sealed class QuestListValues
    {
        [SerializeField, Tooltip("의뢰 바 아래 끝에서 패널까지 (0 = 바로 아래에 붙임)")] private int _barGap = 0;
        [SerializeField, Tooltip("패널 안쪽 왼쪽·오른쪽 여백 (종이 가장자리 그늘에 글자가 묻히지 않게)")] private int _paddingX = 9;
        [SerializeField, Tooltip("맨 위 항목 위와 맨 아래 항목 아래 여백 (항상 같음, 10-2)")] private int _paddingY = 10;
        [SerializeField, Tooltip("항목 사이 간격 (임시값 하나로 통일, 13장)")] private int _itemGap = 4;
        [SerializeField, Tooltip("아이템 줄 들여쓰기 (제목의 항목 기호 뒤 글자에 맞춤)")] private int _requirementIndent = 8;
        [SerializeField, Min(1), Tooltip("이 개수(제목 + 아이템 1줄 기준)만큼 보이면 더 늘리지 않고 스크롤 (10-2: 대략 4개)")] private int _maxVisibleItems = 4;
        [SerializeField, Tooltip("스크롤바 폭 (트랙 8)")] private int _scrollbarWidth = 8;
        [SerializeField, Tooltip("목록과 스크롤바 사이")] private int _scrollbarGap = 2;
        [SerializeField, Min(1), Tooltip("휠 한 칸에 움직이는 px")] private int _wheelStep = 16;
        [SerializeField, Tooltip("의뢰 제목 글자 (갈무리9 10px)")] private UiTextStyle _titleStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("갈무리9에는 굵은체가 없어 제목을 1px 오른쪽에 한 번 더 그려 굵게 보이게 한다")] private bool _titlePixelBold = true;
        [SerializeField, Tooltip("재료 줄 글자 (갈무리9 10px)")] private UiTextStyle _requirementStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("완료(납품 가능)한 의뢰 글자색 (13장 임시 #4A90C8)")] private Color _completedColor = new Color32(0x4A, 0x90, 0xC8, 0xFF);
        [Header("마우스 올림 (누르면 책이 열린다)")]
        [SerializeField, Tooltip("마우스를 올린 의뢰 글자색 (대사창 선택지와 같은 강조색)")] private Color _hoverColor = new Color32(0xC0, 0x60, 0x3A, 0xFF);
        [SerializeField, Tooltip("누르는 동안 글자색")] private Color _pressedColor = new Color32(0x8E, 0x45, 0x27, 0xFF);
        [SerializeField, Tooltip("마우스를 올린 의뢰 뒤 옅은 바탕 (반투명)")] private Color _hoverBacking = new Color32(191, 160, 112, 80);

        public int BarGap => _barGap;
        public int PaddingX => _paddingX;
        public int PaddingY => _paddingY;
        public int ItemGap => _itemGap;
        public int RequirementIndent => _requirementIndent;
        public int MaxVisibleItems => Mathf.Max(1, _maxVisibleItems);
        public int ScrollbarWidth => _scrollbarWidth;
        public int ScrollbarGap => _scrollbarGap;
        public int WheelStep => Mathf.Max(1, _wheelStep);
        public UiTextStyle TitleStyle => _titleStyle;
        public bool TitlePixelBold => _titlePixelBold;
        public UiTextStyle RequirementStyle => _requirementStyle;
        public Color CompletedColor => _completedColor;
        public Color HoverColor => _hoverColor;
        public Color PressedColor => _pressedColor;
        public Color HoverBacking => _hoverBacking;
    }

    /// <summary>의뢰 완료 알림 창(UI_SPEC 10-6, 13장 임시: 3초, 페이드, 여러 건은 하나씩).</summary>
    [System.Serializable]
    public sealed class QuestToastValues
    {
        [SerializeField, Tooltip("화면 왼쪽·아래 모서리 여백")] private int _margin = 8;
        [SerializeField, Tooltip("글자 둘레 여백 (x 좌우, y 위아래)")] private Vector2Int _padding = new Vector2Int(7, 5);
        [SerializeField, Tooltip("글자와 X 버튼 사이")] private int _closeGap = 4;
        [SerializeField, Min(0f), Tooltip("완전히 보이는 시간(초, 시간 정지와 무관)")] private float _showSeconds = 3f;
        [SerializeField, Min(0f), Tooltip("사라지는 페이드 시간(초)")] private float _fadeSeconds = 0.4f;
        [SerializeField] private UiTextStyle _textStyle = UiTextStyle.Body;

        public int Margin => _margin;
        public Vector2Int Padding => _padding;
        public int CloseGap => _closeGap;
        public float ShowSeconds => _showSeconds;
        public float FadeSeconds => _fadeSeconds;
        public UiTextStyle TextStyle => _textStyle;
    }

    /// <summary>책(메뉴) 화면(UI_SPEC 5장): 왼쪽 페이지 + 책등 + 오른쪽 페이지, 오른쪽 가장자리에 사이드 탭. 크기는 화면 960×540 기준 px.</summary>
    [System.Serializable]
    public sealed class BookValues
    {
        [SerializeField, Tooltip("페이지 한 장 크기 (두 장 같음). 책 폭 = 페이지 × 2 + 책등 (임시, 프리뷰 비율)")] private Vector2Int _pageSize = new Vector2Int(220, 300);
        [SerializeField, Tooltip("페이지 가장자리에서 내용까지")] private int _contentInset = 16;
        [SerializeField, Tooltip("책 위 끝에서 첫 탭까지")] private int _firstTabY = 12;
        [SerializeField, Tooltip("탭 사이 간격 (탭 높이 + 2)")] private int _tabStep = 34;
        [SerializeField, Tooltip("탭 왼쪽이 표지 아래로 들어가는 폭 (5-1)")] private int _tabTuck = 4;
        [SerializeField, Tooltip("탭 크기: 평상시 (9-slice로 늘려 외곽선은 1px 그대로, 원본 20×20)")] private Vector2Int _tabSize = new Vector2Int(37, 32);
        [SerializeField, Tooltip("탭 크기: 선택 (평상시보다 4 더 튀어나옴, 원본 24×20)")] private Vector2Int _tabSelectedSize = new Vector2Int(41, 32);
        [SerializeField, Min(1), Tooltip("탭 아이콘 배수 (12×12 × 정수 배)")] private int _tabIconScale = 2;
        [SerializeField, Tooltip("탭 그림 외곽선 두께. 아이콘은 표지 밖으로 보이는 안쪽 칸의 가운데에 둔다")] private int _tabOutline = 1;
        [SerializeField, Tooltip("구분선 색")] private Color _lineColor = new Color32(191, 160, 112, 255);
        [SerializeField] private Sprite _pageLeft;
        [SerializeField] private Sprite _pageRight;
        [SerializeField] private Sprite _spine;
        [SerializeField, Tooltip("탭마다 색 스프라이트와 아이콘 (위에서 아래 순서는 BookTab 순서)")] private List<BookTabValues> _tabs = new List<BookTabValues>();

        [Header("페이지 넘김 (5-3)")]
        [SerializeField, Min(0.001f), Tooltip("한 프레임 시간(초, 시간 정지와 무관). 9프레임 × 0.045 ≈ 0.4초")] private float _turnFrameSeconds = 0.045f;
        [SerializeField, Min(1), Tooltip("프레임 수 k = 0 ~ n−1, p = (k+1)/(n+1)")] private int _turnFrames = 9;
        [SerializeField, Tooltip("페이지 표지 테두리 두께: 넘어가는 종이는 이 안쪽을 덮는다")] private int _paperInset = 4;
        [SerializeField, Tooltip("가장 많이 들어 올리는 높이(px) = round(이 값 × sin(πp))")] private int _turnLift = 4;
        [SerializeField, Tooltip("폭 비율이 이 값 이상이면 leaf_0")] private float _leafFlatRatio = 0.8f;
        [SerializeField, Tooltip("폭 비율이 이 값 이상이면 leaf_1, 아래면 leaf_2")] private float _leafCurveRatio = 0.45f;
        [SerializeField] private Sprite[] _leaves = new Sprite[3];
        [SerializeField] private Sprite _leafEdge;
        [SerializeField] private Sprite _turnShadow;

        [Header("의뢰 탭")]
        [SerializeField, Tooltip("목록 한 칸 높이")] private int _rowHeight = 22;
        [SerializeField, Tooltip("칸 안 글자 왼쪽 여백")] private int _rowTextInset = 5;
        [SerializeField, Tooltip("머리(수락한 의뢰(n)) 아래 구분선까지")] private int _headerGap = 4;
        [SerializeField, Tooltip("체크 상자와 글자 사이")] private int _checkboxGap = 4;
        [SerializeField, Tooltip("체크 상자 세로 보정(px, 음수 = 위로). 글자 줄 높이엔 아래 여백이 있어 줄 가운데에 두면 상자가 글자보다 내려가 보인다")] private int _checkboxNudgeY = -2;
        [SerializeField, Tooltip("본문 제목 → 구분선 사이")] private int _titleLineGap = 3;
        [SerializeField, Tooltip("구분선 → 대사 사이")] private int _titleGap = 6;
        [SerializeField, Tooltip("오른쪽 본문 제목 글자 (갈무리11 굵게 12px)")] private UiTextStyle _detailTitleStyle = UiTextStyle.BodyBold;
        [SerializeField, Tooltip("소제목 글자: 필요한 재료·보상 (갈무리9 10px)")] private UiTextStyle _detailLabelStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("갈무리9에는 굵은체가 없어 소제목을 1px 오른쪽에 한 번 더 그려 굵게 보이게 한다")] private bool _detailLabelPixelBold = true;
        [SerializeField, Tooltip("내용 글자: 대사·재료·보상 값 (갈무리9 10px, 소제목과는 굵기로만 구분)")] private UiTextStyle _detailBodyStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("소제목 → 내용 사이")] private int _labelGap = 4;
        [SerializeField, Tooltip("소제목·보상 줄 왼쪽 들여쓰기 (제목·대사 기준)")] private int _sectionIndent = 6;
        [SerializeField, Tooltip("책 글자 버튼(포기 등) 글자")] private UiTextStyle _textButtonStyle = UiTextStyle.BodyBold;
        [SerializeField, Tooltip("책 글자 버튼 바탕 안 글자 둘레 여백 (x 좌우, y 위아래, 테두리 1px 제외). 목록 칸과 같게 위아래 4")] private Vector2Int _textButtonPadding = new Vector2Int(5, 4);
        [SerializeField, Tooltip("본문 묶음 사이 (대사 → 재료 → 보상)")] private int _sectionGap = 10;
        [SerializeField, Tooltip("재료 줄 들여쓰기 (소제목 기준)")] private int _requirementIndent = 1;
        [SerializeField, Tooltip("'보상'과 값 사이")] private int _rewardGap = 8;
        [Header("장 표지 (고를 것이 없는 탭의 왼쪽 페이지)")]
        [SerializeField, Min(1), Tooltip("탭 아이콘 배수 (12×12 × 정수 배)")] private int _coverIconScale = 4;
        [SerializeField, Tooltip("아이콘과 탭 이름 사이")] private int _coverIconGap = 12;
        [SerializeField, Tooltip("이름·구분선·한 줄 문구 사이")] private int _coverLineGap = 6;
        [SerializeField, Tooltip("구분선 길이")] private int _coverLineWidth = 80;
        [SerializeField] private UiTextStyle _coverCaptionStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("한 줄 문구 색 (본문보다 옅게)")] private Color _coverCaptionColor = new Color32(150, 120, 84, 255);

        [Header("메뉴 탭")]
        [SerializeField, Tooltip("메뉴 버튼 높이")] private int _menuButtonHeight = 28;
        [SerializeField, Tooltip("책 페이지 버튼 그림 (9-slice 4, 찢김 없는 깔끔한 모양): 평상시·마우스 올림·누름")] private Sprite _pageButtonNormal;
        [SerializeField] private Sprite _pageButtonHover;
        [SerializeField] private Sprite _pageButtonPressed;
        [SerializeField, Tooltip("메뉴 버튼 사이")] private int _menuButtonGap = 8;
        [SerializeField] private Sprite _checkboxOn;
        [SerializeField] private Sprite _checkboxOnHover;
        [SerializeField] private Sprite _checkboxOff;
        [SerializeField] private Sprite _checkboxOffHover;

        public Vector2Int PageSize => _pageSize;
        public int ContentInset => _contentInset;
        public int FirstTabY => _firstTabY;
        public int TabStep => _tabStep;
        public int TabTuck => _tabTuck;
        public Vector2Int TabSize(bool selected) => selected ? _tabSelectedSize : _tabSize;
        public int TabIconScale => Mathf.Max(1, _tabIconScale);
        public int TabOutline => Mathf.Max(0, _tabOutline);
        public Color LineColor => _lineColor;
        public Sprite PageLeft => _pageLeft;
        public Sprite PageRight => _pageRight;
        public Sprite Spine => _spine;
        public int SpineWidth => _spine != null ? Mathf.RoundToInt(_spine.rect.width) : 8;
        public BookTabValues Tab(VoxelMagic.Core.BookTab id) => _tabs.Find(t => t.Id == id);
        public float TurnFrameSeconds => Mathf.Max(0.001f, _turnFrameSeconds);
        public int TurnFrames => Mathf.Max(1, _turnFrames);
        public int PaperInset => Mathf.Max(0, _paperInset);
        public int TurnLift => _turnLift;
        public Sprite LeafEdge => _leafEdge;
        public Sprite TurnShadow => _turnShadow;
        /// <summary>폭 비율에 맞는 넘어가는 종이 모양 (평평 → 휘어짐 → 많이 휘어짐).</summary>
        public Sprite Leaf(float ratio)
        {
            int index = ratio >= _leafFlatRatio ? 0 : ratio >= _leafCurveRatio ? 1 : 2;
            return _leaves != null && index < _leaves.Length ? _leaves[index] : null;
        }

        public void SetTurnSprites(Sprite[] leaves, Sprite edge, Sprite shadow)
        {
            _leaves = leaves;
            _leafEdge = edge;
            _turnShadow = shadow;
        }
        public int RowHeight => _rowHeight;
        public int RowTextInset => _rowTextInset;
        public int HeaderGap => _headerGap;
        public int CheckboxGap => _checkboxGap;
        public int CheckboxNudgeY => _checkboxNudgeY;
        public int TitleGap => _titleGap;
        public int TitleLineGap => _titleLineGap;
        public UiTextStyle DetailTitleStyle => _detailTitleStyle;
        public UiTextStyle DetailLabelStyle => _detailLabelStyle;
        public bool DetailLabelPixelBold => _detailLabelPixelBold;
        public UiTextStyle DetailBodyStyle => _detailBodyStyle;
        public int SectionIndent => _sectionIndent;
        public UiTextStyle TextButtonStyle => _textButtonStyle;
        public Vector2Int TextButtonPadding => _textButtonPadding;
        public int LabelGap => _labelGap;
        public int SectionGap => _sectionGap;
        public int RequirementIndent => _requirementIndent;
        public int RewardGap => _rewardGap;
        public int CoverIconScale => Mathf.Max(1, _coverIconScale);
        public int CoverIconGap => _coverIconGap;
        public int CoverLineGap => _coverLineGap;
        public int CoverLineWidth => _coverLineWidth;
        public UiTextStyle CoverCaptionStyle => _coverCaptionStyle;
        public Color CoverCaptionColor => _coverCaptionColor;
        public int MenuButtonHeight => _menuButtonHeight;
        public int MenuButtonGap => _menuButtonGap;
        public Sprite PageButton(bool hover, bool pressed) =>
            pressed && _pageButtonPressed != null ? _pageButtonPressed : hover && _pageButtonHover != null ? _pageButtonHover : _pageButtonNormal;

        public void SetPageButtonSprites(Sprite normal, Sprite hover, Sprite pressed)
        {
            _pageButtonNormal = normal;
            _pageButtonHover = hover;
            _pageButtonPressed = pressed;
        }
        public Sprite Checkbox(bool on, bool hover) => on ? (hover && _checkboxOnHover != null ? _checkboxOnHover : _checkboxOn) : (hover && _checkboxOffHover != null ? _checkboxOffHover : _checkboxOff);

        public void SetSprites(Sprite left, Sprite right, Sprite spine, IEnumerable<BookTabValues> tabs, Sprite[] checkbox)
        {
            _pageLeft = left;
            _pageRight = right;
            _spine = spine;
            _tabs = new List<BookTabValues>(tabs);
            _checkboxOn = checkbox[0];
            _checkboxOnHover = checkbox[1];
            _checkboxOff = checkbox[2];
            _checkboxOffHover = checkbox[3];
        }
    }

    [System.Serializable]
    public sealed class BookTabValues
    {
        [SerializeField] private VoxelMagic.Core.BookTab _id;
        [SerializeField] private Sprite _normal;
        [SerializeField] private Sprite _selected;
        [SerializeField] private Sprite _icon;

        public BookTabValues(VoxelMagic.Core.BookTab id, Sprite normal, Sprite selected, Sprite icon)
        {
            _id = id;
            _normal = normal;
            _selected = selected;
            _icon = icon;
        }

        public VoxelMagic.Core.BookTab Id => _id;
        public Sprite Normal => _normal;
        public Sprite Selected => _selected;
        public Sprite Icon => _icon;
    }

    /// <summary>
    /// 초상화 대사창(UI_SPEC 6-2): 고정 크기 그림(9-slice 없음). 대사 패널을 아래에, 왼쪽 열(초상화 창 + 이름표)을 위에 그려 4px 겹친다.
    /// 위치 값은 모두 그림 왼쪽 위 기준 1배 px. 묶음 전체를 Scale배로 키워 화면 아래 가운데에 둔다.
    /// </summary>
    [System.Serializable]
    public sealed class DialogueValues
    {
        [SerializeField, Min(0.5f), Tooltip("묶음 확대 배수(0.05 단위). 1·1.5·2배는 1080p에서 도트 폭이 고르고, 그 밖의 값(사용자 결정 1.25)은 도트 폭이 조금 고르지 않다")] private float _scale = 1.25f;
        [SerializeField, Tooltip("화면 아래에서 대사창까지 (확대 뒤 화면 px)")] private int _bottomMargin = 8;
        [SerializeField, Tooltip("왼쪽 열과 패널이 겹치는 폭")] private int _overlap = 4;
        [SerializeField, Tooltip("왼쪽 열 안 초상화 창 위치 (왼쪽 열 아래 층)")] private Vector2Int _portraitPosition = new Vector2Int(4, 4);
        [SerializeField, Tooltip("초상화 크기 = 초상화 창 크기. 다른 크기 그림은 이 크기로 늘려 그린다")] private Vector2Int _portraitSize = new Vector2Int(72, 72);
        [SerializeField, Tooltip("초상화 뒤 배경색 (배경이 투명한 초상화 뒤로 게임 화면이 비치지 않게)")] private Color _portraitBackingColor = new Color32(233, 214, 173, 255);
        [SerializeField, Tooltip("왼쪽 열 그림이 없을 때 배치에 쓸 크기 (그림이 있으면 그림 크기)")] private Vector2Int _leftColumnSize = new Vector2Int(80, 96);
        [SerializeField, Tooltip("패널 그림이 없을 때 배치에 쓸 크기 (그림이 있으면 그림 크기)")] private Vector2Int _panelSize = new Vector2Int(320, 96);
        [SerializeField, Tooltip("▼ 그림이 없을 때 크기 (그림이 있으면 그림 크기)")] private Vector2Int _arrowSize = new Vector2Int(7, 4);
        [SerializeField, Tooltip("왼쪽 열 안 이름표 칸 (x, y, 폭, 높이). 세로는 위 베벨·아래 그늘을 뺀 크림색 줄만(79~91), 이름은 실제 글자 모양 기준 가운데")] private RectInt _namePlate = new RectInt(4, 79, 72, 13);
        [SerializeField, Tooltip("이름 글자 좌우 최소 여백")] private int _namePadding = 2;
        [SerializeField, Tooltip("이름이 길면 차례로 작은 글씨로 (갈무리11 Bold 12 → 갈무리9 10 → 갈무리7 8). 마지막에도 넘치면 … 으로 자른다")]
        private UiTextStyle[] _nameStyles = { UiTextStyle.BodyBold, UiTextStyle.Small, UiTextStyle.Tiny };
        [SerializeField, Tooltip("패널 안 대사 글자 칸 (x, y, 폭, 높이). 12px·줄 16·최대 3줄. 글자 모양이 칸 위 1px 아래에서 시작해, 크림색 글자판에서 왼쪽·위 여백이 9로 같다")] private RectInt _textArea = new RectInt(14, 13, 292, 48);
        [SerializeField, Min(1), Tooltip("최대 줄 수. 넘치면 콘솔 경고(대사를 나눌 것)")] private int _maxLines = 3;
        [SerializeField, Tooltip("패널 안 ▼ 위치. 글자판(크림색) 오른쪽·아래 끝에서 같은 여백 8")] private Vector2Int _arrowPosition = new Vector2Int(301, 80);
        [SerializeField, Min(1f), Tooltip("타이핑 속도(글자/초, 시간 정지와 무관)")] private float _charsPerSecond = 30f;
        [SerializeField, Min(0.01f), Tooltip("▼가 1px 오르내리는 간격(초)")] private float _arrowStepSeconds = 0.35f;
        [SerializeField, Min(0f), Tooltip("열 때 페이드 시간(초)")] private float _openSeconds = 0.12f;
        [SerializeField, Tooltip("열 때 아래에서 올라오는 거리(px, 1배 기준)")] private int _openRise = 6;
        [SerializeField] private Sprite _panel;
        [SerializeField] private Sprite _leftColumn;
        [SerializeField] private Sprite _nextArrow;
        [SerializeField, Tooltip("화자에 초상화가 없을 때 (테스트용)")] private Sprite _placeholderPortrait;

        [Header("선택지 (6-4: 대사창 안 글자 버튼)")]
        [SerializeField, Tooltip("선택지 화면의 질문 한 줄 칸 (패널 안 x, y, 폭, 높이)")] private RectInt _choicePromptArea = new RectInt(14, 12, 292, 16);
        [SerializeField, Tooltip("첫 선택지 줄의 위 (패널 안 y)")] private int _choiceTop = 30;
        [SerializeField, Tooltip("선택지 한 줄 높이")] private int _choiceRowHeight = 14;
        [SerializeField, Tooltip("선택지 글자의 왼쪽 들여쓰기 (커서 ▶ 자리 포함, 글자 칸 왼쪽 기준)")] private int _choiceIndent = 10;
        [SerializeField, Tooltip("커서 ▶ 위치 (선택지 줄 왼쪽 위 기준)")] private Vector2Int _choiceCursorOffset = new Vector2Int(0, 3);
        [SerializeField, Min(1), Tooltip("한 번에 보이는 선택지 줄 수. 넘치면 콘솔 경고")] private int _maxChoices = 4;
        [SerializeField] private UiTextStyle _choiceStyle = UiTextStyle.Body;
        [SerializeField, Tooltip("오른쪽 작은 글자 (보상 +n)")] private UiTextStyle _choiceDetailStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("올려놓음·키보드로 고른 선택지 글자색")] private Color _choiceSelectedColor = new Color32(0xC0, 0x60, 0x3A, 0xFF);
        [SerializeField, Tooltip("누르는 동안 글자색 (글자는 1px 내려감)")] private Color _choicePressedColor = new Color32(0x8E, 0x45, 0x27, 0xFF);
        [SerializeField, Tooltip("지금은 안 되는 선택지 글자색 (그래도 고를 수 있음)")] private Color _choiceDimmedColor = new Color32(150, 120, 84, 255);
        [SerializeField, Tooltip("누를 때 글자가 내려가는 거리")] private int _choicePressDrop = 1;
        [SerializeField, Tooltip("커서 ▶ (오른쪽을 가리키는 4×7)")] private Sprite _choiceCursor;

        public float Scale => Mathf.Max(0.5f, Mathf.Round(_scale * 20f) / 20f);
        public int BottomMargin => _bottomMargin;
        public int Overlap => _overlap;
        public Vector2Int PortraitPosition => _portraitPosition;
        public Vector2Int PortraitSize => _portraitSize;
        public Color PortraitBackingColor => _portraitBackingColor;
        public Vector2Int LeftColumnSize => _leftColumnSize;
        public Vector2Int PanelSize => _panelSize;
        public Vector2Int ArrowSize => _arrowSize;
        public RectInt NamePlate => _namePlate;
        public int NamePadding => _namePadding;
        public IReadOnlyList<UiTextStyle> NameStyles => _nameStyles;
        public RectInt TextArea => _textArea;
        public int MaxLines => Mathf.Max(1, _maxLines);
        public Vector2Int ArrowPosition => _arrowPosition;
        public float CharsPerSecond => Mathf.Max(1f, _charsPerSecond);
        public float ArrowStepSeconds => Mathf.Max(0.01f, _arrowStepSeconds);
        public float OpenSeconds => Mathf.Max(0f, _openSeconds);
        public int OpenRise => _openRise;
        public Sprite Panel => _panel;
        public Sprite LeftColumn => _leftColumn;
        public Sprite NextArrow => _nextArrow;
        public Sprite PlaceholderPortrait => _placeholderPortrait;
        public RectInt ChoicePromptArea => _choicePromptArea;
        public int ChoiceTop => _choiceTop;
        public int ChoiceRowHeight => Mathf.Max(1, _choiceRowHeight);
        public int ChoiceIndent => _choiceIndent;
        public Vector2Int ChoiceCursorOffset => _choiceCursorOffset;
        public int MaxChoices => Mathf.Max(1, _maxChoices);
        public UiTextStyle ChoiceStyle => _choiceStyle;
        public UiTextStyle ChoiceDetailStyle => _choiceDetailStyle;
        public Color ChoiceSelectedColor => _choiceSelectedColor;
        public Color ChoicePressedColor => _choicePressedColor;
        public Color ChoiceDimmedColor => _choiceDimmedColor;
        public int ChoicePressDrop => _choicePressDrop;
        public Sprite ChoiceCursor => _choiceCursor;
        public void SetChoiceCursor(Sprite cursor) => _choiceCursor = cursor;

        public void SetSprites(Sprite panel, Sprite leftColumn, Sprite arrow, Sprite placeholder)
        {
            _panel = panel;
            _leftColumn = leftColumn;
            _nextArrow = arrow;
            _placeholderPortrait = placeholder;
        }
    }

    /// <summary>공용 툴팁(종이 바탕 + 글자 한 줄). 맨 위 Overlay 층에 하나만 둔다.</summary>
    [System.Serializable]
    public sealed class TooltipValues
    {
        [SerializeField, Tooltip("글자 둘레 여백 (x 좌우, y 위아래)")] private Vector2Int _padding = new Vector2Int(5, 3);
        [SerializeField, Tooltip("화면 가장자리에서 최소 거리")] private int _screenMargin = 4;
        [SerializeField] private UiTextStyle _textStyle = UiTextStyle.Body;

        public Vector2Int Padding => _padding;
        public int ScreenMargin => _screenMargin;
        public UiTextStyle TextStyle => _textStyle;
    }

    /// <summary>스킬 HUD(주문 칸, 퀵슬롯 오른쪽) 값. 칸 크기·테두리는 퀵슬롯 값을 같이 쓴다. 자세히 패널 값도 여기.</summary>
    [System.Serializable]
    public sealed class SkillBarValues
    {
        [SerializeField, Tooltip("퀵슬롯 바 오른쪽 끝에서 스킬 바까지 (x), 바닥선을 위아래로 옮김 (y, +위)")] private Vector2Int _offset = new Vector2Int(8, 0);
        [SerializeField, Tooltip("시전할 수 없을 때(책·대화·시전 중) 칸 투명도")] [Range(0f, 1f)] private float _unavailableAlpha = 0.45f;
        [SerializeField, Tooltip("단축키 글자 (바 바깥, 칸 위 가운데)")] private UiTextStyle _keyStyle = UiTextStyle.Tiny;
        [SerializeField, Tooltip("단축키 글자색 (게임 화면 위라 밝게)")] private Color _keyColor = new Color32(244, 232, 205, 255);
        [SerializeField, Tooltip("바 위 끝에서 단축키 글자 아래 끝까지")] private int _keyGap = 1;
        [SerializeField, Tooltip("임시 글자 아이콘 글자")] private UiTextStyle _letterStyle = UiTextStyle.BodyBold;
        [SerializeField, Tooltip("지속 효과 남은 시간 막대 높이·칸 아래 테두리에서 위로 띄움")] private int _remainingHeight = 2;
        [SerializeField] private int _remainingInset = 1;
        [SerializeField] private Color _remainingBack = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] private Color _remainingFill = new Color(1f, 0.9f, 0.45f);

        [Header("자세히 패널 (마우스 올림)")]
        [SerializeField, Tooltip("칸 위 끝 가운데에서 패널까지 (x +오른쪽, y = 칸 위로 띄우는 거리)")] private Vector2Int _detailOffset = new Vector2Int(0, 6);
        [SerializeField, Tooltip("패널 안쪽 여백 (x 좌우, y 위아래)")] private Vector2Int _detailPadding = new Vector2Int(6, 5);
        [SerializeField, Tooltip("제목과 본문 사이")] private int _detailTitleGap = 3;
        [SerializeField, Tooltip("본문 줄 사이 추가 간격")] private int _detailLineGap = 1;
        [SerializeField] private UiTextStyle _detailTitleStyle = UiTextStyle.BodyBold;
        [SerializeField] private UiTextStyle _detailBodyStyle = UiTextStyle.Small;

        public Vector2Int Offset => _offset;
        public float UnavailableAlpha => _unavailableAlpha;
        public UiTextStyle KeyStyle => _keyStyle;
        public Color KeyColor => _keyColor;
        public int KeyGap => _keyGap;
        public UiTextStyle LetterStyle => _letterStyle;
        public int RemainingHeight => _remainingHeight;
        public int RemainingInset => _remainingInset;
        public Color RemainingBack => _remainingBack;
        public Color RemainingFill => _remainingFill;
        public Vector2Int DetailOffset => _detailOffset;
        public Vector2Int DetailPadding => _detailPadding;
        public int DetailTitleGap => _detailTitleGap;
        public int DetailLineGap => _detailLineGap;
        public UiTextStyle DetailTitleStyle => _detailTitleStyle;
        public UiTextStyle DetailBodyStyle => _detailBodyStyle;
    }

    /// <summary>화면 오른쪽 위 시간대 HUD(UI_SPEC 8장, 13장). 위치는 틀 그림 왼쪽 위 기준 1배 px, 아래가 +y.</summary>
    [System.Serializable]
    public sealed class TimeValues
    {
        [SerializeField, Tooltip("화면 오른쪽·위 모서리 여백 (확대 뒤 화면 px)")] private int _margin = 8;
        [SerializeField, Min(0.5f), Tooltip("틀·아이콘·룰렛 확대 배수 (0.5 단위). 그 밖의 값은 도트 폭이 고르지 않고 조각 사이에 틈이 생긴다")] private float _scale = 1.5f;

        [Header("조각 위치 (틀 왼쪽 위 기준, 1배 px)")]
        [SerializeField, Min(0), Tooltip("틀 그림의 바깥 외곽선 두께(px). 외곽선 그림 = 1, 원본 = 0. 아래 조각 위치를 모두 그만큼 밀어 틀 안에 맞춘다")] private int _outlinePx;
        [SerializeField, Tooltip("틀 뒤 받침 칸(틀 구멍 뒤를 채워 조각 사이 틈이 비치지 않게). x, y, 폭, 높이")] private RectInt _backing = new RectInt(8, 8, 41, 18);
        [SerializeField, Tooltip("받침 색 (틀 안쪽 테두리 색)")] private Color _backingColor = new Color32(196, 154, 108, 255);
        [SerializeField, Tooltip("왼쪽 칸 시간대 그림 (틀보다 앞에 그린다)")] private Vector2Int _iconPosition = new Vector2Int(8, 8);
        [SerializeField, Tooltip("오른쪽 칸 룰렛")] private Vector2Int _roulettePosition = new Vector2Int(35, 8);
        [SerializeField, Tooltip("화살표 회전 중심. 세로 = 룰렛 반원 중심, 가로 = 반원 중심(35)보다 2px 왼쪽(화살표가 룰렛 그림을 덜 가리게, 사용자 결정). 0.5 단위 가능")] private Vector2 _arrowPivot = new Vector2(33f, 16.5f);
        [SerializeField, Tooltip("화살표 그림 안의 회전 중심 (그림 왼쪽 위 기준)")] private Vector2Int _arrowPivotInSprite = new Vector2Int(0, 4);
        [SerializeField, Tooltip("날짜 글자 칸 위치 (아래 패널 안)")] private Vector2Int _datePosition = new Vector2Int(3, 36);
        [SerializeField, Tooltip("날짜 글자 칸 크기")] private Vector2Int _dateSize = new Vector2Int(48, 16);
        [SerializeField, Tooltip("개발용 '멈춰 있음' 글자 위치 (8-2)")] private Vector2Int _pausedPosition = new Vector2Int(0, 56);
        [SerializeField, Tooltip("날짜 글자 스타일 (수락한 의뢰 제목처럼 굵게)")] private UiTextStyle _dateStyle = UiTextStyle.HudTitle;

        [Header("시각 → 화살표 각도 (시계 연결 전 미리보기용 시각, 연결되면 TimeConfig 구간 시각을 쓴다)")]
        [SerializeField, Range(0, 24), Tooltip("방과후 시작 시각")] private int _afterSchoolStartHour = 16;
        [SerializeField, Range(0, 24), Tooltip("밤 시작 시각 (방과후 끝)")] private int _nightStartHour = 20;
        [SerializeField, Range(0, 24), Tooltip("밤 끝 시각")] private int _nightEndHour = 24;
        [SerializeField, Tooltip("방과후 시작 때 화살표 각도 (0 = 오른쪽, +는 위로)")] private int _startAngle = 75;
        [SerializeField, Tooltip("방과후→밤 경계 각도 (룰렛 색 경계)")] private int _boundaryAngle = 0;
        [SerializeField, Tooltip("밤 끝 때 화살표 각도")] private int _endAngle = -75;

        [Header("임박 경고 (19:40 밤 임박, 23:40 하루 끝 임박 — 시각은 TimeConfig)")]
        [SerializeField, Tooltip("경고 중 화살표 색")] private Color _warningArrowColor = new Color32(255, 96, 64, 255);
        [SerializeField, Min(0f), Tooltip("경고 중 깜빡임 간격(초). 0이면 색만 바꾼다")] private float _warningBlinkSeconds = 0.5f;

        [Header("시계 연결 전 미리보기")]
        [SerializeField, Min(1)] private int _previewDay = 1;
        [SerializeField, Min(1), Tooltip("플레이하는 날 수. 날짜 판 = D-(이 값 − 며칠째 + 1): 1일째 D-8 … 마지막 날 D-1. 게임 시계가 생기면 규칙 쪽 값으로 옮길 것")] private int _playDays = 8;
        [SerializeField, Range(0, 24)] private int _previewHour = 16;

        [Header("툴팁")]
        [SerializeField, Tooltip("마우스 끝에서 툴팁까지 (확대 뒤 화면 px, x +오른쪽 y +아래)")] private Vector2Int _tooltipOffset = new Vector2Int(-8, 12);

        [Header("스프라이트")]
        [SerializeField, Tooltip("나무 틀 + 날짜 패널 (수정본 v2 시트: 날짜 판 가운데, 잎 없음)")] private Sprite _frame;
        [SerializeField, Tooltip("룰렛 반원 (위 주황 = 방과후, 아래 파랑 = 밤)")] private Sprite _roulette;
        [SerializeField, Tooltip("가로 화살표 한 개 (회전해서 씀)")] private Sprite _arrow;
        [SerializeField, Tooltip("방과후 큰 아이콘 (노을 해)")] private Sprite _afterSchoolIcon;
        [SerializeField, Tooltip("밤 큰 아이콘 (달)")] private Sprite _nightIcon;

        public int Margin => _margin;
        public float Scale => Mathf.Max(0.5f, Mathf.Round(_scale * 2f) / 2f);
        public int OutlinePx => Mathf.Max(0, _outlinePx);
        public RectInt Backing => _backing;
        public Color BackingColor => _backingColor;
        public Vector2Int IconPosition => _iconPosition;
        public Vector2Int RoulettePosition => _roulettePosition;
        public Vector2 ArrowPivot => _arrowPivot;
        public Vector2Int ArrowPivotInSprite => _arrowPivotInSprite;
        public Vector2Int DatePosition => _datePosition;
        public Vector2Int DateSize => _dateSize;
        public Vector2Int PausedPosition => _pausedPosition;
        public UiTextStyle DateStyle => _dateStyle;
        public int PreviewDay => Mathf.Max(1, _previewDay);
        /// <summary>며칠째 → 남은 날 n (D-n). 마지막 날이 1.</summary>
        public int DaysLeft(int day) => Mathf.Max(0, Mathf.Max(1, _playDays) - day + 1);
        public int PreviewHour => _previewHour;
        public Color WarningArrowColor => _warningArrowColor;
        public float WarningBlinkSeconds => _warningBlinkSeconds;
        public int NightStartHour => _nightStartHour;
        public Vector2Int TooltipOffset => _tooltipOffset;
        public Sprite Frame => _frame;
        public Sprite Roulette => _roulette;
        public Sprite Arrow => _arrow;
        public Sprite Icon(bool night) => night ? _nightIcon : _afterSchoolIcon;

        /// <summary>정시 → 화살표 각도(정수 도). 방과후는 시작~경계, 밤은 경계~끝 각도에 나눠 놓아 구간 길이가 달라도 색 경계에서 바뀐다(스텝, 13장).</summary>
        public int ArrowAngle(int hour) => ArrowAngle(hour, _afterSchoolStartHour, _nightStartHour, _nightEndHour);

        /// <summary>게임 시계의 구간 시각(방과후 시작·밤 시작·하루 끝)으로 각도를 구한다. 시계가 연결되면 이쪽을 쓴다.</summary>
        public int ArrowAngle(int hour, int afterSchoolStartHour, int nightStartHour, int nightEndHour)
        {
            if (hour < nightStartHour)
                return Lerp(_startAngle, _boundaryAngle, afterSchoolStartHour, nightStartHour, hour);
            return Lerp(_boundaryAngle, _endAngle, nightStartHour, nightEndHour, hour);
        }

        /// <summary>소수 시각(예: 18.5 = 18:30) → 화살표 각도(소수 도). 시간에 따라 부드럽게 돌릴 때 쓴다(2026-11-24 사용자 결정).</summary>
        public float ArrowAngle(float hour, int afterSchoolStartHour, int nightStartHour, int nightEndHour)
        {
            if (hour < nightStartHour)
                return LerpF(_startAngle, _boundaryAngle, afterSchoolStartHour, nightStartHour, hour);
            return LerpF(_boundaryAngle, _endAngle, nightStartHour, nightEndHour, hour);
        }

        private static float LerpF(int from, int to, int startHour, int endHour, float hour)
        {
            if (endHour <= startHour) return from;
            return Mathf.Lerp(from, to, Mathf.Clamp01((hour - startHour) / (endHour - startHour)));
        }

        private static int Lerp(int from, int to, int startHour, int endHour, int hour)
        {
            if (endHour <= startHour) return from;
            float t = Mathf.Clamp01((hour - startHour) / (float)(endHour - startHour));
            return Mathf.RoundToInt(Mathf.Lerp(from, to, t));
        }

        public void SetSprites(Sprite frame, Sprite roulette, Sprite arrow, Sprite afterSchool, Sprite night)
        {
            _frame = frame;
            _roulette = roulette;
            _arrow = arrow;
            _afterSchoolIcon = afterSchool;
            _nightIcon = night;
        }
    }

    /// <summary>점수 한 묶음(글자 + 숫자)의 손 조정 값. 묶음 전체, 글자만, 숫자만 따로 옮긴다. 가운데 정렬 계산에는 들어가지 않는다.</summary>
    [System.Serializable]
    public sealed class ScoreGroupOffsets
    {
        public static readonly ScoreGroupOffsets None = new ScoreGroupOffsets();

        [SerializeField, Tooltip("글자와 숫자를 함께 옮김")] private Vector2Int _group;
        [SerializeField, Tooltip("글자(예상 점수)만 옮김. y 0 = 숫자 줄 가운데")] private Vector2Int _label;
        [SerializeField, Tooltip("숫자(밑줄 포함)만 옮김")] private Vector2Int _number;

        public Vector2Int Group => _group;
        public Vector2Int Label => _label;
        public Vector2Int Number => _number;
    }

    /// <summary>확인 창(예/아니요, 포기·나가기 등): 깔끔한 종이 9-slice 바탕 + 책 페이지 버튼 두 개. 크기는 1배 px.</summary>
    [System.Serializable]
    public sealed class ConfirmValues
    {
        [SerializeField, Tooltip("창 바탕 (confirm_ui/confirm_panel.png, 9-slice 8)")] private Sprite _panel;
        [SerializeField, Tooltip("창 안쪽 여백 (테두리 포함, 글자·버튼까지)")] private int _padding = 12;
        [SerializeField, Tooltip("메시지 → 버튼 사이")] private int _messageGap = 10;
        [SerializeField, Tooltip("예·아니요 버튼 크기 (책 페이지 버튼 그림)")] private Vector2Int _buttonSize = new Vector2Int(56, 20);
        [SerializeField, Tooltip("두 버튼 사이")] private int _buttonGap = 12;
        [SerializeField, Tooltip("창 폭 범위: 메시지 길이에 맞추되 이 안에서 (넘으면 낱말 단위 줄바꿈)")] private Vector2Int _widthRange = new Vector2Int(160, 260);
        [SerializeField] private UiTextStyle _messageStyle = UiTextStyle.Body;

        public Sprite Panel => _panel;
        public int Padding => _padding;
        public int MessageGap => _messageGap;
        public Vector2Int ButtonSize => _buttonSize;
        public int ButtonGap => _buttonGap;
        public Vector2Int WidthRange => _widthRange;
        public UiTextStyle MessageStyle => _messageStyle;

        public void SetPanel(Sprite panel) => _panel = panel;
    }

    /// <summary>의뢰 게시판 창(낡은 종이 Tiled 바탕): 머리·의뢰 칸(왼쪽 글자 4줄 + 오른쪽 수락·보상·이유)·아래 씨앗 버튼과 안내. 크기는 1배 px.</summary>
    [System.Serializable]
    public sealed class RequestBoardValues
    {
        [SerializeField, Tooltip("창 폭 (높이는 의뢰 수에 맞춰 계산)")] private int _width = 320;
        [SerializeField, Tooltip("창 안쪽 여백 (찢긴 가장자리 6 + 4)")] private int _padding = 12;
        [SerializeField, Tooltip("구분선 위아래 간격")] private int _lineGap = 6;
        [SerializeField, Tooltip("의뢰 한 칸 높이 (제목 16 + 대사 + 재료 + 힌트)")] private int _entryHeight = 56;
        [SerializeField, Tooltip("의뢰 칸 사이 (가운데에 1px 구분선)")] private int _entryGap = 7;
        [SerializeField, Tooltip("오른쪽 칸(수락·보상·이유) 폭")] private int _rightColumn = 64;
        [SerializeField] private Vector2Int _acceptSize = new Vector2Int(56, 20);
        [SerializeField] private Vector2Int _refillSize = new Vector2Int(100, 20);
        [SerializeField] private UiTextStyle _titleStyle = UiTextStyle.BodyBold;
        [SerializeField] private UiTextStyle _bodyStyle = UiTextStyle.Small;
        [SerializeField, Tooltip("서식지 힌트·못 받는 이유 (갈무리7 8px)")] private UiTextStyle _smallStyle = UiTextStyle.Tiny;
        [SerializeField, Tooltip("옅은 글자: '모아 올 것'·힌트·흐린 버튼")] private Color _mutedColor = new Color32(150, 120, 84, 255);
        [SerializeField, Tooltip("보상 '필기 +n'")] private Color _rewardColor = new Color32(0xC0, 0x60, 0x3A, 0xFF);
        [SerializeField, Tooltip("못 받는 이유·게시판 안내")] private Color _warnColor = new Color32(0x8C, 0x2F, 0x2A, 0xFF);

        public int Width => _width;
        public int Padding => _padding;
        public int LineGap => _lineGap;
        public int EntryHeight => _entryHeight;
        public int EntryGap => _entryGap;
        public int RightColumn => _rightColumn;
        public Vector2Int AcceptSize => _acceptSize;
        public Vector2Int RefillSize => _refillSize;
        public UiTextStyle TitleStyle => _titleStyle;
        public UiTextStyle BodyStyle => _bodyStyle;
        public UiTextStyle SmallStyle => _smallStyle;
        public Color MutedColor => _mutedColor;
        public Color RewardColor => _rewardColor;
        public Color WarnColor => _warnColor;
    }

    /// <summary>획득 창: 밝은 종이 창 왼쪽에 도는 재료 모델(툰 3단 + 도트 외곽선), 오른쪽에 "○○ 획득!"과 설명. 크기는 1배 px.</summary>
    [System.Serializable]
    public sealed class AcquireValues
    {
        [Header("창")]
        [SerializeField, Tooltip("화면 위 끝에서 창까지 (점수 HUD 아래)")] private int _top = 56;
        [SerializeField, Tooltip("내용 상자(왼쪽 그림 + 글자 묶음) 둘레 여백, 상하좌우 같음. 창(밝은 종이 QuestToast, Tiled)은 내용 상자 + 이 여백 크기")] private int _padding = 8;
        [SerializeField, Tooltip("글자 묶음 최대 너비. 넘으면 설명을 낱말 단위로 줄바꿈 (짧으면 창도 좁아짐)")] private int _maxTextWidth = 128;
        [SerializeField, Tooltip("모델 칸 크기 = 렌더 텍스처 크기 (정수 px)")] private int _cellSize = 56;
        [SerializeField, Tooltip("왼쪽 그림과 글자 사이")] private int _textGap = 6;
        [SerializeField, Tooltip("제목 → 설명 사이")] private int _descriptionGap = 3;
        [SerializeField] private UiTextStyle _titleStyle = UiTextStyle.BodyBold;
        [SerializeField] private UiTextStyle _descriptionStyle = UiTextStyle.Small;
        [SerializeField, Min(1), Tooltip("모델이 없는 아이템은 아이콘(16px)을 이 배수로")] private int _iconScale = 3;

        [Header("모델 회전·촬영")]
        [SerializeField, Tooltip("세로축 회전 속도 (도/초, 시간 정지와 무관)")] private float _spinDegreesPerSecond = 150f;
        [SerializeField, Tooltip("내려다보는 각도")] private float _cameraPitch = 25f;
        [SerializeField, Tooltip("모델을 감싸는 구 반지름 × 이 값 = 카메라 직교 크기 (작을수록 모델이 크게)")] private float _fit = 1f;
        [SerializeField, Tooltip("촬영 무대 위치 (게임 화면에 안 보이는 먼 곳)")] private Vector3 _stagePosition = new Vector3(0f, -2000f, 0f);

        [Header("툰 3단 · 외곽선")]
        [SerializeField, Tooltip("빛이 오는 방향 (월드, 고정 → 낮·밤 같은 모습)")] private Vector3 _lightDirection = new Vector3(-0.45f, 0.75f, -0.5f);
        [SerializeField, Tooltip("N·L이 이 값보다 크면 밝음, 둘째 값보다 크면 중간, 아니면 그늘")] private Vector2 _thresholds = new Vector2(0.45f, 0.05f);
        [SerializeField, Tooltip("밝음·중간·그늘 밝기 배수")] private Vector3 _levels = new Vector3(1f, 0.82f, 0.64f);
        [SerializeField, Range(0, 4), Tooltip("외곽선 두께 (px)")] private int _outlineWidth = 1;
        [SerializeField, Tooltip("외곽선 색 (아이템 아이콘과 같은 진갈색)")] private Color _outlineColor = new Color32(0x2B, 0x1D, 0x22, 0xFF);
        [SerializeField, Tooltip("모델용 툰 셰이더 (VoxelMagic/ToonPreview)")] private Shader _toonShader;
        [SerializeField, Tooltip("모델 그림용 외곽선 셰이더 (VoxelMagic/UI/PixelOutline)")] private Shader _outlineShader;

        public int Top => _top;
        public int Padding => Mathf.Max(0, _padding);
        public int MaxTextWidth => Mathf.Max(16, _maxTextWidth);
        public int CellSize => Mathf.Max(8, _cellSize);
        public int TextGap => _textGap;
        public int DescriptionGap => _descriptionGap;
        public UiTextStyle TitleStyle => _titleStyle;
        public UiTextStyle DescriptionStyle => _descriptionStyle;
        public int IconScale => Mathf.Max(1, _iconScale);
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public float CameraPitch => _cameraPitch;
        public float Fit => Mathf.Max(0.1f, _fit);
        public Vector3 StagePosition => _stagePosition;
        public Vector3 LightDirection => _lightDirection;
        public Vector2 Thresholds => _thresholds;
        public Vector3 Levels => _levels;
        public int OutlineWidth => _outlineWidth;
        public Color OutlineColor => _outlineColor;
        public Shader ToonShader => _toonShader;
        public Shader OutlineShader => _outlineShader;

        public void SetShaders(Shader toon, Shader outline)
        {
            _toonShader = toon;
            _outlineShader = outline;
        }
    }
}

namespace VoxelMagic.UI
{
    /// <summary>상호작용 안내(B안, UI_SPEC 14장): 대상 위에 키캡, 그 아래 외곽선 행동 글자.</summary>
    [Serializable]
    public sealed class PromptValues
    {
        [SerializeField, Tooltip("키캡 (할 수 있음)")] private Sprite _key;
        [SerializeField, Tooltip("키캡 (할 수 없음, 회색)")] private Sprite _keyBlocked;
        [SerializeField, Tooltip("키캡 위 글자 스타일")] private UiTextStyle _keyStyle = UiTextStyle.BodyBold;
        [SerializeField] private Color _keyColor = new Color32(0x5C, 0x41, 0x28, 0xFF);
        [SerializeField] private Color _keyBlockedColor = new Color32(0x8E, 0x83, 0x70, 0xFF);
        [SerializeField, Tooltip("키 글자를 키캡 가운데에서 옮김 (+위). 윗면이 위쪽 11px이라 1 위로")] private Vector2Int _keyTextOffset = new Vector2Int(0, 1);
        [SerializeField, Tooltip("행동 글자 스타일 (배경 없이 읽히는 외곽선 글씨, 굵지 않게)")] private UiTextStyle _actionStyle = UiTextStyle.HudLabelRegular;
        [SerializeField, Tooltip("할 수 없을 때 이유 글자색")] private Color _blockedColor = new Color32(0xC4, 0xB9, 0xA4, 0xFF);
        [SerializeField, Tooltip("키캡 아래 끝과 행동 글자 위 끝 사이")] private int _gap = 1;
        [SerializeField, Tooltip("대상 표시 위치(머리 위 점)에서 안내 아래 끝까지 띄움")] private int _lift = 4;
        [SerializeField, Tooltip("나타날 때 이만큼 아래에서 올라온다")] private int _risePx = 2;
        [SerializeField, Min(0f)] private float _riseSeconds = 0.12f;
        [SerializeField, Tooltip("화면 가장자리에서 최소 거리")] private int _screenMargin = 4;

        public Sprite Key => _key;
        public Sprite KeyBlocked => _keyBlocked;
        public UiTextStyle KeyStyle => _keyStyle;
        public Color KeyColor => _keyColor;
        public Color KeyBlockedColor => _keyBlockedColor;
        public Vector2Int KeyTextOffset => _keyTextOffset;
        public UiTextStyle ActionStyle => _actionStyle;
        public Color BlockedColor => _blockedColor;
        public int Gap => _gap;
        public int Lift => _lift;
        public int RisePx => _risePx;
        public float RiseSeconds => _riseSeconds;
        public int ScreenMargin => _screenMargin;

        /// <summary>에디터 도구가 비어 있는 키캡 스프라이트를 채울 때.</summary>
        public void SetSprites(Sprite key, Sprite blocked)
        {
            if (_key == null) _key = key;
            if (_keyBlocked == null) _keyBlocked = blocked;
        }
    }

    /// <summary>낚시 미니게임 패널·입질 느낌표 (UI_SPEC 15장, fishing_ui/README). 크기는 1배 px, 칸 위치는 패널 왼쪽 위 기준.</summary>
    [Serializable]
    public sealed class FishingValues
    {
        [Header("패널")]
        [SerializeField, Tooltip("바탕 (물 칸·게이지 홈이 그려져 있음)")] private Sprite _panel;
        [SerializeField] private Vector2Int _panelSize = new Vector2Int(58, 196);
        [SerializeField, Tooltip("물 칸")] private RectInt _track = new RectInt(8, 12, 24, 172);
        [SerializeField, Tooltip("게이지 홈")] private RectInt _gauge = new RectInt(40, 8, 10, 180);
        [SerializeField, Tooltip("잡기 바 (회색조, 9-slice 4)")] private Sprite _catchBar;
        [SerializeField] private Color _barOnFish = new Color32(0x8E, 0xE0, 0x5A, 0xFF);
        [SerializeField] private Color _barOffFish = new Color(0x8E / 255f, 0xE0 / 255f, 0x5A / 255f, 0.55f);
        [SerializeField, Tooltip("게이지 채움 (회색조, 9-slice 2)")] private Sprite _gaugeFill;
        [SerializeField] private Color _gaugeLow = new Color32(0xE0, 0x60, 0x3A, 0xFF);
        [SerializeField] private Color _gaugeHigh = new Color32(0x8E, 0xE0, 0x5A, 0xFF);
        [SerializeField, Tooltip("게이지를 이보다 낮게 그리지 않음 (9-slice가 찌그러지지 않게)")] private int _gaugeMinHeight = 4;
        [SerializeField, Tooltip("물고기 표시 (물고기 색을 곱함)")] private Sprite _fish;
        [SerializeField, Tooltip("물고기 표시의 크림 링 (색 안 곱함)")] private Sprite _fishRing;
        [SerializeField] private Vector2Int _fishSize = new Vector2Int(22, 14);

        [Header("패널 위치 (캐릭터 옆)")]
        [SerializeField, Tooltip("캐릭터 가운데에서 패널 가까운 변까지")] private int _playerGap = 36;
        [SerializeField, Tooltip("카메라를 당겨 캐릭터가 클 때 캐릭터 옆면에서 띄울 거리")] private int _playerClearance = 8;
        [SerializeField, Tooltip("화면 가장자리·퀵슬롯 바에서 최소 거리")] private int _screenMargin = 8;

        [Header("안내판")]
        [SerializeField, Tooltip("바탕 (confirm_ui/confirm_panel.png, 9-slice 8)")] private Sprite _hintPanel;
        [SerializeField] private Sprite _scrollIcon;
        [SerializeField] private Vector2Int _hintSize = new Vector2Int(148, 36);
        [SerializeField, Tooltip("패널 위에서 띄움")] private int _hintGap = 4;
        [SerializeField] private int _hintIconX = 8;
        [SerializeField] private int _hintTextX = 24;
        [SerializeField, Tooltip("두 줄 사이를 글꼴 기본 줄 높이에서 더하거나 뺄 px")] private int _hintLineSpacing = -2;
        [SerializeField] private UiTextStyle _hintStyle = UiTextStyle.Body;

        [Header("입질 느낌표")]
        [SerializeField] private Sprite _biteMark;
        [SerializeField] private Sprite _biteMarkFlash;
        [SerializeField, Tooltip("한 번 튈 때마다 깜빡임 그림과 번갈아 보이기")] private bool _biteFlash = true;
        [SerializeField] private Vector2Int _biteSize = new Vector2Int(13, 27);
        [SerializeField, Tooltip("머리 위 점에서 띄움")] private int _biteLift = 4;
        [SerializeField, Tooltip("튀는 높이 (정수 px로만 움직임)")] private int _biteBouncePx = 4;
        [SerializeField, Min(0f), Tooltip("한 번 튀는 시간(초)")] private float _biteBounceSeconds = 0.31f;

        public Sprite Panel => _panel;
        public Vector2Int PanelSize => _panelSize;
        public RectInt Track => _track;
        public RectInt Gauge => _gauge;
        public Sprite CatchBar => _catchBar;
        public Color BarOnFish => _barOnFish;
        public Color BarOffFish => _barOffFish;
        public Sprite GaugeFill => _gaugeFill;
        public Color GaugeLow => _gaugeLow;
        public Color GaugeHigh => _gaugeHigh;
        public int GaugeMinHeight => _gaugeMinHeight;
        public Sprite Fish => _fish;
        public Sprite FishRing => _fishRing;
        public Vector2Int FishSize => _fishSize;
        public int PlayerGap => _playerGap;
        public int PlayerClearance => _playerClearance;
        public int ScreenMargin => _screenMargin;
        public Sprite HintPanel => _hintPanel;
        public Sprite ScrollIcon => _scrollIcon;
        public Vector2Int HintSize => _hintSize;
        public int HintGap => _hintGap;
        public int HintIconX => _hintIconX;
        public int HintTextX => _hintTextX;
        public int HintLineSpacing => _hintLineSpacing;
        public UiTextStyle HintStyle => _hintStyle;
        public Sprite BiteMark => _biteMark;
        public Sprite BiteMarkFlash => _biteMarkFlash;
        public bool BiteFlash => _biteFlash;
        public Vector2Int BiteSize => _biteSize;
        public int BiteLift => _biteLift;
        public int BiteBouncePx => _biteBouncePx;
        public float BiteBounceSeconds => _biteBounceSeconds;

        /// <summary>에디터 도구가 비어 있는 스프라이트만 채울 때. load는 파일 이름 → 스프라이트.</summary>
        public void FillSprites(Func<string, Sprite> load, Sprite hintPanel)
        {
            if (_panel == null) _panel = load("fishing_panel");
            if (_catchBar == null) _catchBar = load("fishing_catchbar");
            if (_gaugeFill == null) _gaugeFill = load("fishing_gauge_fill");
            if (_fish == null) _fish = load("fishing_fish");
            if (_fishRing == null) _fishRing = load("fishing_fish_ring");
            if (_scrollIcon == null) _scrollIcon = load("icon_scroll");
            if (_biteMark == null) _biteMark = load("bite_mark");
            if (_biteMarkFlash == null) _biteMarkFlash = load("bite_mark_flash");
            if (_hintPanel == null) _hintPanel = hintPanel;
        }
    }
}
