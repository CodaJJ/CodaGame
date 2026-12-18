// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System.Collections.Generic;
using JetBrains.Annotations;

namespace CodaGame
{
    /// <summary>
    /// Base class for Capability (pure logic) modules on an Actor.
    /// Capability instances use default reference equality for lifecycle tracking.
    /// Type-unique per Actor. `ownedTags` / `blockTags` are immutable (set at construction).
    /// Lifecycle: OnInit -> N * (ShouldActivate true -> OnActivate -> N * OnLogicTick/OnShowTick -> OnDeactivate) -> OnDiscard.
    /// Each LogicTick, an accepted capability blocks peers that own one of its blockTags.
    /// Blocking dependencies between distinct capabilities on one Actor must be acyclic.
    /// Logic phases run in ascending order across all actors, independently of tag arbitration.
    /// Capabilities in the same phase must not depend on one another's execution order.
    /// Only OnLogicTick may disable or destroy Actors. Other callbacks must not change Actor lifetime.
    /// </summary>
    public abstract class _ACapability
    {
        [NotNull] private readonly _AActor _m_owner;
        private readonly int _m_phase;
        private readonly List<int> _m_ownedTags;
        private readonly List<int> _m_blockTags;
        private bool _m_isActive;
        

        protected _ACapability([NotNull] _AActor _owner, int _phase, IReadOnlyCollection<int> _ownedTags, IReadOnlyCollection<int> _blockTags)
        {
            _m_owner = _owner;
            _m_phase = _phase;
            _m_ownedTags = _ownedTags.CopyToListOrNull();
            _m_blockTags = _blockTags.CopyToListOrNull();
        }
        

        [NotNull] public _AActor owner { get { return _m_owner; } }
        public int phase { get { return _m_phase; } }
        public ReadOnlyList<int> ownedTags { get { return _m_ownedTags; } }
        public ReadOnlyList<int> blockTags { get { return _m_blockTags; } }
        public bool isActive { get { return _m_isActive; } }
        

        internal void Activate()
        {
            _m_isActive = true;
            OnActivate();
        }
        internal void Deactivate()
        {
            OnDeactivate();
            _m_isActive = false;
        }


        protected internal virtual void OnInit() { }
        protected internal virtual void OnDiscard() { }

        /// <summary>
        /// Must read only Attributes (never tags). Called every LogicTick while registered,
        /// before any activation/deactivation callbacks for this frame's arbitration are applied.
        /// </summary>
        protected internal abstract bool ShouldActivate();

        protected virtual void OnActivate() { }
        protected virtual void OnDeactivate() { }
        protected internal virtual void OnLogicTick() { }
        /// <summary>
        /// Presentation only. Must not disable or destroy Actors.
        /// </summary>
        /// <param name="_alpha">Interpolation factor between the previous and current logic poses.</param>
        /// <param name="_deltaTime">Elapsed game seconds since the last ShowTick, including the effect of gameSpeed.</param>
        protected internal virtual void OnShowTick(float _alpha, float _deltaTime) { }
    }
}
