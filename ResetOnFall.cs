using UnityEngine;

namespace TactFeedback
{
    public class ResetOnFall : MonoBehaviour
    {
        public float   fallThreshold = 8f;
        public Vector3 resetPosition = new Vector3(0f, 0f, 0f);
        [Tooltip("Seconds to wait before starting to check — lets physics settle on spawn")]
        public float   startDelay    = 2f;

        Rigidbody _rb;
        float     _elapsed;

        void Awake() => _rb = GetComponent<Rigidbody>();

        void FixedUpdate()
        {
            _elapsed += Time.fixedDeltaTime;
            if (_elapsed < startDelay) return;
            if (transform.position.y > -fallThreshold) return;

            _elapsed = 0f;

            if (_rb != null)
            {
                _rb.position        = resetPosition;
                _rb.linearVelocity  = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            else
            {
                transform.position = resetPosition;
            }
        }
    }
}
