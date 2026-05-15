# TactFeedback

[Русский](README.md)

Unity runtime system that drives a BLE haptic glove to give tactile feedback when touching virtual objects in XR.

When your hand touches a virtual object, the system detects the contact type (tap, slide, grab, pinch), reads the object's material properties (hardness, texture), and sends a modulated vibration command to the glove over Bluetooth.

## Requirements

- Unity 6 (6000.3.x)
- [XR Hands](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.7/manual/index.html) 1.7.3
- [XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html) 3.3.1
- [OpenXR Plugin](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/index.html) 1.16.1
- Android target (Meta Quest or compatible device)

## Installation

### Via UPM (recommended)

Window → Package Manager → + → Add package from git URL:

```
https://github.com/your-name/TactFeedback.git
```

### Manual

Copy the repository contents into `Assets/Runtime/TactFeedback/` in your project.

## Scene Setup

**Hand object:**
- `HandPhysicsController` — set Side (Left/Right), assign a `PhysicsMaterial` for the bone capsules

**Analyzer object (can be same GO):**
- `ContactAnalyzer` — assign the `HandPhysicsController`

**Pipeline object:**
- `HapticPipelineConnector` — assign both `ContactAnalyzer` references (left/right), `HapticPatternLibrary`, `BLECommandTransport`, and optionally `GloveActuatorMap`
- `BLECommandTransport` — fill in `ServiceUUID` and `CharacteristicUUID` matching your glove firmware
- `HapticPatternLibrary` — assign your `HapticPattern` assets

**On each interactive object:**
- `TactileObjectProperties` — set hardness, texture, weight, type
- (optional) `TactilePhysicsSync` — auto-sets Rigidbody mass from weight
- (optional) `ResetOnFall` — teleports the object back if it falls out of the play area

## Assets

Create haptic patterns via **Assets → Create → TactFeedback → HapticPattern**.  
Create an actuator map via **Assets → Create → TactFeedback → GloveActuatorMap**.

### HapticPattern fields

| Field | Description |
|---|---|
| `triggerType` | Which interaction triggers this pattern |
| `duration` | Total playback duration in seconds |
| `loop` | Repeat until a new contact event interrupts |
| `frames` | Array of vibration frames played in order |

### PatternFrame fields

| Field | Description |
|---|---|
| `actuatorMask` | Bitmask of actuators to activate |
| `intensity` | Base intensity 0–255 (scaled at runtime by object hardness and contact strength) |
| `frequency` | Base frequency in Hz (scaled at runtime by object texture) |
| `frameDuration` | How long this frame plays in milliseconds |

## Interaction Types

| Type | When |
|---|---|
| `Touch` | Finger actively presses against a surface |
| `Slide` | Finger moves laterally along a surface |
| `Hold` | Hand rests in contact without movement |
| `Pinch` | Thumb and index finger both contact the same object |
| `Grasp` | Full grab with 4+ contact zones |
| `Release` | Contact ends |

## BLE

`BLECommandTransport` expects a native Java class `com.tactfeedback.ble.BLEManager` on device. Without it the system works fully in editor — haptic commands are logged to the console instead of sent over BLE. The plugin is not included in this repository as the target hardware is still in development.

Packet format: 7 bytes `[CMD(1), ActuatorMask(1), Intensity(1), FreqLo(1), FreqHi(1), DurLo(1), DurHi(1)]`

## Debug

Add `HandDebugUI` to a Canvas and assign a `ContactAnalyzer`. It shows active zones, interaction type, strength, and material info as a color-coded overlay.

Enable `debugMode` on `HandPhysicsController` to hide the hand visualizer and show the physics capsules instead.

## License

MIT
