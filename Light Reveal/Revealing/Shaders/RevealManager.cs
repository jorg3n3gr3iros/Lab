// ─────────────────────────────────────────────────────────────────────
// RevealManager.cs
// Created by: Jorge Negreiros
// Date: 2026-05-22
// ─────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Global reveal light manager. Sets global shader arrays so all materials
/// using RevealingCore.hlsl respond to registered reveal lights.
/// Place one instance in the scene. Register lights via the Inspector list
/// or at runtime with <see cref="Register"/> / <see cref="Unregister"/>.
/// </summary>
[ExecuteInEditMode]
public class RevealManager : MonoBehaviour
{
    /// <summary>Maximum number of simultaneous reveal lights supported.</summary>
    public const int MAX_LIGHTS = 4;

    /// <summary>
    /// Configuration for a single reveal light source.
    /// </summary>
    [System.Serializable]
    public class RevealLight
    {
        /// <summary>The spotlight component driving this reveal cone.</summary>
        [Tooltip("The spotlight driving this reveal cone")]
        public Light spotLight;

        /// <summary>Optional extra angle (degrees) added to the spotlight's own angle for a wider reveal area.</summary>
        public float coneAngleAdditional = 0f;

        /// <summary>Strength multiplier controlling how sharply the cone edge transitions.</summary>
        [Tooltip("Strength multiplier for this light")]
        public float strengthScalor = 50f;
    }

    /// <summary>Enable or disable the entire revealing effect globally. When disabled, all objects return alpha 1 (fully visible).</summary>
    [Header("Global Settings")]
    [Tooltip("Enable or disable the entire revealing effect globally")]
    public bool revealEnabled = true;

    /// <summary>List of reveal lights managed by this instance.</summary>
    [Header("Reveal Lights")]
    public List<RevealLight> lights = new();

    // ─── Static access for runtime registration ───────────────────

    private static RevealManager _instance;

    /// <summary>
    /// Registers a spotlight as a reveal light at runtime.
    /// </summary>
    /// <param name="spotLight">The spotlight to register.</param>
    /// <param name="strength">Strength multiplier for the reveal cone edge.</param>
    public static void Register(Light spotLight, float strength = 50f)
    {
        if (_instance == null) return;
        if (_instance.lights.Count >= MAX_LIGHTS)
        {
            Debug.LogWarning("[Reveal] Max reveal lights reached. Cannot register more.");
            return;
        }
        _instance.lights.Add(new RevealLight { spotLight = spotLight, strengthScalor = strength });
    }

    /// <summary>
    /// Unregisters a spotlight from the reveal system.
    /// </summary>
    /// <param name="spotLight">The spotlight to remove.</param>
    public static void Unregister(Light spotLight)
    {
        if (_instance == null) return;
        _instance.lights.RemoveAll(l => l.spotLight == spotLight);
    }

    /// <summary>
    /// Enables or disables the global reveal effect at runtime.
    /// When disabled, all affected objects become fully visible (alpha 1).
    /// </summary>
    /// <param name="state">True to enable revealing, false to disable.</param>
    public static void SetEnabled(bool state)
    {
        if (_instance != null) _instance.revealEnabled = state;
    }

    // ─── Shader property IDs ──────────────────────────────────────

    private static readonly int _idPositions = Shader.PropertyToID("_RevealLightPositions");
    private static readonly int _idDirections = Shader.PropertyToID("_RevealLightDirections");
    private static readonly int _idAngles = Shader.PropertyToID("_RevealLightAngles");
    private static readonly int _idStrengths = Shader.PropertyToID("_RevealStrengthScalors");
    private static readonly int _idLayerMasks = Shader.PropertyToID("_RevealLightLayerMasks");
    private static readonly int _idCount = Shader.PropertyToID("_RevealLightCount");
    private static readonly int _idEnabled = Shader.PropertyToID("_RevealEnabled");

    private Vector4[] _positions = new Vector4[MAX_LIGHTS];
    private Vector4[] _directions = new Vector4[MAX_LIGHTS];
    private float[] _angles = new float[MAX_LIGHTS];
    private float[] _strengths = new float[MAX_LIGHTS];
    private float[] _layerMasks = new float[MAX_LIGHTS];

    /// <summary>Sets this instance as the singleton on Awake.</summary>
    void Awake()
    {
        _instance = this;
    }

    /// <summary>Sets this instance as the singleton on enable.</summary>
    void OnEnable()
    {
        _instance = this;
    }

    /// <summary>Disables the reveal effect in shaders and clears the singleton reference.</summary>
    void OnDisable()
    {
        Shader.SetGlobalFloat(_idEnabled, 0f);
        if (_instance == this) _instance = null;
    }

    /// <summary>
    /// Updates global shader properties every frame with current light data.
    /// Handles light enable/disable state and rendering layer masks.
    /// </summary>
    void Update()
    {
        Shader.SetGlobalFloat(_idEnabled, revealEnabled ? 1f : 0f);

        int count = Mathf.Min(lights.Count, MAX_LIGHTS);

        for (int i = 0; i < count; i++)
        {
            var rl = lights[i];
            if (rl.spotLight == null)
            {
                ClearSlot(i);
                continue;
            }

            // Skip lights that are disabled (component off or GameObject inactive)
            if (!rl.spotLight.enabled || !rl.spotLight.gameObject.activeInHierarchy)
            {
                ClearSlot(i);
                continue;
            }

            _positions[i] = rl.spotLight.transform.position;
            _directions[i] = -rl.spotLight.transform.forward;
            _angles[i] = rl.spotLight.spotAngle + rl.coneAngleAdditional;
            _strengths[i] = rl.strengthScalor;
            _layerMasks[i] = UintBitsToFloat((uint)rl.spotLight.renderingLayerMask);
        }

        // Zero out unused slots
        for (int i = count; i < MAX_LIGHTS; i++)
            ClearSlot(i);

        Shader.SetGlobalVectorArray(_idPositions, _positions);
        Shader.SetGlobalVectorArray(_idDirections, _directions);
        Shader.SetGlobalFloatArray(_idAngles, _angles);
        Shader.SetGlobalFloatArray(_idStrengths, _strengths);
        Shader.SetGlobalFloatArray(_idLayerMasks, _layerMasks);
        Shader.SetGlobalInt(_idCount, count);
    }

    /// <summary>
    /// Clears all shader data for a given light slot.
    /// </summary>
    /// <param name="i">Slot index to clear.</param>
    private void ClearSlot(int i)
    {
        _positions[i] = Vector4.zero;
        _directions[i] = new Vector4(0, 0, 1, 0);
        _angles[i] = 0f;
        _strengths[i] = 0f;
        _layerMasks[i] = 0f;
    }

    /// <summary>
    /// Reinterprets a uint bit pattern as a float value (zero-allocation).
    /// Used to pass rendering layer masks to shaders via float arrays,
    /// preserving the bit pattern for <c>asuint()</c> decoding in HLSL.
    /// </summary>
    /// <param name="value">The uint value to reinterpret.</param>
    /// <returns>Float with the same bit pattern as the input uint.</returns>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
    private struct UintFloatUnion
    {
        [System.Runtime.InteropServices.FieldOffset(0)] public uint uintValue;
        [System.Runtime.InteropServices.FieldOffset(0)] public float floatValue;
    }

    private static float UintBitsToFloat(uint value)
    {
        UintFloatUnion u;
        u.floatValue = 0;
        u.uintValue = value;
        return u.floatValue;
    }
}