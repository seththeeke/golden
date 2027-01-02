using Golden.Core.Boss;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Goldie's procedural animation (docs/specs/31-goldie-art.md rule 3.3.4): a pose per action at its running time, in degrees and
    /// model meters over her rest pose. Legs swing positive to send a paw back; a jaw, a lid or a head opens, closes or dips by a positive
    /// pitch. <see cref="GoldieView"/> blends each action's pose into the next and adds the eyes, the blinks and the impulses.
    /// </summary>
    public static class GoldieMotion
    {
        /// <summary>Barks in her intro bark: three woofs, at these seconds of the bark.</summary>
        public static readonly float[] BarkTimes = { 0.25f, 0.9f, 1.55f };

        /// <summary>When the wet-dog shake of her growth starts and ends, and when she barks at its end.</summary>
        public const float ShakeStart = 0.9f, ShakeEnd = 2.15f, GrowBark = 2.3f;

        /// <summary>When she rears up to roar.</summary>
        public const float RoarAt = 0.55f;

        /// <summary>Digging strokes a second.</summary>
        public const float DigHertz = 5f;

        /// <summary>A pose's face: how closed her eyes are, and how happy or angry her lids look, each 0 to 1.</summary>
        public struct Face
        {
            public float Closure, Happy, Angry;
        }

        /// <summary>What shapes a pose beyond the action and its time.</summary>
        public struct Context
        {
            /// <summary>Yaw and pitch toward the player from her head, in degrees.</summary>
            public float LookYaw, LookPitch;

            /// <summary>How hard she just hurled, 1 at a launch, falling away.</summary>
            public float Hurl;

            /// <summary>How far she rolls over, for the concession.</summary>
            public float Roll;
        }

        /// <summary>Writes the pose of <paramref name="action"/> at <paramref name="t"/> seconds into it (and <paramref name="clock"/> seconds overall) into <paramref name="f"/>; returns her face.</summary>
        public static Face Evaluate(GoldieAction action, float t, float clock, Context ctx, GoldieRig.Frame f)
        {
            f.Clear();
            var lids = 0.12f;
            var brows = 0f;
            var angry = 0f;
            var look = 0.35f;
            switch (action)
            {
                case GoldieAction.STROLL:
                    Trot(f, clock, 2.2f, 24f, 38f);
                    Wag(f, clock, 2.6f, 38f, -30f);
                    Perk(f, 0.4f);
                    look = 0.5f;
                    break;
                case GoldieAction.RUN:
                    Gallop(f, clock);
                    break;
                case GoldieAction.BOUND:
                    Bound(f, clock);
                    break;
                case GoldieAction.LOOK:
                    f.Rotate(GoldieRig.Head, 0f, 0f, Mathf.Sin(t * Mathf.PI * 1.1f) * 20f);
                    Perk(f, 1f);
                    Wag(f, clock, 1.8f, 45f, -35f);
                    brows = 1f;
                    look = 0.8f;
                    lids = 0.05f;
                    break;
                case GoldieAction.BARK:
                    Bark(f, t, clock);
                    brows = 0.8f;
                    look = 0.7f;
                    break;
                case GoldieAction.PANT:
                    Sit(f);
                    f.Rotate(GoldieRig.Jaw, 24f + (Mathf.Sin(clock * 18f) * 3f));
                    f.Breath = Mathf.Sin(clock * Mathf.PI * 6f) * 0.03f;
                    Wag(f, clock, 1.4f, 28f, -5f);
                    Perk(f, 0.2f);
                    lids = 0.45f;
                    look = 0.6f;
                    break;
                case GoldieAction.GROW:
                    Grow(f, t, clock);
                    angry = 1f;
                    look = t > ShakeEnd ? 0.8f : 0.2f;
                    break;
                case GoldieAction.DIG:
                    Dig(f, clock);
                    look = 0f;
                    break;
                case GoldieAction.ROAR:
                    Roar(f, t, clock);
                    angry = 1f;
                    look = 0.6f;
                    lids = 0f;
                    break;
                case GoldieAction.HURL:
                    Hurl(f, clock, ctx.Hurl);
                    angry = 1f;
                    look = 0.9f;
                    break;
                case GoldieAction.SHRINK:
                    f.Rotate(GoldieRig.Body, 0f, Ease(Mathf.Clamp01(t / 2f)) * 360f, 0f);
                    f.Rotate(GoldieRig.Head, 0f, 0f, Mathf.Sin(clock * 9f) * 14f);
                    Floppy(f, clock);
                    lids = 0.6f;
                    look = 0f;
                    break;
                case GoldieAction.BELLY_UP:
                    BellyUp(f, t, clock, ctx.Roll);
                    lids = 0.5f;
                    brows = 0.6f;
                    look = 0.4f;
                    break;
                case GoldieAction.ASLEEP:
                    Asleep(f, clock);
                    lids = 1f;
                    look = 0f;
                    break;
            }

            return Finish(f, ctx, lids, brows, angry, look, action is GoldieAction.PANT or GoldieAction.BELLY_UP ? 0.8f : 0f);
        }

        /// <summary>Writes Goldie's pose at a story spot (docs/specs/20-goldie-story.md section 2) in <paramref name="mood"/>; returns her face.</summary>
        public static Face EvaluateSpot(Golden.Core.Goldie.GoldieSpotPose pose, Golden.Core.Goldie.GoldieMood mood, float t, float clock, Context ctx, GoldieRig.Frame f)
        {
            f.Clear();
            var playful = mood == Golden.Core.Goldie.GoldieMood.PLAYFUL;
            var impatient = mood == Golden.Core.Goldie.GoldieMood.IMPATIENT;
            var brows = impatient ? 0f : 0.6f;
            var angry = impatient ? 0.7f : 0f;
            var happy = playful ? 0.7f : 0.2f;
            var lids = 0.08f;
            var look = 0.9f;
            switch (pose)
            {
                case Golden.Core.Goldie.GoldieSpotPose.PRESS_GLASS:
                    PressGlass(f, clock, impatient);
                    happy = playful ? 0.9f : happy;
                    look = 0.2f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.HANG_PEEK:
                    HangPeek(f, clock);
                    brows = impatient ? 0f : 1f;
                    look = 1f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.PEEK_OVER:
                    PawsUp(f, clock, impatient);
                    look = 0.9f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.SPRAWL:
                    BellyUp(f, 5f, clock, 1f);
                    happy = 0.9f;
                    look = 0.5f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.BOUNCE:
                    Bounce(f, clock, impatient ? 1.2f : playful ? 1.8f : 1.5f);
                    look = 0.7f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.MOONWALK:
                    // Walking backwards: her trot run in reverse, casual, tail up, eyes on the player.
                    Trot(f, -clock, impatient ? 2.6f : 1.8f, 24f, 38f);
                    Wag(f, clock, 1.6f, 30f, -30f);
                    Perk(f, 0.3f);
                    look = 0.8f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.RUN_ALONG:
                    Gallop(f, clock);
                    look = 0.9f;
                    break;
                case Golden.Core.Goldie.GoldieSpotPose.PEEK_LEFT:
                case Golden.Core.Goldie.GoldieSpotPose.PEEK_RIGHT:
                    Peek(f, clock, pose == Golden.Core.Goldie.GoldieSpotPose.PEEK_RIGHT ? 1f : -1f);
                    brows = 1f;
                    look = 1f;
                    break;
                default:
                    if (playful)
                    {
                        Sit(f);
                        f.Rotate(GoldieRig.Jaw, 22f + (Mathf.Sin(clock * 18f) * 3f));
                        f.Breath = Mathf.Sin(clock * Mathf.PI * 6f) * 0.03f;
                        Wag(f, clock, 1.6f, 30f, -5f);
                    }
                    else
                    {
                        f.Rotate(GoldieRig.Head, 0f, 0f, Mathf.Sin(clock * 1.3f) * (impatient ? 4f : 16f));
                        Perk(f, impatient ? 0.3f : 1f);
                        Wag(f, clock, impatient ? 0.8f : 1.8f, impatient ? 10f : 40f, impatient ? -5f : -35f);
                        if (impatient)
                        {
                            // A huff and a paw stamp every few seconds.
                            var huff = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 1.7f)), 24f);
                            f.Rotate(GoldieRig.Jaw, 6f + (20f * huff));
                            f.Rotate(GoldieRig.LegFR, -30f * huff);
                        }
                    }

                    break;
            }

            return Finish(f, ctx, lids, brows, angry, look, happy);
        }

        private static Face Finish(GoldieRig.Frame f, Context ctx, float lids, float brows, float angry, float look, float happy)
        {
            // The eyes follow the player, the head part of the way.
            var yaw = Mathf.Clamp(ctx.LookYaw, -60f, 60f);
            var pitch = Mathf.Clamp(ctx.LookPitch, -30f, 30f);
            f.Rotate(GoldieRig.Head, -pitch * look * 0.5f, yaw * look * 0.6f, 0f);
            var eyeYaw = Mathf.Clamp(yaw * (1f - (look * 0.6f)), -28f, 28f);
            var eyePitch = Mathf.Clamp(pitch * (1f - (look * 0.5f)), -18f, 18f);
            f.Rotate(GoldieRig.EyeL, -eyePitch, eyeYaw, 0f);
            f.Rotate(GoldieRig.EyeR, -eyePitch, eyeYaw, 0f);

            // Brows: raised in curiosity, knitted in anger.
            f.Offsets[GoldieRig.BrowL] = new Vector3(0f, (brows * 0.008f) - (angry * 0.004f), 0f);
            f.Offsets[GoldieRig.BrowR] = f.Offsets[GoldieRig.BrowL];
            f.Rotate(GoldieRig.BrowL, 0f, 0f, (brows * 8f) - (angry * 26f));
            f.Rotate(GoldieRig.BrowR, 0f, 0f, (-brows * 8f) + (angry * 26f));
            return new Face { Closure = Mathf.Clamp01(lids), Happy = happy, Angry = angry };
        }

        /// <summary>On all fours with her head bowed, the flat top of her skull pushed against the glass, leaning into it and rubbing it slowly side to side, eyes rolled up at the player, tail going; impatient, she shoves harder and stamps.</summary>
        private static void PressGlass(GoldieRig.Frame f, float clock, bool impatient)
        {
            var push = 0.5f + (0.5f * Mathf.Sin(clock * 1.3f));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.02f, 0.03f * push);
            f.Rotate(GoldieRig.Body, 8f);
            var stamp = impatient ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 2.2f)), 12f) * 30f : 0f;
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -16f - stamp, 10f + stamp);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -16f, 10f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 18f, 14f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 18f, 14f);
            var rub = Mathf.Sin(clock * 1.7f);
            f.Rotate(GoldieRig.Head, 68f + (4f * push), rub * 7f, rub * 6f);
            f.Offsets[GoldieRig.Head] = new Vector3(0f, -0.02f, 0.03f);
            f.Rotate(GoldieRig.Jaw, 8f + (Mathf.Max(0f, Wave(clock, 0.8f)) * 8f));
            f.Rotate(GoldieRig.EarL, -25f, 0f, -20f);
            f.Rotate(GoldieRig.EarR, -25f, 0f, 20f);
            Wag(f, clock, impatient ? 1.4f : 3f, impatient ? 20f : 48f, -30f);
            f.Breath = Wave(clock, 2.2f) * 0.025f;
        }

        /// <summary>Reared up with her front paws over a hedge's top and her head above it; impatient, she paws at it.</summary>
        private static void PawsUp(GoldieRig.Frame f, float clock, bool impatient)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(0f, 0.12f, 0.05f);
            f.Rotate(GoldieRig.Body, -42f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 32f, 35f, -5f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 32f, 35f, 5f);
            var paw = impatient ? Mathf.Max(0f, Wave(clock, 2.4f)) * 25f : 0f;
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -70f - paw, 75f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -70f + (paw * 0.5f), 75f);
            f.Rotate(GoldieRig.Head, 30f, 0f, Mathf.Sin(clock * 1.2f) * 12f);
            Perk(f, 0.8f);
            f.Rotate(GoldieRig.Jaw, 10f);
            Wag(f, clock, 2.4f, 40f, -30f);
            f.Breath = Wave(clock, 2.5f) * 0.025f;
        }

        /// <summary>Bouncing on a bed: up and down at <paramref name="hertz"/>, paws tucked in the air, ears flying, tongue out.</summary>
        private static void Bounce(GoldieRig.Frame f, float clock, float hertz)
        {
            var hop = Mathf.Abs(Mathf.Sin(clock * Mathf.PI * hertz));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, (hop * 0.32f) - 0.04f, 0f);
            f.Rotate(GoldieRig.Body, Mathf.Sin(clock * Mathf.PI * hertz * 2f) * 5f);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -25f * hop, 60f * hop);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -25f * hop, 60f * hop);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 25f * hop, 55f * hop);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 25f * hop, 55f * hop);
            var fly = 1f - hop;
            f.Rotate(GoldieRig.EarL, -50f * hop + (30f * fly), 0f, -40f * hop);
            f.Rotate(GoldieRig.EarR, -50f * hop + (30f * fly), 0f, 40f * hop);
            f.Rotate(GoldieRig.Jaw, 18f);
            Wag(f, clock, 3f, 45f, -35f);
        }

        /// <summary>Peeking around a corner: her body held back behind it, leaning out to one side (<paramref name="side"/> +1 her right), head tilted, ears up.</summary>
        private static void Peek(GoldieRig.Frame f, float clock, float side)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(-side * 0.1f, -0.02f, 0f);
            f.Rotate(GoldieRig.Body, 0f, side * 18f, side * 8f);
            f.Offsets[GoldieRig.Head] = new Vector3(side * 0.05f, 0f, 0.02f);
            f.Rotate(GoldieRig.Head, 6f, side * 30f, -side * (26f + (Mathf.Sin(clock * 1.4f) * 6f)));
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -6f, 8f, side * 6f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -6f, 8f, side * 6f);
            Perk(f, 1f);
            Wag(f, clock, 2f, 25f, -30f);
        }

        /// <summary>Hanging upside down (the view turns her over) with her head peering in: paws tucked, ears dangling toward the ground, a slow curious sway.</summary>
        private static void HangPeek(GoldieRig.Frame f, float clock)
        {
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -60f, 80f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -60f, 80f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 40f, 60f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 40f, 60f);
            var sway = Mathf.Sin(clock * 0.9f);
            f.Rotate(GoldieRig.Head, -28f, 0f, sway * 18f);
            // Upside down, her ears flop the other way, toward the floor.
            f.Rotate(GoldieRig.EarL, 0f, 0f, 160f + (sway * 10f));
            f.Rotate(GoldieRig.EarR, 0f, 0f, -160f + (sway * 10f));
            f.Rotate(GoldieRig.Jaw, 12f);
            f.Rotate(GoldieRig.Tail, -30f, Wave(clock, 1.4f) * 30f, 0f);
        }

        private static float Ease(float t) => t * t * (3f - (2f * t));

        private static float Wave(float clock, float hertz, float phase = 0f) => Mathf.Sin(((clock * hertz) + phase) * Mathf.PI * 2f);

        private static void Leg(GoldieRig.Frame f, int upper, int lower, float swing, float bend, float splay = 0f)
        {
            f.Rotate(upper, swing, 0f, splay);
            f.Rotate(lower, bend);
        }

        private static void Wag(GoldieRig.Frame f, float clock, float hertz, float degrees, float lift)
        {
            var wag = Wave(clock, hertz) * degrees;
            f.Rotate(GoldieRig.Tail, lift, wag, 0f);
            f.Rotate(GoldieRig.TailTip, 0f, Wave(clock, hertz, -0.15f) * degrees * 0.6f, 0f);
        }

        private static void Perk(GoldieRig.Frame f, float amount)
        {
            f.Rotate(GoldieRig.EarL, -20f * amount, 0f, -28f * amount);
            f.Rotate(GoldieRig.EarR, -20f * amount, 0f, 28f * amount);
        }

        private static void Floppy(GoldieRig.Frame f, float clock)
        {
            f.Rotate(GoldieRig.EarL, Wave(clock, 3f) * 25f, 0f, -Wave(clock, 2.2f) * 30f);
            f.Rotate(GoldieRig.EarR, Wave(clock, 3f, 0.3f) * 25f, 0f, Wave(clock, 2.2f, 0.3f) * 30f);
        }

        private static void EarsBack(GoldieRig.Frame f, float clock, float amount)
        {
            var flutter = Wave(clock, 9f) * 10f * amount;
            f.Rotate(GoldieRig.EarL, (70f * amount) + flutter, 0f, -20f * amount);
            f.Rotate(GoldieRig.EarR, (70f * amount) - flutter, 0f, 20f * amount);
        }

        /// <summary>A trot: diagonal pairs in step, a bob in the body and a nod in the head.</summary>
        private static void Trot(GoldieRig.Frame f, float clock, float hertz, float swing, float bend)
        {
            float[] phase = { 0f, 0.5f, 0.5f, 0f };
            for (var i = 0; i < 4; i++)
            {
                var p = Wave(clock, hertz, phase[i]);
                var lift = Mathf.Max(0f, Wave(clock, hertz, phase[i] + 0.25f));
                Leg(f, GoldieRig.LegFL + i, GoldieRig.PawFL + i, p * swing, lift * bend);
            }

            f.Offsets[GoldieRig.Body] = new Vector3(0f, Mathf.Abs(Wave(clock, hertz * 2f)) * 0.012f, 0f);
            f.Rotate(GoldieRig.Head, Wave(clock, hertz * 2f) * 3f);
        }

        /// <summary>The rotary gallop: fronts then hinds, the spine rocking, ears flying back, tail streaming, tongue out.</summary>
        private static void Gallop(GoldieRig.Frame f, float clock)
        {
            const float hertz = 3.2f;
            float[] phase = { 0f, 0.12f, 0.5f, 0.62f };
            for (var i = 0; i < 4; i++)
            {
                var p = Wave(clock, hertz, phase[i]);
                var lift = Mathf.Max(0f, Wave(clock, hertz, phase[i] + 0.25f));
                var front = i < 2;
                Leg(f, GoldieRig.LegFL + i, GoldieRig.PawFL + i, p * (front ? 55f : 50f), lift * (front ? 85f : 70f));
            }

            f.Offsets[GoldieRig.Body] = new Vector3(0f, Mathf.Max(0f, Wave(clock, hertz, 0.1f)) * 0.06f, 0f);
            f.Rotate(GoldieRig.Body, Wave(clock, hertz) * 7f);
            f.Rotate(GoldieRig.Head, 10f + (Wave(clock, hertz, 0.2f) * 6f));
            f.Rotate(GoldieRig.Jaw, 16f);
            EarsBack(f, clock, 1f);
            f.Rotate(GoldieRig.Tail, 25f, Wave(clock, hertz) * 10f, 0f);
            f.Rotate(GoldieRig.TailTip, 10f, Wave(clock, hertz, -0.2f) * 14f, 0f);
            f.Breath = Wave(clock, hertz) * 0.02f;
        }

        /// <summary>Bounding leaps: both fronts reach, both hinds push, the body arcs through the air.</summary>
        private static void Bound(GoldieRig.Frame f, float clock)
        {
            const float hertz = 1.7f;
            var c = Wave(clock, hertz, 0.25f);
            var air = Mathf.Max(0f, Wave(clock, hertz));
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -48f * c, 30f + (40f * Mathf.Max(0f, -c)));
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -44f * c, 30f + (40f * Mathf.Max(0f, -c)));
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 52f * c, 20f + (50f * Mathf.Max(0f, c)));
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 48f * c, 20f + (50f * Mathf.Max(0f, c)));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, air * 0.22f, 0f);
            f.Rotate(GoldieRig.Body, -12f * c);
            f.Rotate(GoldieRig.Jaw, 12f);
            EarsBack(f, clock, air);
            f.Rotate(GoldieRig.Tail, 20f, Wave(clock, hertz * 2f) * 20f, 0f);
        }

        /// <summary>The intro's bark: a play bow, then three woofs, each a thrust of the head and a snap of the jaw.</summary>
        private static void Bark(GoldieRig.Frame f, float t, float clock)
        {
            var bow = Ease(Mathf.Clamp01(t / 0.25f));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.06f * bow, 0f);
            f.Rotate(GoldieRig.Body, 16f * bow);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -55f * bow, 75f * bow);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -55f * bow, 75f * bow);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, -14f * bow, 0f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, -14f * bow, 0f);
            var woof = 0f;
            foreach (var at in BarkTimes)
            {
                var dt = t - at;
                if (dt >= -0.08f && dt < 0.5f)
                {
                    woof = Mathf.Max(woof, dt < 0f ? 1f + (dt / 0.08f) : Mathf.Exp(-dt * 7f));
                }
            }

            f.Rotate(GoldieRig.Head, -30f * woof, 0f, 0f);
            f.Offsets[GoldieRig.Head] = new Vector3(0f, 0f, 0.025f * woof);
            f.Rotate(GoldieRig.Jaw, 4f + (40f * woof));
            f.Rotate(GoldieRig.EarL, 40f * woof, 0f, -15f * woof);
            f.Rotate(GoldieRig.EarR, 40f * woof, 0f, 15f * woof);
            f.Breath = woof * 0.04f;
            Wag(f, clock, 3.2f, 40f, -40f);
        }

        /// <summary>Sitting back on her haunches, chest up, front legs straight.</summary>
        private static void Sit(GoldieRig.Frame f)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.085f, -0.04f);
            f.Rotate(GoldieRig.Body, -24f);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, 20f, 0f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, 20f, 0f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, -62f, 118f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, -62f, 118f);
            f.Rotate(GoldieRig.Head, 14f);
        }

        /// <summary>Powering up: a trembling crouch, a wet-dog shake from nose to tail, then a bark.</summary>
        private static void Grow(GoldieRig.Frame f, float t, float clock)
        {
            var crouch = Ease(Mathf.Clamp01(t / 0.4f)) * (1f - Ease(Mathf.Clamp01((t - ShakeStart) / 0.3f)));
            var tremble = crouch * 3f;
            f.Offsets[GoldieRig.Body] = new Vector3(Mathf.Sin(clock * 53f) * 0.003f * crouch, -0.05f * crouch, 0f);
            f.Rotate(GoldieRig.Body, Mathf.Sin(clock * 47f) * tremble, 0f, Mathf.Sin(clock * 61f) * tremble);
            for (var i = 0; i < 4; i++)
            {
                Leg(f, GoldieRig.LegFL + i, GoldieRig.PawFL + i, (i < 2 ? -10f : 12f) * crouch, 30f * crouch);
            }

            var shake = t > ShakeStart && t < ShakeEnd ? Mathf.Sin((t - ShakeStart) / (ShakeEnd - ShakeStart) * Mathf.PI) : 0f;
            var s = Mathf.Sin(clock * Mathf.PI * 2f * 7f);
            f.Rotate(GoldieRig.Body, 0f, 0f, 26f * s * shake);
            f.Rotate(GoldieRig.Head, 0f, 0f, -40f * s * shake);
            f.Rotate(GoldieRig.EarL, 0f, 0f, -70f * Mathf.Abs(s) * shake);
            f.Rotate(GoldieRig.EarR, 0f, 0f, 70f * Mathf.Abs(s) * shake);
            f.Rotate(GoldieRig.Tail, -20f, 60f * s * shake, 0f);
            f.Rotate(GoldieRig.Jaw, 10f * shake);
            var bark = t > GrowBark ? Mathf.Exp(-(t - GrowBark) * 5f) : 0f;
            f.Rotate(GoldieRig.Head, -32f * bark);
            f.Rotate(GoldieRig.Jaw, 44f * bark);
            f.Breath = (bark * 0.05f) + (shake * 0.02f);
        }

        /// <summary>Digging: front down and butt up, the front paws flinging in turn, the tail going.</summary>
        private static void Dig(GoldieRig.Frame f, float clock)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.03f, 0f);
            f.Rotate(GoldieRig.Body, 22f);
            var a = Wave(clock, DigHertz);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -38f + (55f * a), 35f + (45f * Mathf.Max(0f, a)));
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -38f - (55f * a), 35f + (45f * Mathf.Max(0f, -a)));
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, -14f, 6f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, -14f, 6f);
            f.Rotate(GoldieRig.Head, 26f + (Wave(clock, DigHertz * 2f) * 4f));
            f.Rotate(GoldieRig.EarL, -15f, 0f, -10f);
            f.Rotate(GoldieRig.EarR, -15f, 0f, 10f);
            Wag(f, clock, 4f, 45f, -45f);
        }

        /// <summary>The rage: she rears up on her hind legs, front paws churning, head thrown back in a roar.</summary>
        private static void Roar(GoldieRig.Frame f, float t, float clock)
        {
            var rise = Ease(Mathf.Clamp01(t / RoarAt));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, 0.13f * rise, -0.08f * rise);
            f.Rotate(GoldieRig.Body, -44f * rise);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 34f * rise, 30f * rise, -6f * rise);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 34f * rise, 30f * rise, 6f * rise);
            var churn = Wave(clock, 3f);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, (-50f * rise) + (24f * churn * rise), 70f * rise);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, (-50f * rise) - (24f * churn * rise), 70f * rise);
            var roar = t > RoarAt ? 1f : rise;
            f.Rotate(GoldieRig.Head, -22f * roar);
            f.Rotate(GoldieRig.Jaw, (50f * roar) + (Mathf.Sin(clock * 40f) * 3f * roar));
            EarsBack(f, clock, roar);
            f.Rotate(GoldieRig.Tail, -40f * roar, Wave(clock, 6f) * 15f, 0f);
            f.Breath = roar * 0.05f;
        }

        /// <summary>Hurling: a wide braced stance; each launch snaps her head up and forward with her jaw wide.</summary>
        private static void Hurl(GoldieRig.Frame f, float clock, float hurl)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.02f, 0f);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -12f, 10f, -9f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -12f, 10f, 9f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, 10f, 10f, -7f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, 10f, 10f, 7f);
            f.Rotate(GoldieRig.Body, 6f - (10f * hurl));
            f.Rotate(GoldieRig.Head, 12f - (48f * hurl));
            f.Offsets[GoldieRig.Head] = new Vector3(0f, 0f, 0.03f * hurl);
            f.Rotate(GoldieRig.Jaw, 6f + (46f * hurl) + (Mathf.Sin(clock * 30f) * 2f));
            EarsBack(f, clock, 0.4f + (0.6f * hurl));
            f.Rotate(GoldieRig.Tail, -35f, Wave(clock, 5f) * 8f, 0f);
            f.Breath = (Wave(clock, 1.2f) * 0.02f) + (hurl * 0.04f);
        }

        /// <summary>Conceding: she rolls onto her back, paws paddling, tongue out, tail thumping.</summary>
        private static void BellyUp(GoldieRig.Frame f, float t, float clock, float roll)
        {
            var over = Mathf.Max(roll, Ease(Mathf.Clamp01(t / 0.9f)));
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.27f * over, 0f);
            f.Rotate(GoldieRig.Body, 0f, 0f, 180f * over);
            for (var i = 0; i < 4; i++)
            {
                var paddle = Wave(clock, 1.6f, i * 0.25f) * 22f * over;
                Leg(f, GoldieRig.LegFL + i, GoldieRig.PawFL + i, (i < 2 ? -30f : 30f) * over + paddle, 60f * over);
            }

            f.Rotate(GoldieRig.Head, 0f, 0f, 26f * over);
            f.Rotate(GoldieRig.Jaw, 20f * over);
            f.Rotate(GoldieRig.Tail, 0f, Wave(clock, 2.2f) * 45f * over, 0f);
            Floppy(f, clock * 0.5f);
            f.Breath = Wave(clock, 1.5f) * 0.03f;
        }

        /// <summary>Asleep: curled on her bed, chin on her paws, breathing slow, an ear twitching now and then.</summary>
        private static void Asleep(GoldieRig.Frame f, float clock)
        {
            f.Offsets[GoldieRig.Body] = new Vector3(0f, -0.24f, 0f);
            Leg(f, GoldieRig.LegFL, GoldieRig.PawFL, -84f, -6f, -4f);
            Leg(f, GoldieRig.LegFR, GoldieRig.PawFR, -84f, -6f, 4f);
            Leg(f, GoldieRig.LegBL, GoldieRig.PawBL, -70f, 125f, -10f);
            Leg(f, GoldieRig.LegBR, GoldieRig.PawBR, -70f, 125f, 10f);
            f.Rotate(GoldieRig.Head, 24f, 12f, 8f);
            f.Offsets[GoldieRig.Head] = new Vector3(0f, -0.06f, 0f);
            var twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 0.7f)), 40f);
            f.Rotate(GoldieRig.EarL, -30f * twitch, 0f, 0f);
            f.Rotate(GoldieRig.Tail, 30f, 85f, 0f);
            f.Rotate(GoldieRig.TailTip, 0f, 40f, 0f);
            f.Breath = Wave(clock, 0.25f) * 0.028f;
        }
    }
}
