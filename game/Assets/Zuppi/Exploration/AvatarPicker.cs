using System;
using UnityEngine;
using UnityEngine.UI;
using Zuppi.Saves;

namespace Zuppi.Exploration
{
    public sealed class AvatarPicker : MonoBehaviour
    {
        [Serializable]
        class Swatch
        {
            public TrailButton button;
            public string id;
            public Material material;

            public bool Ready => material && !string.IsNullOrEmpty(id) && ChoiceRow.Valid(button);
        }

        [Serializable]
        class Outfit : Swatch
        {
            public Material scarf;
        }

        [SerializeField] RectTransform portrait;
        [SerializeField] TrailButton settings;
        [SerializeField] TrailButton explore;
        [SerializeField] Text exploreLabel;
        [SerializeField] Swatch[] skin;
        [SerializeField] TrailButton[] styles;
        [SerializeField] string[] styleIds;
        [SerializeField] Swatch[] colors;
        [SerializeField] Outfit[] outfits;

        Canvas canvas;
        AvatarChoice choice;

        public AvatarChoice Choice => choice;

        public bool ReadyFor(ExplorerAppearance explorer) => explorer && explorer.Ready &&
            portrait && portrait.GetComponentInParent<Canvas>(true) && settings && explore && exploreLabel &&
            Valid(skin) && Valid(colors) && Valid(outfits) &&
            Array.TrueForAll(outfits, outfit => outfit.scarf) &&
            styles != null && styles.Length == explorer.StyleCount && ChoiceRow.Valid(styles) &&
            styleIds != null && styleIds.Length == styles.Length && !Array.Exists(styleIds, string.IsNullOrEmpty);

        static bool Valid(Swatch[] row) => row != null && row.Length > 0 &&
            Array.TrueForAll(row, item => item != null && item.Ready);

        public void Bind(ExplorerAppearance explorer, AvatarChoice? saved, Action openSettings, Action start)
        {
            canvas = portrait.GetComponentInParent<Canvas>(true);
            settings.onClick.AddListener(() => openSettings());
            explore.onClick.AddListener(() => start());
            exploreLabel.text = saved.HasValue ? "Continue" : "Explore";
            ChoiceRow.Bind(Array.ConvertAll(skin, item => item.button), Find(skin, saved?.Skin, skin.Length / 2), index =>
            {
                choice.Skin = skin[index].id;
                explorer.SetSkin(skin[index].material);
            });
            ChoiceRow.Bind(styles, Mathf.Max(0, Array.IndexOf(styleIds, saved?.Style)), index =>
            {
                choice.Style = styleIds[index];
                explorer.SetStyle(index);
            });
            ChoiceRow.Bind(Array.ConvertAll(colors, item => item.button), Find(colors, saved?.Hair, 0), index =>
            {
                choice.Hair = colors[index].id;
                explorer.SetHair(colors[index].material);
            });
            ChoiceRow.Bind(Array.ConvertAll(outfits, item => item.button), Find(outfits, saved?.Outfit, 0), index =>
            {
                choice.Outfit = outfits[index].id;
                explorer.SetOutfit(outfits[index].material, outfits[index].scarf);
            });
        }

        // An option that no longer exists falls back to the starting look.
        static int Find(Swatch[] row, string id, int fallback)
        {
            var index = Array.FindIndex(row, item => item.id == id);
            return index < 0 ? fallback : index;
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
            companion.SetPositionAndRotation(player.position + new Vector3(-0.72f, 0.52f, 0.04f),
                Quaternion.Euler(0, 145, 0));
        }
    }
}
