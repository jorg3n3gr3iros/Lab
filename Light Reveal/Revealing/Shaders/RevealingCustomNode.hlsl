#ifndef REVEALING_CUSTOM_NODE_INCLUDED
#define REVEALING_CUSTOM_NODE_INCLUDED

// Include the core logic
#include "RevealingCore.hlsl"

// ─── Shader Graph Custom Function Node ──────────────────────────────
// Usage: Create a Custom Function node in Shader Graph
//   Type: File
//   Source: This file
//   Name: RevealingEffect
//   Inputs: WorldPos (Vector3)
//   Outputs: Alpha (Float), Strength (Float)
//
// Rendering layer mask is read automatically from the mesh renderer.
// During Shader Graph preview, all layers match (fallback).

void RevealingEffect_float(float3 WorldPos, out float Alpha, out float Strength)
{
#ifdef SHADERGRAPH_PREVIEW
    // Preview mode: no URP uniforms available, just show full strength
    Strength = 1.0;
#else
    uint meshLayer = asuint(unity_RenderingLayer.x);
    Strength = ComputeRevealFromAllLights(WorldPos, meshLayer);
#endif
    Alpha = Strength;
}

void RevealingEffect_half(float3 WorldPos, out float Alpha, out float Strength)
{
#ifdef SHADERGRAPH_PREVIEW
    Strength = 1.0;
#else
    uint meshLayer = asuint(unity_RenderingLayer.x);
    Strength = ComputeRevealFromAllLights(WorldPos, meshLayer);
#endif
    Alpha = Strength;
}

#endif // REVEALING_CUSTOM_NODE_INCLUDED
