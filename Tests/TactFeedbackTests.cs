using NUnit.Framework;
using UnityEngine;

namespace TactFeedback.Tests
{
    public class BLEProtocolTests
    {
        [Test]
        public void Serialize_ReturnsSevenBytes()
        {
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 128, frequency = 250, duration = 100 };
            byte[] packet = BLEProtocol.Serialize(cmd);
            Assert.AreEqual(BLEProtocol.PACKET_SIZE, packet.Length);
        }

        [Test]
        public void Serialize_FirstByteIsHapticCommand()
        {
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 128, frequency = 250, duration = 100 };
            byte[] packet = BLEProtocol.Serialize(cmd);
            Assert.AreEqual(BLEProtocol.CMD_HAPTIC, packet[0]);
        }

        [Test]
        public void Serialize_Deserialize_PreservesAllFields()
        {
            var original = new HapticCommand
            {
                actuatorMask = 0b00001111,
                intensity    = 200,
                frequency    = 300,
                duration     = 150
            };
            HapticCommand result = BLEProtocol.Deserialize(BLEProtocol.Serialize(original));
            Assert.AreEqual(original.actuatorMask, result.actuatorMask);
            Assert.AreEqual(original.intensity,    result.intensity);
            Assert.AreEqual(original.frequency,    result.frequency);
            Assert.AreEqual(original.duration,     result.duration);
        }

        [Test]
        public void StopPacket_FirstByteIsStopCommand()
        {
            byte[] packet = BLEProtocol.StopPacket();
            Assert.AreEqual(BLEProtocol.CMD_STOP, packet[0]);
        }

        [Test]
        public void StopPacket_DefaultMaskIsAllActuators()
        {
            byte[] packet = BLEProtocol.StopPacket();
            Assert.AreEqual(0xFF, packet[1]);
        }

        [Test]
        public void Deserialize_ThrowsOnShortPacket()
        {
            Assert.Throws<System.ArgumentException>(() =>
                BLEProtocol.Deserialize(new byte[3]));
        }

        [Test]
        public void Serialize_FrequencyEncodedAsLittleEndian()
        {
            ushort freq = 0x0201;
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 1, frequency = freq, duration = 1 };
            byte[] packet = BLEProtocol.Serialize(cmd);
            Assert.AreEqual(0x01, packet[3]);
            Assert.AreEqual(0x02, packet[4]);
        }
    }

    public class HapticCommandTests
    {
        [Test]
        public void IsEmpty_WhenIntensityZero()
        {
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 0, frequency = 250, duration = 100 };
            Assert.IsTrue(cmd.IsEmpty);
        }

        [Test]
        public void IsEmpty_WhenActuatorMaskZero()
        {
            var cmd = new HapticCommand { actuatorMask = 0, intensity = 128, frequency = 250, duration = 100 };
            Assert.IsTrue(cmd.IsEmpty);
        }

        [Test]
        public void IsEmpty_WhenDurationZero()
        {
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 128, frequency = 250, duration = 0 };
            Assert.IsTrue(cmd.IsEmpty);
        }

        [Test]
        public void IsEmpty_ReturnsFalse_WhenAllFieldsSet()
        {
            var cmd = new HapticCommand { actuatorMask = 1, intensity = 128, frequency = 250, duration = 100 };
            Assert.IsFalse(cmd.IsEmpty);
        }

        [Test]
        public void Empty_IsEmpty()
        {
            Assert.IsTrue(HapticCommand.Empty.IsEmpty);
        }
    }

    public class GloveActuatorMapTests
    {
        GloveActuatorMap _map;

        [SetUp]
        public void SetUp()
        {
            _map = ScriptableObject.CreateInstance<GloveActuatorMap>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_map);
        }

        [Test]
        public void ZoneMaskToActuatorMask_ThumbTip_MapsToActuator0()
        {
            int zoneMask = 1 << HandZone.ThumbTip;
            byte actuatorMask = _map.ZoneMaskToActuatorMask(zoneMask);
            Assert.AreEqual(1 << _map.actuatorIndex[HandZone.ThumbTip], actuatorMask);
        }

        [Test]
        public void ZoneMaskToActuatorMask_EmptyZone_ReturnsZero()
        {
            byte actuatorMask = _map.ZoneMaskToActuatorMask(0);
            Assert.AreEqual(0, actuatorMask);
        }

        [Test]
        public void ZoneMaskToActuatorMask_MultipleZones_SetsMultipleBits()
        {
            int zoneMask = (1 << HandZone.ThumbTip) | (1 << HandZone.IndexTip);
            byte actuatorMask = _map.ZoneMaskToActuatorMask(zoneMask);
            Assert.AreNotEqual(0, actuatorMask);
            // Both actuator bits must be set
            int expectedBit0 = 1 << _map.actuatorIndex[HandZone.ThumbTip];
            int expectedBit1 = 1 << _map.actuatorIndex[HandZone.IndexTip];
            Assert.AreEqual(expectedBit0, actuatorMask & expectedBit0);
            Assert.AreEqual(expectedBit1, actuatorMask & expectedBit1);
        }

        [Test]
        public void ZoneMaskToActuatorMask_AllZones_NonZeroResult()
        {
            int allZones = (1 << GloveActuatorMap.actuatorCount) - 1;
            byte actuatorMask = _map.ZoneMaskToActuatorMask(allZones);
            Assert.AreNotEqual(0, actuatorMask);
        }
    }

    public class ContactEventTests
    {
        [Test]
        public void IsValid_ReturnsFalse_ForReleaseWithZeroStrength()
        {
            var evt = new ContactEvent { type = InteractionType.Release, strength = 0f };
            Assert.IsFalse(evt.IsValid);
        }

        [Test]
        public void IsValid_ReturnsTrue_ForTouch()
        {
            var evt = new ContactEvent { type = InteractionType.Touch, strength = 0.5f };
            Assert.IsTrue(evt.IsValid);
        }

        [Test]
        public void IsValid_ReturnsTrue_ForReleaseWithStrength()
        {
            var evt = new ContactEvent { type = InteractionType.Release, strength = 0.5f };
            Assert.IsTrue(evt.IsValid);
        }
    }
}
