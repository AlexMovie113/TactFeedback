using System.Collections;
using UnityEngine;

namespace TactFeedback
{
    public class HapticPipelineConnector : MonoBehaviour
    {
        [Header("Refs")]
        public ContactAnalyzer      analyzerLeft;
        public ContactAnalyzer      analyzerRight;
        public HapticPatternLibrary library;
        public BLECommandTransport  transport;
        public GloveActuatorMap     actuatorMap;

        Coroutine _activePattern;

        void OnEnable()
        {
            if (analyzerLeft  != null) analyzerLeft.onContactEvent  += OnContact;
            if (analyzerRight != null) analyzerRight.onContactEvent += OnContact;
        }

        void OnDisable()
        {
            if (analyzerLeft  != null) analyzerLeft.onContactEvent  -= OnContact;
            if (analyzerRight != null) analyzerRight.onContactEvent -= OnContact;
        }

        void OnContact(ContactEvent evt)
        {
            if (!library.TryGetPattern(evt.type, out var pattern)) return;

            if (_activePattern != null) StopCoroutine(_activePattern);
            _activePattern = StartCoroutine(PlayPattern(pattern, evt));
        }

        IEnumerator PlayPattern(HapticPattern pattern, ContactEvent evt)
        {
            if (pattern.frames.Length == 0) yield break;

            do
            {
                float elapsed = 0f;

                foreach (var frame in pattern.frames)
                {
                    float normalizedTime = pattern.duration > 0f ? elapsed / pattern.duration : 0f;
                    float curveScale     = pattern.intensityCurve.Evaluate(normalizedTime);

                    HapticCommand cmd = actuatorMap != null
                        ? library.ModulateFrame(frame, evt.objectProperties, evt.strength,
                                                evt.activatedZonesMask, actuatorMap)
                        : library.ModulateFrame(frame, evt.objectProperties, evt.strength);

                    cmd.intensity = (byte)Mathf.Clamp(cmd.intensity * curveScale, 0, 255);

                    transport.Send(cmd);

                    Debug.Log($"[Haptic] {evt.type} | strength={evt.strength:F2} " +
                              $"| intensity={cmd.intensity} freq={cmd.frequency}Hz " +
                              $"| curve={curveScale:F2} mat={evt.objectProperties.type}");

                    elapsed += frame.frameDuration / 1000f;
                    yield return new WaitForSeconds(frame.frameDuration / 1000f);
                }
            }
            while (pattern.loop);

            _activePattern = null;
        }
    }
}
