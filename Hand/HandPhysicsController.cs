using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace TactFeedback
{
    public enum HandSide { Left, Right }

    public static class HandZone
    {
        public const int ThumbTip  = 0;
        public const int IndexTip  = 1;
        public const int MiddleTip = 2;
        public const int RingTip   = 3;
        public const int PinkyTip  = 4;
        public const int IndexMid  = 5;
        public const int MiddleMid = 6;
        public const int Palm      = 7;
        public const int Wrist     = 8;
    }

    public class HandPhysicsController : MonoBehaviour
    {
        [Header("Setup")]
        public HandSide side = HandSide.Left;
        public PhysicsMaterial boneMaterial;

        [Header("Grab")]
        [Tooltip("Min bone segments touching same object to consider grab")]
        public int grabThreshold = 2;
        [Tooltip("Dot product threshold for opposing normals in pinch (-1=perfect, -0.3=rough)")]
        public float opposingDotThreshold = -0.3f;
        [Tooltip("Frames contact must persist before grab triggers")]
        public int grabContactFrames = 6;
        [Tooltip("Max wrist speed (m/s) at which grab can trigger")]
        public float grabMaxSpeed = 1.0f;

        [Header("Release")]
        [Tooltip("Average fingertip-to-palm distance that counts as open hand (metres)")]
        public float openHandDistance = 0.07f;


        [Header("Debug")]
        [Tooltip("Hide hand visualizer and show physics capsules")]
        public bool debugMode = false;
        [Tooltip("Material for debug bone capsules (optional)")]
        public Material debugBoneMaterial;
        [Tooltip("Hand visualizer GameObject to hide in debug mode")]
        public GameObject handVisualizer;

        // ── Bone segment definitions ─────────────────────────────────────────
        static readonly (XRHandJointID a, XRHandJointID b, float r, int zone)[] SegDefs =
        {
            (XRHandJointID.Wrist,                XRHandJointID.Palm,                0.015f, HandZone.Palm),
            (XRHandJointID.ThumbMetacarpal,      XRHandJointID.ThumbProximal,       0.009f, HandZone.Palm),
            (XRHandJointID.ThumbProximal,        XRHandJointID.ThumbDistal,         0.008f, HandZone.ThumbTip),
            (XRHandJointID.ThumbDistal,          XRHandJointID.ThumbTip,            0.007f, HandZone.ThumbTip),
            (XRHandJointID.IndexProximal,        XRHandJointID.IndexIntermediate,   0.007f, HandZone.IndexMid),
            (XRHandJointID.IndexIntermediate,    XRHandJointID.IndexDistal,         0.006f, HandZone.IndexMid),
            (XRHandJointID.IndexDistal,          XRHandJointID.IndexTip,            0.006f, HandZone.IndexTip),
            (XRHandJointID.MiddleProximal,       XRHandJointID.MiddleIntermediate,  0.007f, HandZone.MiddleMid),
            (XRHandJointID.MiddleIntermediate,   XRHandJointID.MiddleDistal,        0.006f, HandZone.MiddleMid),
            (XRHandJointID.MiddleDistal,         XRHandJointID.MiddleTip,           0.006f, HandZone.MiddleTip),
            (XRHandJointID.RingProximal,         XRHandJointID.RingIntermediate,    0.006f, HandZone.RingTip),
            (XRHandJointID.RingIntermediate,     XRHandJointID.RingDistal,          0.006f, HandZone.RingTip),
            (XRHandJointID.RingDistal,           XRHandJointID.RingTip,             0.005f, HandZone.RingTip),
            (XRHandJointID.LittleProximal,       XRHandJointID.LittleIntermediate,  0.006f, HandZone.PinkyTip),
            (XRHandJointID.LittleIntermediate,   XRHandJointID.LittleDistal,        0.005f, HandZone.PinkyTip),
            (XRHandJointID.LittleDistal,         XRHandJointID.LittleTip,           0.005f, HandZone.PinkyTip),
        };

        // ── Runtime state ────────────────────────────────────────────────────
        XRHandSubsystem   _sub;
        HandBoneSegment[] _bones;

        readonly Dictionary<Rigidbody, HashSet<HandBoneSegment>> _touching      = new();
        readonly Dictionary<Rigidbody, int>                      _contactFrames = new();
        readonly Dictionary<XRHandJointID, Pose>                 _poses         = new();

        bool    _tracked;
        bool    _initialized;
        Pose    _wrist;
        Vector3 _prevWristPos;
        float   _wristSpeed;
        Vector3 _prevAnchorPos;
        Vector3 _anchorVelocity;

        Rigidbody  _grabbed;
        Vector3    _grabLocalPos;
        Quaternion _grabLocalRot;

        // ── Public API ───────────────────────────────────────────────────────
        public bool      IsGrabbing    => _grabbed != null;
        public Rigidbody GrabbedObject => _grabbed;
        public IReadOnlyList<HandBoneSegment> Bones   => _bones;
        public IReadOnlyDictionary<Rigidbody, HashSet<HandBoneSegment>> Touching => _touching;

        public event Action<Rigidbody> OnGrab;
        public event Action<Rigidbody> OnRelease;

        // ── Lifecycle ────────────────────────────────────────────────────────
        void Awake()
        {
            CreateBoneSegments();
            IgnoreInterBoneCollisions();

            if (debugMode && handVisualizer != null)
                handVisualizer.SetActive(false);
        }

        void CreateBoneSegments()
        {
            _bones = new HandBoneSegment[SegDefs.Length];
            for (int i = 0; i < SegDefs.Length; i++)
            {
                var (a, b, r, zone) = SegDefs[i];
                var go = new GameObject($"Seg_{a}_{b}");
                go.transform.SetParent(transform, false);

                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic            = true;
                rb.interpolation          = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var col = go.AddComponent<CapsuleCollider>();
                col.direction = 2;
                col.radius    = r;
                col.height    = r * 2f;
                if (boneMaterial) col.material = boneMaterial;

                var seg = go.AddComponent<HandBoneSegment>();
                seg.jointA    = a;
                seg.jointB    = b;
                seg.zoneIndex = zone;
                seg.capsule   = col;
                seg.rb        = rb;
                seg.onEnter  += OnSegmentEnter;
                seg.onExit   += OnSegmentExit;
                col.enabled   = false;

                if (debugMode && debugBoneMaterial != null)
                {
                    seg.debugMesh = CreateDebugMesh(go.transform, debugBoneMaterial);
                    seg.debugMesh.GetComponent<MeshRenderer>().enabled = false;
                }

                _bones[i] = seg;
            }
        }

        static Transform CreateDebugMesh(Transform parent, Material mat)
        {
            var child = new GameObject("DebugMesh");
            child.transform.SetParent(parent, false);
            child.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            child.AddComponent<MeshFilter>().mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            child.AddComponent<MeshRenderer>().material = mat;
            Destroy(temp);
            return child.transform;
        }

        void IgnoreInterBoneCollisions()
        {
            for (int i = 0; i < _bones.Length; i++)
                for (int j = i + 1; j < _bones.Length; j++)
                    Physics.IgnoreCollision(_bones[i].capsule, _bones[j].capsule);
        }

        // ── Update: cache XR Hands poses ─────────────────────────────────────
        void Update()
        {
            _tracked = false;
            _poses.Clear();

            if (_sub == null || !_sub.running)
            {
                var list = new List<XRHandSubsystem>();
                SubsystemManager.GetSubsystems(list);
                if (list.Count == 0 || !list[0].running) return;
                _sub = list[0];
            }

            var hand = side == HandSide.Left ? _sub.leftHand : _sub.rightHand;
            if (!hand.isTracked) return;

            _tracked = true;
            foreach (var seg in _bones)
            {
                CachePose(hand, seg.jointA);
                CachePose(hand, seg.jointB);
            }
            CachePose(hand, XRHandJointID.Wrist);
            CachePose(hand, XRHandJointID.Palm);
            foreach (var tip in TipJoints) CachePose(hand, tip);
        }

        static readonly XRHandJointID[] TipJoints =
        {
            XRHandJointID.ThumbTip,
            XRHandJointID.IndexTip,
            XRHandJointID.MiddleTip,
            XRHandJointID.RingTip,
            XRHandJointID.LittleTip,
        };

        void CachePose(XRHand hand, XRHandJointID id)
        {
            if (!_poses.ContainsKey(id) && hand.GetJoint(id).TryGetPose(out var p))
                _poses[id] = p;
        }

        bool IsHandOpen()
        {
            if (!_poses.TryGetValue(XRHandJointID.Palm, out var palm)) return false;
            float total = 0f; int count = 0;
            foreach (var tip in TipJoints)
                if (_poses.TryGetValue(tip, out var tp))
                    { total += Vector3.Distance(tp.position, palm.position); count++; }
            return count > 0 && (total / count) >= openHandDistance;
        }

        // ── FixedUpdate ───────────────────────────────────────────────────────
        void FixedUpdate()
        {
            if (!_tracked)
            {
                if (_initialized)
                {
                    _initialized = false;
                    foreach (var seg in _bones)
                    {
                        seg.capsule.enabled = false;
                        if (seg.debugMesh != null)
                            seg.debugMesh.GetComponent<MeshRenderer>().enabled = false;
                    }
                }
                return;
            }

            foreach (var seg in _bones)
                MoveSeg(seg);

            if (!_initialized)
            {
                _initialized = true;
                foreach (var seg in _bones)
                {
                    seg.capsule.enabled = true;
                    if (seg.debugMesh != null)
                        seg.debugMesh.GetComponent<MeshRenderer>().enabled = true;
                }
            }

            if (_poses.TryGetValue(XRHandJointID.Wrist, out var wrist))
            {
                _wristSpeed    = (_wrist.position - _prevWristPos).magnitude / Time.fixedDeltaTime;
                _prevWristPos  = _wrist.position;
                _anchorVelocity = (wrist.position - _prevAnchorPos) / Time.fixedDeltaTime;
                _prevAnchorPos  = wrist.position;
                _wrist          = wrist;
            }

            CarryGrabbed();
            UpdateGrab();
        }

        void MoveSeg(HandBoneSegment seg)
        {
            if (!_poses.TryGetValue(seg.jointA, out var pA) ||
                !_poses.TryGetValue(seg.jointB, out var pB)) return;

            Vector3 dir = pB.position - pA.position;
            float   len = dir.magnitude;
            if (len < 0.001f) return;

            Vector3 up = pA.rotation * Vector3.up;
            if (Mathf.Abs(Vector3.Dot(up, dir / len)) > 0.99f)
                up = pA.rotation * Vector3.right;

            seg.rb.MovePosition((pA.position + pB.position) * 0.5f);
            seg.rb.MoveRotation(Quaternion.LookRotation(dir, up));

            float h = len + seg.capsule.radius * 2f;
            seg.capsule.height = h;

            if (seg.debugMesh != null)
            {
                float r = seg.capsule.radius;
                seg.debugMesh.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
            }
        }

        // ── Grab logic ───────────────────────────────────────────────────────
        void UpdateGrab()
        {
            var stale = new List<Rigidbody>();
            foreach (var rb in _touching.Keys)
                if (rb == null) stale.Add(rb);
            foreach (var rb in stale) _touching.Remove(rb);

            if (_grabbed != null)
            {
                if (IsHandOpen())
                    Release();
                return;
            }

            foreach (var rb in new List<Rigidbody>(_contactFrames.Keys))
            {
                if (_touching.ContainsKey(rb) &&
                    _touching[rb].Count >= grabThreshold &&
                    HasOpposingContacts(rb))
                    _contactFrames[rb]++;
                else
                    _contactFrames[rb] = 0;
            }

            if (_wristSpeed >= grabMaxSpeed) return;

            Rigidbody best      = null;
            int       bestCount = 0;
            foreach (var (rb, segs) in _touching)
            {
                if (rb == null || rb.isKinematic) continue;
                if (segs.Count >= grabThreshold &&
                    HasOpposingContacts(rb) &&
                    segs.Count > bestCount)
                { bestCount = segs.Count; best = rb; }
            }

            if (best == null) return;
            if (!ThumbTouching(best)) return;
            if (!_contactFrames.ContainsKey(best)) _contactFrames[best] = 0;
            if (_contactFrames[best] >= grabContactFrames)
                Grab(best);
        }

        // Any two touching bones must have opposing contact normals
        bool HasOpposingContacts(Rigidbody rb)
        {
            if (!_touching.TryGetValue(rb, out var segs)) return false;
            var list = new List<HandBoneSegment>(segs);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].lastContactNormal == Vector3.zero) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (list[j].lastContactNormal == Vector3.zero) continue;
                    if (Vector3.Dot(list[i].lastContactNormal, list[j].lastContactNormal)
                        < opposingDotThreshold)
                        return true;
                }
            }
            return false;
        }

        bool ThumbTouching(Rigidbody rb)
        {
            if (!_touching.TryGetValue(rb, out var segs)) return false;
            foreach (var seg in segs)
                if (FingerGroup(seg.jointA) == 0) return true;
            return false;
        }

        static int FingerGroup(XRHandJointID id)
        {
            if (id >= XRHandJointID.ThumbMetacarpal && id <= XRHandJointID.ThumbTip)  return 0;
            if (id >= XRHandJointID.IndexProximal   && id <= XRHandJointID.IndexTip)  return 1;
            if (id >= XRHandJointID.MiddleProximal  && id <= XRHandJointID.MiddleTip) return 2;
            if (id >= XRHandJointID.RingProximal    && id <= XRHandJointID.RingTip)   return 3;
            if (id >= XRHandJointID.LittleProximal  && id <= XRHandJointID.LittleTip) return 4;
            return -1;
        }

        void Grab(Rigidbody rb)
        {
            _grabbed          = rb;
            rb.isKinematic    = true;
            _grabLocalPos     = Quaternion.Inverse(_wrist.rotation) * (rb.position - _wrist.position);
            _grabLocalRot     = Quaternion.Inverse(_wrist.rotation) * rb.rotation;
            _prevAnchorPos    = _wrist.position;
            OnGrab?.Invoke(rb);
        }

        void CarryGrabbed()
        {
            if (_grabbed == null) return;
            _grabbed.MovePosition(_wrist.position + _wrist.rotation * _grabLocalPos);
            _grabbed.MoveRotation(_wrist.rotation * _grabLocalRot);
        }

        void Release()
        {
            var prev = _grabbed;
            _grabbed = null;
            if (prev != null)
            {
                prev.isKinematic    = false;
                prev.linearVelocity = _anchorVelocity;
                prev.angularVelocity = Vector3.zero;
            }
            OnRelease?.Invoke(prev);
        }

        // ── Contact callbacks ─────────────────────────────────────────────────
        void OnSegmentEnter(HandBoneSegment seg, Collision col)
        {
            var rb = col.rigidbody;
            if (rb == null || (rb.isKinematic && rb != _grabbed)) return;
            if (!_touching.ContainsKey(rb)) _touching[rb] = new HashSet<HandBoneSegment>();
            _touching[rb].Add(seg);
            if (!_contactFrames.ContainsKey(rb)) _contactFrames[rb] = 0;
        }

        void OnSegmentExit(HandBoneSegment seg, Collision col)
        {
            var rb = col.rigidbody;
            if (rb == null) return;
            if (_touching.TryGetValue(rb, out var segs))
            {
                segs.Remove(seg);
                if (segs.Count == 0)
                {
                    _touching.Remove(rb);
                    _contactFrames.Remove(rb);
                }
            }
        }
    }
}
