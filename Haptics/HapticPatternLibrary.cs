using System.Collections.Generic;
using UnityEngine;

namespace TactFeedback
{
    public class HapticPatternLibrary : MonoBehaviour
    {
        public List<HapticPattern> patterns = new List<HapticPattern>();

        readonly Dictionary<InteractionType, HapticPattern> _lookup
            = new Dictionary<InteractionType, HapticPattern>();

        void Awake()
        {
            foreach (var p in patterns)
                if (p != null) _lookup[p.triggerType] = p;
        }

        public bool TryGetPattern(InteractionType type, out HapticPattern pattern)
            => _lookup.TryGetValue(type, out pattern);

        // Returns a modulated HapticCommand for the first frame of pattern,
        // scaled by TactileProperties (hardness/texture).
        public HapticCommand Modulate(HapticPattern pattern, TactileProperties props, float strength)
        {
            if (pattern.frames.Length == 0) return HapticCommand.Empty;

            PatternFrame frame = pattern.frames[0];

            float intensityScale = strength * props.hardness;
            float textureBoost   = 1f + props.texture * 0.5f;

            byte intensity = (byte)Mathf.Clamp(frame.intensity * intensityScale * textureBoost, 0, 255);
            ushort freq    = (ushort)Mathf.Clamp(frame.frequency * textureBoost, 20, 1000);

            return new HapticCommand
            {
                actuatorMask = frame.actuatorMask,
                intensity    = intensity,
                frequency    = freq,
                duration     = frame.frameDuration
            };
        }

        public HapticCommand ModulateForZone(HapticPattern pattern, TactileProperties props,
                                             float strength, int zoneMask,
                                             GloveActuatorMap actuatorMap)
        {
            HapticCommand cmd = Modulate(pattern, props, strength);
            cmd.actuatorMask  = actuatorMap.ZoneMaskToActuatorMask(zoneMask);
            return cmd;
        }

        public HapticCommand ModulateFrame(PatternFrame frame, TactileProperties props, float strength)
        {
            float intensityScale = strength * props.hardness;
            float textureBoost   = 1f + props.texture * 0.5f;

            return new HapticCommand
            {
                actuatorMask = frame.actuatorMask,
                intensity    = (byte)Mathf.Clamp(frame.intensity * intensityScale * textureBoost, 0, 255),
                frequency    = (ushort)Mathf.Clamp(frame.frequency * textureBoost, 20, 1000),
                duration     = frame.frameDuration
            };
        }

        public HapticCommand ModulateFrame(PatternFrame frame, TactileProperties props, float strength,
                                           int zoneMask, GloveActuatorMap actuatorMap)
        {
            HapticCommand cmd = ModulateFrame(frame, props, strength);
            cmd.actuatorMask  = actuatorMap.ZoneMaskToActuatorMask(zoneMask);
            return cmd;
        }
    }
}
