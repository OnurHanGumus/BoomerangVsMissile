using Enums;
using Signals;
using UnityEngine;

namespace Controllers
{
    public class BoomerangSoundController : MonoBehaviour
    {
        #region Self Variables

        #region Serialized Variables

        [SerializeField] private AudioSource audioSource;

        #endregion

        #region Private Variables

        private const string CatchSoundPath = "Sounds/BoomerangCatch";
        private const float CatchVolume = 0.35f;
        private const float ReturnSwellDistance = 3f;
        private const float DistantReturnVolumeMultiplier = 0.85f;
        private const float CatchApproachPitchMultiplier = 1.12f;

        private AudioSource _catchSource;
        private BoomerangSignals _boomerangSignals;
        private CoreGameSignals _coreGameSignals;
        private Vector3 _throwOrigin;
        private float _flightVolume;
        private float _flightPitch;
        private bool _catchPending;
        private bool _isReturning;

        #endregion

        #endregion

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            _flightVolume = audioSource.volume;
            _flightPitch = audioSource.pitch;
            StopFlightSound();

            _catchSource = gameObject.AddComponent<AudioSource>();
            _catchSource.playOnAwake = false;
            _catchSource.volume = CatchVolume;
            _catchSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            _catchSource.clip = Resources.Load<AudioClip>(CatchSoundPath);
        }

        #region Event Subscription

        private void OnEnable()
        {
            _boomerangSignals = BoomerangSignals.Instance;
            _boomerangSignals.onBoomerangThrown += OnBoomerangThrown;
            _boomerangSignals.onBoomerangReturning += OnBoomerangReturning;
            _boomerangSignals.onBoomerangHasReturned += StopFlightSound;
            _boomerangSignals.onPlayerTouchedBoomerang += OnPlayerTouchedBoomerang;

            _coreGameSignals = CoreGameSignals.Instance;
            _coreGameSignals.onPlay += ResetFeedback;
            _coreGameSignals.onLevelSuccessful += ResetFeedback;
            _coreGameSignals.onLevelFailed += ResetFeedback;
            _coreGameSignals.onRestartLevel += ResetFeedback;
        }

        private void OnDisable()
        {
            _boomerangSignals.onBoomerangThrown -= OnBoomerangThrown;
            _boomerangSignals.onBoomerangReturning -= OnBoomerangReturning;
            _boomerangSignals.onBoomerangHasReturned -= StopFlightSound;
            _boomerangSignals.onPlayerTouchedBoomerang -= OnPlayerTouchedBoomerang;

            _coreGameSignals.onPlay -= ResetFeedback;
            _coreGameSignals.onLevelSuccessful -= ResetFeedback;
            _coreGameSignals.onLevelFailed -= ResetFeedback;
            _coreGameSignals.onRestartLevel -= ResetFeedback;

            ResetFeedback();
        }

        #endregion

        private void OnBoomerangThrown()
        {
            _catchPending = true;
            _throwOrigin = transform.position;
            StopFlightSound();
            audioSource.enabled = true;
            audioSource.Play();
        }

        private void OnBoomerangReturning()
        {
            _isReturning = audioSource.enabled;
        }

        private void LateUpdate()
        {
            if (!_isReturning)
            {
                return;
            }

            float distance = Vector3.Distance(transform.position, _throwOrigin);
            float proximity = Mathf.Clamp01(1f - distance / ReturnSwellDistance);
            audioSource.volume = _flightVolume * Mathf.SmoothStep(DistantReturnVolumeMultiplier, 1f, proximity);
            audioSource.pitch = _flightPitch * Mathf.SmoothStep(1f, CatchApproachPitchMultiplier, proximity);
        }

        private void OnPlayerTouchedBoomerang()
        {
            if (!_catchPending)
            {
                return;
            }

            _catchPending = false;
            StopFlightSound();
            _catchSource.PlayOneShot(_catchSource.clip);
            PitchSignals.Instance.onPlayPitch(PitchEnums.BoomerangCatch);
        }

        private void StopFlightSound()
        {
            _isReturning = false;
            audioSource.Stop();
            audioSource.enabled = false;
            audioSource.volume = _flightVolume;
            audioSource.pitch = _flightPitch;
        }

        private void ResetFeedback()
        {
            _catchPending = false;
            StopFlightSound();
            _catchSource.Stop();
        }
    }
}
