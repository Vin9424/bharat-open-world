using UnityEngine;

namespace BharatOpenWorld.Core
{
    /// <summary>
    /// Synthesizes lightweight runtime PCM audio clips so footsteps, engine loops, horn,
    /// brake skid, door clunk, UI clicks, and ambient breeze work immediately before importing foley packs.
    /// </summary>
    public static class SimpleAudioSynthesizer
    {
        private const int SampleRate = 22050;

        public static AudioClip CreateFootstepClip(bool onAsphalt)
        {
            int len = (int)(SampleRate * 0.14f);
            float[] data = new float[len];
            var rng = new System.Random(onAsphalt ? 11 : 29);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * (onAsphalt ? 38f : 26f));
                float thud = Mathf.Sin(2f * Mathf.PI * (onAsphalt ? 115f : 78f) * t) * 0.65f;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * (onAsphalt ? 0.25f : 0.45f);
                data[i] = Mathf.Clamp((thud + grit) * env * 0.55f, -1f, 1f);
            }
            return BuildClip(onAsphalt ? "SFX_Footstep_Asphalt" : "SFX_Footstep_Dirt", data);
        }

        public static AudioClip CreateEngineLoopClip()
        {
            float duration = 0.6f;
            int len = (int)(SampleRate * duration);
            float[] data = new float[len];
            float baseFreq = 52f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float sample =
                    Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.42f +
                    Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t) * 0.26f +
                    Mathf.Sin(2f * Mathf.PI * baseFreq * 3f * t) * 0.12f +
                    Mathf.Sin(2f * Mathf.PI * baseFreq * 4f * t) * 0.06f;
                float pulse = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 13.33f * t);
                data[i] = Mathf.Clamp(sample * pulse * 0.55f, -1f, 1f);
            }
            return BuildClip("SFX_Engine_Loop", data);
        }

        public static AudioClip CreateHornClip()
        {
            int len = (int)(SampleRate * 0.45f);
            float[] data = new float[len];
            // Dual-tone Indian car horn harmonic chord (approx 415 Hz + 520 Hz).
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Min(1f, (0.45f - t) / 0.04f);
                float tone =
                    Mathf.Sin(2f * Mathf.PI * 415f * t) * 0.35f +
                    Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.35f +
                    Mathf.Sin(2f * Mathf.PI * 830f * t) * 0.15f;
                data[i] = Mathf.Clamp(tone * env * 0.55f, -1f, 1f);
            }
            return BuildClip("SFX_Horn_Loop", data);
        }

        public static AudioClip CreateDoorClunkClip()
        {
            int len = (int)(SampleRate * 0.22f);
            float[] data = new float[len];
            var rng = new System.Random(47);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 28f);
                float body = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.7f;
                float latch = (t > 0.06f && t < 0.09f) ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.5f : 0f;
                data[i] = Mathf.Clamp((body * env + latch) * 0.65f, -1f, 1f);
            }
            return BuildClip("SFX_DoorClunk", data);
        }

        public static AudioClip CreateLandingClip()
        {
            int len = (int)(SampleRate * 0.20f);
            float[] data = new float[len];
            var rng = new System.Random(73);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 22f);
                float low = Mathf.Sin(2f * Mathf.PI * 64f * t) * 0.75f;
                float scuff = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f;
                data[i] = Mathf.Clamp((low + scuff) * env * 0.6f, -1f, 1f);
            }
            return BuildClip("SFX_Land", data);
        }

        public static AudioClip CreateUiClickClip()
        {
            int len = (int)(SampleRate * 0.055f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 85f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * env * 0.3f;
            }
            return BuildClip("SFX_UI_Click", data);
        }

        public static AudioClip CreateAmbientWindClip()
        {
            int len = SampleRate * 4;
            float[] data = new float[len];
            var rng = new System.Random(101);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Simple low-pass filter for warm breeze bed.
                prev = Mathf.Lerp(prev, white, 0.035f);
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                // Soft periodic distant bird chirp.
                float chirp = 0f;
                if (t > 1.3f && t < 1.48f)
                {
                    float ct = t - 1.3f;
                    float f = 2200f + ct * 3800f;
                    chirp = Mathf.Sin(2f * Mathf.PI * f * ct) * Mathf.Sin(Mathf.PI * ct / 0.18f) * 0.06f;
                }
                else if (t > 1.56f && t < 1.72f)
                {
                    float ct = t - 1.56f;
                    float f = 2600f - ct * 2100f;
                    chirp = Mathf.Sin(2f * Mathf.PI * f * ct) * Mathf.Sin(Mathf.PI * ct / 0.16f) * 0.05f;
                }
                data[i] = Mathf.Clamp(prev * swell * 0.42f + chirp, -1f, 1f);
            }
            return BuildClip("SFX_Ambient_Village", data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
