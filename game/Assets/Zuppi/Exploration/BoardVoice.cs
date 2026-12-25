using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Reads the board's instructions aloud. Lines without a recording stay as text.
    public sealed class BoardVoice : MonoBehaviour
    {
        // How far music and forest sounds step back while someone speaks.
        public const float Underneath = 0.3f;

        [SerializeField] AudioSource source;
        // Each recording is named after its line on the board.
        [SerializeField] AudioClip[] lines;

        float level;
        bool held;
        bool readsAloud;
        bool sampling;
        string said;

        public bool Ready => source && lines != null;
        public bool HasLines => Ready && Array.Exists(lines, clip => clip);
        // At level 0 nobody hears a line, so nothing needs to step back for it.
        public bool Speaking => source && source.isPlaying && level > 0;

        // The line being spoken now, also at level 0, so its words can light up for a child who cannot hear it.
        public string Saying => source && source.isPlaying ? said : null;
        public bool Subtitles { get; private set; }

        public void ShowWords(bool on) => Subtitles = on;

        public bool Has(string line) => HasLines && Find(line);

        AudioClip Find(string line) => Array.Find(lines, clip => clip && clip.name == line);

        public void SetVolume(int volume)
        {
            level = ForestSounds.Level(volume);
            source.volume = level;
        }

        public void Say(string line)
        {
            if (held || !Has(line)) return;
            source.clip = Find(line);
            said = line;
            source.Play();
        }

        // Speaks a line that has just appeared, unless the child prefers to ask with Listen.
        public void Announce(string line)
        {
            if (readsAloud) Say(line);
        }

        public void ReadAloud(bool on)
        {
            readsAloud = on;
            // A line frozen by Pause must not carry on after this is turned off.
            if (!on) Stop();
        }

        public void Stop()
        {
            if (source) source.Stop();
        }

        // Lets a child hear each new level in Settings.
        public void Sample()
        {
            sampling = true;
            said = null;
            source.clip = Array.Find(lines, clip => clip);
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
