using UnityEngine;

namespace Golden.Presentation.Hair
{
    /// <summary>The shape of a hair pile (docs/specs/28-hair-at-scale.md rule 3.2): a low, lumpy heap with a ragged edge, as a height over the pile's model space (unit radius on the floor). HairHeap.hlsl is the same function on the GPU; keep the two identical.</summary>
    public static class HairHeap
    {
        /// <summary>The unit-radius heap of <paramref name="seed"/> at <paramref name="p"/>, before normalization: 0 past its ragged edge.</summary>
        public static float Raw(Vector2 p, uint seed, float lumpiness)
        {
            var r = p.magnitude;
            var a = Mathf.Atan2(p.y, p.x);
            var edge = 0.86f + (0.14f * ((Mathf.Sin((2f * a) + (6.2832f * Rand(seed, 0u))) * 0.5f)
                + (Mathf.Sin((3f * a) + (6.2832f * Rand(seed, 1u))) * 0.35f)
                + (Mathf.Sin((5f * a) + (6.2832f * Rand(seed, 2u))) * 0.15f)));
            var q = r / edge;
            if (q >= 1f)
            {
                return 0f;
            }

            var dome = Mathf.Pow(1f - (q * q), 0.6f);
            // Tufts: a dozen soft clumps of fur heaped together, merging into one ragged mound.
            var lumps = 0f;
            for (var i = 0u; i < 12u; i++)
            {
                var c = ((new Vector2(Rand(seed, 40u + (i * 4u)), Rand(seed, 41u + (i * 4u))) * 2f) - Vector2.one) * 0.62f;
                var rad = 0.16f + (0.24f * Rand(seed, 42u + (i * 4u)));
                var amp = 0.5f + (0.5f * Rand(seed, 43u + (i * 4u)));
                var d = p - c;
                lumps += amp * Mathf.Exp(-Vector2.Dot(d, d) / (rad * rad));
            }

            // Tufts: a finer, lopsided ripple, so the heap is ragged rather than a smooth hill.
            var fine = (Mathf.Sin((p.x * 9f) + (6.2832f * Rand(seed, 30u))) * Mathf.Sin((p.y * 11f) + (6.2832f * Rand(seed, 31u))) * 0.06f)
                + (Mathf.Sin((p.x * 17f) + (p.y * 5f) + (6.2832f * Rand(seed, 32u))) * 0.035f);
            return dome * (0.3f + (lumpiness * 0.55f * lumps) + fine);
        }

        /// <summary>1 over the highest raw point of <paramref name="seed"/>'s heap, so a heap's peak stands at its height.</summary>
        public static float Normalization(uint seed, float lumpiness)
        {
            var peak = 0f;
            for (var x = -20; x <= 20; x++)
            {
                for (var z = -20; z <= 20; z++)
                {
                    peak = Mathf.Max(peak, Raw(new Vector2(x / 20f, z / 20f), seed, lumpiness));
                }
            }

            return peak > 1e-4f ? 1f / peak : 1f;
        }

        /// <summary>Uniform in [0, 1) from <paramref name="seed"/> and <paramref name="k"/>, as the GPU computes it.</summary>
        public static float Rand(uint seed, uint k) => (Hash((seed * 16u) + k) & 0xffffffu) / 16777216f;

        /// <summary>An integer hash, identical on the GPU.</summary>
        public static uint Hash(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7feb352du;
                x ^= x >> 15;
                x *= 0x846ca68bu;
                x ^= x >> 16;
                return x;
            }
        }
    }
}
