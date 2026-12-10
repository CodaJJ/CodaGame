// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using JetBrains.Annotations;
using UnityEngine;

namespace CodaGame.Base
{
    /// <summary>
    /// Reads and writes the logic root's world rotation. ShowTick interpolates the presentation root.
    /// </summary>
    public class RotationAttribute : _AShowSyncAttribute
    {
        [NotNull] private readonly Transform _m_transform;
        private Quaternion _m_last;


        public RotationAttribute([NotNull] _AActor _owner) : base(_owner)
        {
            _m_transform = _owner.transform;
            _m_last = _m_transform.rotation;
        }


        public virtual Quaternion current { get { return _m_transform.rotation; } set { _m_transform.rotation = value; } }
        public virtual Quaternion last { get { return _m_last; } }


        /// <summary>
        /// Sets the logic rotation and resets the presentation snapshot.
        /// </summary>
        public virtual void Snap(Quaternion _rotation)
        {
            current = _rotation;
            CollapseShow();
        }


        protected internal override void OnCaptureLast() { _m_last = current; }
        protected internal override void OnShowSync([NotNull] Transform _showRoot, float _alpha)
        {
            _showRoot.rotation = Quaternion.Slerp(_m_last, current, _alpha);
        }
    }
}
