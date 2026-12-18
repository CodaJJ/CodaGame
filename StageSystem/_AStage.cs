// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodaGame
{
    /// <summary>
    /// Typed entry point for a scene. Attach exactly one concrete Stage to a root GameObject.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class _AStage : MonoBehaviour
    {
        internal static T FindInScene<T>(Scene _scene, AssetIndex _assetIndex) where T : _AStage
        {
            if (!_scene.IsValid())
            {
                Console.LogError(SystemNames.Stage, $"Failed to load scene for AssetIndex {_assetIndex}.");
                return null;
            }

            _AStage found = null;
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                _AStage stage = root.GetComponent<_AStage>();
                if (stage == null)
                    continue;

                if (found != null)
                {
                    Console.LogError(SystemNames.Stage, $"Scene {_scene.name} has multiple Stage roots. Using {found.GetType().Name}.");
                    break;
                }
                found = stage;
            }

            if (found is not T typed)
            {
                string actual = found == null ? "no Stage" : found.GetType().Name;
                Console.LogError(SystemNames.Stage, $"Expected {typeof(T).Name} on a root of scene {_scene.name}, found {actual}.");
                return null;
            }
            typed._m_assetIndex = _assetIndex;
            return typed;
        }


        private AssetIndex _m_assetIndex = AssetIndex.Invalid;


        internal AssetIndex assetIndex { get { return _m_assetIndex; } }


        /// <summary>
        /// Called once when the stage takes ownership of its resources.
        /// </summary>
        protected virtual void OnLoaded() { }
        /// <summary>
        /// Called once before unloading the scene. Overlays release their resources on the last reference.
        /// </summary>
        protected virtual void OnUnloaded() { }


        internal void TriggerLoaded()
        {
            OnLoaded();
        }
        internal void TriggerUnloaded()
        {
            OnUnloaded();
        }
    }
}
