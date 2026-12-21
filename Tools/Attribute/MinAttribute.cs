// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using System.Diagnostics;
using UnityEngine;

namespace CodaGame
{
    /// <summary>
    /// Sets a lower bound for a float or int in the Inspector while keeping
    /// the field in Coda's PropertyDrawerExtension chain.
    /// </summary>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field)]
    public class MinAttribute : PropertyAttribute
    {
        public readonly float min;


        public MinAttribute(float _min)
        {
            min = _min;
        }
    }
}
