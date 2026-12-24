using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    // Draws tied groups of planks. The counts always come from the plan.
    public sealed class BundlePicture : MonoBehaviour
    {
        [SerializeField] Sprite plank;
        [SerializeField] Sprite band;
        [SerializeField] Sprite outline;
        [SerializeField, Min(1)] float plankAspect = 3;
        [SerializeField, Range(0, 0.5f)] float seam = 0.06f;
        [SerializeField, Min(0)] float groupGap = 1.3f;

        static readonly Color Highlight = new Color32(255, 189, 87, 255);

        Image[] outlines = { };
        int groups;
        int size;

        public bool Ready => plank && band && outline;
        public int Groups => groups;
        public int Planks => groups * size;

        public void Draw(int groupCount, int perGroup)
        {
            if (groups == groupCount && size == perGroup) return;
            groups = groupCount;
            size = perGroup;
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var old = transform.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            var area = ((RectTransform)transform).rect.size;
            // Width in plank units: every plank, the seams inside groups and the wider gaps between them.
            var groupUnits = perGroup + (perGroup - 1) * seam;
            var units = groupCount * groupUnits + (groupCount - 1) * groupGap;
            var width = Mathf.Min(area.x / (units + 0.6f), area.y / (plankAspect + 0.5f));
            var height = width * plankAspect;
            outlines = new Image[groupCount];
            for (var g = 0; g < groupCount; g++)
            {
                var center = (g * (groupUnits + groupGap) + groupUnits / 2 - units / 2) * width;
                var span = groupUnits * width;
                outlines[g] = Piece("Outline", outline, center, new Vector2(span + width * 0.46f, height + width * 0.46f));
                outlines[g].type = Image.Type.Sliced;
                outlines[g].color = Highlight;
                outlines[g].enabled = false;
                for (var p = 0; p < perGroup; p++)
                    Piece("Plank", plank, center - span / 2 + (p * (1 + seam) + 0.5f) * width, new Vector2(width, height));
                Piece("Band", band, center, new Vector2(span + width * 0.12f, width * 0.36f)).type = Image.Type.Sliced;
            }
        }

        public void Outline(System.Predicate<int> marked)
        {
            for (var i = 0; i < outlines.Length; i++) outlines[i].enabled = marked != null && marked(i);
        }

        Image Piece(string label, Sprite sprite, float x, Vector2 extent)
        {
            var piece = new GameObject(label, typeof(RectTransform), typeof(Image)) { layer = gameObject.layer };
            var rect = (RectTransform)piece.transform;
            rect.SetParent(transform, false);
            rect.anchoredPosition = new Vector2(x, 0);
            rect.sizeDelta = extent;
            var image = piece.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
