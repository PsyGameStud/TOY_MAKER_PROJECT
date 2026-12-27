using Core.Services.Configurations.Audio;
using UnityEngine;

namespace Core.Services.Audio
{
    /// <summary>
    /// Временные звуки-заглушки, синтезированные в коде: шорох бумаги, скрип ручки, мотор шредера,
    /// короткие «взял» и «положил». Заменить на записанные звуки, когда они появятся.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int SAMPLE_RATE = 44100;

        /// <summary>Заглушка по имени из <see cref="SfxDefinition.Procedural"/>.</summary>
        public static AudioClip Get(ProceduralClip clip) => clip switch
        {
            ProceduralClip.Rustle => Rustle,
            ProceduralClip.Scratch => Scratch,
            ProceduralClip.Motor => Motor,
            ProceduralClip.Pick => Pick,
            ProceduralClip.Place => Place,
            ProceduralClip.Crinkle => Crinkle,
            ProceduralClip.Crunch => Crunch,
            ProceduralClip.Tap => Tap,
            ProceduralClip.BinThud => BinThud,
            ProceduralClip.Bell => Bell,
            ProceduralClip.Ratchet => Ratchet,
            ProceduralClip.Whoosh => Whoosh,
            ProceduralClip.DoorCreak => DoorCreak,
            ProceduralClip.PhoneRing => PhoneRing,
            ProceduralClip.Pencil => Pencil,
            ProceduralClip.ShredTear => ShredTear,
            ProceduralClip.FireCrackle => FireCrackle,
            ProceduralClip.MotorCough => MotorCough,
            ProceduralClip.MetalThump => MetalThump,
            ProceduralClip.MotorStall => MotorStall,
            ProceduralClip.Stamp => Stamp,
            ProceduralClip.AcceptClick => AcceptClick,
            ProceduralClip.RadioStatic => RadioStatic,
            _ => null,
        };

        private static AudioClip _rustle;
        private static AudioClip _scratch;
        private static AudioClip _motor;
        private static AudioClip _pick;
        private static AudioClip _place;

        public static AudioClip Rustle => _rustle ??= Create("Rustle", 2f, true, RustleSample);
        public static AudioClip Scratch => _scratch ??= Create("PenScratch", 1.5f, true, ScratchSample);
        public static AudioClip Motor => _motor ??= Create("ShredderMotor", 2f, true, MotorSample);
        public static AudioClip Pick => _pick ??= Create("PaperPick", 0.22f, false, PickSample);
        public static AudioClip Place => _place ??= Create("PaperPlace", 0.18f, false, PlaceSample);
        public static AudioClip Crinkle => _crinkle ??= Create("PaperCrinkle", 2f, true, CrinkleSample);
        public static AudioClip Crunch => _crunch ??= Create("PaperCrunch", 0.35f, false, CrunchSample);
        public static AudioClip Tap => _tap ??= Create("PaperBallTap", 0.12f, false, TapSample);
        public static AudioClip BinThud => _binThud ??= Create("BinThud", 0.6f, false, BinThudSample);

        private static AudioClip _crinkle;
        private static AudioClip _crunch;
        private static AudioClip _tap;
        private static AudioClip _binThud;

        private delegate float Sampler(int index, float time, float duration, ref State state);

        private struct State
        {
            public System.Random Random;
            public float Low;
            public float High;
            public float Envelope;
            public float Crackle;
        }

        private static AudioClip Create(string name, float duration, bool loop, Sampler sampler)
        {
            int count = Mathf.RoundToInt(duration * SAMPLE_RATE);
            var data = new float[count];
            var state = new State { Random = new System.Random(name.GetHashCode()) };

            for (int i = 0; i < count; i++)
                data[i] = sampler(i, i / (float)SAMPLE_RATE, duration, ref state);

            if (loop)
            {
                // Сшиваем конец с началом, чтобы петля не щёлкала.
                int fade = Mathf.Min(count / 8, 2000);
                for (int i = 0; i < fade; i++)
                {
                    float k = i / (float)fade;
                    data[i] = data[i] * k + data[count - fade + i] * (1f - k);
                }

                System.Array.Resize(ref data, count - fade);
                count -= fade;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Noise(ref State s) => (float)(s.Random.NextDouble() * 2.0 - 1.0);

        // Шорох: шум в среднем диапазоне + редкие хрусткие щелчки, громкость «дышит».
        private static float RustleSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.35f;
            s.High = n - s.Low;
            if (s.Random.NextDouble() < 0.0015)
                s.Crackle = 1f;
            s.Crackle *= 0.995f;
            float swell = 0.55f + 0.45f * Mathf.PerlinNoise(t * 7f, 0.5f);
            return (s.Low * 0.5f + s.High * 0.25f + Noise(ref s) * s.Crackle * 0.6f) * swell * 0.7f;
        }

        // Скрип ручки: высокочастотный шум с мелкой зернистостью.
        private static float ScratchSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.6f;
            float high = n - s.Low;
            float grain = 0.4f + 0.6f * Mathf.PerlinNoise(t * 90f, 2.3f);
            return high * grain * 0.45f;
        }

        // Мотор: гудение ~100 Гц с гармониками и шумом ножей.
        private static float MotorSample(int i, float t, float d, ref State s)
        {
            float hum = Mathf.Sin(t * 2f * Mathf.PI * 100f) * 0.35f +
                        Mathf.Sin(t * 2f * Mathf.PI * 200f) * 0.18f +
                        Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 50f)) * 0.06f;
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.2f;
            float grind = s.Low * (0.5f + 0.5f * Mathf.PerlinNoise(t * 18f, 7f));
            return (hum + grind * 0.6f) * 0.5f;
        }

        private static float PickSample(int i, float t, float d, ref State s)
        {
            float env = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI) * Mathf.Exp(-t * 6f);
            return RustleSample(i, t, d, ref s) * env * 1.4f;
        }

        // Сминание: плотные хрусткие щелчки поверх шороха.
        private static float CrinkleSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.45f;
            if (s.Random.NextDouble() < 0.012)
                s.Crackle = 0.6f + (float)s.Random.NextDouble() * 0.4f;
            s.Crackle *= 0.985f;
            float swell = 0.5f + 0.5f * Mathf.PerlinNoise(t * 11f, 3.1f);
            return ((n - s.Low) * s.Crackle * 0.9f + s.Low * 0.25f * swell) * 0.8f;
        }

        // Последний хруст: короткий плотный залп щелчков.
        private static float CrunchSample(int i, float t, float d, ref State s)
        {
            float env = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 300f);
            return CrinkleSample(i, t, d, ref s) * env * 1.6f;
        }

        // Комок обо что-то: глухой бумажный стук.
        private static float TapSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.15f;
            float env = Mathf.Exp(-t * 45f) * Mathf.Clamp01(t * 800f);
            return (s.Low * 2.4f + (n - s.Low) * 0.3f) * env;
        }

        // Попадание в урну: шорох влёта и гулкий удар о жесть.
        private static float BinThudSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.1f;
            float knock = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t * 600f);
            float ring = Mathf.Sin(t * 2f * Mathf.PI * 180f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 437f) * 0.25f +
                         Mathf.Sin(t * 2f * Mathf.PI * 811f) * 0.12f;
            float rustle = (n - s.Low) * Mathf.Exp(-t * 6f) * 0.35f;
            return (s.Low * 1.6f * knock + ring * Mathf.Exp(-t * 7f) * 0.35f + rustle) * 0.9f;
        }

        // Лист ложится: мягкий хлопок воздуха.
        private static float PlaceSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.08f;
            float env = Mathf.Exp(-t * 30f) * Mathf.Clamp01(t * 400f);
            return (s.Low * 2.2f + n * 0.08f) * env;
        }

        // --- Звонок, храповик, воздух ---

        private static AudioClip _bell;
        private static AudioClip _ratchet;
        private static AudioClip _whoosh;

        public static AudioClip Bell => _bell ??= Create("TypewriterBell", 1.2f, false, BellSample);
        public static AudioClip Ratchet => _ratchet ??= Create("TypewriterRatchet", 0.06f, false, RatchetSample);
        public static AudioClip Whoosh => _whoosh ??= Create("PneumaticWhoosh", 1.1f, false, WhooshSample);

        // Звоночек конца строки.
        private static float BellSample(int i, float t, float d, ref State s)
        {
            float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 2000f);
            float tone = Mathf.Sin(t * 2f * Mathf.PI * 2093f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 5150f) * 0.18f * Mathf.Exp(-t * 9f) +
                         Mathf.Sin(t * 2f * Mathf.PI * 2100.5f) * 0.3f;
            return tone * env * 0.6f;
        }

        // Щелчок храповика (листаем фамилии).
        private static float RatchetSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.3f;
            return (n - s.Low) * Mathf.Exp(-t * 220f) * 0.8f + Mathf.Sin(t * 2f * Mathf.PI * 3100f) * Mathf.Exp(-t * 120f) * 0.2f;
        }

        // Капсулу засасывает в трубу: нарастающий и уходящий свист воздуха.
        private static float WhooshSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            float k = 0.02f + 0.25f * Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI);
            s.Low += (n - s.Low) * k;
            float env = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI);
            float pop = t < 0.05f ? Mathf.Exp(-t * 80f) * 0.6f : 0f;
            return (s.Low * 1.8f * env * env) + pop * n;
        }

        // --- Скрип ---

        private static AudioClip _doorCreak;

        public static AudioClip DoorCreak => _doorCreak ??= Create("DoorCreak", 2.4f, false, DoorCreakSample);

        // Скрип петель: «смычок» с плавающей высотой и шершавым трением.
        private static float DoorCreakSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            float u = t / d;
            float pitch = 380f + Mathf.Sin(u * 7.3f) * 90f + Mathf.Sin(u * 23f) * 25f + u * 120f;
            s.Envelope += pitch / SAMPLE_RATE;
            if (s.Envelope >= 1f)
                s.Envelope -= 1f;
            float saw = s.Envelope * 2f - 1f;
            // Прерывистость трения: скрип то цепляет, то срывается.
            float grip = Mathf.Clamp01(Mathf.Sin(u * 61f) * 0.5f + 0.6f + n * 0.25f);
            s.Low += (saw * grip - s.Low) * 0.35f;
            float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * Mathf.Clamp01(t * 20f);
            return (s.Low * 0.7f + n * 0.05f) * env;
        }

        // --- Телефон -----------------------------------------------------

        private static AudioClip _phoneRing;

        /// <summary>Звонок: 2 с трели, 2 с тишины (петля).</summary>
        public static AudioClip PhoneRing => _phoneRing ??= Create("PhoneRing", 4f, true, PhoneRingSample);

        // Электромеханический звонок: молоточек бьёт по двум чашкам ~20 раз в секунду.
        private static float PhoneRingSample(int i, float t, float d, ref State s)
        {
            if (t > 2f)
                return 0f;
            float strike = (t * 20f) % 1f;
            float env = Mathf.Exp(-strike * 6f) * Mathf.Clamp01(t * 30f) * Mathf.Clamp01((2f - t) * 30f);
            float bells = Mathf.Sin(t * 2f * Mathf.PI * 1180f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 1430f) * 0.4f +
                          Mathf.Sin(t * 2f * Mathf.PI * 3020f) * 0.12f;
            return bells * (0.35f + env * 0.65f) * 0.55f;
        }

        // --- Карандаш ---

        private static AudioClip _pencil;

        /// <summary>Грифель царапает карточку (петля).</summary>
        public static AudioClip Pencil => _pencil ??= Create("PencilScratch", 1.2f, true, PencilSample);

        // Короткие штрихи грифеля с паузами — будто кто-то торопливо пишет.
        private static float PencilSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.5f;
            float hiss = n - s.Low;
            float stroke = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 4.5f + Mathf.Sin(t * 7f) * 1.5f));
            float grain = 0.5f + 0.5f * Mathf.PerlinNoise(t * 140f, 4.1f);
            return hiss * stroke * grain * 0.35f;
        }

        public static AudioClip ShredTear =>_shredTear ??= Create("ShredTear", 2f, true, ShredTearSample);
        private static AudioClip _shredTear;

        // Ножи рвут бумагу: частый сухой хруст с ритмом зубьев.
        private static float ShredTearSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.35f;
            float crisp = n - s.Low;
            float teeth = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 31f));
            if (s.Random.NextDouble() < 0.004)
                s.Crackle = 1f;
            s.Crackle *= 0.97f;
            return crisp * teeth * 0.45f + n * s.Crackle * 0.3f;
        }

        public static AudioClip FireCrackle =>_fireCrackle ??= Create("FireCrackle", 3f, true, FireCrackleSample);
        private static AudioClip _fireCrackle;
        public static AudioClip MotorCough => _motorCough ??= Create("MotorCough", 0.9f, false, MotorCoughSample);
        private static AudioClip _motorCough;
        public static AudioClip MetalThump => _metalThump ??= Create("MetalThump", 0.4f, false, MetalThumpSample);
        private static AudioClip _metalThump;
        public static AudioClip MotorStall => _motorStall ??= Create("MotorStall", 1.1f, false, MotorStallSample);
        private static AudioClip _motorStall;

        public static AudioClip Stamp => _stamp ??= Create("Stamp", 0.45f, false, StampSample);
        private static AudioClip _stamp;
        public static AudioClip AcceptClick => _acceptClick ??= Create("AcceptClick", 0.12f, false, AcceptClickSample);
        private static AudioClip _acceptClick;
        public static AudioClip RadioStatic => _radioStatic ??= Create("RadioStatic", 3f, true, RadioStaticSample);
        private static AudioClip _radioStatic;

        // Помехи: ровное шипение, которое то наплывает, то уходит, и редкие щелчки.
        private static float RadioStaticSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.3f;
            float swell = 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI / d * 2f);
            if (s.Random.NextDouble() < 0.0002)
                s.Crackle = 1f;
            s.Crackle *= 0.99f;
            return s.Low * swell * 0.6f + n * s.Crackle * 0.4f;
        }

        // Штамп: глухой удар резины о бумагу на столе и короткий деревянный отзвук ручки.
        private static float StampSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.06f;
            float thud = s.Low * Mathf.Exp(-t * 28f) * Mathf.Clamp01(t * 900f) * 4f;
            float body = Mathf.Sin(t * 2f * Mathf.PI * 95f) * Mathf.Exp(-t * 22f) * 0.6f;
            float knock = Mathf.Sin(t * 2f * Mathf.PI * 640f) * Mathf.Exp(-t * 60f) * 0.25f;
            return (thud + body + knock) * 0.8f;
        }

        // Щелчок принятия: сухой короткий щелчок, как дырокол или тумблер.
        private static float AcceptClickSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            float click = Mathf.Sin(t * 2f * Mathf.PI * 1800f) * Mathf.Exp(-t * 120f);
            float snap = n * Mathf.Exp(-t * 200f);
            return (click * 0.6f + snap * 0.5f) * 0.8f;
        }

        // Огонь: глухой рокот + частые сухие щелчки.
        private static float FireCrackleSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.02f;
            float roar = s.Low * (0.6f + 0.4f * Mathf.PerlinNoise(t * 3f, 1.7f)) * 2.2f;
            if (s.Random.NextDouble() < 0.0016)
                s.Crackle = 0.6f + (float)s.Random.NextDouble() * 0.6f;
            s.Crackle *= 0.985f;
            return roar * 0.5f + n * s.Crackle * 0.5f;
        }

        // Мотор пытается завестись: три рывка, каждый глохнет.
        private static float MotorCoughSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            float burst = 0f;
            for (int k = 0; k < 3; k++)
            {
                float local = t - (0.05f + k * 0.27f);
                if (local > 0f)
                    burst += Mathf.Exp(-local * 9f) * Mathf.Clamp01(local * 60f);
            }

            s.High += (55f + 25f * burst) / SAMPLE_RATE;
            float saw = (s.High - Mathf.Floor(s.High)) * 2f - 1f;
            s.Low += (saw + n * 0.4f - s.Low) * 0.2f;
            return s.Low * burst * 0.8f;
        }

        // Удар ладонью по железному корпусу.
        private static float MetalThumpSample(int i, float t, float d, ref State s)
        {
            float n = Noise(ref s);
            s.Low += (n - s.Low) * 0.08f;
            float thud = s.Low * Mathf.Exp(-t * 30f) * 3f;
            float ring = (Mathf.Sin(t * 2f * Mathf.PI * 410f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 1130f) * 0.25f) * Mathf.Exp(-t * 11f);
            return (thud + ring * 0.6f) * 0.8f;
        }

        // Мотор захлёбывается и глохнет: высота падает, звук рвётся.
        private static float MotorStallSample(int i, float t, float d, ref State s)
        {
            float k = t / d;
            s.High += Mathf.Lerp(120f, 30f, k * k) / SAMPLE_RATE;
            float saw = (s.High - Mathf.Floor(s.High)) * 2f - 1f;
            float n = Noise(ref s);
            float chop = Mathf.PerlinNoise(t * 28f, 0.4f) > 0.35f ? 1f : 0.3f;
            s.Low += (saw + n * 0.5f - s.Low) * 0.25f;
            return s.Low * chop * (1f - k) * 0.9f;
        }
    }
}
