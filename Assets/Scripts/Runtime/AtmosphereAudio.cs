using UnityEngine;

namespace MidnightPump
{
    public static class ProceduralAudio
    {
        public static AudioClip Tone(string name, float freq, float duration, float volume = 0.35f, float decay = 8f)
        {
            int rate = 22050;
            int samples = Mathf.Max(16, Mathf.CeilToInt(rate * duration));
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-decay * t) * volume;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip NoiseBurst(string name, float duration, float volume = 0.4f)
        {
            int rate = 22050;
            int samples = Mathf.Max(16, Mathf.CeilToInt(rate * duration));
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            var data = new float[samples];
            float seed = 0.17f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                seed = Mathf.Repeat(seed * 57.31f + 0.13f, 1f);
                float n = seed * 2f - 1f;
                float env = Mathf.Pow(1f - t, 2.2f) * volume;
                data[i] = n * env;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Hum(string name, float duration = 2f)
        {
            int rate = 22050;
            int samples = Mathf.CeilToInt(rate * duration);
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float hum = Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.045f;
                hum += Mathf.Sin(2f * Mathf.PI * 116f * t) * 0.02f;
                hum += (Mathf.PerlinNoise(t * 3.1f, 0.4f) - 0.5f) * 0.03f;
                data[i] = hum;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Chime()
        {
            int rate = 22050;
            float duration = 0.9f;
            int samples = Mathf.CeilToInt(rate * duration);
            var clip = AudioClip.Create("door_chime", samples, 1, rate, false);
            var data = new float[samples];
            float[] freqs = { 784f, 988f, 1174f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-3.2f * t) * 0.28f;
                float s = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    s += Mathf.Sin(2f * Mathf.PI * freqs[f] * t) * (1f - f * 0.2f);
                data[i] = s * env;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }

    public class AtmosphereController : MonoBehaviour
    {
        AudioSource _hum;
        AudioSource _oneShot;
        public AudioClip Beep { get; private set; }
        public AudioClip Gunshot { get; private set; }
        public AudioClip Cash { get; private set; }
        public AudioClip Chime { get; private set; }
        public AudioClip Deny { get; private set; }
        public AudioClip Reload { get; private set; }

        public void Build(StationAnchors anchors)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.05f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.018f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.01f, 0.015f, 0.03f);
            }

            CreateLight("Moon", LightType.Directional, new Vector3(0f, 8f, 0f), Quaternion.Euler(38f, -30f, 0f), new Color(0.35f, 0.42f, 0.62f), 0.35f, 0f);
            Vector3 interior = anchors.FloorCenter + Vector3.up * 2.4f;
            CreateLight("Fluorescent A", LightType.Point, interior + anchors.Right * -1.6f, Quaternion.identity, new Color(0.75f, 0.86f, 1f), 1.35f, 9f);
            CreateLight("Fluorescent B", LightType.Point, interior + anchors.Right * 1.8f + anchors.Forward * 2.2f, Quaternion.identity, new Color(0.72f, 0.84f, 0.95f), 1.1f, 8f);
            CreateLight("Counter Lamp", LightType.Point, anchors.CounterTopCenter + Vector3.up * 0.85f, Quaternion.identity, new Color(1f, 0.92f, 0.75f), 1.4f, 4.5f);
            Vector3 pump = anchors.DoorOutside + Vector3.up * 2.6f + anchors.Forward * -1.5f;
            CreateLight("Pump Glow", LightType.Point, pump, Quaternion.identity, new Color(1f, 0.55f, 0.22f), 2.2f, 12f);

            Beep = ProceduralAudio.Tone("scan_beep", 1480f, 0.09f, 0.3f, 18f);
            Gunshot = ProceduralAudio.NoiseBurst("gunshot", 0.28f, 0.7f);
            Cash = ProceduralAudio.Tone("cash", 880f, 0.22f, 0.28f, 7f);
            Chime = ProceduralAudio.Chime();
            Deny = ProceduralAudio.Tone("deny", 180f, 0.25f, 0.3f, 6f);
            Reload = ProceduralAudio.Tone("reload", 420f, 0.12f, 0.25f, 10f);

            _hum = gameObject.AddComponent<AudioSource>();
            _hum.clip = ProceduralAudio.Hum("station_hum");
            _hum.loop = true;
            _hum.volume = 0.35f;
            _hum.spatialBlend = 0f;
            _hum.Play();

            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.spatialBlend = 0.2f;
            _oneShot.playOnAwake = false;
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip == null || _oneShot == null) return;
            _oneShot.PlayOneShot(clip, volume);
        }

        void CreateLight(string name, LightType type, Vector3 pos, Quaternion rot, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = type == LightType.Directional ? LightShadows.Soft : LightShadows.None;
        }
    }
}
