using System;
using UnityEngine;

namespace TactFeedback
{
    [Serializable]
    public struct PatternFrame
    {
        [Range(0f, 1f)] public float time;       // normalized 0..1 within pattern duration
        public byte   actuatorMask;
        [Range(0, 255)] public int intensity;
        public ushort frequency;
        public ushort frameDuration;             // ms, how long this frame's command lasts
    }

    [CreateAssetMenu(menuName = "TactFeedback/HapticPattern")]
    public class HapticPattern : ScriptableObject
    {
        public InteractionType triggerType;

        [Tooltip("Total playback duration in seconds")]
        public float duration = 0.3f;

        public bool loop = false;

        [Tooltip("Frames are played in order; time field is informational only")]
        public PatternFrame[] frames = new PatternFrame[0];

        [Tooltip("Multiplied into intensity at runtime by modulation")]
        public AnimationCurve intensityCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
    }
}
