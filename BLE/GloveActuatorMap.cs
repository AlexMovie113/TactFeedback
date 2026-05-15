using UnityEngine;

namespace TactFeedback
{
    // Maps HandZone bitmask indices to physical glove actuator bit positions.
    // Glove has up to 8 actuators; indices match the actuatorMask byte in HapticCommand.
    [CreateAssetMenu(menuName = "TactFeedback/GloveActuatorMap")]
    public class GloveActuatorMap : ScriptableObject
    {
        public const int actuatorCount = 9; // matches HandZone constants count

        [Tooltip("actuatorIndex[i] = which bit in actuatorMask corresponds to HandZone i")]
        public int[] actuatorIndex = new int[]
        {
            0, // HandZone.ThumbTip  → actuator 0
            1, // HandZone.IndexTip  → actuator 1
            2, // HandZone.MiddleTip → actuator 2
            3, // HandZone.RingTip   → actuator 3
            4, // HandZone.PinkyTip  → actuator 4
            5, // HandZone.IndexMid  → actuator 5
            6, // HandZone.MiddleMid → actuator 6
            7, // HandZone.Palm      → actuator 7
            7, // HandZone.Wrist     → actuator 7 (shared with palm if <8 actuators)
        };

        // Converts a HandZone bitmask to a glove actuatorMask byte.
        public byte ZoneMaskToActuatorMask(int zoneMask)
        {
            byte result = 0;
            for (int zone = 0; zone < actuatorCount && zone < actuatorIndex.Length; zone++)
            {
                if ((zoneMask & (1 << zone)) != 0)
                {
                    int bit = actuatorIndex[zone];
                    if (bit >= 0 && bit < 8)
                        result |= (byte)(1 << bit);
                }
            }
            return result;
        }
    }
}
