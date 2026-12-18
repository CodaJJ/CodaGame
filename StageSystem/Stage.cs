// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using CodaGame.Base;
using JetBrains.Annotations;

namespace CodaGame
{
    /// <summary>
    /// Public facade for the Stage system. Manages loading and unloading of Unity Scenes as typed Stages.
    /// </summary>
    /// <remarks>
    /// <para>Switching Main stages unloads the previous scene completely before loading the next.
    /// The Base scene is active between Main stages.</para>
    /// <para>Overlay stages have independent reference counts and leave the Active Scene unchanged.</para>
    /// </remarks>
    public static class Stage
    {
        [NotNull] private static StageManager manager { get { return StageManager.instance; } }


        /// <summary>
        /// The Main stage owning the Active Scene. Null at startup, between stages and after a failed replacement.
        /// </summary>
        public static _AMainStage currentMain { get { return manager.currentMain; } }


        /// <summary>
        /// Switch to the requested Main stage, or return the current instance for the same asset.
        /// </summary>
        /// <remarks>
        /// <para>Overlapping requests are rejected with an error and a null result, including requests from
        /// stage lifecycle hooks. The completion callback may start another switch.</para>
        /// <para>Once the previous Main has been unloaded, a failed load leaves no current Main.</para>
        /// </remarks>
        /// <param name="_sceneAsset">The AssetIndex of the scene to load. The scene's root must carry an <see cref="_AMainStage"/> subclass.</param>
        /// <param name="_complete">Callback invoked when the operation completes. Receives null on failure.</param>
        public static void LoadMain(AssetIndex _sceneAsset, Action<_AMainStage> _complete = null)
        {
            manager.LoadMain(_sceneAsset, _complete);
        }
        /// <summary>
        /// Switch to a Main stage of the requested type. Only a matching stage receives its lifecycle callbacks.
        /// </summary>
        /// <remarks>
        /// Follows the same lifecycle as <see cref="LoadMain(AssetIndex, Action{_AMainStage})"/>.
        /// A type mismatch releases the newly loaded scene and reports null.
        /// </remarks>
        public static void LoadMain<T>(AssetIndex _sceneAsset, Action<T> _complete = null) where T : _AMainStage
        {
            manager.LoadMain<T>(_sceneAsset, _complete);
        }
        /// <summary>
        /// Load a scene as an Overlay stage. Multiple Overlay loads coexist; ref-counted per scene asset.
        /// Does not affect the Active Scene or any Main stage.
        /// </summary>
        /// <param name="_sceneAsset">The AssetIndex of the scene to load. The scene's root must carry an <see cref="_AOverlayStage"/> subclass.</param>
        /// <param name="_complete">Callback invoked when the load completes. Receives null on failure or type mismatch.</param>
        public static void LoadOverlay(AssetIndex _sceneAsset, Action<_AOverlayStage> _complete = null)
        {
            manager.LoadOverlay(_sceneAsset, _complete);
        }
        /// <summary>
        /// Load a scene as an Overlay stage, casting to a specific subclass.
        /// </summary>
        public static void LoadOverlay<T>(AssetIndex _sceneAsset, Action<T> _complete = null) where T : _AOverlayStage
        {
            manager.LoadOverlay<T>(_sceneAsset, _complete);
        }
        /// <summary>
        /// Unload an Overlay stage. Decrements the ref count; the scene only unloads when the count reaches zero.
        /// </summary>
        /// <remarks>
        /// Main stages cannot be unloaded directly — the framework owns their lifecycle. To leave a Main, load a
        /// different Main with <see cref="LoadMain(AssetIndex, Action{_AMainStage})"/>.
        /// </remarks>
        public static void Unload(_AOverlayStage _stage)
        {
            manager.Unload(_stage);
        }
    }
}
