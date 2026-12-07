using System.Collections.Generic;
using UnityEngine;

namespace Glassmarsh
{
    // Short local cues for navigation and run transitions.
    internal sealed class MarshSound
    {
        internal enum Cue { Travel, Reward, Victory, Defeat }

        private readonly AudioSource source;
        private readonly Dictionary<Cue, AudioClip> clips;
        private readonly Texture2D markerTexture;

        internal Sprite RouteMarker { get; }

        internal MarshSound(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            clips = new Dictionary<Cue, AudioClip>
            {
                { Cue.Travel, Create("Passage", 0.15f, 330, 490) },
                { Cue.Reward, Create("Salvage", 0.28f, 392, 523, 659) },
                { Cue.Victory, Create("Warden falls", 0.68f, 294, 392, 494, 588) },
                { Cue.Defeat, Create("Lantern fades", 0.65f, 220, 175, 131) }
            };

            markerTexture = new Texture2D(28, 28, TextureFormat.RGBA32, false);
            markerTexture.name = "Route chevron";
            markerTexture.filterMode = FilterMode.Point;
            for (int y = 0; y < 28; y++)
            for (int x = 0; x < 28; x++)
            {
                float vertical = Mathf.Abs(y - 13.5f);
                float edge = 21 - vertical;
                bool chevron = vertical <= 8.5f && x <= edge && x >= edge - 3f;
                bool border = (x == 3 || x == 24) && vertical < 8
                    || (y == 3 || y == 24) && x >= 7 && x <= 20;
                markerTexture.SetPixel(x, y, chevron || border ? Color.white : Color.clear);
            }
            markerTexture.Apply(false, true);
            RouteMarker = Sprite.Create(markerTexture, new Rect(0, 0, 28, 28), Vector2.one * 0.5f, 28f);
        }

        internal void Play(Cue cue) => source.PlayOneShot(clips[cue], 0.27f);

        internal void Dispose()
        {
            foreach (var clip in clips.Values)
                Object.Destroy(clip);
            Object.Destroy(RouteMarker);
            Object.Destroy(markerTexture);
        }

        private static AudioClip Create(string name, float duration, params float[] notes)
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[samples];
            for (int index = 0; index < samples; index++)
            {
                float time = index / (float)sampleRate;
                float mix = 0f;
                for (int note = 0; note < notes.Length; note++)
                {
                    float age = time - note * duration * 0.58f / notes.Length;
                    if (age < 0f)
                        continue;
                    float envelope = Mathf.Min(1f, age * 180f) * Mathf.Exp(-age * 13f);
                    float phase = age * notes[note] * Mathf.PI * 2f;
                    mix += envelope * (Mathf.Sin(phase) + 0.2f * Mathf.Sin(phase * 2f));
                }
                data[index] = mix * 0.25f * Mathf.Clamp01((duration - time) * 38f);
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

