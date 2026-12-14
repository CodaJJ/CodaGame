// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text;
using JetBrains.Annotations;

namespace CodaGame
{
    public abstract partial class _AActor
    {
        private enum VisitState : byte { Unvisited, Visiting, Finished }


        // Cached for the installed capabilities. Frame-local decisions use execution-list indices.
        private int[] _m_arbitrationOrder = Array.Empty<int>();
        [NotNull] private readonly HashSet<int> _m_resolutionBlockTags = new HashSet<int>();
        [NotNull] private readonly List<bool> _m_capabilityActivationResults = new List<bool>();


        internal void ResolveCapabilityActivations()
        {
            _m_resolutionBlockTags.Clear();
            _m_capabilityActivationResults.Clear();
            foreach (_ACapability cap in _m_capabilities)
                _m_capabilityActivationResults.Add(cap.ShouldActivate());
            foreach (int index in _m_arbitrationOrder)
            {
                if (!_m_capabilityActivationResults[index])
                    continue;
                _ACapability cap = _m_capabilities[index];
                foreach (int tag in cap.ownedTags)
                {
                    if (_m_resolutionBlockTags.Contains(tag))
                    {
                        _m_capabilityActivationResults[index] = false;
                        break;
                    }
                }
                if (_m_capabilityActivationResults[index])
                    foreach (int tag in cap.blockTags)
                        _m_resolutionBlockTags.Add(tag);
            }
        }
        // Indices refer to the Actor's execution-ordered list. Visit each blocker before its
        // targets in the returned order. Independent capabilities retain execution order when possible.
        private static int[] BuildArbitrationOrder(List<_ACapability> _capabilities, out string _cycle)
        {
            int count = _capabilities.Count;
            int[] order = new int[count];
            VisitState[] states = new VisitState[count];
            List<int> path = new List<int>();
            int writeIndex = count;

            string Visit(int source)
            {
                states[source] = VisitState.Visiting;
                path.Add(source);
                for (int target = count - 1; target >= 0; --target)
                {
                    // An owned tag can also be used to block peers. Never add a self-edge.
                    if (source == target || states[target] == VisitState.Finished ||
                        !TryGetBlockTag(_capabilities[source], _capabilities[target], out _))
                        continue;

                    if (states[target] == VisitState.Visiting)
                        return DescribeCycle(_capabilities, path, target);

                    string cycle = Visit(target);
                    if (cycle != null)
                        return cycle;
                }
                path.RemoveAt(path.Count - 1);
                states[source] = VisitState.Finished;
                order[--writeIndex] = source;
                return null;
            }

            for (int i = count - 1; i >= 0; --i)
            {
                if (states[i] != VisitState.Unvisited)
                    continue;
                _cycle = Visit(i);
                if (_cycle != null)
                    return null;
            }
            _cycle = null;
            return order;
        }
        private static bool TryGetBlockTag(_ACapability _source, _ACapability _target, out int _tag)
        {
            foreach (int tag in _source.blockTags)
            {
                if (_target.ownedTags.Contains(tag))
                {
                    _tag = tag;
                    return true;
                }
            }
            _tag = default;
            return false;
        }
        private static string DescribeCycle(List<_ACapability> _capabilities, List<int> _path, int _start)
        {
            StringBuilder description = new StringBuilder(_capabilities[_start].GetType().ToString());
            for (int i = _path.IndexOf(_start); i < _path.Count; ++i)
            {
                int next = i + 1 < _path.Count ? _path[i + 1] : _start;
                TryGetBlockTag(_capabilities[_path[i]], _capabilities[next], out int tag);
                description.Append(" --[").Append(tag).Append("]--> ").Append(_capabilities[next].GetType());
            }
            return description.ToString();
        }
    }
}
