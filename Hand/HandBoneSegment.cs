using System;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace TactFeedback
{
    [RequireComponent(typeof(Rigidbody))]
    public class HandBoneSegment : MonoBehaviour
    {
        [HideInInspector] public XRHandJointID jointA;
        [HideInInspector] public XRHandJointID jointB;
        [HideInInspector] public int zoneIndex;
        [HideInInspector] public Rigidbody rb;
        [HideInInspector] public CapsuleCollider capsule;

        // Last collision data, updated every OnCollisionStay
        [HideInInspector] public Vector3    lastContactNormal;
        [HideInInspector] public float      lastSlideSpeed;
        [HideInInspector] public float      lastNormalSpeed;
        [HideInInspector] public Collider   lastOtherCollider;
        [HideInInspector] public float      lastImpulse;
        [HideInInspector] public Transform  debugMesh;

        public event Action<HandBoneSegment, Collision> onEnter;
        public event Action<HandBoneSegment, Collision> onStay;
        public event Action<HandBoneSegment, Collision> onExit;

        void Awake() => rb = GetComponent<Rigidbody>();

        void OnCollisionEnter(Collision col)
        {
            UpdateContactData(col);
            onEnter?.Invoke(this, col);
        }

        void OnCollisionStay(Collision col)
        {
            UpdateContactData(col);
            onStay?.Invoke(this, col);
        }

        void OnCollisionExit(Collision col)
        {
            lastSlideSpeed    = 0f;
            lastNormalSpeed   = 0f;
            lastImpulse       = 0f;
            lastContactNormal = Vector3.zero;
            onExit?.Invoke(this, col);
        }

        void UpdateContactData(Collision col)
        {
            if (col.contactCount == 0) return;
            var cp = col.GetContact(0);

            lastContactNormal = cp.normal;
            lastOtherCollider = col.collider;
            lastImpulse       = col.impulse.magnitude;

            Vector3 relVel   = col.relativeVelocity;
            lastNormalSpeed  = Mathf.Abs(Vector3.Dot(relVel, cp.normal));
            lastSlideSpeed   = Vector3.ProjectOnPlane(relVel, cp.normal).magnitude;
        }
    }
}
