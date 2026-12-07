using System;
using System.Collections.Generic;
using Commands;
using Controllers;
using Data.UnityObject;
using Data.ValueObject;
using Enums;
using Signals;
using UnityEngine;

using DG.Tweening;

namespace Managers
{
    public class TimeManager : MonoBehaviour
    {
        #region Self Variables

        #region Private Variables
        private TimeData _data;
        private bool _isLost = false;
        private bool _isClicking = false;
        private Tween _hitStopTween;
        private float _recallGuideSpeed = 1f;
        private float _normalFixedDeltaTime;
        private CoreGameSignals _coreSignals;
        private InputSignals _inputSignals;
        private MissileSignals _missileSignals;
        private TutorialSignals _tutorialSignals;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            _data = GetData();
            _normalFixedDeltaTime = Time.fixedDeltaTime;
        }

        public TimeData GetData() => Resources.Load<CD_Time>("Data/CD_Time").Data;

        #region Event Subscription

        private void SubscribeEvents()
        {
            _coreSignals = CoreGameSignals.Instance;
            _inputSignals = InputSignals.Instance;
            _missileSignals = MissileSignals.Instance;
            _tutorialSignals = TutorialSignals.Instance;
            _coreSignals.onPlay += OnPlay;
            _coreSignals.onLevelFailed += OnLevelFailed;
            _coreSignals.onRestartLevel += OnRestartLevel;
            _missileSignals.onMissileDestroyed += OnTriggerHitStop;
            _missileSignals.onMissileArmorHit += OnArmorHit;
            _inputSignals.onClicking += OnClicking;
            _inputSignals.onInputReleased += OnInputReleased;
            _inputSignals.onEnableInput += ResumeRecallGuide;
            _tutorialSignals.onRecallGuideSpeedChanged += SetRecallGuideSpeed;
        }

        private void OnDestroy()
        {
            _coreSignals.onPlay -= OnPlay;
            _coreSignals.onLevelFailed -= OnLevelFailed;
            _coreSignals.onRestartLevel -= OnRestartLevel;
            _missileSignals.onMissileDestroyed -= OnTriggerHitStop;
            _missileSignals.onMissileArmorHit -= OnArmorHit;
            _inputSignals.onClicking -= OnClicking;
            _inputSignals.onInputReleased -= OnInputReleased;
            _inputSignals.onEnableInput -= ResumeRecallGuide;
            _tutorialSignals.onRecallGuideSpeedChanged -= SetRecallGuideSpeed;
            _hitStopTween?.Kill();
            ApplyRecallPhysicsSpeed(1f);
        }

        #endregion

        private void OnArmorHit() => OnTriggerHitStop(0f);

        private void SetRecallGuideSpeed(float speed)
        {
            ApplyRecallPhysicsSpeed(speed);
            if (!_hitStopTween.IsActive() || _hitStopTween.IsComplete())
            {
                RestoreTimeScale();
            }
        }

        private void ApplyRecallPhysicsSpeed(float speed)
        {
            _recallGuideSpeed = speed;
            // Keep Rigidbody motion updating at its normal real-time cadence during the recall cue.
            Time.fixedDeltaTime = _normalFixedDeltaTime * speed;
        }

        private void ResumeRecallGuide()
        {
            if (_recallGuideSpeed != 1f) SetRecallGuideSpeed(_recallGuideSpeed);
        }

        private void OnTriggerHitStop(float strength = 0f)
        {
            if (_isLost || Time.timeScale == 0f)
            {
                return;
            }

            Time.timeScale = _data.HitStopTimeScale;
            _hitStopTween?.Kill();
            _hitStopTween = DOVirtual.DelayedCall(_data.HitStopDuration, RestoreTimeScale, true);
        }

        private void RestoreTimeScale()
        {
            if (_isLost || Time.timeScale == 0f)
            {
                return;
            }

            Time.timeScale = _isClicking ? _data.ClickingTimeScale : _data.NormalTimeScale * _recallGuideSpeed;
        }

        private void OnPlay()
        {
            ApplyRecallPhysicsSpeed(1f);
            _isLost = false;
            _isClicking = false;
            _hitStopTween?.Kill();
            Time.timeScale = _data.NormalTimeScale;
        }

        private void OnLevelFailed()
        {
            _hitStopTween?.Kill();
            ApplyRecallPhysicsSpeed(1f);
            _isLost = true;
        }

        private void OnClicking(Vector3 empty)
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            _isClicking = true;
            if (_hitStopTween == null || !_hitStopTween.IsActive() || _hitStopTween.IsComplete())
            {
                Time.timeScale = _data.ClickingTimeScale;
            }
        }

        private void OnInputReleased()
        {
            _isClicking = false;
            if (Time.timeScale == 0f)
            {
                return;
            }

            if (_hitStopTween == null || !_hitStopTween.IsActive() || _hitStopTween.IsComplete())
            {
                RestoreTimeScale();
            }
        }

        private void OnRestartLevel()
        {
            ApplyRecallPhysicsSpeed(1f);
            _hitStopTween?.Kill();
            _isLost = false;
            _isClicking = false;
            Time.timeScale = _data.NormalTimeScale;
        }
    }
}
