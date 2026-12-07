using UnityEngine;

namespace Glassmarsh
{
    internal sealed class MarshMusic
    {
        private const string MutedKey = "Glassmarsh.MusicMuted";
        private const float Gain = 0.78f;
        private readonly AudioSource[] sources = new AudioSource[2];
        private readonly float[] mix = new float[2];
        private int active = -1;
        private bool muted;

        internal MarshMusic(GameObject owner)
        {
            muted = PlayerPrefs.GetInt(MutedKey) != 0;
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = owner.AddComponent<AudioSource>();
                sources[i].loop = true;
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
                sources[i].volume = 0f;
                sources[i].priority = 20;
            }
        }

        internal void Play(AudioClip track)
        {
            if (track == null || (active >= 0 && sources[active].clip == track))
                return;

            int next = active == 0 ? 1 : 0;
            var source = sources[next];
            source.Stop();
            mix[next] = 0f;
            source.volume = 0f;
            source.clip = track;
            source.Play();
            active = next;
        }

        internal bool Toggle()
        {
            muted = !muted;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            return !muted;
        }

        internal void Tick(float dt)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                bool selected = active == i;
                mix[i] = Mathf.MoveTowards(mix[i], selected ? 1f : 0f, dt / 1.1f);
                var source = sources[i];
                source.volume = muted ? 0f : Mathf.Sqrt(mix[i]) * Gain;
                if (!selected && mix[i] == 0f && source.clip != null)
                {
                    source.Stop();
                    source.clip = null;
                }
            }
        }
    }
}

