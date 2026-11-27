using UnityEditor;
using UnityEngine;

namespace AngryKoala.UI
{
    [CustomEditor(typeof(UIButton))]
    public sealed class UIButtonEditor : Editor
    {
        private UIButton _button;

        private SerializedProperty _buttonVisualProperty;

        private SerializedProperty _animateOnClickProperty;

        private SerializedProperty _pressedMoveByProperty;
        private SerializedProperty _pressedRotateByProperty;
        private SerializedProperty _pressedScaleByProperty;

        private SerializedProperty _pressDurationProperty;
        private SerializedProperty _releaseDurationProperty;

        private SerializedProperty _pressEaseProperty;
        private SerializedProperty _releaseEaseProperty;

        private SerializedProperty _allowMultipleClicksProperty;
        private SerializedProperty _disableDurationProperty;

        private SerializedProperty _disableAfterClickProperty;

        private SerializedProperty _onPointerDownEventProperty;
        private SerializedProperty _onPointerUpEventProperty;
        private SerializedProperty _onClickEventProperty;

        private GUIContent _onPointerDownLabel;
        private GUIContent _onPointerUpLabel;
        private GUIContent _onClickLabel;

        private void OnEnable()
        {
            _button = (UIButton)target;

            SetSerializedProperties();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_buttonVisualProperty);

            DrawAnimateOnClickSection();

            DrawMultipleClicksSection();

            EditorGUILayout.PropertyField(_disableAfterClickProperty);

            DrawEvents();

            DrawButtonControls();

            serializedObject.ApplyModifiedProperties();
        }

        private void SetSerializedProperties()
        {
            if (_buttonVisualProperty != null)
            {
                return;
            }

            _buttonVisualProperty = serializedObject.FindProperty("_buttonVisual");

            _animateOnClickProperty = serializedObject.FindProperty("_animateOnClick");

            _pressedMoveByProperty = serializedObject.FindProperty("_pressedMoveBy");
            _pressedRotateByProperty = serializedObject.FindProperty("_pressedRotateBy");
            _pressedScaleByProperty = serializedObject.FindProperty("_pressedScaleBy");

            _pressDurationProperty = serializedObject.FindProperty("_pressDuration");
            _releaseDurationProperty = serializedObject.FindProperty("_releaseDuration");

            _pressEaseProperty = serializedObject.FindProperty("_pressEase");
            _releaseEaseProperty = serializedObject.FindProperty("_releaseEase");

            _allowMultipleClicksProperty = serializedObject.FindProperty("_allowMultipleClicks");
            _disableDurationProperty = serializedObject.FindProperty("_disableDuration");

            _disableAfterClickProperty = serializedObject.FindProperty("_disableAfterClick");

            _onPointerDownEventProperty = serializedObject.FindProperty("OnPointerDownEvent");
            _onPointerUpEventProperty = serializedObject.FindProperty("OnPointerUpEvent");
            _onClickEventProperty = serializedObject.FindProperty("OnClickEvent");
        }

        private void DrawAnimateOnClickSection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.PropertyField(_animateOnClickProperty);

            if (!_animateOnClickProperty.boolValue)
            {
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.PropertyField(_pressedMoveByProperty);
            EditorGUILayout.PropertyField(_pressedRotateByProperty);
            EditorGUILayout.PropertyField(_pressedScaleByProperty);

            EditorGUILayout.PropertyField(_pressDurationProperty);
            EditorGUILayout.PropertyField(_releaseDurationProperty);

            EditorGUILayout.PropertyField(_pressEaseProperty);
            EditorGUILayout.PropertyField(_releaseEaseProperty);

            EditorGUILayout.EndVertical();
        }

        private void DrawMultipleClicksSection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.PropertyField(_allowMultipleClicksProperty);

            if (_allowMultipleClicksProperty.boolValue)
            {
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.PropertyField(_disableDurationProperty);

            if (_disableDurationProperty.floatValue < 0f)
            {
                _disableDurationProperty.floatValue = 0f;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawEvents()
        {
            _onPointerDownLabel ??= new GUIContent("OnPointerDown");
            _onPointerUpLabel ??= new GUIContent("OnPointerUp");
            _onClickLabel ??= new GUIContent("OnClick");

            EditorGUILayout.PropertyField(_onPointerDownEventProperty, _onPointerDownLabel);
            EditorGUILayout.PropertyField(_onPointerUpEventProperty, _onPointerUpLabel);
            EditorGUILayout.PropertyField(_onClickEventProperty, _onClickLabel);
        }

        private void DrawButtonControls()
        {
            EditorGUI.BeginDisabledGroup(!EditorApplication.isPlaying || !_button.isActiveAndEnabled ||
                                         EditorUtility.IsPersistent(_button));

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Enable"))
            {
                _button.EnableButton();
            }

            if (GUILayout.Button("Disable"))
            {
                _button.DisableButton();
            }

            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Set Initial Transform Values"))
            {
                _button.SetInitialTransformValues();
            }

            if (GUILayout.Button("Reset Transform Values"))
            {
                _button.ResetTransformValues();
            }

            EditorGUILayout.EndVertical();

            EditorGUI.EndDisabledGroup();
        }
    }
}
