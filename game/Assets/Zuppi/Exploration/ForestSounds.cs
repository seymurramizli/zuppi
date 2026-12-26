using System;
using UnityEngine;

namespace Zuppi.Exploration
{
    // Plays the forest's effects. Everything heard here can also be seen, so play works without sound.
    public sealed class ForestSounds : MonoBehaviour
    {
        public const int Loudest = 10;

        [SerializeField] TrailWalker walker;
        [SerializeField] BridgeDeck deck;
        [SerializeField] Transform ear;
        [SerializeField] BoardVoice voice;
        [SerializeField] AudioSource air;
        [SerializeField] AudioSource river;
        [SerializeField] AudioSource bird;
        [SerializeField] AudioSource steps;
        [SerializeField] AudioSource wood;
        [SerializeField] AudioClip[] calls;
        [SerializeField] AudioClip[] trail;
        [SerializeField] AudioClip[] boards;
        [SerializeField] AudioClip[] planks;
        [SerializeField] AudioClip uncovered;
        [SerializeField] Vector3[] perches;
        [SerializeField] Bounds bridge = new Bounds(new Vector3(0, 0, 15), new Vector3(3.3f, 2, 6.3f));
        // Under the bridge, then along the river to the waterfall.
        [SerializeField] Bounds[] water =
        {
            new Bounds(new Vector3(0, 0, 15), new Vector3(28, 0, 4)), new Bounds(new Vector3(9, 0, 21), new Vector3(4, 0, 6)),
            new Bounds(new Vector3(10, 0, 30), new Vector3(5, 0, 12)), new Bounds(new Vector3(8.6f, 0, 40), new Vector3(5, 0, 8))
        };
        [SerializeField, Range(0, 1)] float airLoudness = 0.7f;
        [SerializeField, Range(0, 1)] float riverLoudness = 0.8f;
        [SerializeField, Range(0, 1)] float birdLoudness = 1;
        [SerializeField, Range(0, 1)] float stepLoudness = 0.7f;
        [SerializeField, Range(0, 1)] float woodLoudness = 1;
        [SerializeField, Min(1)] float shortestQuiet = 12;
        [SerializeField, Min(1)] float longestQuiet = 28;
        [SerializeField, Min(0.1f)] float easeSeconds = 1.5f;

        float level;
        float ease;
        float near = 1;
        float quiet;
        int lastStep = -1;
        bool lightFoot;
        int lastCall = -1;
        bool bound;
        bool held;

        public bool Ready => walker && deck && ear && voice && air && air.clip && river && river.clip && bird && steps && wood && uncovered &&
            Valid(calls) && Valid(trail) && Valid(boards) && Valid(planks) && perches != null && perches.Length > 0 && water != null && water.Length > 0;

        // Two or more, so the same one never plays twice in a row.
        static bool Valid(AudioClip[] clips) => clips != null && clips.Length > 1 && Array.TrueForAll(clips, clip => clip);

        public void Bind(int volume)
        {
            bound = true;
            SetVolume(volume);
            quiet = shortestQuiet;
            walker.Stepped += Step;
            deck.Landed += Land;
        }

        void OnDestroy()
        {
            if (walker) walker.Stepped -= Step;
            if (deck) deck.Landed -= Land;
        }

        // Squared, so each step of a slider sounds like an even change.
        public static float Level(int volume)
        {
            var share = Mathf.Clamp01(volume / (float)Loudest);
            return share * share;
        }

        public void SetVolume(int volume)
        {
            level = Level(volume);
            Mix();
        }

        // Pause is quiet. Settings stays audible so a child can hear the level they choose.
        public void Hold(bool quietly)
        {
            if (!bound || held == quietly) return;
            held = quietly;
            foreach (var source in new[] { air, river, bird, steps, wood })
                if (held) source.Pause();
                else source.UnPause();
            ease = 0;
            Mix();
        }

        public void Uncover() => Play(wood, uncovered, woodLoudness, 1);

        public void Knock() => Play(wood, planks[0], woodLoudness, 1);

        void Update()
        {
            if (!bound || held) return;
            river.transform.position = NearestWater();
            ease = Mathf.Min(1, ease + Time.deltaTime / easeSeconds);
            near = Mathf.MoveTowards(near, voice.Speaking ? BoardVoice.Underneath : 1, Time.deltaTime * 1.5f);
            Mix();
            quiet -= Time.deltaTime;
            if (quiet > 0) return;
            quiet = UnityEngine.Random.Range(shortestQuiet, longestQuiet);
            bird.transform.position = perches[UnityEngine.Random.Range(0, perches.Length)];
            lastCall = Other(calls, lastCall);
            Play(bird, calls[lastCall], birdLoudness, UnityEngine.Random.Range(0.94f, 1.04f));
        }

        Vector3 NearestWater()
        {
            var nearest = water[0].ClosestPoint(ear.position);
            foreach (var stretch in water)
            {
                var point = stretch.ClosestPoint(ear.position);
                if ((point - ear.position).sqrMagnitude < (nearest - ear.position).sqrMagnitude) nearest = point;
            }
            return nearest;
        }

        void Mix()
        {
            // The forest and river start from silence at launch and after a pause.
            Flow(air, airLoudness);
            Flow(river, riverLoudness);
            if (level > 0) return;
            foreach (var source in new[] { bird, steps, wood }) source.Stop();
        }

        void Flow(AudioSource source, float loudness)
        {
            source.volume = level * ease * near * loudness;
            var flowing = bound && !held && level > 0;
            if (flowing && !source.isPlaying) source.Play();
            else if (!flowing && !held && source.isPlaying) source.Stop();
        }

        void Step(float pace)
        {
            var ground = bridge.Contains(walker.transform.position) ? boards : trail;
            lastStep = Other(ground, lastStep);
            // One foot lands lighter than the other. Equal steps sound like knocking when the explorer runs.
            var foot = lightFoot ? 0.62f : 1;
            lightFoot = !lightFoot;
            Play(steps, ground[lastStep], stepLoudness * foot * Mathf.Lerp(0.6f, 1, pace), UnityEngine.Random.Range(0.94f, 1.06f));
        }

        // Planks settle at slightly different notes, one knock for each plank a child can count.
        void Land(int plank) => Play(wood, planks[plank % planks.Length], woodLoudness, 1);

        void Play(AudioSource source, AudioClip clip, float loudness, float pitch)
        {
            if (!bound || held || level <= 0) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, loudness * level);
        }

        static int Other(AudioClip[] clips, int last)
        {
            var next = UnityEngine.Random.Range(0, clips.Length - 1);
            return next >= last && last >= 0 && last < clips.Length ? next + 1 : next;
        }
    }
}
