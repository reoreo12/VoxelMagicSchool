// 책의 "환경 설정" 탭(UI_SPEC 5-2): 왼쪽 = 장 표지, 오른쪽 = 제목 + 음성 주문 마이크 드롭다운(지금 장치 버튼 하나, 누르면 아래로 기본 장치 + 연결된 마이크 목록이 펼쳐짐).
// 마이크 목록은 Core의 IVoiceSettingsPort로만 읽고 바꾼다(UI → Core). 버튼은 템플릿 하나를 복제한다. 음성 켬/끔 등은 B6에서 이 페이지에 붙인다.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class SettingsBookPage : BookPage, IGameContextBinder
    {
        [SerializeField, Tooltip("왼쪽 페이지 장 표지")] private BookCoverView _cover;
        [SerializeField, Tooltip("오른쪽 페이지 제목")] private ThemedText _header;
        [SerializeField] private Image _headerLine;
        [SerializeField, Tooltip("\"음성 주문 마이크\" 소제목")] private ThemedText _micLabel;
        [SerializeField, Tooltip("마이크 버튼 템플릿 (꺼 둔 채 복제)")] private BookMenuButton _deviceTemplate;
        [SerializeField, Tooltip("목록 아래 안내 (마이크 없음·음성 없음)")] private ThemedText _note;

        private readonly List<BookMenuButton> _buttons = new List<BookMenuButton>();
        private readonly List<string> _options = new List<string>(); // "" = 기본 장치
        private GameContext _context;
        private BookMenuButton _dropdown;
        private bool _expanded;

        public void Bind(GameContext context) => _context = context;

        // 펼칠 때마다 장치 목록을 새로 읽는다 (헤드셋을 나중에 꽂아도 보이게).
        public override void OnOpened()
        {
            _expanded = false;
            Port?.RefreshDevices();
            Relayout();
        }

        private IVoiceSettingsPort Port => _context?.VoiceSettings;

        protected override void Relayout()
        {
            var theme = Theme;
            if (theme == null || Left == null || Right == null || _header == null) return;
            var values = theme.Book;
            var texts = theme.Texts;

            if (_cover != null)
                _cover.Show(values.Tab(Tab)?.Icon, texts?.Get(UiTextKeys.BookSettingsTitle), texts?.Get(UiTextKeys.BookSettingsCaption), theme, LeftSize);

            int width = RightSize.x;
            int headerLine = LineOf(theme, UiTextStyle.HudTitle);
            _header.SetStyle(UiTextStyle.HudTitle);
            if (texts != null) _header.SetText(texts.Get(UiTextKeys.BookSettingsHeader));
            PixelLayout.PlaceTopLeft((RectTransform)_header.transform, 0, 0, width, headerLine);
            int y = headerLine + values.HeaderGap;
            if (_headerLine != null)
            {
                _headerLine.sprite = null;
                _headerLine.color = values.LineColor;
                _headerLine.raycastTarget = false;
                PixelLayout.PlaceTopLeft(_headerLine.rectTransform, 0, y, width, 1);
            }
            y += 1 + values.SectionGap;

            int labelLine = LineOf(theme, UiTextStyle.BodyBold);
            if (_micLabel != null)
            {
                _micLabel.SetStyle(UiTextStyle.BodyBold);
                if (texts != null) _micLabel.SetText(texts.Get(UiTextKeys.BookSettingsMic));
                PixelLayout.PlaceTopLeft((RectTransform)_micLabel.transform, 0, y, width, labelLine);
            }
            y += labelLine + values.MenuButtonGap;

            var port = Port;
            BuildOptions(port);
            int h = values.MenuButtonHeight;
            string current = port != null ? port.CurrentDevice ?? "" : "";

            // 닫힌 드롭다운: 지금 장치 이름 + ▼ 버튼 하나.
            var dropdown = Dropdown();
            dropdown.gameObject.SetActive(port != null);
            if (port != null && texts != null)
                dropdown.Show(string.Format(texts.Get(_expanded ? UiTextKeys.BookSettingsMicOpen : UiTextKeys.BookSettingsMicClosed), OptionName(current, texts)),
                    values, 0, y, width, h);
            int listY = y + h; // 펼친 목록은 버튼 바로 아래에 붙여 다른 줄 위에 덮어 그린다
            y += h + values.MenuButtonGap;

            int shown = 0;
            if (_expanded && port != null)
            {
                for (int i = 0; i < _options.Count; i++)
                {
                    if (listY + h > RightSize.y) break; // 페이지를 넘치면 그만 (장치가 아주 많을 때)
                    var button = ButtonAt(i);
                    string name = OptionName(_options[i], texts);
                    string label = _options[i] == current && texts != null ? string.Format(texts.Get(UiTextKeys.BookSettingsMicSelected), name) : name;
                    button.gameObject.SetActive(true);
                    button.transform.SetAsLastSibling();
                    button.Show(label, values, 0, listY, width, h);
                    listY += h;
                    shown++;
                }
            }
            for (int i = shown; i < _buttons.Count; i++) _buttons[i].gameObject.SetActive(false);

            if (_note != null)
            {
                string note = port == null ? texts?.Get(UiTextKeys.BookSettingsNoVoice)
                    : !port.IsMicrophoneAvailable ? texts?.Get(UiTextKeys.BookSettingsNoMic) : null;
                _note.gameObject.SetActive(!string.IsNullOrEmpty(note));
                if (!string.IsNullOrEmpty(note))
                {
                    _note.SetStyle(UiTextStyle.Small);
                    _note.SetText(note);
                    PixelLayout.PlaceTopLeft((RectTransform)_note.transform, 0, y, width, LineOf(theme, UiTextStyle.Small) * 2);
                }
            }
        }

        private void BuildOptions(IVoiceSettingsPort port)
        {
            _options.Clear();
            if (port == null) return;
            _options.Add("");
            foreach (var device in port.Devices) if (!string.IsNullOrEmpty(device)) _options.Add(device);
        }

        private string OptionName(string device, ITextSource texts)
            => string.IsNullOrEmpty(device) ? texts?.Get(UiTextKeys.BookSettingsMicDefault) : ShortName(device);

        private BookMenuButton Dropdown()
        {
            if (_dropdown != null) return _dropdown;
            _dropdown = Instantiate(_deviceTemplate, _deviceTemplate.transform.parent);
            _dropdown.name = "DeviceDropdown";
            if (Theme != null) _dropdown.SetLabelPadding(Theme.Book.TextButtonPadding.x);
            _dropdown.SetLabelStyles(UiTextStyle.Small, UiTextStyle.Small); // 드롭다운은 작은 글자 (사용자 요청)
            _dropdown.Clicked += () => { _expanded = !_expanded; Relayout(); };
            return _dropdown;
        }

        private BookMenuButton ButtonAt(int index)
        {
            while (_buttons.Count <= index)
            {
                var copy = Instantiate(_deviceTemplate, _deviceTemplate.transform.parent);
                copy.name = $"Device{_buttons.Count}";
                if (Theme != null) copy.SetLabelPadding(Theme.Book.TextButtonPadding.x);
                copy.SetLabelStyles(UiTextStyle.Small, UiTextStyle.Small);
                int option = _buttons.Count;
                copy.Clicked += () => Choose(option);
                _buttons.Add(copy);
            }
            return _buttons[index];
        }

        private void Choose(int option)
        {
            if (option < 0 || option >= _options.Count || Port == null) return;
            Port.SetDevice(_options[option]);
            _expanded = false;
            Relayout();
        }

        // Windows 장치 이름은 "마이크 (HyperX Cloud III Wireless)" 꼴이라 버튼에는 괄호 안 이름만 보인다 (긴 이름은 … 로 잘림).
        private static string ShortName(string device)
        {
            int open = device.IndexOf(" (", System.StringComparison.Ordinal);
            if (open < 0 || !device.EndsWith(")")) return device;
            string inner = device.Substring(open + 2, device.Length - open - 3).Trim();
            return inner.Length > 0 ? inner : device;
        }

        private static int LineOf(UiTheme theme, UiTextStyle id)
        {
            var style = theme.TextStyle(id);
            return style != null ? style.LineHeightFrom(theme.Fonts) : 16;
        }
    }
}
