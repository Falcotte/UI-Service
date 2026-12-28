using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditorInternal;
using UnityEngine;

namespace AngryKoala.UI
{
    [CustomEditor(typeof(ScreenRegistry))]
    public sealed class ScreenRegistryEditor : Editor
    {
        private ReorderableList _reorderableList;

        private ScreenAddressIndex _addresses;
        private IReadOnlyList<ScreenRegistryIssue> _issues;
        private bool _addressesStale = true;
        private bool _validationStale = true;
        private int _lastDirtyCount = -1;

        private GUIContent _refreshAddressesContent;
        private GUIContent _keyHeaderContent;
        private GUIContent _addressHeaderContent;

        private const float _headerIndent = 16f;

        private GUIContent RefreshAddressesContent =>
            _refreshAddressesContent ??= new GUIContent("Refresh Addresses",
                "Checks the Addressables entries and registered prefab assets again.");

        private GUIContent KeyHeaderContent => _keyHeaderContent ??= new GUIContent("Key");

        private GUIContent AddressHeaderContent => _addressHeaderContent ??= new GUIContent("Address");

        private void OnEnable()
        {
            AddressableAssetSettings.OnModificationGlobal += OnAddressablesModified;
            Undo.undoRedoPerformed += InvalidateAddresses;
            EditorApplication.projectChanged += InvalidateAddresses;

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
            Undo.undoRedoPerformed -= InvalidateAddresses;
            EditorApplication.projectChanged -= InvalidateAddresses;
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
            foreach (var issue in _issues)
            {
                EditorGUILayout.HelpBox(issue.Message, issue.Severity);
            }
        }

        private void OnAddressablesModified(AddressableAssetSettings settings,
            AddressableAssetSettings.ModificationEvent modificationEvent, object data)
        {
            InvalidateAddresses();
        }

        private void InvalidateAddresses()
        {
            _addressesStale = true;
            Repaint();
        }

        private void RefreshCachesIfStale()
        {
            if (_addressesStale)
            {
                _addresses = ScreenAddressIndex.Read(out _addressesStale);
                _validationStale = true;
            }

            if (_validationStale)
            {
                _issues = ScreenRegistryValidator.Validate((ScreenRegistry)target, _addresses);
                _validationStale = false;
            }
        }
    }
}
