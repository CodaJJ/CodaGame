// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CodaGame.Editor
{
    /// <summary>
    /// Configures when to set a boolean parameter on the owning Animator Controller.
    /// </summary>
    [CustomEditor(typeof(SetAnimatorBool))]
    public sealed class SetAnimatorBoolEditor : UnityEditor.Editor
    {
        private AnimatorController _m_controller;
        private SerializedProperty _m_timing;
        private string[] _m_timingOptions;
        private SerializedProperty _m_parameterName;
        private SerializedProperty _m_value;


        private void OnEnable()
        {
            StateMachineBehaviourContext[] contexts = AnimatorController.FindStateMachineBehaviourContext((StateMachineBehaviour)target);
            _m_controller = contexts.Length > 0 ? contexts[0].animatorController : null;
            _m_timing = serializedObject.FindProperty("_m_timing");
            _m_parameterName = serializedObject.FindProperty("_m_parameterName");
            _m_value = serializedObject.FindProperty("_m_value");

            _m_timingOptions = _m_timing.enumDisplayNames;
            // A behaviour attached to an individual state only receives State Enter and State Exit.
            if (contexts.Length > 0 && contexts[0].animatorObject is AnimatorState)
                Array.Resize(ref _m_timingOptions, 2);
        }

        public override void OnInspectorGUI()
        {
            if (_m_controller == null)
            {
                DrawDefaultInspector();
                return;
            }

            serializedObject.Update();
            DrawTimingPopup();
            DrawParameterPopup();
            EditorGUILayout.PropertyField(_m_value, new GUIContent("Value"));
            serializedObject.ApplyModifiedProperties();
        }


        private void DrawTimingPopup()
        {
            int index = _m_timing.enumValueIndex;
            if (index >= _m_timingOptions.Length)
            {
                EditorGUILayout.HelpBox("Attach this behaviour to a state machine or select a state callback.", MessageType.Warning);
                index = -1;
            }

            int selected = EditorGUILayout.Popup("Timing", index, _m_timingOptions);
            if (selected != index)
                _m_timing.enumValueIndex = selected;
        }

        private void DrawParameterPopup()
        {
            List<string> names = GetBoolParameterNames();
            string current = _m_parameterName.stringValue;
            int index = names.IndexOf(current);
            if (index < 0)
            {
                string prompt = names.Count == 0 ? "No Bool parameters" : "Select a Bool parameter";
                names.Insert(0, string.IsNullOrEmpty(current) ? prompt : $"{current} (missing)");
                index = 0;
            }

            int selected = EditorGUILayout.Popup("Parameter", index, names.ToArray());
            if (selected != index)
                _m_parameterName.stringValue = names[selected];
        }

        private List<string> GetBoolParameterNames()
        {
            List<string> names = new List<string>();
            foreach (AnimatorControllerParameter parameter in _m_controller.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Bool)
                    names.Add(parameter.name);
            }

            return names;
        }
    }
}
