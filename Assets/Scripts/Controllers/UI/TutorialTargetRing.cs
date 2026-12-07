using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class TutorialTargetRing : MaskableGraphic
    {
        private Tween _pulse;

        public void Show(Vector2 screenPosition, float diameter, bool repeat)
        {
            enabled = true;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform.parent, screenPosition, canvas.worldCamera, out Vector2 position);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = Vector2.one * diameter / canvas.scaleFactor;
            rectTransform.localScale = Vector3.one;
            _pulse?.Kill();
            _pulse = rectTransform.DOScale(1.18f, 0.55f).SetEase(Ease.InOutSine)
                .SetLoops(repeat ? -1 : 2, LoopType.Yoyo).SetUpdate(true);
            if (!repeat) _pulse.OnComplete(Hide);
        }

        public void Hide()
        {
            _pulse?.Kill();
            enabled = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 48;
            Vector2 radius = rectTransform.rect.size * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                Vector2 outer = Vector2.Scale(radius, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                mesh.AddVert(outer, color, Vector2.zero);
                mesh.AddVert(outer * 0.94f, color, Vector2.zero);
                int start = i * 2;
                int next = (start + 2) % (2 * segments);
                mesh.AddTriangle(start, start + 1, next);
                mesh.AddTriangle(next, start + 1, next + 1);
            }
        }

        protected override void OnDestroy()
        {
            _pulse?.Kill();
            base.OnDestroy();
        }
    }
}
