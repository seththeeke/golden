using System;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>Generates each cue's placeholder clip in code, the same every run (docs/specs/12-audio-feedback.md rule 3.4).</summary>
    public static class PlaceholderClipFactory
    {
        /// <summary>Samples per second of every placeholder clip.</summary>
        public const int SampleRate = 44100;

        private const double FadeSeconds = 0.005;
        private const double LoopCrossfadeSeconds = 0.010;

        /// <summary>A new mono 44,100 Hz clip for <paramref name="cue"/>; the caller owns and destroys it.</summary>
        public static AudioClip Create(AudioCueId cue)
        {
            var samples = Samples(cue);
            var clip = AudioClip.Create($"Placeholder{cue}", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>The clip's samples, shaped, faded and scaled to the cue's peak.</summary>
        internal static float[] Samples(AudioCueId cue)
        {
            var random = new System.Random((int)cue);
            var raw = cue switch
            {
                AudioCueId.FOOTSTEP => Decay(LowPass(Noise(random, Count(0.08)), 0.2), 0.02),
                AudioCueId.JUMP => Decay(Sweep(Count(0.12), 300, 500), 0.05),
                AudioCueId.LAND => LandSound(random, Count(0.15)),
                AudioCueId.TOOL_SWING => HalfSine(HighPass(Noise(random, Count(0.1)), 0.1)),
                AudioCueId.COLLECT_USE => Decay(Sine(Count(0.06), 1200), 0.015),
                AudioCueId.COLLECT_LOOP => LoopSound(random),
                AudioCueId.COLLECT_DENIED => Square(Count(0.15), 110),
                AudioCueId.CONTAINER_WARNING => Decay(Sine(Count(0.2), 880), 0.08),
                AudioCueId.DEPOSIT => Concat(Normalized(LandSound(random, Count(0.1))), Decay(Sweep(Count(0.3), 660, 990), 0.12)),
                AudioCueId.PURCHASE => Concat(Decay(Sine(Count(0.15), 784), 0.06), Decay(Sine(Count(0.15), 1047), 0.06)),
                AudioCueId.PURCHASE_DENIED => Square(Count(0.25), 110),
                AudioCueId.UI_OPEN => Sine(Count(0.05), 1500),
                AudioCueId.UI_CLOSE => Sine(Count(0.05), 1000),
                AudioCueId.DOOR_OPEN => HalfSine(SweptLowPass(Noise(random, Count(0.4)), 0.05, 0.3)),
                AudioCueId.SIGN_DROP => Concat(Decay(LowPass(Noise(random, Count(0.1)), 0.3), 0.03), Decay(LowPass(Noise(random, Count(0.2)), 0.1), 0.05)),
                AudioCueId.BOSS_BARK => Decay(Concat(Sweep(Count(0.08), 420, 260), Decay(LowPass(Noise(random, Count(0.14)), 0.25), 0.06)), 0.12),
                AudioCueId.BOSS_ROAR => HalfSine(Mix(Sweep(Count(1.2), 180, 90), LowPass(Noise(random, Count(1.2)), 0.08))),
                AudioCueId.BOSS_WHIMPER => HalfSine(Sweep(Count(0.6), 900, 600)),
                AudioCueId.HAIRBALL_LAUNCH => HalfSine(SweptLowPass(Noise(random, Count(0.25)), 0.4, 0.05)),
                AudioCueId.HAIRBALL_LAND => Decay(LowPass(Noise(random, Count(0.2)), 0.06), 0.05),
                AudioCueId.SPLAT => Decay(Mix(LowPass(Noise(random, Count(0.35)), 0.15), Sweep(Count(0.35), 200, 80)), 0.1),
                AudioCueId.BOSS_PHASE_WON => Concat(Concat(Decay(Sine(Count(0.12), 659), 0.05), Decay(Sine(Count(0.12), 784), 0.05)), Decay(Sine(Count(0.24), 1047), 0.1)),
                AudioCueId.VICTORY_RISE => HalfSine(Sweep(Count(2.0), 220, 880)),
                AudioCueId.FIND_POP => Concat(Normalized(Decay(LowPass(Noise(random, Count(0.03)), 0.15), 0.03)), Decay(Sweep(Count(0.15), 500, 900), 0.06)),
                AudioCueId.FIND_PICKUP => Concat(Decay(Chime(Count(0.1), 1319), 0.08), Decay(Chime(Count(0.25), 1760), 0.08)),
                _ => throw new ArgumentOutOfRangeException(nameof(cue), cue, "has no placeholder"),
            };

            if (cue != AudioCueId.COLLECT_LOOP)
            {
                Fade(raw);
            }

            return Scale(raw, Peak(cue));
        }

        private static double Peak(AudioCueId cue) => cue switch
        {
            AudioCueId.FOOTSTEP => 0.6,
            AudioCueId.JUMP => 0.5,
            AudioCueId.LAND => 0.8,
            AudioCueId.TOOL_SWING => 0.25,
            AudioCueId.COLLECT_USE => 0.5,
            AudioCueId.COLLECT_LOOP => 0.35,
            AudioCueId.COLLECT_DENIED => 0.3,
            AudioCueId.CONTAINER_WARNING => 0.6,
            AudioCueId.DEPOSIT => 0.8,
            AudioCueId.PURCHASE => 0.6,
            AudioCueId.PURCHASE_DENIED => 0.3,
            AudioCueId.UI_OPEN or AudioCueId.UI_CLOSE => 0.4,
            AudioCueId.DOOR_OPEN => 0.4,
            AudioCueId.SIGN_DROP => 0.6,
            AudioCueId.BOSS_BARK => 0.8,
            AudioCueId.BOSS_ROAR => 0.9,
            AudioCueId.BOSS_WHIMPER => 0.5,
            AudioCueId.HAIRBALL_LAUNCH => 0.4,
            AudioCueId.HAIRBALL_LAND => 0.6,
            AudioCueId.SPLAT => 0.8,
            AudioCueId.BOSS_PHASE_WON => 0.6,
            AudioCueId.VICTORY_RISE => 0.5,
            AudioCueId.FIND_POP => 0.5,
            AudioCueId.FIND_PICKUP => 0.6,
            _ => throw new ArgumentOutOfRangeException(nameof(cue), cue, "has no placeholder"),
        };

        private static int Count(double seconds) => (int)Math.Round(seconds * SampleRate);

        private static double[] LandSound(System.Random random, int count) => Decay(LowPass(Noise(random, count), 0.08), 0.04);

        /// <summary>High-passed then low-passed noise whose tail crossfades into its head, so the clip loops without a click.</summary>
        private static double[] LoopSound(System.Random random)
        {
            var length = Count(1.0);
            var overlap = Count(LoopCrossfadeSeconds);
            var extended = LowPass(HighPass(Noise(random, length + overlap), 0.05), 0.5);
            var result = new double[length];
            Array.Copy(extended, result, length);
            for (var i = 0; i < overlap; i++)
            {
                var weight = (double)i / overlap;
                result[i] = (extended[i] * weight) + (extended[length + i] * (1 - weight));
            }

            return result;
        }

        /// <summary>A sine at <paramref name="hertz"/> with its octave at 0.3 of the level.</summary>
        private static double[] Chime(int count, double hertz)
        {
            var tone = Sine(count, hertz);
            var octave = Sine(count, hertz * 2);
            for (var i = 0; i < count; i++)
            {
                tone[i] += 0.3 * octave[i];
            }

            return tone;
        }

        private static double[] Noise(System.Random random, int count)
        {
            var result = new double[count];
            for (var i = 0; i < count; i++)
            {
                result[i] = (random.NextDouble() * 2) - 1;
            }

            return result;
        }

        private static double[] LowPass(double[] input, double coefficient)
        {
            var result = new double[input.Length];
            var state = 0.0;
            for (var i = 0; i < input.Length; i++)
            {
                state += coefficient * (input[i] - state);
                result[i] = state;
            }

            return result;
        }

        /// <summary>A one-pole low-pass whose coefficient rises linearly from <paramref name="fromCoefficient"/> to <paramref name="toCoefficient"/> over the clip.</summary>
        private static double[] SweptLowPass(double[] input, double fromCoefficient, double toCoefficient)
        {
            var result = new double[input.Length];
            var state = 0.0;
            for (var i = 0; i < input.Length; i++)
            {
                var coefficient = fromCoefficient + ((toCoefficient - fromCoefficient) * i / input.Length);
                state += coefficient * (input[i] - state);
                result[i] = state;
            }

            return result;
        }

        private static double[] HighPass(double[] input, double coefficient)
        {
            var low = LowPass(input, coefficient);
            var result = new double[input.Length];
            for (var i = 0; i < input.Length; i++)
            {
                result[i] = input[i] - low[i];
            }

            return result;
        }

        private static double[] Decay(double[] input, double timeConstantSeconds)
        {
            for (var i = 0; i < input.Length; i++)
            {
                input[i] *= Math.Exp(-(double)i / SampleRate / timeConstantSeconds);
            }

            return input;
        }

        private static double[] HalfSine(double[] input)
        {
            for (var i = 0; i < input.Length; i++)
            {
                input[i] *= Math.Sin(Math.PI * i / input.Length);
            }

            return input;
        }

        private static double[] Sine(int count, double hertz)
        {
            var result = new double[count];
            for (var i = 0; i < count; i++)
            {
                result[i] = Math.Sin(2 * Math.PI * hertz * i / SampleRate);
            }

            return result;
        }

        private static double[] Sweep(int count, double fromHertz, double toHertz)
        {
            var result = new double[count];
            var phase = 0.0;
            for (var i = 0; i < count; i++)
            {
                result[i] = Math.Sin(phase);
                var hertz = fromHertz + ((toHertz - fromHertz) * i / count);
                phase += 2 * Math.PI * hertz / SampleRate;
            }

            return result;
        }

        private static double[] Square(int count, double hertz)
        {
            var result = new double[count];
            for (var i = 0; i < count; i++)
            {
                result[i] = Math.Sin(2 * Math.PI * hertz * i / SampleRate) >= 0 ? 1 : -1;
            }

            return result;
        }

        private static double[] Concat(double[] first, double[] second)
        {
            var result = new double[first.Length + second.Length];
            Array.Copy(first, result, first.Length);
            Array.Copy(second, 0, result, first.Length, second.Length);
            return result;
        }

        /// <summary>The two inputs summed sample by sample, each scaled to a peak of 1 first; the shorter one ends early.</summary>
        private static double[] Mix(double[] first, double[] second)
        {
            Normalized(first);
            Normalized(second);
            var result = new double[Math.Max(first.Length, second.Length)];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = (i < first.Length ? first[i] : 0) + (i < second.Length ? second[i] : 0);
            }

            return result;
        }

        private static double[] Normalized(double[] input)
        {
            var max = MaxAbs(input);
            if (max > 0)
            {
                for (var i = 0; i < input.Length; i++)
                {
                    input[i] /= max;
                }
            }

            return input;
        }

        private static void Fade(double[] input)
        {
            var fade = Math.Min(Count(FadeSeconds), input.Length / 2);
            for (var i = 0; i < fade; i++)
            {
                var weight = (double)i / fade;
                input[i] *= weight;
                input[input.Length - 1 - i] *= weight;
            }
        }

        private static float[] Scale(double[] input, double peak)
        {
            var max = MaxAbs(input);
            var factor = max > 0 ? peak / max : 0;
            var result = new float[input.Length];
            for (var i = 0; i < input.Length; i++)
            {
                result[i] = (float)(input[i] * factor);
            }

            return result;
        }

        private static double MaxAbs(double[] input)
        {
            var max = 0.0;
            for (var i = 0; i < input.Length; i++)
            {
                max = Math.Max(max, Math.Abs(input[i]));
            }

            return max;
        }
    }
}
