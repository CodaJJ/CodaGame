// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using JetBrains.Annotations;
using UnityEngine;

namespace CodaGame.Base
{
    /// <summary>
    /// Reads and writes the logic root's local scale. ShowTick interpolates the presentation root.
    /// </summary>
    public class ScaleAttribute : _AShowSyncAttribute
    {
        [NotNull] private readonly Transform _m_transform;
        private Vector3 _m_last;


        public ScaleAttribute([NotNull] _AActor _owner) : base(_owner)
        {
            _m_transform = _owner.transform;
            _m_last = _m_transform.localScale;
        }


        public virtual Vector3 current { get { return _m_transform.localScale; } set { _m_transform.localScale = value; } }
        public virtual Vector3 last { get { return _m_last; } }


        /// <summary>
        /// Sets the logic scale and resets the presentation snapshot.
        /// </summary>
        public virtual void Snap(Vector3 _scale)
        {
            current = _scale;
            CollapseShow();
        }


        protected internal override void OnCaptureLast() { _m_last = current; }
        protected internal override void OnShowSync([NotNull] Transform _showRoot, float _alpha)
        {
            Vector3 logicScale = current;
            Vector3 displayScale = Vector3.Lerp(_m_last, logicScale, _alpha);
            // A child inherits a collapsed parent axis for as long as that axis is zero.
            _showRoot.localScale = new Vector3(
                logicScale.x == 0f ? 1f : displayScale.x / logicScale.x,
                logicScale.y == 0f ? 1f : displayScale.y / logicScale.y,
                logicScale.z == 0f ? 1f : displayScale.z / logicScale.z);
        }
    }
}
