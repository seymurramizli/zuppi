using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    static class ChoiceRow
    {
        public static bool Valid(TrailButton button) => button && button.image && button.GetComponent<Outline>();
        public static bool Valid(TrailButton[] row) => Array.TrueForAll(row, Valid);

        public static void Bind(TrailButton[] choices, int initial, Action<int> apply)
        {
            void Select(int index)
            {
                for (var i = 0; i < choices.Length; i++)
                {
                    var selected = i == index;
                    choices[i].image.color = selected
                        ? new Color32(255, 189, 87, 255) : new Color32(206, 232, 207, 255);
                    choices[i].GetComponent<Outline>().enabled = selected;
                }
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
