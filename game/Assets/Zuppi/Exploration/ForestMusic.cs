using UnityEngine;

namespace Zuppi.Exploration
{
    // Plays one gentle tune, then leaves the forest to itself for a while.
    public sealed class ForestMusic : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [SerializeField] BoardVoice voice;
        [SerializeField] PlanBoard board;
        [SerializeField, Range(0, 1)] float loudness = 0.6f;
        [SerializeField, Range(0, 1)] float whileCounting = 0.45f;
        [SerializeField, Min(0)] float firstRest = 3;
        [SerializeField, Min(0)] float rest = 60;
        [SerializeField, Min(0.1f)] float easeSeconds = 2;

        float level;
        float ease;
        float near = 1;
        float quiet;
        bool bound;
        bool held;

        public bool Ready => source && source.clip && voice && board;

        public void Bind(int volume)
        {
            bound = true;
            quiet = firstRest;
            SetVolume(volume);
        }

        public void SetVolume(int volume)
        {
            level = ForestSounds.Level(volume);
            if (level <= 0) source.Stop();
            Mix();
        }

        // Let a child who moves the slider hear the tune at once.
        public void Preview()
        {
            if (!source.isPlaying) quiet = 0;
        }

        public void Hold(bool quietly)
        {
            if (!bound || held == quietly) return;
            held = quietly;
            if (held) source.Pause();
            else source.UnPause();
            ease = 0;
            Mix();
        }

        void Update()
        {
            if (!bound || held) return;
            ease = Mathf.Min(1, ease + Time.deltaTime / easeSeconds);
            var wanted = voice.Speaking ? BoardVoice.Underneath : board.Open ? whileCounting : 1;
            near = Mathf.MoveTowards(near, wanted, Time.deltaTime * 1.5f);
            Mix();
            if (source.isPlaying || level <= 0) return;
            quiet -= Time.deltaTime;
            if (quiet > 0) return;
            quiet = rest;
            source.Play();
        }

        void Mix() => source.volume = level * ease * near * loudness;
    }
}
