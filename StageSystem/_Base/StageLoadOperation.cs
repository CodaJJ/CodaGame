// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace CodaGame.Base
{
    /// <summary>
    /// Holds one Overlay scene from its first load until its last reference is released.
    /// </summary>
    internal class StageLoadOperation : _AReferenceCountAsyncOperation
    {
        private readonly AssetIndex _m_assetIndex;
        private SceneInstance _m_sceneInstance;
        private _AOverlayStage _m_stage;


        public StageLoadOperation(AssetIndex _assetIndex)
        {
            _m_assetIndex = _assetIndex;
        }


        public _AOverlayStage stage { get { return _m_stage; } }


        protected override void OnOperationStart(Action _complete)
        {
            AssetLoader.LoadSceneAsync(_m_assetIndex, _scene =>
            {
                _m_sceneInstance = _scene;
                _m_stage = _AStage.FindInScene<_AOverlayStage>(_scene.Scene, _m_assetIndex);
                if (_m_stage != null)
                    _m_stage.TriggerLoaded();
                _complete.Invoke();
            });
        }

        protected override void OnOperationEnd(Action _complete)
        {
            if (_m_stage != null)
            {
                _m_stage.TriggerUnloaded();
                _m_stage = null;
            }

            if (!_m_sceneInstance.Scene.IsValid())
            {
                _complete.Invoke();
                return;
            }

            SceneInstance toUnload = _m_sceneInstance;
            _m_sceneInstance = default;
            AssetLoader.UnloadSceneAsync(toUnload, _complete);
        }
    }
}
