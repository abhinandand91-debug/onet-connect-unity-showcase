using System.Collections.Generic;
using Onet.Runtime.UI;
using UnityEngine;

namespace Onet.Runtime.Juice
{
    public enum Sfx { Select, Match, Reject, Win, Lose, Shuffle, Hint, Click, Combo }

    /// <summary>
    /// Procedural sound effects so the game has audio before real assets exist.
    /// Every clip is synthesised once at startup (short sine/triangle blips and arpeggios);
    /// swap in recorded clips via <see cref="Override"/> without touching any caller.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        const int Rate = 44100;

        [SerializeField, Range(0f, 1f)] float volume = 0.7f;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        AudioSource _src;

        public bool Muted { get; set; }

        //--------- Unity Methods ------
        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _clips[Sfx.Select] = Tone("select", 0.07f, 660f, 880f);
            _clips[Sfx.Match] = Arp("match", 0.07f, 523.25f, 659.25f, 783.99f);
            _clips[Sfx.Combo] = Arp("combo", 0.06f, 783.99f, 987.77f, 1174.66f, 1567.98f);
            _clips[Sfx.Reject] = Tone("reject", 0.16f, 220f, 150f);
            _clips[Sfx.Win] = Arp("win", 0.12f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f);
            _clips[Sfx.Lose] = Arp("lose", 0.18f, 392f, 349.23f, 311.13f, 261.63f);
            _clips[Sfx.Shuffle] = Sweep("shuffle", 0.4f, 300f, 900f);
            _clips[Sfx.Hint] = Arp("hint", 0.08f, 880f, 1108.73f);
            _clips[Sfx.Click] = Tone("click", 0.04f, 500f, 500f);
        }

        // Every feedback button clicks through this player while it is enabled
        void OnEnable()
        {
            ButtonFeedback.Clicked += PlayClick;
        }

        void OnDisable()
        {
            ButtonFeedback.Clicked -= PlayClick;
        }
        //--------- Unity Methods ------

        void PlayClick()
        {
            Play(Sfx.Click);
        }

        public void Override(Sfx sfx, AudioClip clip) => _clips[sfx] = clip;

        public void Play(Sfx sfx, float pitch = 1f)
        {
            if (Muted || !_clips.TryGetValue(sfx, out var clip))
            {
                return;
            }

            _src.pitch = pitch;
            _src.PlayOneShot(clip, volume);
        }

        /// <summary>Combo 1..5 maps to a rising pitch so streaks sound rewarding.</summary>
        public void PlayMatch(int combo) => Play(combo > 1 ? Sfx.Combo : Sfx.Match, 1f + 0.06f * Mathf.Clamp(combo - 1, 0, 4));

        // ------------------------------------------------------------------ synthesis

        static AudioClip Tone(string name, float seconds, float f0, float f1) => Build(name, seconds, (time, progress) =>
            Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(f0, f1, progress) * time) * Env(progress));

        static AudioClip Sweep(string name, float seconds, float f0, float f1) => Build(name, seconds, (time, progress) =>
        {
            float frequency = Mathf.Lerp(f0, f1, progress * progress);
            return (Mathf.Sin(2 * Mathf.PI * frequency * time) * 0.6f + (Mathf.PerlinNoise(time * 400f, 0f) - 0.5f) * 0.5f) * Env(progress) * 0.8f;
        });

        static AudioClip Arp(string name, float step, params float[] notes)
        {
            float total = step * notes.Length + 0.12f;
            return Build(name, total, (time, progress) =>
            {
                int index = Mathf.Min(notes.Length - 1, (int)(time / step));
                float local = (time - index * step) / (step + 0.12f);
                float note = notes[index];
                float sample = Mathf.Sin(2 * Mathf.PI * note * time) + 0.25f * Mathf.Sin(4 * Mathf.PI * note * time);
                return sample * 0.6f * Mathf.Exp(-3f * Mathf.Clamp01(local));
            });
        }

        static float Env(float progress) => Mathf.Min(1f, progress * 20f) * (1f - progress) * (1f - progress);

        delegate float Gen(float time, float progress);

        static AudioClip Build(string name, float seconds, Gen gen)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (int index = 0; index < count; index++)
            {
                data[index] = Mathf.Clamp(gen(index / (float)Rate, index / (float)count), -1f, 1f) * 0.5f;
            }

            var clip = AudioClip.Create("sfx_" + name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
