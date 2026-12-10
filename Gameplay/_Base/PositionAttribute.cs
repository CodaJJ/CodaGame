// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using JetBrains.Annotations;
using UnityEngine;

namespace CodaGame.Base
{
    /// <summary>
    /// Reads and writes the logic root's world position. ShowTick interpolates the presentation root.
    /// </summary>
    public class PositionAttribute : _AShowSyncAttribute
    {
        [NotNull] private readonly Transform _m_transform;
        private Vector3 _m_last;


        public PositionAttribute([NotNull] _AActor _owner) : base(_owner)
        {
            _m_transform = _owner.transform;
            _m_last = _m_transform.position;
        }


        public virtual Vector3 current { get { return _m_transform.position; } set { _m_transform.position = value; } }
        public virtual Vector3 last { get { return _m_last; } }


        /// <summary>
        /// Sets both `current` and `last` to the given position; next ShowTick shows it instantly.
        /// </summary>
        public virtual void Snap(Vector3 _position)
        {
            current = _position;
            CollapseShow();
        }


        protected internal override void OnCaptureLast()
        {
            _m_last = current;
        }
        protected internal override void OnShowSync([NotNull] Transform _showRoot, float _alpha)
        {
            _showRoot.position = Vector3.Lerp(_m_last, current, _alpha);
        }
    }
}
