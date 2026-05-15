using System;

namespace TactFeedback
{
    // One actuator command packet: maps directly to BLE wire format.
    [Serializable]
    public struct HapticCommand
    {
        public byte   actuatorMask; // bit per actuator (up to 8 actuators)
        public byte   intensity;    // 0-255
        public ushort frequency;    // Hz
        public ushort duration;     // ms

        public static readonly HapticCommand Empty = new HapticCommand
        {
            actuatorMask = 0,
            intensity    = 0,
            frequency    = 0,
            duration     = 0
        };

        public bool IsEmpty => actuatorMask == 0 || intensity == 0 || duration == 0;
    }
}
