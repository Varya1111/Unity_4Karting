using UnityEngine;

namespace SimulationCourse
{
    public sealed class GateCourse : MonoBehaviour
    {
        public Transform kart;
        public Transform[] gates;
        public int Passed { get; private set; }
        public int Total => gates.Length;
        public float Elapsed { get; private set; }
        public bool Finished => Passed >= Total;
        private Rigidbody _body;
        private Vector3 _previousPosition;
        private bool _started;
        private Vector3 Position => _body != null ? _body.position : kart.position;

        private void Start() { ResetCourse(); }
        public void ResetCourse()
        {
            Passed = 0; Elapsed = 0; _started = false;
            if (kart == null) return;
            _body = kart.GetComponent<Rigidbody>();
            // Берём положение физического тела, а не запаздывающего визуала.
            _previousPosition = Position;
        }
        private void FixedUpdate()
        {
            if (kart == null || Finished) return;
            Vector3 position = Position;
            Vector3 velocity = _body != null ? _body.linearVelocity :
                (position - _previousPosition) / Time.fixedDeltaTime;
            // Вертикальная посадка на землю и телепортация не запускают часы.
            if (!_started && Vector3.ProjectOnPlane(velocity, Vector3.up).sqrMagnitude > 0.01f)
                _started = true;
            if (_started) Elapsed += Time.fixedDeltaTime;
            Transform gate = gates[Passed];
            Vector3 previous = gate.InverseTransformPoint(_previousPosition);
            Vector3 current = gate.InverseTransformPoint(position);
            if (previous.z < 0 && current.z >= 0)
            {
                float fraction = -previous.z / (current.z - previous.z);
                Vector3 crossing = Vector3.Lerp(previous, current, fraction);
                if (Mathf.Abs(crossing.x) < 5 && crossing.y > -1.6f && crossing.y < 1.5f) Passed++;
            }
            _previousPosition = position;
        }
    }
}
