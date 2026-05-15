using UnityEngine;

namespace TactFeedback
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(TactileObjectProperties))]
    public class TactilePhysicsSync : MonoBehaviour
    {
        void Awake()
        {
            var props = GetComponent<TactileObjectProperties>();
            var rb    = GetComponent<Rigidbody>();
            rb.mass   = Mathf.Max(0.01f, props.properties.weight);
        }
    }
}
