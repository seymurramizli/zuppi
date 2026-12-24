using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    public sealed class AvatarPicker : MonoBehaviour
    {
        [Serializable]
        class Swatch
        {
            public TrailButton button;
            public Material material;

            public bool Ready => material && ChoiceRow.Valid(button);
        }

        [Serializable]
        class Outfit : Swatch
        {
            public Material scarf;
        }

        [SerializeField] RectTransform portrait;
        [SerializeField] TrailButton settings;
        [SerializeField] TrailButton explore;
        [SerializeField] Swatch[] skin;
        [SerializeField] TrailButton[] styles;
        [SerializeField] Swatch[] colors;
        [SerializeField] Outfit[] outfits;

        Canvas canvas;

        public bool ReadyFor(ExplorerAppearance explorer) => explorer && explorer.Ready &&
            portrait && portrait.GetComponentInParent<Canvas>(true) && settings && explore &&
            Valid(skin) && Valid(colors) && Valid(outfits) &&
            Array.TrueForAll(outfits, outfit => outfit.scarf) &&
            styles != null && styles.Length == explorer.StyleCount && ChoiceRow.Valid(styles);

        static bool Valid(Swatch[] row) => row != null && row.Length > 0 &&
            Array.TrueForAll(row, item => item != null && item.Ready);

        public void Bind(ExplorerAppearance explorer, Action openSettings, Action start)
        {
            canvas = portrait.GetComponentInParent<Canvas>(true);
            settings.onClick.AddListener(() => openSettings());
            explore.onClick.AddListener(() => start());
            ChoiceRow.Bind(Array.ConvertAll(skin, item => item.button), skin.Length / 2,
                index => explorer.SetSkin(skin[index].material));
            ChoiceRow.Bind(styles, 0, explorer.SetStyle);
            ChoiceRow.Bind(Array.ConvertAll(colors, item => item.button), 0,
                index => explorer.SetHair(colors[index].material));
            ChoiceRow.Bind(Array.ConvertAll(outfits, item => item.button), 0,
                index => explorer.SetOutfit(outfits[index].material, outfits[index].scarf));
        }

        // Frame the actual actors in the free part of the safe area. No second camera or texture.
        public void Pose(Transform player, Transform companion, Camera lens)
        {
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var center = RectTransformUtility.WorldToScreenPoint(uiCamera, portrait.position);
            var top = portrait.TransformPoint(Vector3.up * (portrait.rect.height / 2));
            var height = (RectTransformUtility.WorldToScreenPoint(uiCamera, top).y - center.y) * 2;
            if (height <= 0) return;
            const float portraitMetres = 1.85f;
            var distance = portraitMetres * lens.pixelHeight /
                (2 * height * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * 0.5f));
            var target = player.position + new Vector3(-0.34f, 0.76f, 0);
            lens.transform.rotation = Quaternion.Euler(9, 0, 0);
            lens.transform.position += target - lens.ScreenToWorldPoint(new Vector3(center.x, center.y, distance));
            player.rotation = Quaternion.Euler(0, 160, 0);
            companion.SetPositionAndRotation(player.position + new Vector3(-0.72f, 0.58f, 0.04f),
                Quaternion.Euler(0, 145, 0));
        }
    }
}
