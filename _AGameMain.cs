// Copyright (c) 2025 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using CodaGame.Base;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using PlayerInputManager = CodaGame.Base.PlayerInputManager;

namespace CodaGame
{
    public abstract class _AGameMain : MonoBehaviour
    {
        private const int _k_defaultLogicFps = 60;
        private const double _k_defaultMaxDeltaTime = 1.0 / 30.0;
        // Input snapshots retain this much logic time, including the current frame.
        private const float _k_inputHistorySeconds = 2f;


        [NotNull]
        protected internal static _AGameMain instance
        {
            get
            {
                if (_g_instance == null)
                {
                    // Do NOT route this through Console.LogCrush — Console.Log reads
                    // _AGameMain.instance.logLevel, which re-enters this getter and recurses
                    // until StackOverflow kills the Editor process (no managed catch possible).
                    // Use Debug.LogError directly to break the cycle.
                    Debug.LogError($"[{SystemNames.Main}] GameMain instance is null.");
                    throw new NullReferenceException("GameMain instance is null.");
                }

                return _g_instance;
            }
        }
        private static _AGameMain _g_instance;

        /// <summary>
        /// Null-safe variant of <see cref="instance"/>. Returns null instead of throwing when
        /// no GameMain exists yet — for callers (Editor tooling, internal logging) that must
        /// not re-enter <see cref="instance"/> from inside their own error path.
        /// </summary>
        internal static _AGameMain instanceOrNull { get { return _g_instance; } }


        /// <summary>
        /// The log level of the console.
        /// </summary>
        /// <remarks>
        /// <para>The log level is used to filter the log messages.</para>
        /// <para>The log messages with a log type lower than the log level will be ignored.(Verbose &lt; Debug &lt; System &lt; Warning &lt; Error &lt; Crush)</para>
        /// </remarks>
        public ELogLevel logLevel = ELogLevel.Debug;
        
        [SerializeField, RuntimeReadOnly]
        private int _m_logicFps = _k_defaultLogicFps;
        [SerializeField, RuntimeReadOnly]
        [Tooltip("Maximum real seconds added to the logic loop per Update, before game speed. Excess time is discarded.")]
        private double _m_maxDeltaTime = _k_defaultMaxDeltaTime;
        private int _m_inputHistoryFrameCount;
        [SerializeField, RuntimeReadOnly]
        private string _m_gameVersion = "1.0.0";
        [SerializeField, RuntimeReadOnly]
        private InspectorList<Transform> _m_uiLayers;
        [SerializeField, RuntimeReadOnly]
        private AudioMixer _m_audioMixer;

        [NotNull] private readonly LogicLoop _m_logicLoopTask;
        [NotNull] private readonly ShowLoop _m_showLoopTask;

        private float _m_gameSpeed = 1f;
        // The Unity Scene this GameMain instance lives in. Cached in Awake. By project convention this is
        // the persistent "Base" scene that is loaded at game launch and never unloaded; all other scenes
        // are loaded additively (typically via the Stage system).
        private Scene _m_baseScene;


        public _AGameMain()
        {
            _m_logicLoopTask = new LogicLoop(this);
            _m_showLoopTask = new ShowLoop(this);
        }


        public int logicFps { get { return _m_logicFps; } }
        public int logicFrameCount { get { return _m_logicLoopTask.frameCount; } }
        public float logicAlpha { get { return _m_logicLoopTask.currentAlpha; } }
        /// <summary>
        /// Multiplier on simulation speed. 1 = normal, 0.5 = slow-mo, 2 = double speed, 0 = pause.
        /// Changing speed preserves progress already made toward the next logic frame.
        /// Changes made in LogicTick apply to the remaining real time in the same Update.
        /// Finite negative values are clamped to 0. NaN and infinity are logged and ignored.
        /// </summary>
        public float gameSpeed
        {
            get { return _m_gameSpeed; }
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    Console.LogError(SystemNames.Main, $"Invalid gameSpeed {value}. Keeping {_m_gameSpeed}.");
                    return;
                }

                _m_gameSpeed = Mathf.Max(0f, value);
            }
        }
        public string gameVersion { get { return _m_gameVersion; } }
        public ReadOnlyList<Transform> uiLayers { get { return _m_uiLayers; } }
        public AudioMixer audioMixer { get { return _m_audioMixer; } }
        /// <summary>
        /// The persistent Base scene this <see cref="_AGameMain"/> lives in. By project convention this scene
        /// is loaded at game launch and never unloaded; all other scenes are loaded additively (typically via
        /// the Stage system).
        /// </summary>
        public Scene baseScene { get { return _m_baseScene; } }
        
        
        internal int inputHistoryFrameCount { get { return _m_inputHistoryFrameCount; } }
        // The open frame accepts pending input strictly before this real-time boundary.
        internal double inputTimeExclusive { get { return _m_logicLoopTask.inputTimeExclusive; } }


        private void Awake()
        {
            if (_g_instance != null && _g_instance != this)
            {
                Destroy(gameObject);
                Console.LogWarning(SystemNames.Main, "Duplicate GameMain instance detected. Destroying the new instance.");
                return;
            }

            _g_instance = this;
            _m_baseScene = gameObject.scene;

            if (_m_logicFps <= 0)
            {
                Console.LogWarning(SystemNames.Main, $"Logic FPS must be greater than 0. Setting to default value of {_k_defaultLogicFps}.");
                _m_logicFps = _k_defaultLogicFps;
            }
            if (!(_m_maxDeltaTime > 0) || double.IsInfinity(_m_maxDeltaTime))
            {
                Console.LogWarning(SystemNames.Main, "Invalid maximum logic delta time. Using 1/30 second.");
                _m_maxDeltaTime = _k_defaultMaxDeltaTime;
            }
            _m_inputHistoryFrameCount = Mathf.CeilToInt(_k_inputHistorySeconds * _m_logicFps);

            if (InputSystem.settings.updateMode != InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)
            {
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                Console.LogWarning(SystemNames.Main, "Input System update mode set to ProcessEventsInDynamicUpdate.");
            }

            Physics.autoSyncTransforms = false;
            Physics2D.autoSyncTransforms = false;
            Physics.simulationMode = SimulationMode.Script;
            Physics2D.simulationMode = SimulationMode2D.Script;

            _m_logicLoopTask.Run();
            _m_showLoopTask.Run();
        }
        private void Start()
        {
            // Defer OnStartGame by one frame. The very first frame can have anomalous Time readings —
            // unscaledTime may include pre-Awake startup time and the first deltaTime can be large — which
            // throws off delay-based scheduling kicked off by downstream gameplay code. By yielding one
            // frame here, every Flow / Stage / Task scheduled from OnStartGame onward sees canonical Time.
            Task.RunNextFrameActionTask(OnStartGame);
        }
        private void OnDestroy()
        {
            _m_logicLoopTask.Stop();
            _m_showLoopTask.Stop();

            if (_g_instance == this)
                _g_instance = null;
        }


        /// <summary>
        /// Project-specific game entry point. Called once after framework initialization and after every
        /// other component in the Base scene has finished its <c>Awake</c>. Implementations typically start
        /// the initial <c>Flow</c>, load the first Main <c>Stage</c>, or trigger save-load.
        /// </summary>
        protected abstract void OnStartGame();
        /// <summary>
        /// Runs once per logic frame after all actors and both physics simulations have advanced.
        /// The current frame's input is still available.
        /// </summary>
        protected virtual void OnLogicTick() { }
        /// <summary>
        /// Runs in LateUpdate after all actors have applied their presentation poses, even while paused.
        /// </summary>
        /// <param name="_deltaTime">
        /// Game seconds since the previous ShowTick, including interpolated logic progress.
        /// Already accounts for gameSpeed and is zero while the game clock is stationary.
        /// </param>
        protected virtual void OnShowTick(float _deltaTime) { }


        private class LogicLoop : _AEveryFrameContinuousTask
        {
            [NotNull] private readonly _AGameMain _m_gameMain;

            private double _m_lastUnscaledTime;
            private double _m_accumulatedGameTime; // Game seconds toward the next logic tick.
            private int _m_frameCount;
            private float _m_currentAlpha;


            public LogicLoop([NotNull] _AGameMain _gameMain)
                : base("Main Logic Loop", UpdateType.Update, true)
            {
                _m_gameMain = _gameMain;
            }


            public int frameCount { get { return _m_frameCount; } }
            public float currentAlpha { get { return _m_currentAlpha; } }
            public double inputTimeExclusive { get; private set; }


            protected override void OnRun()
            {
                _m_lastUnscaledTime = Time.unscaledTimeAsDouble;
                inputTimeExclusive = _m_lastUnscaledTime;
                _m_accumulatedGameTime = 0d;
                _m_frameCount = 0;
                _m_currentAlpha = 0f;
            }
            protected override void OnStop()
            {
            }
            protected override void OnTick(float _)
            {
                int fps = _m_gameMain._m_logicFps;
                // Unity freezes this timestamp for the frame. A stall after input processing
                // contributes to the next Update, after the next batch of events is available.
                double now = Time.unscaledTimeAsDouble;
                double wallDelta = now - _m_lastUnscaledTime;
                _m_lastUnscaledTime = now;

                if (fps <= 0)
                    return;

                // Pauses and discarded stall time shift the input boundary even if no tick runs.
                float speed = _m_gameMain._m_gameSpeed;
                double remainingWallTime = speed > 0f ? Math.Min(wallDelta, _m_gameMain._m_maxDeltaTime) : 0d;
                inputTimeExclusive += wallDelta - remainingWallTime;
                if (speed <= 0f)
                {
                    PlayerInputManager.instance.AdvanceLogicFrame(_m_frameCount);
                    return;
                }

                double step = 1.0 / fps;
                int frameAtStart = _m_frameCount;
                while (speed > 0f)
                {
                    // Convert only up to the next tick. That tick may change speed or pause the game.
                    double wallTimeToTick = (step - _m_accumulatedGameTime) / speed;
                    if (remainingWallTime < wallTimeToTick)
                    {
                        _m_accumulatedGameTime += remainingWallTime * speed;
                        break;
                    }

                    remainingWallTime -= wallTimeToTick;
                    _m_accumulatedGameTime = 0d;
                    // [frame start, frame end): an event exactly at the end belongs to the next frame.
                    inputTimeExclusive = now - remainingWallTime;
                    PlayerInputManager.instance.AdvanceLogicFrame(_m_frameCount);

                    LogicTick((float)step);

                    // Hit-stop discards the rest of this Update. Its inputs belong to the next frame.
                    speed = _m_gameMain._m_gameSpeed;
                    if (speed <= 0f)
                        inputTimeExclusive = now;

                    // Open the new frame before the next catch-up tick or ShowTick can query input.
                    _m_frameCount++;
                    PlayerInputManager.instance.AdvanceLogicFrame(_m_frameCount);
                }

                // Hit-stop already showed the end pose. Keep it until a logic tick supplies a new pose.
                if (_m_frameCount == frameAtStart && _m_currentAlpha >= 1f)
                    return;

                _m_currentAlpha = speed > 0f ? (float)(_m_accumulatedGameTime / step) : 1f;
            }


            /// <summary>
            /// Syncs scene transforms for gameplay queries, then advances both default physics
            /// worlds after actors have submitted movement and forces for this logic frame.
            /// </summary>
            private void LogicTick(float _step)
            {
                Physics.SyncTransforms();
                Physics2D.SyncTransforms();
                ActorManager.instance.LogicTick();
                Physics.Simulate(_step);
                Physics2D.Simulate(_step);
                _m_gameMain.OnLogicTick();
            }
        }
        private class ShowLoop : _AEveryFrameContinuousTask
        {
            [NotNull] private readonly _AGameMain _m_gameMain;
            private double _m_lastShownFrame;


            public ShowLoop([NotNull] _AGameMain _gameMain)
                : base("Main Show Loop", UpdateType.LateUpdate, true)
            {
                _m_gameMain = _gameMain;
            }


            protected override void OnRun()
            {
                _m_lastShownFrame = 0d;
            }
            protected override void OnStop()
            {
            }
            protected override void OnTick(float _)
            {
                float alpha = _m_gameMain.logicAlpha;
                double shownFrame = _m_gameMain.logicFrameCount + (double)alpha;
                float deltaTime = (float)((shownFrame - _m_lastShownFrame) / _m_gameMain.logicFps);
                _m_lastShownFrame = shownFrame;

                ActorManager.instance.ShowTick(alpha, deltaTime);
                _m_gameMain.OnShowTick(deltaTime);
            }
        }
    }
}
