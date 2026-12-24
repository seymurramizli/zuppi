using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    public sealed class ExplorerAppearance : MonoBehaviour
    {
        [SerializeField] Renderer[] skin;
        [SerializeField] Renderer[] hair;
        [SerializeField] GameObject[] hairstyles;
        [SerializeField] Renderer[] jacket;
        [SerializeField] Renderer scarf;

        public int StyleCount => hairstyles?.Length ?? 0;
        public bool Ready => Complete(skin) && Complete(hair) && Complete(jacket) && scarf &&
            StyleCount > 0 && Array.TrueForAll(hairstyles, style => style);

        static bool Complete(Renderer[] parts) => parts != null && parts.Length > 0 &&
            Array.TrueForAll(parts, part => part);

        public void SetSkin(Material tone) => ApplyMaterial(skin, tone);
        public void SetHair(Material color) => ApplyMaterial(hair, color);

        public void SetStyle(int index)
        {
            if (index < 0 || index >= StyleCount) throw new ArgumentOutOfRangeException(nameof(index));
            for (var i = 0; i < hairstyles.Length; i++) hairstyles[i].SetActive(i == index);
        }

        public void SetOutfit(Material coat, Material trim)
        {
            ApplyMaterial(jacket, coat);
            scarf.sharedMaterial = trim;
        }

        static void ApplyMaterial(Renderer[] parts, Material material)
        {
            foreach (var part in parts) part.sharedMaterial = material;
        }
    }
}
