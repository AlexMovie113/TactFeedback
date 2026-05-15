using System;
using UnityEngine;

namespace TactFeedback
{
    public enum InteractionType { Touch, Slide, Hold, Release }

    [Serializable]
    public struct ContactEvent
    {
        public InteractionType type;

        [Range(0f, 1f)] public float strength;

        // Which glove actuator zones are active (bitmask: bit0=thumbTip, bit1=indexTip ... bit9=palm)
        public int activatedZonesMask;

        public TactileProperties objectProperties;

        public Vector3 contactNormal;

        public float slideVelocity;     // m/s, relevant for Slide type

        public float contactForce;      // N, raw impulse magnitude

        public bool IsValid => type != InteractionType.Release || strength > 0f;
    }
}
