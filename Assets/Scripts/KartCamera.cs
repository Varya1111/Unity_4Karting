using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public sealed class KartCamera : MonoBehaviour
    {
        public Transform target;
        private bool _overhead;
        private void LateUpdate()
        {
            if (target == null) return;
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) _overhead = !_overhead;
            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
            Vector3 offset = _overhead ? new Vector3(0, 28, -0.01f) : Vector3.up * 2.6f - forward * 4.7f;
            transform.position = Vector3.Lerp(transform.position, target.position + offset,
                1 - Mathf.Exp(-8 * Time.deltaTime));
            Quaternion look = Quaternion.LookRotation(target.position + Vector3.up * 0.35f - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1 - Mathf.Exp(-12 * Time.deltaTime));
        }
    }
}
