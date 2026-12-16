using UnityEngine;

namespace Controllers.UI
{
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(-50)]
    public class SafeAreaFitter : MonoBehaviour
    {
        #region Self Variables

        #region Serialized Variables
        [SerializeField] private bool applyTop = true;
        [SerializeField] private bool applyBottom = true;
        [SerializeField] private bool applyLeft = true;
        [SerializeField] private bool applyRight = true;
        #endregion

        #region Private Variables
        private RectTransform _rectTransform;
        private Vector2 _baseAnchorMin;
        private Vector2 _baseAnchorMax;
        private Rect _lastSafeArea;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private bool _isInitialized;
        private bool _isApplying;
        #endregion

        #endregion

        private void Awake()
        {
            Initialize();
            RefreshSafeArea();
        }

        private void OnEnable()
        {
            Initialize();
            RefreshSafeArea();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!_isInitialized || _isApplying)
            {
                return;
            }

            RefreshSafeArea();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _isInitialized)
            {
                RefreshSafeArea();
            }
        }

        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            _rectTransform = GetComponent<RectTransform>();
            _baseAnchorMin = _rectTransform.anchorMin;
            _baseAnchorMax = _rectTransform.anchorMax;
            _isInitialized = true;
        }

        public void RefreshSafeArea()
        {
            ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);
        }

        public void ApplySafeArea(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return;
            }

            if (safeArea == _lastSafeArea && screenWidth == _lastScreenWidth && screenHeight == _lastScreenHeight)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreenWidth = screenWidth;
            _lastScreenHeight = screenHeight;

            float safeMinX = applyLeft ? Mathf.Clamp01(safeArea.xMin / screenWidth) : 0f;
            float safeMaxX = applyRight ? Mathf.Clamp01(safeArea.xMax / screenWidth) : 1f;
            float safeMinY = applyBottom ? Mathf.Clamp01(safeArea.yMin / screenHeight) : 0f;
            float safeMaxY = applyTop ? Mathf.Clamp01(safeArea.yMax / screenHeight) : 1f;

            _isApplying = true;
            _rectTransform.anchorMin = new Vector2(
                Mathf.Lerp(safeMinX, safeMaxX, _baseAnchorMin.x),
                Mathf.Lerp(safeMinY, safeMaxY, _baseAnchorMin.y));
            _rectTransform.anchorMax = new Vector2(
                Mathf.Lerp(safeMinX, safeMaxX, _baseAnchorMax.x),
                Mathf.Lerp(safeMinY, safeMaxY, _baseAnchorMax.y));
            _isApplying = false;
        }
    }
}
