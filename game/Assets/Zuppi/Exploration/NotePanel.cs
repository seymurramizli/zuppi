using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zuppi.Exploration
{
    // One message at a time, with an optional second answer.
    public sealed class NotePanel : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Text message;
        [SerializeField] TrailButton back;
        [SerializeField] Text backLabel;
        [SerializeField] TrailButton action;
        [SerializeField] Text actionLabel;
        [SerializeField] GameObject picture;
        [SerializeField, Min(1)] float wide = 564;
        [SerializeField, Min(1)] float narrow = 420;
        [SerializeField] float firstSlot = 114;
        [SerializeField] float lastSlot = 322;

        Action onBack;
        Action onAction;
        Action closed;
        Sprite usual;
        bool open;
        bool allowed = true;
        float wait;

        public bool Open => open;
        public bool Ready => panel && title && message && back && backLabel && action && actionLabel && picture;

        public void Bind(Action onClosed)
        {
            closed = onClosed;
            back.onClick.AddListener(Dismiss);
            action.onClick.AddListener(() => Close(onAction));
            Refresh();
        }

        public void Tell(string speaker, string text, bool showPicture = false) =>
            Show(speaker, text, "Back", null, null, null, showPicture);

        // Shows what the child has just found, then carries on when they are ready.
        public void TellThen(float seconds, string speaker, string text, Sprite sprite, Action next)
        {
            var image = picture.GetComponent<Image>();
            if (!usual) usual = image.sprite;
            Show(speaker, text, "Back", next, null, null, sprite);
            if (sprite) image.sprite = sprite;
            wait = seconds;
            Refresh();
        }

        // Lets the child see what has just changed before the words cover it.
        public void TellAfter(float seconds, string speaker, string text)
        {
            Tell(speaker, text);
            wait = seconds;
            Refresh();
        }

        public void Ask(string speaker, string text, string yes, Action accepted, string no, Action declined) =>
            Show(speaker, text, no, declined, yes, accepted, false);

        void Show(string speaker, string text, string no, Action declined, string yes, Action accepted, bool showPicture)
        {
            title.text = speaker;
            message.text = text;
            backLabel.text = no;
            actionLabel.text = yes ?? "";
            onBack = declined;
            onAction = accepted;
            back.gameObject.SetActive(no != null);
            action.gameObject.SetActive(yes != null);
            picture.SetActive(showPicture);
            if (usual) picture.GetComponent<Image>().sprite = usual;

            // Leave room for whatever shares the row with the words.
            var shared = showPicture || yes != null && no != null;
            Slide(back, yes != null ? firstSlot : lastSlot);
            Slide(action, lastSlot);
            var rect = message.rectTransform;
            var left = rect.anchoredPosition.x - rect.sizeDelta.x / 2;
            var width = shared ? narrow : wide;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(left + width / 2, rect.anchoredPosition.y);
            open = true;
            wait = 0;
            Refresh();
        }

        // Ignores the second tap of a double tap on the message before this one.
        public void Rest()
        {
            back.Rest();
            action.Rest();
        }

        static void Slide(TrailButton button, float x)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        public void Dismiss()
        {
            if (back.gameObject.activeSelf) Close(onBack);
        }

        // Takes the message away without choosing an answer.
        public void Clear()
        {
            open = false;
            Refresh();
        }

        void Close(Action next)
        {
            open = false;
            Refresh();
            next?.Invoke();
            closed();
        }

        // Pause hides an open message without losing it.
        public void Allow(bool visible)
        {
            allowed = visible;
            Refresh();
        }

        // Pausing holds the wait too.
        void Update()
        {
            if (!open || !allowed || wait <= 0) return;
            wait -= Time.deltaTime;
            if (wait <= 0) Refresh();
        }

        void Refresh() => panel.SetActive(open && allowed && wait <= 0);
    }
}
