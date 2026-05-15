using System;
using UnityEngine;

namespace TactFeedback
{
    public enum TactileObjectType { Rigid, Soft, Granular, Liquid }

    [Serializable]
    public struct TactileProperties
    {
        [Range(0f, 1f)] public float hardness;  // 0=soft → 1=hard
        [Range(0f, 1f)] public float texture;   // 0=smooth → 1=rough
        [Range(0f, 10f)] public float weight;   // kg
        public TactileObjectType type;
    }

    public class TactileObjectProperties : MonoBehaviour
    {
        public TactileProperties properties = new TactileProperties
        {
            hardness = 0.8f,
            texture  = 0.2f,
            weight   = 0.5f,
            type     = TactileObjectType.Rigid
        };
    }
}
