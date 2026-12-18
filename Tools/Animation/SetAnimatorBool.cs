// Copyright (c) 2026 Coda
//
// This file is part of CodaGame, licensed under the MIT License.
// See the LICENSE file in the project root for license information.

using UnityEngine;

namespace CodaGame
{
    /// <summary>
    /// Sets a boolean Animator parameter when a state or state machine is entered or exited.
    /// </summary>
    public sealed class SetAnimatorBool : StateMachineBehaviour
    {
        private enum ETriggerTiming
        {
            StateEnter = 0,
            StateExit = 1,
            StateMachineEnter = 2,
            StateMachineExit = 3
        }


        [SerializeField] private ETriggerTiming _m_timing = ETriggerTiming.StateEnter;
        [SerializeField] private string _m_parameterName;
        [SerializeField] private bool _m_value;


        public override void OnStateEnter(Animator _animator, AnimatorStateInfo _stateInfo, int _layerIndex)
        {
            SetIfMatching(_animator, ETriggerTiming.StateEnter);
        }

        public override void OnStateExit(Animator _animator, AnimatorStateInfo _stateInfo, int _layerIndex)
        {
            SetIfMatching(_animator, ETriggerTiming.StateExit);
        }

        public override void OnStateMachineEnter(Animator _animator, int _stateMachinePathHash)
        {
            SetIfMatching(_animator, ETriggerTiming.StateMachineEnter);
        }

        public override void OnStateMachineExit(Animator _animator, int _stateMachinePathHash)
        {
            SetIfMatching(_animator, ETriggerTiming.StateMachineExit);
        }


        private void SetIfMatching(Animator _animator, ETriggerTiming _timing)
        {
            if (_m_timing == _timing)
                _animator.SetBool(_m_parameterName, _m_value);
        }
    }
}
