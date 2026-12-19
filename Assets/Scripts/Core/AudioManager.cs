using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    /// <summary>Central audio helper. Clips are loaded from Resources/Audio.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        AudioSource ui, ambientA, ambientB;

        void Awake()
        {
            Instance = this;
            ui = gameObject.AddComponent<AudioSource>();
            ui.spatialBlend = 0f;
            ambientA = MakeLoop("ambience_city", 0.5f);
            ambientB = MakeLoop("ambient_hum", 0.25f);
        }

        AudioSource MakeLoop(string clipName, float baseVol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = GetClip(clipName);
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = baseVol * GameSettings.AmbientVolume;
            s.playOnAwake = false;
            if (s.clip != null) s.Play();
            s.priority = 200;
            ambientBase[s] = baseVol;
            return s;
        }

        readonly Dictionary<AudioSource, float> ambientBase = new Dictionary<AudioSource, float>();

        void Update()
        {
            foreach (var kv in ambientBase)
                if (kv.Key != null) kv.Key.volume = kv.Value * GameSettings.AmbientVolume;
        }

        public static AudioClip Clip(string name)
        {
            return Instance != null ? Instance.GetClip(name) : Resources.Load<AudioClip>("Audio/" + name);
        }

        public AudioClip GetClip(string name)
        {
            AudioClip c;
            if (!cache.TryGetValue(name, out c))
            {
                c = Resources.Load<AudioClip>("Audio/" + name);
                if (c == null) Debug.LogWarning("[CityLife] Missing audio clip: " + name);
                cache[name] = c;
            }
            return c;
        }

        public static void PlayUI(string name, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            var c = Instance.GetClip(name);
            if (c == null) return;
            Instance.ui.pitch = pitch;
            Instance.ui.PlayOneShot(c, volume * GameSettings.SfxVolume);
        }

        public static void PlayAt(string name, Vector3 pos, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            var c = Instance.GetClip(name);
            if (c == null) return;
            var go = new GameObject("sfx_" + name);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = c;
            s.volume = volume * GameSettings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.minDistance = 4f;
            s.maxDistance = 60f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.Play();
            Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }
    }
}
