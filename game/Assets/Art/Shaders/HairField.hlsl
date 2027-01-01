// The hair field's per-instance data and its deformations (docs/specs/28-hair-at-scale.md section 3).
// HairField draws every pile with procedural instancing: each instance's matrices, its shell
// layer and up to four bites come from _HairInstances. A bite is where hair was taken: the fur
// inside it collapses into a dent. _HairSuction (set globally by the tools) leans fur that
// responds to suction toward the point pulling it.
#ifndef GOLDEN_HAIR_FIELD_INCLUDED
#define GOLDEN_HAIR_FIELD_INCLUDED

struct HairInstance
{
    float4x4 objectToWorld;
    float4x4 worldToObject;
    float4 data;      // x: shell layer 0..1, y: seed, z: shell count, w: fur height scale (0 means 1)
    float4 bites[4];  // xyz: center in object space, w: radius in object space
    float4 depths;    // each bite's depth, 0 untouched to 1 eaten to the floor
    float4 heap;      // a pile's heap (HairHeap.hlsl): x height in object units (0: not a heap), y seed, z lumpiness, w normalization
};

#include "HairHeap.hlsl"

#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
StructuredBuffer<HairInstance> _HairInstances;
#endif

float4 _HairSuction;        // xyz: world point pulling the hair, w: strength 0..1
float4 _HairSuctionShape;   // x: reach in meters, y: lean in meters, z: shimmer in meters

void HairFieldSetup()
{
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    HairInstance instance = _HairInstances[unity_InstanceID];
    unity_ObjectToWorld = instance.objectToWorld;
    unity_WorldToObject = instance.worldToObject;
#endif
}

float4 HairInstanceHeap()
{
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    return _HairInstances[unity_InstanceID].heap;
#else
    return float4(0, 0, 0, 0);
#endif
}

// The heap's surface under a body vertex at xz: its height and normal, thinned by the bites.
// Past the heap's edge the body sinks below the floor, out of sight.
float3 HairHeapSurface(float2 xz, out float3 normalOS, out float eaten, out float heightFrac)
{
    normalOS = float3(0, 1, 0);
    eaten = 0;
    heightFrac = 0;
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    HairInstance instance = _HairInstances[unity_InstanceID];
    float h = HeapHeight(xz, instance.heap, instance.bites, instance.depths);
    eaten = HeapEaten(xz, instance.bites, instance.depths);
    normalOS = HeapNormalAt(xz, h, instance.heap, instance.bites, instance.depths);
    heightFrac = saturate(h / max(instance.heap.x, 1e-3));
    return float3(xz.x, h > 0.004 ? h : -0.04, xz.y);
#else
    return float3(xz.x, 0, xz.y);
#endif
}

float4 HairInstanceData()
{
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    return _HairInstances[unity_InstanceID].data;
#else
    return float4(0, 0, 0, 0);
#endif
}

// Collapses fur inside the instance's bites: a vertex sinks toward the floor and is pushed out to
// the dent's rim by how deep the bite is where it stands. `eaten` is how much of it went.
float3 HairBite(float3 positionOS, out float eaten)
{
    eaten = 0;
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
    HairInstance instance = _HairInstances[unity_InstanceID];
    float3 push = 0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float4 bite = instance.bites[i];
        float depth = instance.depths[i];
        if (bite.w <= 0 || depth <= 0)
        {
            continue;
        }

        float3 d = positionOS - bite.xyz;
        float dist = length(d.xz) + abs(d.y) * 0.5;
        float w = (1.0 - smoothstep(bite.w * 0.35, bite.w, dist)) * depth;
        eaten = max(eaten, w);
        float2 outward = length(d.xz) > 1e-4 ? normalize(d.xz) : float2(0, 0);
        push.xz += outward * w * bite.w * 0.25;
    }

    positionOS.y *= 1.0 - eaten * 0.9;
    positionOS.xz += push.xz;
#endif
    return positionOS;
}

// Leans responsive fur toward the suction point and makes it shiver there; `weight` is how free
// the fur is (0 rooted, 1 a loose tip).
float3 HairSuctionLean(float3 positionWS, float weight, float response)
{
    if (_HairSuction.w <= 0 || response <= 0)
    {
        return 0;
    }

    float3 toward = _HairSuction.xyz - positionWS;
    float dist = length(toward);
    float reach = max(_HairSuctionShape.x, 0.01);
    float fall = saturate(1.0 - dist / reach);
    float pull = fall * fall * _HairSuction.w * weight * response;
    float shiver = sin(_Time.y * 47.0 + dot(positionWS, float3(31.0, 17.0, 23.0))) * _HairSuctionShape.z;
    return (toward / max(dist, 1e-3)) * (pull * _HairSuctionShape.y) + float3(shiver, shiver * 0.6, -shiver) * pull;
}

#endif
