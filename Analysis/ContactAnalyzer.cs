using System.Collections.Generic;
using UnityEngine;

namespace TactFeedback
{
    public class ContactAnalyzer : MonoBehaviour
    {
        [Header("Refs")]
        public HandPhysicsController hand;

        [Header("Thresholds")]
        public float slideVelocityThreshold = 0.05f;
        public float pushVelocityThreshold  = 0.10f;
        public float maxExpectedForce       = 20f;

        ContactEvent _lastEvent;
        public ContactEvent lastEvent => _lastEvent;

        InteractionType _prevType = InteractionType.Release;

        public delegate void ContactEventHandler(ContactEvent evt);
        public event ContactEventHandler onContactEvent;

        void Update()
        {
            if (hand == null) return;

            var touching = hand.Touching;

            if (touching.Count == 0)
            {
                if (_prevType != InteractionType.Release)
                    Fire(new ContactEvent { type = InteractionType.Release });
                return;
            }

            Fire(BuildEvent(touching));
        }

        ContactEvent BuildEvent(IReadOnlyDictionary<Rigidbody, HashSet<HandBoneSegment>> touching)
        {
            var evt = new ContactEvent();

            TactileProperties props     = DefaultProperties();
            float             maxImpulse = 0f;
            float             maxSlide   = 0f;
            float             maxPush    = 0f;
            Vector3           avgNormal  = Vector3.zero;
            int               normalCount = 0;

            foreach (var (rb, segs) in touching)
            {
                if (rb == null) continue;

                // Object properties from first object that has them
                if (evt.activatedZonesMask == 0)
                {
                    var objProps = rb.GetComponent<TactileObjectProperties>();
                    if (objProps != null) props = objProps.properties;
                }

                foreach (var seg in segs)
                {
                    evt.activatedZonesMask |= 1 << seg.zoneIndex;

                    maxImpulse  = Mathf.Max(maxImpulse,  seg.lastImpulse);
                    maxSlide    = Mathf.Max(maxSlide,     seg.lastSlideSpeed);
                    maxPush     = Mathf.Max(maxPush,      seg.lastNormalSpeed);

                    if (seg.lastImpulse > 0f)
                    {
                        avgNormal  += seg.lastContactNormal;
                        normalCount++;
                    }
                }
            }

            evt.contactNormal    = normalCount > 0 ? (avgNormal / normalCount).normalized : Vector3.up;
            evt.contactForce     = maxImpulse;
            evt.slideVelocity    = maxSlide;
            evt.objectProperties = props;

            // Classify interaction type
            if (hand.IsGrabbing)
            {
                evt.type = maxSlide > slideVelocityThreshold ? InteractionType.Slide : InteractionType.Hold;
            }
            else if (maxSlide > slideVelocityThreshold)
            {
                evt.type = InteractionType.Slide;
            }
            else if (maxPush > pushVelocityThreshold)
            {
                evt.type = InteractionType.Touch;
            }
            else
            {
                evt.type = InteractionType.Hold;
            }

            evt.strength = Mathf.Clamp01(maxImpulse / maxExpectedForce) * props.hardness;

            return evt;
        }

        void Fire(ContactEvent evt)
        {
            bool changed = evt.type != _prevType ||
                           Mathf.Abs(evt.strength - _lastEvent.strength) > 0.05f;

            if (!changed) return;

            _lastEvent = evt;
            _prevType  = evt.type;
            onContactEvent?.Invoke(evt);
        }

        TactileProperties DefaultProperties() => new TactileProperties
        {
            hardness = 0.8f, texture = 0.2f, weight = 0.5f, type = TactileObjectType.Rigid
        };
    }
}
