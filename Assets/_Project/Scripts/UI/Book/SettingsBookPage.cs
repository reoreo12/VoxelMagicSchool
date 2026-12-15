// 책의 "환경 설정" 탭(UI_SPEC 5-2): 왼쪽 = 장 표지, 오른쪽 = 제목 + 주문 입력 [음성][스킬] + (음성일 때만) 마이크 드롭다운·누르기 방식 [꾹 누르기][눌러서 전환].
// 고른 버튼과 지금 마이크는 진한 바탕. 스킬이면 마이크·누르기 방식을 숨기고 안내 한 줄. 설정은 Core의 IVoiceSettingsPort로만 읽고 바꾼다(UI → Core). 버튼·소제목은 템플릿을 복제한다.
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
        private BookMenuButton _voiceButton, _skillButton, _holdButton, _toggleButton;
        private ThemedText _inputLabel, _pushLabel;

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

            // 버튼·소제목 복제는 플레이 중에만 (편집 모드에서 복제하면 프리팹·씬에 저장돼 쌓인다).
            if (!Application.isPlaying)
            {
                if (_micLabel != null) _micLabel.gameObject.SetActive(false);
                if (_note != null) _note.gameObject.SetActive(false);
                return;
            }

            int labelLine = LineOf(theme, UiTextStyle.BodyBold);
            var port = Port;
            int h = values.MenuButtonHeight;
            bool voice = port != null && port.IsVoiceEnabled;

            // 주문 입력: [음성] [스킬] (음성 엔진이 없는 씬이면 둘 다 숨김)
            int half = (width - values.MenuButtonGap) / 2;
            PlaceLabel(ref _inputLabel, "InputLabel", UiTextKeys.BookSettingsInput, port != null, y, width, labelLine, texts);
            if (port != null) y += labelLine + values.MenuButtonGap;
            ShowChoice(ref _voiceButton, "InputVoice", UiTextKeys.BookSettingsInputVoice, port != null, voice, 0, y, half, h, values, texts,
                () => Port?.SetVoiceEnabled(true));
            ShowChoice(ref _skillButton, "InputSkill", UiTextKeys.BookSettingsInputSkill, port != null, port != null && !voice, width - half, y, half, h, values, texts,
                () => Port?.SetVoiceEnabled(false));
            if (port != null) y += h + values.SectionGap;
            if (!voice) _expanded = false;

            // 음성 주문 마이크 (음성일 때만)
            if (_micLabel != null)
            {
                _micLabel.gameObject.SetActive(voice);
                _micLabel.SetStyle(UiTextStyle.BodyBold);
                if (texts != null) _micLabel.SetText(texts.Get(UiTextKeys.BookSettingsMic));
                PixelLayout.PlaceTopLeft((RectTransform)_micLabel.transform, 0, y, width, labelLine);
            }
            if (voice) y += labelLine + values.MenuButtonGap;

            BuildOptions(port);
            string current = port != null ? port.CurrentDevice ?? "" : "";

            // 닫힌 드롭다운: 지금 장치 이름 + ▼ 버튼 하나.
            var dropdown = Dropdown();
            dropdown.gameObject.SetActive(voice);
            if (port != null && texts != null)
                dropdown.Show(string.Format(texts.Get(_expanded ? UiTextKeys.BookSettingsMicOpen : UiTextKeys.BookSettingsMicClosed), OptionName(current, texts)),
                    values, 0, y, width, h);
            int listY = y + h; // 펼친 목록은 버튼 바로 아래에 붙여 다른 줄 위에 덮어 그린다
            if (voice) y += h + values.SectionGap;

            // 누르기 방식 (음성일 때만): [꾹 누르기] [눌러서 전환]. 펼친 마이크 목록이 이 위를 덮는다.
            bool hold = port == null || port.Mode == PushToTalkMode.Hold;
            PlaceLabel(ref _pushLabel, "PushLabel", UiTextKeys.BookSettingsPush, voice, y, width, labelLine, texts);
            if (voice) y += labelLine + values.MenuButtonGap;
            ShowChoice(ref _holdButton, "PushHold", UiTextKeys.BookSettingsPushHold, voice, hold, 0, y, half, h, values, texts,
                () => Port?.SetMode(PushToTalkMode.Hold));
            ShowChoice(ref _toggleButton, "PushToggle", UiTextKeys.BookSettingsPushToggle, voice, !hold, width - half, y, half, h, values, texts,
                () => Port?.SetMode(PushToTalkMode.Toggle));
            if (voice) y += h + values.MenuButtonGap;

            int shown = 0;
            if (_expanded && port != null)
            {
                for (int i = 0; i < _options.Count; i++)
                {
                    if (listY + h > RightSize.y) break; // 페이지를 넘치면 그만 (장치가 아주 많을 때)
                    var button = ButtonAt(i);
                    string name = OptionName(_options[i], texts);
                    button.gameObject.SetActive(true);
                    button.transform.SetAsLastSibling();
                    button.SetSelected(_options[i] == current); // 지금 장치는 진한 바탕
                    button.Show(name, values, 0, listY, width, h);
                    listY += h;
                    shown++;
                }
            }
            for (int i = shown; i < _buttons.Count; i++) _buttons[i].gameObject.SetActive(false);

            if (_note != null)
            {
                string note = port == null ? texts?.Get(UiTextKeys.BookSettingsNoVoice)
                    : !voice ? texts?.Get(UiTextKeys.BookSettingsSkillNote)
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

        // 소제목 한 줄 (마이크 소제목을 복제해 같은 모양).
        private void PlaceLabel(ref ThemedText label, string name, string key, bool visible, int y, int width, int line, ITextSource texts)
        {
            if (label == null)
            {
                if (_micLabel == null) return;
                label = Instantiate(_micLabel, _micLabel.transform.parent);
                label.name = name;
            }
            label.gameObject.SetActive(visible);
            if (!visible) return;
            label.SetStyle(UiTextStyle.BodyBold);
            if (texts != null) label.SetText(texts.Get(key));
            PixelLayout.PlaceTopLeft((RectTransform)label.transform, 0, y, width, line);
        }

        // 둘 중 하나 고르는 버튼 (고른 쪽 진한 바탕). 누르면 설정을 바꾸고 다시 배치한다.
        private void ShowChoice(ref BookMenuButton button, string name, string key, bool visible, bool selected,
            int x, int y, int width, int height, BookValues values, ITextSource texts, System.Action onClick)
        {
            if (button == null)
            {
                button = Instantiate(_deviceTemplate, _deviceTemplate.transform.parent);
                button.name = name;
                button.Clicked += () => { onClick(); _expanded = false; Relayout(); };
            }
            button.gameObject.SetActive(visible);
            if (!visible) return;
            button.SetSelected(selected);
            button.Show(texts != null ? texts.Get(key) : key, values, x, y, width, height);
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
            if (Theme != null) _dropdown.SetLabelPadding(Theme.Book.TextButtonPadding.x, alignLeft: true);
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
                if (Theme != null) copy.SetLabelPadding(Theme.Book.TextButtonPadding.x, alignLeft: true);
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
