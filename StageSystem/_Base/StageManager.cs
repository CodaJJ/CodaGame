// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace CodaGame.Base
{
    /// <summary>
    /// Serializes Main stage lifetimes and tracks independent, reference-counted Overlays.
    /// </summary>
    internal class StageManager
    {
        [NotNull] public static StageManager instance { get { return _g_instance ??= new StageManager(); } }
        private static StageManager _g_instance;


        private _AMainStage _m_currentMain;
        private SceneInstance _m_mainScene;
        private bool _m_isSwitching;
        [NotNull] private readonly Dictionary<AssetIndex, StageLoadOperation> _m_overlayOperations;


        private StageManager()
        {
            _m_overlayOperations = new Dictionary<AssetIndex, StageLoadOperation>();
        }


        public _AMainStage currentMain { get { return _m_currentMain; } }


        public void LoadMain<T>(AssetIndex _assetIndex, Action<T> _complete) where T : _AMainStage
        {
            if (_m_isSwitching)
            {
                Console.LogError(SystemNames.Stage, $"Stage.LoadMain<{typeof(T).Name}> rejected while a Main stage switch is in progress.");
                _complete?.Invoke(null);
                return;
            }
            if (!_assetIndex.isValid)
            {
                Console.LogError(SystemNames.Stage, $"Stage.LoadMain<{typeof(T).Name}> called with invalid AssetIndex.");
                _complete?.Invoke(null);
                return;
            }

            if (_m_currentMain != null && _m_currentMain.assetIndex.Equals(_assetIndex))
            {
                T current = _m_currentMain as T;
                if (current == null)
                    Console.LogError(SystemNames.Stage, $"Stage.LoadMain<{typeof(T).Name}>: current Main is {_m_currentMain.GetType().Name}.");
                _complete?.Invoke(current);
                return;
            }

            _m_isSwitching = true;
            if (_m_currentMain != null)
            {
                _m_currentMain.TriggerUnloaded();
                _m_currentMain = null;
                SceneManager.SetActiveScene(_AGameMain.instance.baseScene);
            }

            UnloadMainScene(_unloaded =>
            {
                if (!_unloaded)
                {
                    CompleteMainSwitch(null, _complete);
                    return;
                }

                AssetLoader.LoadSceneAsync(_assetIndex, _scene => OnMainSceneLoaded(_assetIndex, _scene, _complete));
            });
        }
        public void LoadOverlay<T>(AssetIndex _assetIndex, Action<T> _complete) where T : _AOverlayStage
        {
            if (!_assetIndex.isValid)
            {
                Console.LogWarning(SystemNames.Stage, $"Stage.LoadOverlay<{typeof(T).Name}> called with invalid AssetIndex.");
                _complete?.Invoke(null);
                return;
            }

            if (!_m_overlayOperations.TryGetValue(_assetIndex, out StageLoadOperation op))
            {
                op = new StageLoadOperation(_assetIndex);
                _m_overlayOperations.Add(_assetIndex, op);
            }

            op.Start(() =>
            {
                T stage = op.stage as T;
                if (stage == null)
                {
                    if (op.stage != null)
                        Console.LogError(SystemNames.Stage, $"Stage.LoadOverlay<{typeof(T).Name}>: loaded stage is {op.stage.GetType().Name}.");
                    ReleaseOverlay(_assetIndex);
                }
                _complete?.Invoke(stage);
            });
        }
        public void Unload(_AOverlayStage _stage)
        {
            if (_stage == null)
            {
                Console.LogWarning(SystemNames.Stage, "Stage.Unload called with null stage.");
                return;
            }

            ReleaseOverlay(_stage.assetIndex);
        }


        private void UnloadMainScene(Action<bool> _complete)
        {
            if (!_m_mainScene.Scene.IsValid())
            {
                _complete.Invoke(true);
                return;
            }

            AssetLoader.UnloadSceneAsync(_m_mainScene, () =>
            {
                // AssetLoader also invokes its callback on failure. Keep the handle if the scene is still loaded.
                bool unloaded = !_m_mainScene.Scene.isLoaded;
                if (unloaded)
                    _m_mainScene = default;
                _complete.Invoke(unloaded);
            });
        }
        private void OnMainSceneLoaded<T>(AssetIndex _assetIndex, SceneInstance _scene, Action<T> _complete) where T : _AMainStage
        {
            _m_mainScene = _scene;
            T stage = _AStage.FindInScene<T>(_scene.Scene, _assetIndex);
            if (stage == null)
            {
                UnloadMainScene(_ => CompleteMainSwitch(null, _complete));
                return;
            }

            _m_currentMain = stage;
            SceneManager.SetActiveScene(_scene.Scene);
            stage.TriggerLoaded();
            CompleteMainSwitch(stage, _complete);
        }
        private void CompleteMainSwitch<T>(T _stage, Action<T> _complete) where T : _AMainStage
        {
            _m_isSwitching = false;
            _complete?.Invoke(_stage);
        }
        private void ReleaseOverlay(AssetIndex _assetIndex)
        {
            if (!_m_overlayOperations.TryGetValue(_assetIndex, out StageLoadOperation op))
            {
                Console.LogWarning(SystemNames.Stage, $"Stage unload: no active Overlay for AssetIndex {_assetIndex}. Already unloaded?");
                return;
            }

            op.End();
            if (op.referenceCount == 0)
                _m_overlayOperations.Remove(_assetIndex);
        }
    }
}
