using UnityEngine;

namespace Zuppi.Exploration
{
    // Fit a fixed landscape layout inside the safe area, including its anchored margin.
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitPanel : MonoBehaviour
    {
        RectTransform panel;
        RectTransform area;

        void Awake()
        {
            panel = (RectTransform)transform;
            area = panel.parent as RectTransform;
            if (!area || panel.rect.width <= 0 || panel.rect.height <= 0)
            {
                Debug.LogError("FitPanel needs a sized panel inside a UI area.", this);
                enabled = false;
            }
        }

        // A discovery can open during ForestWalk.LateUpdate, after our own update slot.
        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        void Fit()
        {
            var margin = panel.anchoredPosition;
            var available = area.rect.size - new Vector2(Mathf.Abs(margin.x), Mathf.Abs(margin.y)) * 2;
            var fit = available / panel.rect.size;
            var scale = Vector3.one * Mathf.Clamp01(Mathf.Min(fit.x, fit.y));
            if (panel.localScale != scale) panel.localScale = scale;
        }
    }
}
