using System.Collections;
using System.Collections.Generic;
using Controllers;
using Controllers.UI;
using Data.UnityObject;
using Data.ValueObject;
using Localization;
using Signals;
using TMPro;
using UnityEngine;

namespace Managers
{
    public class TutorialManager : MonoBehaviour
    {
        private enum Lesson { Inactive, Combo, Recall }

        #region Self Variables

        #region Serialized Variables
        [SerializeField] private TextMeshProUGUI tutorialText;
        #endregion

        #region Private Variables
        private TutorialData _data;
        private TutorialTargetRing _ring;
        private Camera _camera;
        private CoreGameSignals _core;
        private BoomerangSignals _boomerang;
        private TutorialSignals _tutorial;
        private InputSignals _input;
        private readonly List<GameObject> _targets = new List<GameObject>(2);
        private readonly Collider[] _comboColliders = new Collider[2];
        private Lesson _lesson;
        private bool _isTutorialLevel;
        private bool _inFlight;
        private bool _recalled;
        private bool _guideSlowed;
        private int _outlinedTarget = -1;
        #endregion

        #endregion

        private void Awake()
        {
            _data = GetData();
            _camera = Camera.main;
            RectTransform label = tutorialText.rectTransform;
            label.anchorMin = new Vector2(0.06f, 0.8f);
            label.anchorMax = new Vector2(0.94f, 0.8f);
            label.anchoredPosition = Vector2.zero;
            label.sizeDelta = new Vector2(0f, 170f);
            tutorialText.enableAutoSizing = true;
            tutorialText.fontSizeMax = 64f;
            tutorialText.raycastTarget = false;
            tutorialText.alpha = 1f;
            tutorialText.text = string.Empty;

            var cue = new GameObject("Tutorial target ring", typeof(RectTransform));
            cue.transform.SetParent(label, false);
            _ring = cue.AddComponent<TutorialTargetRing>();
            _ring.raycastTarget = false;
            _ring.color = new Color(1f, 0.88f, 0.28f);
            _ring.Hide();
            SubscribeEvents();
        }

        public TutorialData GetData() => Resources.Load<CD_Tutorial>("Data/CD_Tutorial").Data;

        #region Event Subscription
        private void SubscribeEvents()
        {
            _core = CoreGameSignals.Instance;
            _boomerang = BoomerangSignals.Instance;
            _tutorial = TutorialSignals.Instance;
            _input = InputSignals.Instance;
            _tutorial.onTutorialActive += OnTutorialActive;
            _core.onPlay += OnPlay;
            _core.onReset += EndLesson;
            _core.onLevelFailed += EndLesson;
            _input.onReturnPathPreviewed += OnReturnPathPreviewed;
            _boomerang.onBoomerangThrown += OnThrown;
            _boomerang.onCombo += OnCombo;
            _boomerang.onEmergencyRecall += OnRecall;
            _boomerang.onBoomerangHasReturned += OnCaught;
        }

        private void OnDestroy()
        {
            _tutorial.onTutorialActive -= OnTutorialActive;
            _core.onPlay -= OnPlay;
            _core.onReset -= EndLesson;
            _core.onLevelFailed -= EndLesson;
            _input.onReturnPathPreviewed -= OnReturnPathPreviewed;
            _boomerang.onBoomerangThrown -= OnThrown;
            _boomerang.onCombo -= OnCombo;
            _boomerang.onEmergencyRecall -= OnRecall;
            _boomerang.onBoomerangHasReturned -= OnCaught;
        }
        #endregion

        private void OnTutorialActive(bool active) => _isTutorialLevel = active;

        private void OnPlay()
        {
            if (!_isTutorialLevel) return;
            _lesson = Lesson.Combo;
            StartAttempt(false);
        }

        private void StartAttempt(bool retry)
        {
            ClearTargets();
            _recalled = false;
            if (_lesson == Lesson.Combo)
            {
                _comboColliders[0] = SpawnTarget(_data.FirstMissilePosition);
                _comboColliders[1] = SpawnTarget(_data.SecondMissilePosition);
                tutorialText.text = retry ? L10n.Gameplay("tutorial.retry") : L10n.Gameplay("tutorial.hold");
                ShowTarget(_comboColliders[0].bounds);
            }
            else
            {
                Collider target = SpawnTarget(_data.RecallMissilePosition);
                tutorialText.text = L10n.Gameplay("tutorial.throw");
                ShowTarget(target.bounds);
            }
        }

        private Collider SpawnTarget(Vector2 position)
        {
            GameObject target = _tutorial.onSpawnPracticeMissile(position);
            _targets.Add(target);
            return target.GetComponentInChildren<MissilePhysicsController>().GetComponent<Collider>();
        }

        private void ClearTargets()
        {
            foreach (GameObject target in _targets) target.SetActive(false);
            _targets.Clear();
        }

        private void ShowTarget(Bounds bounds)
        {
            Vector3 center = _camera.WorldToScreenPoint(bounds.center);
            float top = _camera.WorldToScreenPoint(bounds.center + Vector3.up * bounds.extents.y).y;
            _ring.Show(center, (top - center.y) * 2.3f, true);
        }

        private void OnReturnPathPreviewed(LineRenderer line, int returnStart)
        {
            if (_lesson != Lesson.Combo || _inFlight) return;
            Vector3 aim = line.GetPosition(returnStart);
            int other = _comboColliders[0].bounds.SqrDistance(aim) < _comboColliders[1].bounds.SqrDistance(aim) ? 1 : 0;
            Bounds bounds = _comboColliders[other].bounds;
            bool aligned = CrossesTarget(line, returnStart, bounds);
            tutorialText.text = aligned ? L10n.Gameplay("tutorial.release") : L10n.Gameplay("tutorial.widen");
            if (aligned && _outlinedTarget != other)
            {
                ShowTarget(bounds);
                _outlinedTarget = other;
            }
            else if (!aligned && _ring.enabled)
            {
                _ring.Hide();
                _outlinedTarget = -1;
            }
        }

        private static bool CrossesTarget(LineRenderer line, int start, Bounds bounds)
        {
            Vector3 previous = line.GetPosition(start);
            for (int i = start + 1; i < line.positionCount; i++)
            {
                Vector3 point = line.GetPosition(i);
                Vector3 delta = point - previous;
                if (bounds.IntersectRay(new Ray(previous, delta), out float distance) &&
                    distance * distance <= delta.sqrMagnitude) return true;
                previous = point;
            }
            return false;
        }

        private void OnThrown()
        {
            if (_lesson == Lesson.Inactive) return;
            _inFlight = true;
            HidePrompt();
            if (_lesson == Lesson.Recall) StartCoroutine(ShowRecallCue());
        }

        private IEnumerator ShowRecallCue()
        {
            yield return new WaitForSeconds(_data.RecallCueDelay);
            _guideSlowed = true;
            _tutorial.onRecallGuideSpeedChanged(_data.RecallGuideSpeed);
            tutorialText.text = L10n.Gameplay("tutorial.recall");
            Vector2 tap = _camera.ViewportToScreenPoint(new Vector3(0.72f, 0.44f));
            _ring.Show(tap, _camera.pixelHeight * 0.055f, false);
            yield return new WaitForSeconds(_data.RecallGuideDuration * _data.RecallGuideSpeed);
            RestoreFlightSpeed();
        }

        private void OnCombo(int value)
        {
            if (_inFlight && _lesson == Lesson.Combo) _lesson = Lesson.Recall;
        }

        private void OnRecall()
        {
            if (!_inFlight) return;
            _recalled = true;
            StopRecallCue();
        }

        private void OnCaught()
        {
            if (!_inFlight) return;
            _inFlight = false;
            StopRecallCue();
            if (_lesson == Lesson.Recall && _recalled)
            {
                EndLesson();
                _tutorial.onTutorialSatisfied();
                return;
            }
            StartAttempt(true);
        }

        private void RestoreFlightSpeed()
        {
            if (!_guideSlowed) return;
            _guideSlowed = false;
            _tutorial.onRecallGuideSpeedChanged(1f);
        }

        private void StopRecallCue()
        {
            StopAllCoroutines();
            RestoreFlightSpeed();
            HidePrompt();
        }

        private void HidePrompt()
        {
            tutorialText.text = string.Empty;
            _ring.Hide();
            _outlinedTarget = -1;
        }

        private void EndLesson()
        {
            _lesson = Lesson.Inactive;
            _inFlight = false;
            StopRecallCue();
            ClearTargets();
        }
    }
}
