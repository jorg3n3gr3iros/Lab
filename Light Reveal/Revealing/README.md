# Revealing System — Readme

**Author:** Jorge Negreiros  
**Date:** 2026-05-22

---

## Overview

The **Revealing** system hides objects in the scene and reveals them only when illuminated by specific spotlights (reveal cones). Objects outside the cone remain invisible (alpha 0); inside the cone, they become visible proportionally to their position within it.
![Reveal Effect Demo](Reveal.gif)
---

## Files

| File | Purpose |
|------|---------|
| `RevealManager.cs` | Singleton C# component — manages lights and sends global data to shaders |
| `RevealingCore.hlsl` | Shared HLSL logic — cone calculation, light loop, rendering layers |
| `RevealingCustomNode.hlsl` | Custom Function for Shader Graph |
| `RevealingShader.shader` | Hand-coded URP shader (alternative to Shader Graph) |

---

## Basic Setup

### 1. RevealManager in the Scene

1. Create an empty GameObject in the scene (e.g., `_RevealManager`).
2. Add the **RevealManager** component.
3. In the Inspector:
   - **Reveal Enabled** — Toggles the effect globally. When disabled, all objects become fully visible (alpha 1).
   - **Lights** — Add the spotlights that will act as "reveal flashlights".

### 2. Per-Light Configuration

For each entry in `Lights`:

| Field | Description |
|-------|-------------|
| **Spot Light** | Reference to the Light component (must be Spot type) |
| **Cone Angle Additional** | Extra degrees added to the light's `spotAngle` to widen the reveal cone |
| **Strength Scalor** | Multiplier for the cone edge transition. High values = sharp edge. Low values = soft falloff |

> **Important:** If a light is disabled (component off or GameObject inactive), it does not reveal anything — objects remain hidden.

---

## Rendering Layers (Layer Filtering)

The system uses Unity's **Rendering Layers** (URP) to control which lights affect which objects.

### How it works

- Each **Light** has a **Rendering Layer Mask** field (Inspector → Rendering tab).
- Each **MeshRenderer** has a **Rendering Layer Mask** field (Inspector → Rendering tab).
- A light only reveals an object if both share **at least one** rendering layer in common (bitwise AND ≠ 0).

### Practical Example

| Element | Rendering Layers |
|---------|-----------------|
| Light A (UV flashlight) | Layer 1 |
| Light B (magic lantern) | Layer 2 |
| Object X (UV clue) | Layer 1 |
| Object Y (magic runes) | Layer 2 |
| Object Z (universal) | Layer 1 + Layer 2 |

**Result:**
- Light A reveals only Object X and Object Z
- Light B reveals only Object Y and Object Z
- No light reveals objects from layers it does not have

### Unity Configuration

1. **Project Settings → Graphics → URP Asset** — Enable "Light Layers" if not already active.
2. **Light Inspector → Rendering** — Select the desired layers.
3. **MeshRenderer Inspector → Rendering** — Select the corresponding layers.

---

## Using with Shader Graph (Custom Node)

### Step by step

1. Open or create a Shader Graph (**Lit** or **Unlit** type, surface set to **Transparent**).

2. Create a **Custom Function** node:
   - **Type:** File
   - **Source:** Select `RevealingCustomNode.hlsl`
   - **Name:** `RevealingEffect`

3. The node will have:
   - **Input:** `WorldPos` (Vector3)
   - **Outputs:** `Alpha` (Float), `Strength` (Float)

4. Connect the nodes:
   ```
   [Position (World)] ──→ WorldPos
                          Alpha ──→ Alpha (Fragment)
                          Strength ──→ (use for emission, color lerp, etc.)
   ```

5. Configure the Shader Graph:
   - **Surface Type:** Transparent
   - **Blending:** Alpha
   - **Render Face:** As needed

### Connection Diagram

```
┌──────────────┐       ┌────────────────────┐       ┌──────────────┐
│   Position   │       │  RevealingEffect   │       │   Fragment   │
│   (World)    │──────→│  WorldPos          │       │              │
└──────────────┘       │            Alpha ──│──────→│  Alpha       │
                       │         Strength ──│──┐    │              │
                       └────────────────────┘  │    │              │
                                               │    │              │
┌──────────────┐                               │    │              │
│   Texture    │───── Color ──────── * ────────┘───→│  Emission    │
└──────────────┘        (multiply strength)         └──────────────┘
```

### Note about Preview

In the Shader Graph preview, the node will show `Strength = 1.0` (everything visible). This is expected — the preview does not have access to runtime global variables. The effect works correctly in Game View and in builds.

---

## Using the Hand-Coded Shader (RevealingShader.shader)

For simple objects that don't need Shader Graph:

1. Create a Material with shader **"Revealing Under Light"**.
2. Configure **Color** and **Albedo texture**.
3. The shader automatically reads global data from RevealManager.

---

## Runtime API (C#)

```csharp
// Register a light at runtime
RevealManager.Register(mySpotLight, strength: 50f);

// Remove a light
RevealManager.Unregister(mySpotLight);

// Toggle the effect globally
RevealManager.SetEnabled(false); // everything visible
RevealManager.SetEnabled(true);  // effect active
```

---

## Performance

| Aspect | Impact |
|--------|--------|
| CPU (RevealManager) | Negligible — 7 SetGlobal calls per frame |
| GPU (per pixel) | Low — loop of up to 4 lights with simple ALU operations |
| Layer check | ~Free — 1 bitwise instruction per light |
| Quest compatible | Yes — optimized for mobile GPU |

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| Object always visible | Check that `Reveal Enabled = true` and at least one light is active |
| Object always invisible | Check rendering layers (light and object must share at least 1 layer) |
| Effect not working in Shader Graph | Ensure the Custom Node points to `RevealingCustomNode.hlsl` and `Name = RevealingEffect` |
| Compilation error in preview | Expected — preview uses fallback. The effect works in Game View |
| Cone too narrow/wide | Adjust `Cone Angle Additional` or `Strength Scalor` on the light |
