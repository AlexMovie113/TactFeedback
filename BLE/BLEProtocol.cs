using System;

namespace TactFeedback
{
    // Wire format: [CommandType(1), ActuatorMask(1), Intensity(1), FreqLow(1), FreqHigh(1), DurLow(1), DurHigh(1)]
    // Total: 7 bytes per packet.
    public static class BLEProtocol
    {
        public const byte CMD_HAPTIC  = 0x01;
        public const byte CMD_STOP    = 0x02;
        public const int  PACKET_SIZE = 7;

        public static byte[] Serialize(HapticCommand cmd)
        {
            byte[] packet = new byte[PACKET_SIZE];
            packet[0] = CMD_HAPTIC;
            packet[1] = cmd.actuatorMask;
            packet[2] = cmd.intensity;
            packet[3] = (byte)(cmd.frequency & 0xFF);
            packet[4] = (byte)(cmd.frequency >> 8);
            packet[5] = (byte)(cmd.duration  & 0xFF);
            packet[6] = (byte)(cmd.duration  >> 8);
            return packet;
        }

        public static byte[] StopPacket(byte actuatorMask = 0xFF)
        {
            byte[] packet = new byte[PACKET_SIZE];
            packet[0] = CMD_STOP;
            packet[1] = actuatorMask;
            return packet;
        }

        public static HapticCommand Deserialize(byte[] packet)
        {
            if (packet == null || packet.Length < PACKET_SIZE)
                throw new ArgumentException("Packet too short");

            return new HapticCommand
            {
                actuatorMask = packet[1],
                intensity    = packet[2],
                frequency    = (ushort)(packet[3] | (packet[4] << 8)),
                duration     = (ushort)(packet[5] | (packet[6] << 8)),
            };
        }
    }
}
