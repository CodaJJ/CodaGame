// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using UnityEditor;
using UnityEngine;

namespace CodaGame.Editor
{
    [CustomPropertyDrawer(typeof(MinAttribute), true)]
    public class MinDrawer : PropertyDrawerExtension
    {
        protected override void OnGUIInternal(Rect _position, SerializedProperty _property, GUIContent _label)
        {
            if (_property.propertyType != SerializedPropertyType.Float && _property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.LabelField(_position, _label.text, "Use Min with float or int only");
                return;
            }

            EditorGUI.BeginChangeCheck();
            base.OnGUIInternal(_position, _property, _label);
            if (!EditorGUI.EndChangeCheck())
                return;

            MinAttribute target = (MinAttribute)attribute;
            if (_property.propertyType == SerializedPropertyType.Float)
                _property.floatValue = Mathf.Max(_property.floatValue, target.min);
            else
                _property.intValue = Mathf.Max(_property.intValue, Mathf.CeilToInt(target.min));
        }
    }
}
