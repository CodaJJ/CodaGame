// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using JetBrains.Annotations;

namespace CodaGame
{
    /// <summary>
    /// Base class for all Attribute (pure data) modules on an Actor.
    /// Each concrete type is unique per Actor. Frame values are cleared on enable and
    /// advanced once per LogicTick. Persistent state survives both operations.
    /// Attribute callbacks must not disable or destroy Actors; lifetime changes belong in Capability.OnLogicTick.
    /// </summary>
    public abstract class _AAttribute
    {
        [NotNull] private readonly _AActor _m_owner;
        

        protected _AAttribute([NotNull] _AActor _owner)
        {
            _m_owner = _owner;
        }
        

        [NotNull] public _AActor owner { get { return _m_owner; } }
        

        protected internal virtual void OnInit() { }

        /// <summary>
        /// Clear current and queued frame values before the Actor registers on enable.
        /// Attributes with only current-frame values can override this method alone.
        /// </summary>
        protected internal virtual void OnClearFrameValues() { }

        /// <summary>
        /// Start a new logic frame before capability arbitration. Buffered attributes override
        /// this method to promote queued values and clear the next-frame buffer.
        /// Neither frame hook should depend on other attributes or trigger capabilities.
        /// </summary>
        protected internal virtual void OnAdvanceFrameValues()
        {
            OnClearFrameValues();
        }

        protected internal virtual void OnDiscard() { }
    }
}
