using System;
using Enums;
using Extensions;
using Keys;
using UnityEngine.Events;

namespace Signals
{
    public class CoreGameSignals : MonoSingleton<CoreGameSignals>
    {
        public UnityAction onLevelInitialize = delegate { };
        public UnityAction onClearActiveLevel = delegate { };
        public UnityAction onLevelFailed = delegate { };
        public UnityAction onLevelSuccessful = delegate { };
        public UnityAction onNextLevel = delegate { };
        public UnityAction onRestartLevel = delegate { };
        public UnityAction onPlay = delegate { };
        public UnityAction onReset = delegate { };

        public UnityAction onSetCameraTarget = delegate { };

        private bool _hasLevelFailed;

        protected override void Awake()
        {
            base.Awake();
            onPlay += ResetLevelFailure;
        }

        protected override void OnDestroy()
        {
            onPlay -= ResetLevelFailure;
            base.OnDestroy();
        }

        public bool TryFailLevel()
        {
            if (_hasLevelFailed)
            {
                return false;
            }

            _hasLevelFailed = true;
            onLevelFailed?.Invoke();
            return true;
        }

        private void ResetLevelFailure()
        {
            _hasLevelFailed = false;
        }
    }
}
