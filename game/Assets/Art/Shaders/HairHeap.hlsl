// The shape of a hair pile (docs/specs/28-hair-at-scale.md rule 3.2): a heap of shed fur, low and
// lumpy with a ragged edge, as a height over the pile's model space (unit radius on the floor).
// HairHeap.cs is the same function on the CPU; keep the two identical. heap: x height in model
// units, y seed, z lumpiness, w the seed's normalization (1 / its highest raw point).
#ifndef GOLDEN_HAIR_HEAP_INCLUDED
#define GOLDEN_HAIR_HEAP_INCLUDED

uint HeapHash(uint x)
{
    x ^= x >> 16;
    x *= 0x7feb352du;
    x ^= x >> 15;
    x *= 0x846ca68bu;
    x ^= x >> 16;
    return x;
}

float HeapRand(uint seed, uint k)
{
    return (HeapHash(seed * 16u + k) & 0xffffffu) / 16777216.0;
}

float HeapRaw(float2 p, uint seed, float lumpiness)
{
    float r = length(p);
    float a = atan2(p.y, p.x);
    float edge = 0.86 + 0.14 * (sin(2.0 * a + 6.2832 * HeapRand(seed, 0u)) * 0.5
        + sin(3.0 * a + 6.2832 * HeapRand(seed, 1u)) * 0.35
        + sin(5.0 * a + 6.2832 * HeapRand(seed, 2u)) * 0.15);
    float q = r / edge;
    if (q >= 1.0)
    {
        return 0.0;
    }

    float dome = pow(1.0 - q * q, 0.6);
    // Tufts: a dozen soft clumps of fur heaped together, merging into one ragged mound.
    float lumps = 0.0;
    [unroll] for (uint i = 0u; i < 12u; i++)
    {
        float2 c = (float2(HeapRand(seed, 40u + i * 4u), HeapRand(seed, 41u + i * 4u)) * 2.0 - 1.0) * 0.62;
        float rad = 0.16 + 0.24 * HeapRand(seed, 42u + i * 4u);
        float amp = 0.5 + 0.5 * HeapRand(seed, 43u + i * 4u);
        float2 d = p - c;
        lumps += amp * exp(-dot(d, d) / (rad * rad));
    }

    // Tufts: a finer, lopsided ripple, so the heap is ragged rather than a smooth hill.
    float fine = sin(p.x * 9.0 + 6.2832 * HeapRand(seed, 30u)) * sin(p.y * 11.0 + 6.2832 * HeapRand(seed, 31u)) * 0.06
        + sin(p.x * 17.0 + p.y * 5.0 + 6.2832 * HeapRand(seed, 32u)) * 0.035;
    return dome * (0.3 + lumpiness * 0.55 * lumps + fine);
}

// How much of the hair a bite took at p: 0 untouched, 1 eaten to the floor.
float HeapEaten(float2 p, float4 bites[4], float4 depths)
{
    float eaten = 0.0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float4 bite = bites[i];
        float depth = depths[i];
        if (bite.w > 0.0 && depth > 0.0)
        {
            float dist = length(p - bite.xz);
            eaten = max(eaten, (1.0 - smoothstep(bite.w * 0.35, bite.w, dist)) * depth);
        }
    }

    return eaten;
}

float HeapHeight(float2 p, float4 heap, float4 bites[4], float4 depths)
{
    float h = heap.x * heap.w * HeapRaw(p, (uint)heap.y, heap.z);
    return h * (1.0 - HeapEaten(p, bites, depths) * 0.92);
}

// The surface normal in model space by forward differences from h, the height already found at p.
float3 HeapNormalAt(float2 p, float h, float4 heap, float4 bites[4], float4 depths)
{
    const float e = 0.04;
    float hx = HeapHeight(p + float2(e, 0), heap, bites, depths) - h;
    float hz = HeapHeight(p + float2(0, e), heap, bites, depths) - h;
    return normalize(float3(-hx, e, -hz));
}

float3 HeapNormal(float2 p, float4 heap, float4 bites[4], float4 depths)
{
    return HeapNormalAt(p, HeapHeight(p, heap, bites, depths), heap, bites, depths);
}

#endif
