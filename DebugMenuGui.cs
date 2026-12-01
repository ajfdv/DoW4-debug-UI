using System;
using System.Collections.Generic;
using System.Linq;
using KingArt.GameCore;
using KingArt.Input.Services;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DOWDebugMenu
{
    internal sealed class DebugMenuGui
    {
        internal static readonly DebugMenuGui Instance = new DebugMenuGui();
        private const float SidebarWidth = 188f;
        private const float DetailHeight = 180f;
        private const float RowHeight = 24f;
        private const float PanelGap = 8f;
        private const float VirtualWidth = 900f;
        private const float VirtualHeight = 710f;
        private static readonly Color WindowBackground = new Color(0.04f, 0.045f, 0.06f, 1f);
        private static readonly Color PanelBackground = new Color(0.065f, 0.075f, 0.09f, 1f);
        private string _search = string.Empty;
        private string _selectedCategory = "All";
        private string _selectedCommandName;
        private List<DebugCommandEntry> _filtered = new List<DebugCommandEntry>();
        private List<string> _categories = new List<string> { "All" };
        private readonly Dictionary<string, string[]> _argumentValues = new Dictionary<string, string[]>();
        private DebugCommandExecution _lastExecution;
        private string _status = "F10 opens the menu.";
        private bool _initialized;
        private bool _catalogLoaded;
        private bool _visible;
        private Key _toggleKey = Key.F10;
        private bool _requireAlt;
        private int _lastToggleFrame = -1;
        private int _page;
        private bool _keyboardWarningLogged;
        private IInputService _inputService;
        private bool _inputLogicDisabled;
        private bool _menuInputCaptured;
        private bool _restoreCursorVisible;
        private CursorLockMode _restoreCursorLock;
        private bool _inputWarningLogged;
        private bool _stylesInitialized;
        private GUIStyle _titleStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _pageStyle;
        private GUIStyle _wrappedStyle;
        private GUIStyle _commandStyle;
        private GUIStyle _categoryStyle;
        private GUIStyle _detailTitleStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _fieldStyle;
        private GUIStyle _fillStyle;

        private void Initialize()
        {
            _initialized = true;
            _requireAlt = Plugin.RequireAltModifier.Value;
            if (Enum.TryParse(Plugin.ToggleKey.Value, true, out Key parsed))
            {
                _toggleKey = parsed;
            }
            else
            {
                Plugin.Logger?.LogWarning($"Invalid toggle key '{Plugin.ToggleKey.Value}'; using F10.");
            }

            if (Plugin.OpenOnStart.Value)
            {
                SetVisible(true);
            }
        }

        internal void Update()
        {
            if (!_initialized)
            {
                Initialize();
            }

            if (!Plugin.Enabled.Value)
            {
                if (_visible)
                {
                    SetVisible(false);
                }

                return;
            }

            if (Time.frameCount == _lastToggleFrame)
            {
                return;
            }

            _lastToggleFrame = Time.frameCount;
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                if (!_keyboardWarningLogged)
                {
                    _keyboardWarningLogged = true;
                    Plugin.Logger?.LogWarning("InputSystem keyboard is not available; debug menu hotkey is inactive.");
                }

                return;
            }

            if (_requireAlt && !keyboard.altKey.isPressed)
            {
                return;
            }

            if (keyboard[_toggleKey].wasPressedThisFrame)
            {
                Plugin.Logger?.LogInfo("Debug menu toggle pressed.");
                SetVisible(!_visible);
            }
        }

        private void SetVisible(bool visible)
        {
            if (_visible == visible)
            {
                return;
            }

            _visible = visible;
            if (_visible)
            {
                CaptureInput();
                if (!_catalogLoaded)
                {
                    RefreshCatalog();
                }
            }
            else
            {
                ReleaseInput();
            }
        }

        private void CaptureInput()
        {
            if (_menuInputCaptured)
            {
                return;
            }

            _restoreCursorVisible = Cursor.visible;
            _restoreCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            _menuInputCaptured = true;

            if (!TryResolveInputService())
            {
                return;
            }

            try
            {
                _inputService.DisableLogic();
                _inputLogicDisabled = true;
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"Could not disable game input while the debug menu is open: {ex.Message}");
            }
        }

        private void ReleaseInput()
        {
            if (!_menuInputCaptured)
            {
                return;
            }

            try
            {
                if (_inputLogicDisabled && _inputService != null)
                {
                    _inputService.EnableLogic();
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"Could not restore game input: {ex.Message}");
            }
            finally
            {
                _inputLogicDisabled = false;
                Cursor.visible = _restoreCursorVisible;
                Cursor.lockState = _restoreCursorLock;
                _menuInputCaptured = false;
            }
        }

        private bool TryResolveInputService()
        {
            if (_inputService != null)
            {
                return true;
            }

            try
            {
                _inputService = ServiceLocator.GetService<IInputService>();
                return _inputService != null;
            }
            catch (Exception ex)
            {
                if (!_inputWarningLogged)
                {
                    _inputWarningLogged = true;
                    Plugin.Logger?.LogWarning($"Input service is not available; game input will not be captured while the menu is open: {ex.Message}");
                }

                return false;
            }
        }

        internal void Draw()
        {
            if (!_initialized)
            {
                Initialize();
            }

            if (!_visible || !Plugin.Enabled.Value)
            {
                return;
            }

            if (!_stylesInitialized)
            {
                InitializeStyles();
            }

            var scale = CalculateScale();
            var offsetX = (Screen.width - VirtualWidth * scale) * 0.5f;
            var offsetY = (Screen.height - VirtualHeight * scale) * 0.5f;
            var previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            try
            {
                DrawWindow();
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawWindow()
        {
            var x = 0f;
            var y = 0f;
            var width = VirtualWidth;
            var height = VirtualHeight;
            FillRect(new Rect(x, y, width, height), WindowBackground);
            GUI.Box(new Rect(x, y, width, height), string.Empty);
            GUI.Label(new Rect(x + 12f, y + 6f, width - 24f, 22f), "Dawn of War IV Debug Menu", _titleStyle);

            var headerY = y + 36f;
            if (GUI.Button(new Rect(x + 12f, headerY, 60f, 24f), "Close"))
            {
                SetVisible(false);
                return;
            }

            if (GUI.Button(new Rect(x + 78f, headerY, 76f, 24f), "Refresh"))
            {
                RefreshCatalog();
            }

            GUI.Label(new Rect(x + 168f, headerY + 3f, 48f, 18f), "Search", _smallStyle);
            var searchRect = new Rect(x + 218f, headerY, width - 230f, 24f);
            var newSearch = GUI.TextField(searchRect, _search ?? string.Empty, 160, _fieldStyle);
            if (newSearch != _search)
            {
                _search = newSearch;
                ApplyFilter();
            }

            var contentTop = headerY + 32f;
            var contentBottom = y + height - 12f;
            var mainHeight = contentBottom - contentTop;
            var listWidth = width - SidebarWidth - 36f;
            var listHeight = mainHeight - DetailHeight - PanelGap;
            var sidebarRect = new Rect(x + 12f, contentTop, SidebarWidth, mainHeight);
            var listRect = new Rect(x + 24f + SidebarWidth, contentTop, listWidth, listHeight);
            var detailRect = new Rect(listRect.x, contentTop + listHeight + PanelGap, listWidth, DetailHeight);

            DrawSidebar(sidebarRect);
            DrawCommandList(listRect);
            DrawDetail(detailRect);
        }

        private void InitializeStyles()
        {
            _stylesInitialized = true;

            _titleStyle = CreateStyle(GUI.skin.label);
            _titleStyle.alignment = TextAnchor.MiddleCenter;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.fontSize = 14;
            _titleStyle.normal.textColor = new Color(0.92f, 0.94f, 0.97f);

            _sectionStyle = CreateStyle(GUI.skin.label);
            _sectionStyle.alignment = TextAnchor.MiddleLeft;
            _sectionStyle.fontStyle = FontStyle.Bold;
            _sectionStyle.fontSize = 13;
            _sectionStyle.normal.textColor = new Color(0.90f, 0.92f, 0.95f);

            _smallStyle = CreateStyle(GUI.skin.label);
            _smallStyle.alignment = TextAnchor.MiddleLeft;
            _smallStyle.fontSize = 11;
            _smallStyle.clipping = TextClipping.Clip;
            _smallStyle.normal.textColor = new Color(0.68f, 0.72f, 0.78f);

            _pageStyle = CreateStyle(_smallStyle);
            _pageStyle.alignment = TextAnchor.MiddleCenter;

            _wrappedStyle = CreateStyle(GUI.skin.label);
            _wrappedStyle.alignment = TextAnchor.UpperLeft;
            _wrappedStyle.fontSize = 12;
            _wrappedStyle.wordWrap = true;
            _wrappedStyle.clipping = TextClipping.Clip;
            _wrappedStyle.normal.textColor = new Color(0.80f, 0.84f, 0.89f);

            _commandStyle = CreateStyle(GUI.skin.button);
            _commandStyle.alignment = TextAnchor.MiddleLeft;
            _commandStyle.fontSize = 12;
            _commandStyle.padding = new RectOffset(10, 6, 2, 2);
            _commandStyle.clipping = TextClipping.Clip;
            _commandStyle.normal.textColor = new Color(0.90f, 0.93f, 0.96f);

            _categoryStyle = CreateStyle(_commandStyle);
            _categoryStyle.fontSize = 11;
            _categoryStyle.padding = new RectOffset(8, 4, 2, 2);

            _detailTitleStyle = CreateStyle(GUI.skin.label);
            _detailTitleStyle.alignment = TextAnchor.MiddleLeft;
            _detailTitleStyle.fontStyle = FontStyle.Bold;
            _detailTitleStyle.fontSize = 14;
            _detailTitleStyle.clipping = TextClipping.Clip;
            _detailTitleStyle.normal.textColor = new Color(0.92f, 0.94f, 0.97f);

            _statusStyle = CreateStyle(_smallStyle);
            _statusStyle.fontSize = 11;
            _statusStyle.normal.textColor = new Color(0.75f, 0.80f, 0.86f);

            _fieldStyle = CreateStyle(GUI.skin.textField);
            _fieldStyle.fontSize = 12;
            _fieldStyle.padding = new RectOffset(6, 6, 3, 3);
            _fieldStyle.clipping = TextClipping.Clip;
            _fieldStyle.normal.textColor = new Color(0.08f, 0.09f, 0.10f);

            _fillStyle = CreateStyle(GUI.skin.box);
            _fillStyle.border = new RectOffset(0, 0, 0, 0);
            _fillStyle.normal.background = Texture2D.whiteTexture;
        }

        private static GUIStyle CreateStyle(GUIStyle source)
        {
            var style = new GUIStyle
            {
                font = source.font,
                fontSize = source.fontSize,
                fontStyle = source.fontStyle,
                alignment = source.alignment,
                wordWrap = source.wordWrap,
                clipping = source.clipping,
                padding = source.padding,
                margin = source.margin,
                border = source.border,
                overflow = source.overflow
            };
            CopyState(style.normal, source.normal);
            CopyState(style.hover, source.hover);
            CopyState(style.active, source.active);
            CopyState(style.focused, source.focused);
            CopyState(style.onNormal, source.onNormal);
            CopyState(style.onHover, source.onHover);
            CopyState(style.onActive, source.onActive);
            CopyState(style.onFocused, source.onFocused);
            return style;
        }

        private static void CopyState(GUIStyleState target, GUIStyleState source)
        {
            target.background = source.background;
            target.textColor = source.textColor;
        }

        private void FillRect(Rect rect, Color color)
        {
            var previousColor = GUI.color;
            GUI.color = color;
            GUI.Box(rect, GUIContent.none, _fillStyle);
            GUI.color = previousColor;
        }

        private static float CalculateScale()
        {
            var horizontal = Screen.width * 0.82f / VirtualWidth;
            var vertical = Screen.height * 0.82f / VirtualHeight;
            return Mathf.Clamp(Mathf.Min(horizontal, vertical), 1f, 2f);
        }

        private void DrawSidebar(Rect rect)
        {
            FillRect(rect, PanelBackground);
            GUI.Box(rect, string.Empty);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), "Categories", _sectionStyle);

            var buttonY = rect.y + 34f;
            foreach (var category in _categories)
            {
                var label = $"{category} ({CountForCategory(category)})";
                var previousColor = GUI.backgroundColor;
                if (string.Equals(category, _selectedCategory, StringComparison.OrdinalIgnoreCase))
                {
                    GUI.backgroundColor = new Color(0.22f, 0.46f, 0.68f);
                }

                if (GUI.Button(new Rect(rect.x + 8f, buttonY, rect.width - 16f, 24f), label, _categoryStyle))
                {
                    _selectedCategory = category;
                    ApplyFilter();
                }

                GUI.backgroundColor = previousColor;
                buttonY += 28f;
            }

            GUI.Label(new Rect(rect.x + 10f, rect.y + rect.height - 26f, rect.width - 20f, 18f), "F10 closes the menu", _smallStyle);
        }

        private void DrawCommandList(Rect rect)
        {
            FillRect(rect, PanelBackground);
            GUI.Box(rect, string.Empty);
            var pageSize = Math.Max(1, (int)((rect.height - 46f) / RowHeight));
            var pageCount = Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)pageSize));
            _page = Math.Max(0, Math.Min(_page, pageCount - 1));
            var pageStart = _page * pageSize;
            var pageEnd = Math.Min(_filtered.Count, pageStart + pageSize);
            if (_filtered.Count > 0 && (string.IsNullOrEmpty(_selectedCommandName)
                || !_filtered.Skip(pageStart).Take(pageEnd - pageStart).Any(command => command.Name == _selectedCommandName)))
            {
                _selectedCommandName = _filtered[pageStart].Name;
            }

            var title = _filtered.Count == DebugCommandCatalog.Entries.Count
                ? $"Commands ({_filtered.Count})"
                : $"Commands ({_filtered.Count}/{DebugCommandCatalog.Entries.Count})";
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, 250f, 20f), title, _sectionStyle);

            var pageRight = rect.x + rect.width - 10f;
            if (GUI.Button(new Rect(pageRight - 26f, rect.y + 6f, 26f, 22f), ">"))
            {
                ChangePage(1, pageSize);
            }

            GUI.Label(new Rect(pageRight - 104f, rect.y + 8f, 72f, 18f), $"Page {_page + 1}/{pageCount}", _pageStyle);
            if (GUI.Button(new Rect(pageRight - 136f, rect.y + 6f, 26f, 22f), "<"))
            {
                ChangePage(-1, pageSize);
            }

            if (_filtered.Count == 0)
            {
                GUI.Label(new Rect(rect.x + 12f, rect.y + 42f, rect.width - 24f, 20f), "No matching commands.", _smallStyle);
                return;
            }

            var rowY = rect.y + 36f;
            for (var i = pageStart; i < pageEnd; i++)
            {
                var command = _filtered[i];
                var selected = command.Name == _selectedCommandName;
                var rowRect = new Rect(rect.x + 8f, rowY, rect.width - 16f, RowHeight - 2f);
                var previousColor = GUI.backgroundColor;
                if (selected)
                {
                    GUI.backgroundColor = new Color(0.22f, 0.46f, 0.68f);
                }

                if (GUI.Button(rowRect, command.Name, _commandStyle))
                {
                    _selectedCommandName = command.Name;
                }

                GUI.backgroundColor = previousColor;
                rowY += RowHeight;
            }
        }

        private void DrawDetail(Rect rect)
        {
            FillRect(rect, PanelBackground);
            GUI.Box(rect, string.Empty);
            var command = SelectedCommand;
            if (command == null)
            {
                GUI.Label(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, 20f), "Select a command.", _sectionStyle);
                return;
            }

            GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 22f), command.Name, _detailTitleStyle);
            var argumentLabel = command.Arguments.Count == 1 ? "1 argument" : $"{command.Arguments.Count} arguments";
            GUI.Label(new Rect(rect.x + 12f, rect.y + 32f, rect.width - 24f, 18f), $"{command.Category} | {argumentLabel}", _smallStyle);
            var description = string.IsNullOrWhiteSpace(command.Description) ? "No description provided." : command.Description;
            GUI.Label(new Rect(rect.x + 12f, rect.y + 52f, rect.width - 24f, 38f), description, _wrappedStyle);

            if (command.Arguments.Count > 0)
            {
                if (!_argumentValues.TryGetValue(command.Name, out var values) || values.Length != command.Arguments.Count)
                {
                    values = new string[command.Arguments.Count];
                    _argumentValues[command.Name] = values;
                }

                var columnWidth = (rect.width - 36f) * 0.5f;
                for (var i = 0; i < command.Arguments.Count; i++)
                {
                    var argument = command.Arguments[i];
                    var column = i % 2;
                    var row = i / 2;
                    var columnX = rect.x + 12f + column * (columnWidth + 12f);
                    var argumentY = rect.y + 94f + row * 26f;
                    GUI.Label(new Rect(columnX, argumentY + 2f, 112f, 18f), $"{argument.Name} ({ShortType(argument.Type)})", _smallStyle);
                    values[i] = GUI.TextField(new Rect(columnX + 116f, argumentY, columnWidth - 116f, 22f), values[i] ?? string.Empty, 256, _fieldStyle);
                }
            }

            if (GUI.Button(new Rect(rect.x + rect.width - 94f, rect.y + rect.height - 32f, 82f, 24f), "Run"))
            {
                Run(command);
            }

            GUI.Label(new Rect(rect.x + 12f, rect.y + rect.height - 28f, rect.width - 118f, 20f), SingleLine(StatusText()), _statusStyle);
        }

        private DebugCommandEntry SelectedCommand
        {
            get
            {
                if (string.IsNullOrEmpty(_selectedCommandName))
                {
                    return null;
                }

                return _filtered.FirstOrDefault(command => command.Name == _selectedCommandName);
            }
        }

        private void Run(DebugCommandEntry command)
        {
            if (command == null)
            {
                return;
            }

            try
            {
                _argumentValues.TryGetValue(command.Name, out var values);
                _lastExecution = DebugCommandRunner.Start(command, values);
                _status = $"Started: {command.Name}";
            }
            catch (Exception ex)
            {
                _lastExecution = null;
                _status = $"Failed: {ex.Message}";
                Plugin.Logger?.LogWarning($"Debug command '{command.Name}' failed to start: {ex}");
            }
        }

        private void ChangePage(int direction, int pageSize)
        {
            var pageCount = Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)pageSize));
            var nextPage = Math.Max(0, Math.Min(pageCount - 1, _page + direction));
            if (nextPage == _page)
            {
                return;
            }

            _page = nextPage;
            if (_filtered.Count > 0)
            {
                _selectedCommandName = _filtered[Math.Min(_filtered.Count - 1, _page * pageSize)].Name;
            }
        }

        private void RefreshCatalog()
        {
            DebugCommandCatalog.Refresh();
            _categories = new List<string> { "All" };
            _categories.AddRange(DebugCommandCatalog.Categories());
            if (!_categories.Contains(_selectedCategory))
            {
                _selectedCategory = "All";
            }

            _catalogLoaded = true;
            _status = $"Loaded {DebugCommandCatalog.Entries.Count} commands.";
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            _filtered = DebugCommandCatalog.Entries
                .Where(command => _selectedCategory == "All" || string.Equals(command.Category, _selectedCategory, StringComparison.OrdinalIgnoreCase))
                .Where(MatchesSearch)
                .ToList();
            _page = 0;
            _selectedCommandName = _filtered.Count > 0 ? _filtered[0].Name : null;
        }

        private bool MatchesSearch(DebugCommandEntry command)
        {
            var search = _search ?? string.Empty;
            if (search.Length == 0)
            {
                return true;
            }

            return command.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || (command.Description ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || command.Category.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private int CountForCategory(string category)
        {
            return DebugCommandCatalog.Entries.Count(command =>
                (category == "All" || string.Equals(command.Category, category, StringComparison.OrdinalIgnoreCase))
                && MatchesSearch(command));
        }

        private string StatusText()
        {
            if (_lastExecution == null)
            {
                return _status;
            }

            return $"{_status} | {_lastExecution.Name}: {_lastExecution.ResultText}";
        }

        private static string SingleLine(string text)
        {
            return (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
        }

        private static string ShortType(string type)
        {
            switch (type)
            {
                case "System.Boolean":
                    return "bool";
                case "System.Int32":
                    return "int";
                case "System.Int64":
                    return "long";
                case "System.Single":
                    return "float";
                case "System.Double":
                    return "double";
                case "System.String":
                    return "string";
                default:
                    var separator = type?.LastIndexOf('.') ?? -1;
                    return separator >= 0 ? type.Substring(separator + 1) : type;
            }
        }
    }
}
