// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using CodaGame.Base;

namespace CodaGame
{
    /// <summary>
    /// Base MonoBehaviour for all gameplay actors. Owns Attributes (pure data, type-unique)
    /// and Capabilities (pure logic, type-unique). Tag dependencies determine arbitration order;
    /// phases order gameplay execution across all actors.
    /// The Actor Transform holds the logic pose. The built-in position, rotation and scale
    /// Attributes interpolate that pose during ShowTick when a presentation child is assigned.
    /// Common transform state is exposed directly via `position` / `rotation` / `scale` properties
    /// and the `Snap(...)` method; the underlying attributes are still retrievable via
    /// GetAttribute&lt;T&gt;() using their exact concrete type when `last` or fancy access is needed.
    /// For replaced built-ins, query the replacement type; position/rotation/scale still use the stored instance.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract partial class _AActor : MonoBehaviour
    {
        [SerializeField, RuntimeReadOnly]
        private Transform _m_showRoot;

        [NotNull] private readonly Dictionary<Type, _AAttribute> _m_attributes = new Dictionary<Type, _AAttribute>();
        [ItemNotNull, NotNull] private readonly List<_AShowSyncAttribute> _m_showSyncAttrs = new List<_AShowSyncAttribute>();
        [ItemNotNull, NotNull] private List<_ACapability> _m_capabilities = new List<_ACapability>();
        // Copy the installed list on the first edit. Only LogicTick publishes the edited list.
        [ItemNotNull] private List<_ACapability> _m_pendingCapabilities;
        // Retained only between publishing this frame's list and dispatching its lifecycle callbacks.
        [ItemNotNull] private List<_ACapability> _m_previousCapabilities;

        [NotNull] private PositionAttribute _m_positionAttr;
        [NotNull] private RotationAttribute _m_rotationAttr;
        [NotNull] private ScaleAttribute _m_scaleAttr;

        private bool _m_isRegistered;
        private bool _m_attributesLocked;


        /// <summary>
        /// World position of the logic root. Use Snap for a teleport that also resets interpolation.
        /// </summary>
        public Vector3 position { get { return _m_positionAttr.current; } set { _m_positionAttr.current = value; } }
        /// <summary>
        /// World position of the presentation root, or the logic position when no presentation root is assigned.
        /// </summary>
        public Vector3 showPosition { get { return _m_showRoot != null ? _m_showRoot.position : position; } }
        /// <summary>
        /// World rotation of the logic root.
        /// </summary>
        public Quaternion rotation { get { return _m_rotationAttr.current; } set { _m_rotationAttr.current = value; } }
        /// <summary>
        /// Local scale of the logic root.
        /// </summary>
        public Vector3 scale { get { return _m_scaleAttr.current; } set { _m_scaleAttr.current = value; } }
        
        
        /// <summary>
        /// Sets any combination of position/rotation/scale and collapses their show-layer
        /// interpolation in one call. Next ShowTick displays the new values instantly (no lerp).
        /// Common uses: teleport, respawn, cutscene cut.
        /// </summary>
        public void Snap(Vector3? _position = null, Quaternion? _rotation = null, Vector3? _scale = null)
        {
            if (_position.HasValue) _m_positionAttr.Snap(_position.Value);
            if (_rotation.HasValue) _m_rotationAttr.Snap(_rotation.Value);
            if (_scale.HasValue)    _m_scaleAttr.Snap(_scale.Value);
        }
        
        /// <summary>
        /// Returns the Attribute whose concrete type is exactly T, or null if absent.
        /// </summary>
        public T GetAttribute<T>() where T : _AAttribute
        {
            return _m_attributes.TryGetValue(typeof(T), out _AAttribute a) ? (T)a : null;
        }
        /// <summary>
        /// Tries to get the Attribute whose concrete type is exactly T.
        /// </summary>
        public bool TryGetAttribute<T>(out T _attr) where T : _AAttribute
        {
            if (_m_attributes.TryGetValue(typeof(T), out _AAttribute a))
            {
                _attr = (T)a;
                return true;
            }
            _attr = null;
            return false;
        }

        /// <summary>
        /// Adds a Capability to the pending list for the next LogicTick. Each concrete type may occur once.
        /// The Capability must belong to this Actor; a mismatched owner is logged and rejected.
        /// OnInit and OnDiscard run only for instances entering or leaving the final list.
        /// A cycle between distinct capabilities in the final tag graph rejects the whole pending batch.
        /// </summary>
        public void AddCapability(_ACapability _cap)
        {
            if (_cap == null)
            {
                Console.LogError(SystemNames.Gameplay, $"Cannot add null Capability to Actor {name}.");
                return;
            }
            if (!ReferenceEquals(_cap.owner, this))
            {
                Console.LogError(SystemNames.Gameplay, $"Cannot add Capability {_cap.GetType().Name} to Actor {name}: owner does not match this Actor.");
                return;
            }
            if (FindCapability(_cap.GetType()) != null)
            {
                Console.LogError(SystemNames.Gameplay, $"Duplicate Capability of type {_cap.GetType().Name} on Actor {name}.");
                return;
            }

            List<_ACapability> pending = GetPendingCapabilitiesForEdit();
            int index = 0;
            while (index < pending.Count && pending[index].phase <= _cap.phase)
                ++index;
            pending.Insert(index, _cap);
        }
        /// <summary>
        /// Queues a Capability instance for removal. Actually removed at the start of the next LogicTick.
        /// </summary>
        public void RemoveCapability(_ACapability _cap)
        {
            if (_cap == null)
            {
                Console.LogError(SystemNames.Gameplay, $"Cannot remove null Capability from Actor {name}.");
                return;
            }
            int index = (_m_pendingCapabilities ?? _m_capabilities).IndexOf(_cap);
            if (index >= 0)
                GetPendingCapabilitiesForEdit().RemoveAt(index);
        }
        /// <summary>
        /// Queues removal of the instance whose concrete type is exactly T, including pending additions.
        /// </summary>
        public void RemoveCapability<T>() where T : _ACapability
        {
            T capability = GetCapability<T>();
            if (capability != null)
                RemoveCapability(capability);
        }
        /// <summary>
        /// Returns the exact concrete type T from the latest requested list, or null if absent.
        /// Lifecycle callbacks see the committed batch plus any edits queued for the next tick.
        /// </summary>
        public T GetCapability<T>() where T : _ACapability
        {
            return (T)FindCapability(typeof(T));
        }
        /// <summary>
        /// Tries to get the Capability whose concrete type is exactly T.
        /// Includes the same pending edits as GetCapability&lt;T&gt;.
        /// </summary>
        public bool TryGetCapability<T>(out T _cap) where T : _ACapability
        {
            _cap = GetCapability<T>();
            return _cap != null;
        }


        /// <summary>
        /// Subclasses may override to return a custom Position attribute.
        /// </summary>
        protected virtual PositionAttribute CreatePositionAttribute() { return new PositionAttribute(this); }
        /// <summary>
        /// Subclasses may override to return a custom Rotation attribute.
        /// </summary>
        protected virtual RotationAttribute CreateRotationAttribute() { return new RotationAttribute(this); }
        /// <summary>
        /// Subclasses may override to return a custom Scale attribute.
        /// </summary>
        protected virtual ScaleAttribute CreateScaleAttribute() { return new ScaleAttribute(this); }

        /// <summary>
        /// Register user Attributes here via AddAttribute&lt;T&gt;. Called once during Awake, after built-ins are added.
        /// </summary>
        protected virtual void OnInitAttributes() { }
        /// <summary>
        /// Register user Capabilities here via AddCapability. Called once during Awake, after OnInitAttributes.
        /// </summary>
        protected virtual void OnInitCapabilities() { }

        /// <summary>
        /// Registers a user Attribute on this Actor. Must be called from OnInitAttributes()
        /// (or from a built-in factory). Calling after Awake logs an error and is a no-op —
        /// Attributes are static for the lifetime of the Actor; Capability lookups via
        /// GetAttribute&lt;T&gt;() are cached at construction and won't see Attributes added later.
        /// A mismatched owner is logged and rejected, returning null.
        /// </summary>
        protected T AddAttribute<T>(T _attr) where T : _AAttribute
        {
            if (_attr == null)
            {
                Console.LogError(SystemNames.Gameplay, $"Cannot add null Attribute to Actor {name}.");
                return null;
            }
            if (_m_attributesLocked)
            {
                Console.LogError(SystemNames.Gameplay, $"Cannot add Attribute {typeof(T).Name} after Awake. Register all Attributes in OnInitAttributes().");
                return _attr;
            }
            if (ValidateAttributeOwner(_attr) == null)
                return null;
            AddAttributeInternal(_attr);
            return _attr;
        }
        
        
        // ---------- Tick (called by ActorManager) ----------
        internal void CaptureLast()
        {
            foreach (_AShowSyncAttribute attr in _m_showSyncAttrs)
                attr.OnCaptureLast();
        }
        internal void AdvanceFrameValues()
        {
            foreach (_AAttribute attr in _m_attributes.Values)
                attr.OnAdvanceFrameValues();
        }
        internal void ApplyCapabilityActivations()
        {
            // Release outgoing capabilities before activating their replacements.
            for (int i = _m_capabilities.Count - 1; i >= 0; --i)
            {
                _ACapability cap = _m_capabilities[i];
                if (!_m_capabilityActivationResults[i] && cap.isActive)
                    cap.Deactivate();
            }
            for (int i = 0; i < _m_capabilities.Count; ++i)
            {
                _ACapability cap = _m_capabilities[i];
                if (_m_capabilityActivationResults[i] && !cap.isActive)
                    cap.Activate();
            }
        }
        internal void CollectActivePhases([NotNull] List<int> _phases)
        {
            foreach (_ACapability cap in _m_capabilities)
                if (cap.isActive && !_phases.Contains(cap.phase))
                    _phases.Add(cap.phase);
        }
        internal void LogicTick(int _phase)
        {
            foreach (_ACapability cap in _m_capabilities)
            {
                if (cap.phase > _phase)
                    break;
                if (cap.phase != _phase || !cap.isActive)
                    continue;
                cap.OnLogicTick();
                // Only these callbacks may disable or destroy Actors.
                if (this == null || !isActiveAndEnabled)
                    return;
            }
        }
        /// <summary>
        /// Runs OnShowTick on active capabilities, then interpolates show-sync attributes
        /// when the Actor has a presentation root.
        /// Presentation callbacks must not disable or destroy Actors.
        /// </summary>
        internal void ShowTick(float _alpha, float _deltaTime)
        {
            foreach (_ACapability cap in _m_capabilities)
            {
                if (cap.isActive)
                    cap.OnShowTick(_alpha, _deltaTime);
            }

            if (_m_showRoot == null)
                return;

            foreach (_AShowSyncAttribute attr in _m_showSyncAttrs)
                attr.OnShowSync(_m_showRoot, _alpha);
        }
        
        internal void CommitPendingCapabilities()
        {
            List<_ACapability> next = _m_pendingCapabilities;
            if (next == null)
                return;

            _m_pendingCapabilities = null;
            if (next.SequenceEqualByReference(_m_capabilities))
                return;
            int[] order = BuildArbitrationOrder(next, out string cycle);
            if (order == null)
            {
                Console.LogError(SystemNames.Gameplay, $"Rejected capability batch on Actor {name}. Tag blocking cycle: {cycle}");
                return;
            }

            _m_previousCapabilities = _m_capabilities;
            _m_capabilities = next;
            _m_arbitrationOrder = order;
        }
        internal void DispatchCapabilityChanges()
        {
            List<_ACapability> previous = _m_previousCapabilities;
            if (previous == null)
                return;

            _m_previousCapabilities = null;
            // Release outgoing instances in reverse execution order, then initialize incoming ones.
            for (int i = previous.Count - 1; i >= 0; --i)
            {
                _ACapability cap = previous[i];
                if (_m_capabilities.Contains(cap))
                    continue;
                if (cap.isActive)
                    cap.Deactivate();
                cap.OnDiscard();
            }
            foreach (_ACapability cap in _m_capabilities)
            {
                if (!previous.Contains(cap))
                    cap.OnInit();
            }
        }


        // ---------- Unity lifecycle ----------
        private void Awake()
        {
            if (_m_showRoot != null && _m_showRoot.parent != transform)
            {
                Console.LogError(SystemNames.Gameplay, $"Show root must be a direct child of Actor {name}.");
                _m_showRoot = null;
            }

            // Built-in transform sync attributes.
            _m_positionAttr = ValidateAttributeOwner(CreatePositionAttribute()) ?? new PositionAttribute(this);
            _m_rotationAttr = ValidateAttributeOwner(CreateRotationAttribute()) ?? new RotationAttribute(this);
            _m_scaleAttr    = ValidateAttributeOwner(CreateScaleAttribute())    ?? new ScaleAttribute(this);
            AddAttributeInternal(_m_positionAttr);
            AddAttributeInternal(_m_rotationAttr);
            AddAttributeInternal(_m_scaleAttr);

            // User hooks. Attributes lock between the two so Capability constructors observe a
            // finalized Attribute set when they cache GetAttribute<T>() references.
            OnInitAttributes();
            _m_attributesLocked = true;
            OnInitCapabilities();
        }
        private void OnEnable()
        {
            if (!_m_isRegistered)
            {
                ClearFrameValues();
                _m_isRegistered = true;
                ActorManager.instance.Register(this);
            }
        }
        private void OnDisable()
        {
            if (_m_isRegistered)
            {
                // Unregister before invoking any user cleanup callbacks.
                _m_isRegistered = false;
                ActorManager.instance.Unregister(this);
                DeactivateAllCapabilities();
            }
        }
        private void OnDestroy()
        {
            // Safety: ensure unregistered (OnDisable may not have fired if destroyed while disabled).
            if (_m_isRegistered)
            {
                _m_isRegistered = false;
                ActorManager.instance.Unregister(this);
                DeactivateAllCapabilities();
            }

            // Discard installed capabilities in reverse execution order, then discard attributes.
            for (int i = _m_capabilities.Count - 1; i >= 0; i--)
                _m_capabilities[i].OnDiscard();
            _m_capabilities.Clear();

            foreach (_AAttribute attr in _m_attributes.Values)
                attr.OnDiscard();
            _m_attributes.Clear();
            _m_showSyncAttrs.Clear();
            _m_pendingCapabilities = null;
            _m_previousCapabilities = null;
        }

        // Factories may return null to use the default. Foreign instances are rejected before
        // they can be stored in the built-in fields or registered as user Attributes.
        private T ValidateAttributeOwner<T>(T _attr) where T : _AAttribute
        {
            if (_attr == null)
                return null;
            if (ReferenceEquals(_attr.owner, this))
                return _attr;
            Console.LogError(SystemNames.Gameplay, $"Cannot add Attribute {_attr.GetType().Name} to Actor {name}: owner does not match this Actor.");
            return null;
        }

        private void AddAttributeInternal([NotNull] _AAttribute _attr)
        {
            Type t = _attr.GetType();
            if (!_m_attributes.TryAdd(t, _attr))
            {
                Console.LogError(SystemNames.Gameplay, $"Duplicate Attribute of type {t.Name} on Actor {name}.");
                return;
            }

            if (_attr is _AShowSyncAttribute sync)
                _m_showSyncAttrs.Add(sync);
            _attr.OnInit();
        }

        private List<_ACapability> GetPendingCapabilitiesForEdit()
        {
            return _m_pendingCapabilities ??= new List<_ACapability>(_m_capabilities);
        }
        private _ACapability FindCapability(Type _type)
        {
            foreach (_ACapability cap in _m_pendingCapabilities ?? _m_capabilities)
                if (cap.GetType() == _type)
                    return cap;
            return null;
        }
        private void ClearFrameValues()
        {
            foreach (_AAttribute attr in _m_attributes.Values)
                attr.OnClearFrameValues();
        }
        private void DeactivateAllCapabilities()
        {
            // Reverse the activation order.
            for (int i = _m_capabilities.Count - 1; i >= 0; --i)
            {
                _ACapability cap = _m_capabilities[i];
                if (cap.isActive)
                    cap.Deactivate();
            }
        }
    }
}
