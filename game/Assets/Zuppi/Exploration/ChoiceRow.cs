using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    static class ChoiceRow
    {
        public static bool Valid(TrailButton button) => button && button.image && button.GetComponent<Outline>();
        public static bool Valid(TrailButton[] row) => Array.TrueForAll(row, Valid);

        public static void Mark(TrailButton choice, bool selected)
        {
            choice.image.color = selected
                ? new Color32(255, 189, 87, 255) : new Color32(206, 232, 207, 255);
            choice.GetComponent<Outline>().enabled = selected;
        }

        public static void Bind(TrailButton[] choices, int initial, Action<int> apply)
        {
            void Select(int index)
            {
                for (var i = 0; i < choices.Length; i++) Mark(choices[i], i == index);
                apply(index);
            }

            for (var i = 0; i < choices.Length; i++)
            {
                var index = i;
                choices[i].onClick.AddListener(() => Select(index));
            }
            Select(initial);
        }
    }
}
