// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using JetBrains.Annotations;
using UnityEngine;

namespace CodaGame
{
    /// <summary>
    /// Abstract base for Attributes that need to interpolate logic-frame data into the show layer.
    /// The framework captures the previous value at the start of each LogicTick. Actors with a
    /// presentation root pass it to OnShowSync each ShowTick to apply the interpolated value.
    /// Subclasses may also expose CollapseShow() — collapses `last` onto `current` so the next ShowTick
    /// shows no interpolation. Used for teleports, respawns, cuts, or any instant state change.
    /// Built-in concrete examples (in CodaGame.Base): PositionAttribute, RotationAttribute, ScaleAttribute.
    /// </summary>
    public abstract class _AShowSyncAttribute : _AAttribute
    {
        protected _AShowSyncAttribute([NotNull] _AActor _owner) : base(_owner) { }
        

        /// <summary>
        /// Forces `last` to equal `current` so the next ShowTick performs no interpolation.
        /// Default impl just calls OnCaptureLast(). Fancy subclasses (springs, history buffers,
        /// reconcile queues) can override to also clear additional interpolation state.
        /// </summary>
        public virtual void CollapseShow() { OnCaptureLast(); }


        /// <summary>Snapshot display data only. Must not disable or destroy Actors.</summary>
        protected internal abstract void OnCaptureLast();
        /// <summary>
        /// Applies the interpolated value to the supplied presentation root. Must not disable or destroy Actors.
        /// </summary>
        protected internal abstract void OnShowSync([NotNull] Transform _showRoot, float _alpha);
    }
}
