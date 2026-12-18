// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

namespace CodaGame
{
    /// <summary>
    /// A "Main" stage: the primary playable scene. At most one Main stage is loaded at a time.
    /// </summary>
    /// <remarks>
    /// <para>During both <see cref="_AStage.OnLoaded"/> and <see cref="_AStage.OnUnloaded"/>,
    /// this stage is <see cref="Stage.currentMain"/> and its scene is the Unity Active Scene.</para>
    /// <para>After OnUnloaded returns, currentMain is cleared and the Base scene becomes active.
    /// The next Main scene starts loading only after this scene has finished unloading.</para>
    /// </remarks>
    public abstract class _AMainStage : _AStage
    {
    }
}
