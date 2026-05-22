#ifndef REVEALING_CORE_INCLUDED
#define REVEALING_CORE_INCLUDED

// ─── Global Properties (set from C# via Shader.SetGlobal*) ──────────
#define REVEAL_MAX_LIGHTS 8

float4 _RevealLightPositions[REVEAL_MAX_LIGHTS];
float4 _RevealLightDirections[REVEAL_MAX_LIGHTS];
float  _RevealLightAngles[REVEAL_MAX_LIGHTS];
float  _RevealStrengthScalors[REVEAL_MAX_LIGHTS];
float  _RevealLightLayerMasks[REVEAL_MAX_LIGHTS];
int    _RevealLightCount;
float  _RevealEnabled;

// ─── Core revealing calculation for a single light ──────────────────
float ComputeRevealStrength(float3 worldPos, float3 lightPos, float3 lightDir, float lightAngle, float strengthScalor)
{
    float3 dir = normalize(lightPos - worldPos);
    float scale = dot(dir, normalize(lightDir));
    float threshold = cos(lightAngle * (3.14159265 / 360.0));
    float strength = scale - threshold;
    return saturate(strength * strengthScalor);
}

// ─── Composite reveal from all active lights ────────────────────────
// Returns alpha value:
// - Effect disabled (_RevealEnabled < 0.5): returns 1.0 (fully visible, no reveal logic)
// - Effect enabled: returns max strength from active lights that match rendering layer
// meshRenderingLayer: the object's rendering layer mask (asuint(unity_RenderingLayer.x))
float ComputeRevealFromAllLights(float3 worldPos, uint meshRenderingLayer)
{
    if (_RevealEnabled < 0.5)
        return 1.0;

    float maxStrength = 0.0;
    int count = min(_RevealLightCount, REVEAL_MAX_LIGHTS);

    for (int i = 0; i < count; i++)
    {
        // Check rendering layer overlap
        uint lightLayer = asuint(_RevealLightLayerMasks[i]);
        if ((meshRenderingLayer & lightLayer) == 0)
            continue;

        float s = ComputeRevealStrength(
            worldPos,
            _RevealLightPositions[i].xyz,
            _RevealLightDirections[i].xyz,
            _RevealLightAngles[i],
            _RevealStrengthScalors[i]
        );
        maxStrength = max(maxStrength, s);
    }

    return maxStrength;
}

#endif // REVEALING_CORE_INCLUDED
