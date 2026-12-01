using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AngryKoala.Services;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AngryKoala.UI
{
    public sealed class UIInspectorEditorWindow : EditorWindow
    {
        private IUIService _service;
        private UIService _uiService;

        private bool _autoRefreshEnabled;
        private double _nextAutoRefreshTime;

        private Vector2 _scroll;

        private readonly List<ScreenData> _screens = new();
        private readonly List<ScreenRegistration> _unloadedRegistrations = new();

        private Object _namedService;
        private Object _namedRegistry;
        private string _serviceName = _noneLabel;
        private string _registryName = _noneLabel;
        private string _countsText = string.Empty;

        private int _loadedCount = -1;
        private int _visibleCount = -1;
        private int _loadingCount = -1;

        private static GUIStyle _headerStyle;
        private static GUIStyle _cellStyle;
        private static GUIStyle _linkStyle;
        private static GUIContent _showContent;
        private static GUIContent _hideContent;
        private static GUIContent _unloadContent;
        private static GUIContent _loadContent;

        private const string _autoRefreshPref = "UIInspector.AutoRefresh";

        private const double _autoRefreshInterval = 0.1d;

        private const float _windowPadding = 8f;
        private const float _boxPadding = 8f;
        private const float _sectionSpacing = 8f;
        private const float _titleHeight = 20f;
        private const float _sectionChromeHeight = _boxPadding * 2f + _titleHeight;
        private const float _lineHeight = 18f;
        private const float _rowHeight = 20f;
        private const float _cellPaddingX = 6f;
        private const float _refreshButtonWidth = 70f;
        private const float _serviceLabelWidth = 110f;
        private const float _buttonSpacing = 2f;
        private const float _borderThickness = 1f;

        private const float _actionButtonWidth = 56f;
        private const float _screenActionsWidth = 3f * _actionButtonWidth + 2f * _buttonSpacing + _cellPaddingX * 2f;
        private const float _unloadedActionsWidth = 2f * _actionButtonWidth + _buttonSpacing + _cellPaddingX * 2f;

        private const string _noneLabel = "-";
        private const string _loadingLabel = "Loading";
        private const string _visibleLabel = "Visible";
        private const string _hiddenLabel = "Hidden";
        private const string _noScreensLabel = "No screens are loaded or loading.";
        private const string _allLoadedLabel = "Every registered screen is loaded.";

        private static readonly string[] _screenHeaders =
            { "Key", "Type", "State", "Subscreen Of", "Address", "Actions" };

        private static readonly float[] _screenWeights =
            { 2f, 2f, 1f, 2f, 3f, -_screenActionsWidth };

        private static readonly float[] _screenWidths = new float[6];

        private static readonly string[] _unloadedHeaders = { "Key", "Address", "Actions" };

        private static readonly float[] _unloadedWeights = { 2f, 3f, -_unloadedActionsWidth };
        private static readonly float[] _unloadedWidths = new float[3];

        private static readonly HashSet<string> _listedKeys = new(StringComparer.Ordinal);
        private static readonly Dictionary<Type, string> _typeNames = new();

        private static readonly Color _headerColor = new(0.5f, 0.5f, 0.5f, 0.25f);
        private static readonly Color _borderColor = new(0.5f, 0.5f, 0.5f, 1f);

        private static readonly Color _darkColumnDarkSkinColor = new(0.18f, 0.18f, 0.18f, 1f);
        private static readonly Color _lightColumnDarkSkinColor = new(0.26f, 0.26f, 0.26f, 1f);
        private static readonly Color _darkColumnLightSkinColor = new(0.76f, 0.76f, 0.76f, 1f);
        private static readonly Color _lightColumnLightSkinColor = new(0.82f, 0.82f, 0.82f, 1f);

        private void OnEnable()
        {
            GetService();

            _autoRefreshEnabled = EditorPrefs.GetBool(_autoRefreshPref, true);

            _nextAutoRefreshTime = EditorApplication.timeSinceStartup + _autoRefreshInterval;

            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        [MenuItem("Angry Koala/UI/UI Inspector")]
        private static void OpenWindow()
        {
            var window = GetWindow<UIInspectorEditorWindow>("UI Inspector");

            window.minSize = new Vector2(600f, 400f);
            window.Show();
        }

        private void GetService()
        {
            if (!EditorApplication.isPlaying)
            {
                ClearService();
                return;
            }

            if (!HasLiveService())
            {
                ServiceLocator.TryGet(out _service);
                _uiService = _service as UIService;
            }
        }

        private void ClearService()
        {
            _service = null;
            _uiService = null;

            _namedService = null;
            _namedRegistry = null;
            _serviceName = _noneLabel;
            _registryName = _noneLabel;

            _screens.Clear();
            _unloadedRegistrations.Clear();

            _loadedCount = -1;
            _visibleCount = -1;
            _loadingCount = -1;
        }

        private void OnEditorUpdate()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            if (!HasLiveService())
            {
                GetService();
            }

            if (!_autoRefreshEnabled)
            {
                return;
            }

            var now = EditorApplication.timeSinceStartup;

            if (now >= _nextAutoRefreshTime)
            {
                Repaint();
                _nextAutoRefreshTime = now + _autoRefreshInterval;
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    GetService();
                    Repaint();
                    break;

                case PlayModeStateChange.ExitingPlayMode:
                    ClearService();
                    Repaint();
                    break;
            }
        }

        private void OnGUI()
        {
            SetGUIStyles();
            DrawToolbar();

            if (!Application.isPlaying)
            {
                DrawMessage("The UI Inspector shows data in Play Mode.", MessageType.Info);
                return;
            }

            if (!HasLiveService())
            {
                DrawMessage("No IUIService is registered.", MessageType.Warning);
                return;
            }

            if (Event.current.type == EventType.Layout)
            {
                RefreshData();
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll, false, false, GUILayout.ExpandWidth(true));

            DrawContent();

            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginDisabledGroup(!EditorApplication.isPlaying || !HasLiveService());

                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(_refreshButtonWidth)))
                {
                    Repaint();
                }

                EditorGUI.EndDisabledGroup();

                GUILayout.FlexibleSpace();

                var autoRefreshEnabled =
                    GUILayout.Toggle(_autoRefreshEnabled, "Auto-refresh", EditorStyles.toolbarButton);

                if (autoRefreshEnabled != _autoRefreshEnabled)
                {
                    _autoRefreshEnabled = autoRefreshEnabled;
                    EditorPrefs.SetBool(_autoRefreshPref, _autoRefreshEnabled);
                    _nextAutoRefreshTime = EditorApplication.timeSinceStartup + _autoRefreshInterval;
                }
            }
        }

        private void DrawMessage(string text, MessageType type)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(_windowPadding);

                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Space(_windowPadding);
                    EditorGUILayout.HelpBox(text, type);
                }

                GUILayout.Space(_windowPadding);
            }
        }

        private void RefreshData()
        {
            _service.GetData(_screens);

            CountScreens(_screens, out var loadedCount, out var visibleCount, out var loadingCount);

            if (loadedCount != _loadedCount || visibleCount != _visibleCount || loadingCount != _loadingCount)
            {
                _loadedCount = loadedCount;
                _visibleCount = visibleCount;
                _loadingCount = loadingCount;

                _countsText = $"Loaded: {loadedCount}    Visible: {visibleCount}    Loading: {loadingCount}";
            }

            var registry = _uiService != null ? _uiService.Registry : null;

            UpdateName(_uiService, ref _namedService, ref _serviceName);
            UpdateName(registry, ref _namedRegistry, ref _registryName);

            BuildUnloadedRegistrations(_screens, registry != null ? registry.GetRegistrations() : null,
                _unloadedRegistrations);
        }

        internal static void CountScreens(IReadOnlyList<ScreenData> screens, out int loadedCount, out int visibleCount,
            out int loadingCount)
        {
            loadedCount = 0;
            visibleCount = 0;
            loadingCount = 0;

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index].IsLoading)
                {
                    loadingCount++;
                    continue;
                }

                loadedCount++;

                if (screens[index].IsVisible)
                {
                    visibleCount++;
                }
            }
        }

        internal static void BuildUnloadedRegistrations(IReadOnlyList<ScreenData> screens,
            IReadOnlyList<ScreenRegistration> registrations, List<ScreenRegistration> results)
        {
            results.Clear();

            if (registrations == null)
            {
                return;
            }

            _listedKeys.Clear();

            for (var index = 0; index < screens.Count; index++)
            {
                _listedKeys.Add(screens[index].Key);
            }

            for (var index = 0; index < registrations.Count; index++)
            {
                var registration = registrations[index];

                if (string.IsNullOrWhiteSpace(registration.Key) || !_listedKeys.Add(registration.Key))
                {
                    continue;
                }

                results.Add(registration);
            }
        }

        private static void UpdateName(Object target, ref Object namedTarget, ref string name)
        {
            if (ReferenceEquals(target, namedTarget))
            {
                return;
            }

            namedTarget = target;
            name = target != null ? target.name : _noneLabel;
        }

        private void DrawContent()
        {
            var serviceHeight = _sectionChromeHeight + 3 * _lineHeight;
            var screensHeight = _sectionChromeHeight + (Mathf.Max(_screens.Count, 1) + 1) * _rowHeight;
            var unloadedHeight = _sectionChromeHeight + (Mathf.Max(_unloadedRegistrations.Count, 1) + 1) * _rowHeight;

            var contentHeight = serviceHeight + screensHeight + unloadedHeight + _sectionSpacing * 2f;

            var content = GUILayoutUtility.GetRect(0f, contentHeight + _windowPadding * 2f,
                GUILayout.ExpandWidth(true));

            var area = new Rect(content.x + _windowPadding, content.y + _windowPadding,
                content.width - _windowPadding * 2f, contentHeight);

            var y = area.y;

            DrawServiceSection(new Rect(area.x, y, area.width, serviceHeight));
            y += serviceHeight + _sectionSpacing;

            DrawScreensSection(new Rect(area.x, y, area.width, screensHeight));
            y += screensHeight + _sectionSpacing;

            DrawUnloadedSection(new Rect(area.x, y, area.width, unloadedHeight));
        }

        private void DrawServiceSection(Rect box)
        {
            var inner = DrawSectionFrame(box, "Service");

            DrawObjectLine(GetLineRect(inner, 0), "Service", _serviceName, _uiService);

            var registry = _uiService != null ? _uiService.Registry : null;
            DrawObjectLine(GetLineRect(inner, 1), "Screen Registry", _registryName, registry);

            GUI.Label(GetLineRect(inner, 2), _countsText, EditorStyles.boldLabel);
        }

        private void DrawObjectLine(Rect line, string label, string objectName, Object target)
        {
            GUI.Label(new Rect(line.x, line.y, _serviceLabelWidth, line.height), label, _cellStyle);

            var objectRect = new Rect(line.x + _serviceLabelWidth, line.y, Mathf.Max(0f, line.width - _serviceLabelWidth),
                line.height);

            EditorGUI.BeginDisabledGroup(target == null);

            if (GUI.Button(objectRect, objectName, _linkStyle))
            {
                EditorGUIUtility.PingObject(target);
            }

            EditorGUI.EndDisabledGroup();
        }

        private void DrawScreensSection(Rect box)
        {
            var inner = DrawSectionFrame(box, "Screens");

            var rowCount = Mathf.Max(_screens.Count, 1);
            var table = new Rect(inner.x, inner.y, inner.width, (rowCount + 1) * _rowHeight);
            DrawTable(table, _screenHeaders, _screenWeights, _screenWidths);

            if (_screens.Count == 0)
            {
                DrawEmptyRow(table, _noScreensLabel);
                return;
            }

            for (var index = 0; index < _screens.Count; index++)
            {
                var data = _screens[index];
                var row = index + 1;

                DrawCell(table, _screenWidths, row, 0, data.Key);
                DrawCell(table, _screenWidths, row, 1, GetTypeName(data.Screen));
                DrawCell(table, _screenWidths, row, 2, GetStateLabel(data));
                DrawCell(table, _screenWidths, row, 3, data.ParentKey ?? _noneLabel);
                DrawCell(table, _screenWidths, row, 4, data.Address);

                DrawScreenRowSelection(table, _screenWidths, row, data);
                DrawScreenActions(GetCellRect(table, _screenWidths, row, _screenWidths.Length - 1), data);
            }
        }

        private void DrawScreenRowSelection(Rect table, float[] widths, int row, ScreenData data)
        {
            var rowRect = new Rect(table.x, table.y + row * _rowHeight, table.width - widths[^1], _rowHeight);

            if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
            {
                SelectScreen(data.Screen);
            }
        }

        private void DrawScreenActions(Rect cell, ScreenData data)
        {
            var service = _service;
            var context = _uiService;
            var key = data.Key;

            EditorGUI.BeginDisabledGroup(!EditorApplication.isPlaying);

            var buttonWidth = (cell.width - _buttonSpacing * 2f) / 3f;

            EditorGUI.BeginDisabledGroup(data.IsVisible || data.IsLoading);

            if (GUI.Button(GetButtonRect(cell, 0, buttonWidth), _showContent, EditorStyles.miniButtonLeft))
            {
                RunAction(() => service.ShowScreenAsync(key), context);
            }

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(!data.IsVisible);

            if (GUI.Button(GetButtonRect(cell, 1, buttonWidth), _hideContent, EditorStyles.miniButtonMid))
            {
                RunAction(() => service.HideScreenAsync(key), context);
            }

            EditorGUI.EndDisabledGroup();

            if (GUI.Button(GetButtonRect(cell, 2, buttonWidth), _unloadContent, EditorStyles.miniButtonRight))
            {
                RunAction(() => service.UnloadScreenAsync(key), context);
            }

            EditorGUI.EndDisabledGroup();
        }

        private void DrawUnloadedSection(Rect box)
        {
            var inner = DrawSectionFrame(box, "Registered, not loaded");

            var rowCount = Mathf.Max(_unloadedRegistrations.Count, 1);
            var table = new Rect(inner.x, inner.y, inner.width, (rowCount + 1) * _rowHeight);
            DrawTable(table, _unloadedHeaders, _unloadedWeights, _unloadedWidths);

            if (_unloadedRegistrations.Count == 0)
            {
                DrawEmptyRow(table, _allLoadedLabel);
                return;
            }

            for (var index = 0; index < _unloadedRegistrations.Count; index++)
            {
                var registration = _unloadedRegistrations[index];
                var row = index + 1;

                DrawCell(table, _unloadedWidths, row, 0, registration.Key);
                DrawCell(table, _unloadedWidths, row, 1, registration.Address ?? string.Empty);

                DrawUnloadedActions(GetCellRect(table, _unloadedWidths, row, _unloadedWidths.Length - 1),
                    registration.Key);
            }
        }

        private void DrawUnloadedActions(Rect cell, string key)
        {
            var service = _service;
            var context = _uiService;

            EditorGUI.BeginDisabledGroup(!EditorApplication.isPlaying);

            var buttonWidth = (cell.width - _buttonSpacing) / 2f;

            if (GUI.Button(GetButtonRect(cell, 0, buttonWidth), _loadContent, EditorStyles.miniButtonLeft))
            {
                RunAction(() => service.LoadScreenAsync(key), context);
            }

            if (GUI.Button(GetButtonRect(cell, 1, buttonWidth), _showContent, EditorStyles.miniButtonRight))
            {
                RunAction(() => service.ShowScreenAsync(key), context);
            }

            EditorGUI.EndDisabledGroup();
        }

        private static void RunAction(Func<Task> action, Object context)
        {
            _ = ObserveAsync(action, context);
        }

        private static async Task ObserveAsync(Func<Task> action, Object context)
        {
            try
            {
                await action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, context);
            }
        }

        private static void SelectScreen(IUIScreen screen)
        {
            if (screen is not UIScreen uiScreen || uiScreen == null)
            {
                return;
            }

            EditorGUIUtility.PingObject(uiScreen.gameObject);
            Selection.activeGameObject = uiScreen.gameObject;
        }

        #region Utility

        private static void SetGUIStyles()
        {
            if (_headerStyle != null)
            {
                return;
            }

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };

            _cellStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };

            _linkStyle = new GUIStyle(EditorStyles.linkLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };

            _showContent = new GUIContent("Show", "Show the screen.");
            _hideContent = new GUIContent("Hide", "Hide the screen.");
            _unloadContent = new GUIContent("Unload", "Unload the screen.");
            _loadContent = new GUIContent("Load", "Load the screen without showing it.");
        }

        private bool HasLiveService()
        {
            return _service is Object serviceObject ? serviceObject != null : _service != null;
        }

        private static string GetTypeName(IUIScreen screen)
        {
            if (screen == null)
            {
                return _noneLabel;
            }

            var type = screen.GetType();

            if (!_typeNames.TryGetValue(type, out var typeName))
            {
                typeName = type.Name;
                _typeNames.Add(type, typeName);
            }

            return typeName;
        }

        private static void DrawEmptyRow(Rect table, string text)
        {
            GUI.Label(new Rect(table.x + _cellPaddingX, table.y + _rowHeight,
                Mathf.Max(0f, table.width - _cellPaddingX * 2f), _rowHeight), text, _cellStyle);
        }

        private static string GetStateLabel(ScreenData data)
        {
            if (data.IsLoading)
            {
                return _loadingLabel;
            }

            return data.IsVisible ? _visibleLabel : _hiddenLabel;
        }

        private static Rect DrawSectionFrame(Rect box, string title)
        {
            GUI.Box(box, GUIContent.none, EditorStyles.helpBox);

            GUI.Label(new Rect(box.x + _boxPadding, box.y + _boxPadding, box.width - _boxPadding * 2f, _titleHeight),
                title, EditorStyles.boldLabel);

            var top = _boxPadding + _titleHeight;

            return new Rect(box.x + _boxPadding, box.y + top, box.width - _boxPadding * 2f,
                box.height - top - _boxPadding);
        }

        private static Rect GetLineRect(Rect inner, int line)
        {
            return new Rect(inner.x, inner.y + line * _lineHeight, inner.width, _lineHeight);
        }

        private static Rect GetButtonRect(Rect cell, int index, float buttonWidth)
        {
            return new Rect(cell.x + index * (buttonWidth + _buttonSpacing), cell.y + 1f, buttonWidth,
                cell.height - 2f);
        }

        private static Color GetColumnColor(int column)
        {
            var isDarkColumn = column % 2 == 0;

            if (EditorGUIUtility.isProSkin)
            {
                return isDarkColumn ? _darkColumnDarkSkinColor : _lightColumnDarkSkinColor;
            }

            return isDarkColumn ? _darkColumnLightSkinColor : _lightColumnLightSkinColor;
        }

        private static void DrawTable(Rect table, string[] headers, float[] weights, float[] widths)
        {
            SetColumnWidths(table.width, weights, widths);

            var x = table.x;

            for (var index = 0; index < widths.Length; index++)
            {
                EditorGUI.DrawRect(new Rect(x, table.y, widths[index], table.height), GetColumnColor(index));
                x += widths[index];
            }

            EditorGUI.DrawRect(new Rect(table.x, table.y, table.width, _rowHeight), _headerColor);
            EditorGUI.DrawRect(
                new Rect(table.x, table.y + _rowHeight - _borderThickness, table.width, _borderThickness),
                _borderColor);
            DrawOutline(table, _borderColor);

            for (var index = 0; index < headers.Length; index++)
            {
                DrawCell(table, widths, 0, index, headers[index]);
            }
        }

        private static void SetColumnWidths(float tableWidth, float[] weights, float[] widths)
        {
            var totalWeight = 0f;
            var fixedWidth = 0f;

            for (var index = 0; index < weights.Length; index++)
            {
                if (weights[index] < 0f)
                {
                    widths[index] = -weights[index];
                    fixedWidth += widths[index];
                }
                else
                {
                    totalWeight += weights[index];
                }
            }

            var unit = totalWeight > 0f ? Mathf.Max(0f, tableWidth - fixedWidth) / totalWeight : 0f;

            for (var index = 0; index < weights.Length; index++)
            {
                if (weights[index] >= 0f)
                {
                    widths[index] = weights[index] * unit;
                }
            }
        }

        private static Rect GetCellRect(Rect table, float[] widths, int row, int column)
        {
            var offset = 0f;

            for (var index = 0; index < column; index++)
            {
                offset += widths[index];
            }

            return new Rect(table.x + offset + _cellPaddingX, table.y + row * _rowHeight,
                Mathf.Max(0f, widths[column] - _cellPaddingX * 2f), _rowHeight);
        }

        private static void DrawCell(Rect table, float[] widths, int row, int column, string text)
        {
            GUI.Label(GetCellRect(table, widths, row, column), text, row == 0 ? _headerStyle : _cellStyle);
        }

        private static void DrawOutline(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, _borderThickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - _borderThickness, rect.width, _borderThickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, _borderThickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - _borderThickness, rect.y, _borderThickness, rect.height), color);
        }

        #endregion
    }
}
