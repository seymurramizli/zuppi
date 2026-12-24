using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Reads the board's instruction aloud when a child asks. Lines without a recording stay as text.
    public sealed class BoardVoice : MonoBehaviour
    {
        // How far music and forest sounds step back while someone speaks.
        public const float Underneath = 0.3f;

        [SerializeField] AudioSource source;
        // Each recording is named after its line on the board.
        [SerializeField] AudioClip[] lines;

        float level;
        bool held;
        bool sampling;

        public bool Ready => source && lines != null && Array.TrueForAll(lines, line => line);
        public bool HasLines => Ready && lines.Length > 0;
        public bool Speaking => source && source.isPlaying;

        public bool Has(string line) => HasLines && Find(line);

        AudioClip Find(string line) => Array.Find(lines, clip => clip.name == line);

        public void SetVolume(int volume)
        {
            level = ForestSounds.Level(volume);
            source.volume = level;
        }

        public void Say(string line)
        {
            if (held || !Has(line)) return;
            source.clip = Find(line);
            source.Play();
        }

        public void Stop()
        {
            if (source) source.Stop();
        }

        // Lets a child hear each new level in Settings.
        public void Sample()
        {
            sampling = true;
            source.clip = lines[0];
            source.Play();
        }

        // Pause freezes a line and Resume finishes it.
        public void Hold(bool quietly)
        {
            if (!Ready || held == quietly) return;
            held = quietly;
            if (sampling) source.Stop();
            else if (held) source.Pause();
            else source.UnPause();
            sampling = false;
        }
    }
}
