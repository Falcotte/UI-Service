using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditorInternal;
using UnityEngine;

namespace AngryKoala.UI
{
    [CustomEditor(typeof(ScreenRegistry))]
    public sealed class ScreenRegistryEditor : Editor
    {
        private ReorderableList _reorderableList;

        private readonly HashSet<string> _knownAddresses = new(StringComparer.Ordinal);
        private readonly List<AddressableAssetEntry> _addressEntries = new();

        private readonly List<int> _blankKeyRows = new();
        private readonly List<string> _paddedKeys = new();
        private readonly List<string> _duplicateKeys = new();
        private readonly List<string> _blankAddressKeys = new();
        private readonly List<string> _unknownAddressKeys = new();

        private string _blankKeyMessage;
        private string _paddedKeyMessage;
        private string _duplicateKeyMessage;
        private string _blankAddressMessage;
        private string _unknownAddressMessage;

        private bool _hasAddressableSettings;
        private bool _addressesStale = true;
        private bool _validationStale = true;
        private int _lastDirtyCount = -1;

        private GUIContent _refreshAddressesContent;
        private GUIContent _keyHeaderContent;
        private GUIContent _addressHeaderContent;

        private const float _headerIndent = 16f;

        private GUIContent RefreshAddressesContent =>
            _refreshAddressesContent ??= new GUIContent("Refresh Addresses",
                "Reads the addresses of all Addressables entries again. Labels and asset GUIDs are not checked.");

        private GUIContent KeyHeaderContent => _keyHeaderContent ??= new GUIContent("Key");

        private GUIContent AddressHeaderContent => _addressHeaderContent ??= new GUIContent("Address");

        private void OnEnable()
        {
            AddressableAssetSettings.OnModificationGlobal += OnAddressablesModified;
            Undo.undoRedoPerformed += OnUndoRedoPerformed;

            _addressesStale = true;
            _validationStale = true;

            SerializedProperty registrationsProperty = serializedObject.FindProperty("_registrations");

            if (registrationsProperty == null)
            {
                return;
            }

            _reorderableList = new ReorderableList(serializedObject, registrationsProperty, true, true, true, true)
            {
                drawHeaderCallback = DrawHeader,
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    SerializedProperty element = registrationsProperty.GetArrayElementAtIndex(index);
                    SerializedProperty keyProperty = element.FindPropertyRelative(nameof(ScreenRegistration.Key));
                    SerializedProperty addressProperty =
                        element.FindPropertyRelative(nameof(ScreenRegistration.Address));

                    float halfWidth = rect.width * 0.5f;
                    Rect keyRect = new Rect(rect.x, rect.y + 2f, halfWidth - 6f, EditorGUIUtility.singleLineHeight);
                    Rect addressRect = new Rect(rect.x + halfWidth + 6f, rect.y + 2f, halfWidth - 6f,
                        EditorGUIUtility.singleLineHeight);

                    EditorGUI.PropertyField(keyRect, keyProperty, GUIContent.none);
                    EditorGUI.PropertyField(addressRect, addressProperty, GUIContent.none);
                }
            };

            _reorderableList.elementHeight = EditorGUIUtility.singleLineHeight + 6f;
        }

        private void OnDisable()
        {
            AddressableAssetSettings.OnModificationGlobal -= OnAddressablesModified;
            Undo.undoRedoPerformed -= OnUndoRedoPerformed;
        }

        public override void OnInspectorGUI()
        {
            if (_reorderableList == null)
            {
                return;
            }

            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            _reorderableList.DoLayoutList();
            bool listChanged = EditorGUI.EndChangeCheck();

            // Applied on every pass: a reorder or a removal does not always register as a GUI change.
            if (serializedObject.ApplyModifiedProperties() || listChanged)
            {
                EditorUtility.SetDirty(target);
                _validationStale = true;
            }

            // Catches a change made outside this inspector: another inspector on the same asset, or code.
            int dirtyCount = EditorUtility.GetDirtyCount(target);
            if (dirtyCount != _lastDirtyCount)
            {
                _lastDirtyCount = dirtyCount;
                _validationStale = true;
            }

            RefreshCachesIfStale();

            DrawRefreshButton();
            DrawValidationMessages();
        }

        private void DrawHeader(Rect rect)
        {
            rect.x += _headerIndent;
            rect.width -= _headerIndent;

            float halfWidth = rect.width * 0.5f;
            Rect keyRect = new Rect(rect.x, rect.y, halfWidth - 6f, rect.height);
            Rect addressRect = new Rect(rect.x + halfWidth + 6f, rect.y, halfWidth - 6f, rect.height);

            EditorGUI.LabelField(keyRect, KeyHeaderContent);
            EditorGUI.LabelField(addressRect, AddressHeaderContent);
        }

        private void DrawRefreshButton()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();

                if (GUILayout.Button(RefreshAddressesContent, EditorStyles.miniButton))
                {
                    _addressesStale = true;
                    RefreshCachesIfStale();
                }
            }
        }

        private void DrawValidationMessages()
        {
            DrawMessage(_blankKeyMessage, MessageType.Warning);
            DrawMessage(_paddedKeyMessage, MessageType.Warning);
            DrawMessage(_duplicateKeyMessage, MessageType.Warning);
            DrawMessage(_blankAddressMessage, MessageType.Error);

            if (_hasAddressableSettings)
            {
                DrawMessage(_unknownAddressMessage, MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox("This project has no Addressables settings, so the addresses cannot be checked.",
                    MessageType.Info);
            }
        }

        private static void DrawMessage(string message, MessageType messageType)
        {
            if (message != null)
            {
                EditorGUILayout.HelpBox(message, messageType);
            }
        }

        private void OnAddressablesModified(AddressableAssetSettings settings,
            AddressableAssetSettings.ModificationEvent modificationEvent, object data)
        {
            _addressesStale = true;
            Repaint();
        }

        private void OnUndoRedoPerformed()
        {
            _validationStale = true;
            Repaint();
        }

        private void RefreshCachesIfStale()
        {
            if (_addressesStale)
            {
                _addressesStale = !TryRebuildKnownAddresses();
                _validationStale = true;
            }

            if (_validationStale)
            {
                RecomputeValidation();
                _validationStale = false;
            }
        }

        private bool TryRebuildKnownAddresses()
        {
            _knownAddresses.Clear();
            _hasAddressableSettings = AddressableAssetSettingsDefaultObject.SettingsExists;

            if (!_hasAddressableSettings)
            {
                return true;
            }

            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                // The settings asset exists but is not loaded yet, as during an import. Tried again on the next pass.
                _hasAddressableSettings = false;
                return false;
            }

            _addressEntries.Clear();
            settings.GetAllAssets(_addressEntries, includeSubObjects: false);

            for (int i = 0; i < _addressEntries.Count; i++)
            {
                _knownAddresses.Add(_addressEntries[i].address);
            }

            _addressEntries.Clear();

            return true;
        }

        private void RecomputeValidation()
        {
            var registry = (ScreenRegistry)target;
            IReadOnlyList<ScreenRegistration> registrations = registry.GetRegistrations();

            ScreenRegistryValidator.GetBlankKeyRows(registrations, _blankKeyRows);
            ScreenRegistryValidator.GetPaddedKeys(registrations, _paddedKeys);
            ScreenRegistryValidator.GetDuplicateKeys(registrations, _duplicateKeys);
            ScreenRegistryValidator.GetKeysWithBlankAddress(registrations, _blankAddressKeys);

            if (_hasAddressableSettings)
            {
                ScreenRegistryValidator.GetKeysWithUnknownAddress(registrations, _knownAddresses,
                    _unknownAddressKeys);
            }
            else
            {
                _unknownAddressKeys.Clear();
            }

            _blankKeyMessage = _blankKeyRows.Count > 0
                ? $"Rows with a blank key are ignored at runtime. Counted from the top: {JoinRowNumbers(_blankKeyRows)}"
                : null;

            _paddedKeyMessage = _paddedKeys.Count > 0
                ? $"Keys with leading or trailing whitespace: {JoinKeys(_paddedKeys)}"
                : null;

            _duplicateKeyMessage = _duplicateKeys.Count > 0
                ? $"Duplicate screen keys detected, the first one wins: {JoinKeys(_duplicateKeys)}"
                : null;

            _blankAddressMessage = _blankAddressKeys.Count > 0
                ? $"Keys with a blank address: {JoinKeys(_blankAddressKeys)}"
                : null;

            _unknownAddressMessage = _unknownAddressKeys.Count > 0
                ? $"No Addressables entry has the address of these keys: {JoinKeys(_unknownAddressKeys)}"
                : null;
        }

        private static string JoinRowNumbers(List<int> rows)
        {
            var numbers = new string[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                numbers[i] = (rows[i] + 1).ToString();
            }

            return string.Join(", ", numbers);
        }

        private static string JoinKeys(List<string> keys)
        {
            var quoted = new string[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                quoted[i] = $"\"{keys[i]}\"";
            }

            return string.Join(", ", quoted);
        }
    }
}
