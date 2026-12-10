using UnityEngine;

namespace SimulationCourse
{
    public sealed class KartWheelSpin : MonoBehaviour
    {
        private Rigidbody _body;
        private KartController _kart;
        private float _angle;
        private void Awake()
        {
            _body = GetComponentInParent<Rigidbody>();
            _kart = GetComponentInParent<KartController>();
        }
        private void LateUpdate()
        {
            if (_body == null || _kart == null) return;
            float radius = Mathf.Max(_kart.Config.wheelRadius, 0.05f);
            // Ось колеса — X: меняем радиус в плоскости YZ, сохраняя ширину.
            float factor = radius / 0.3f;
            transform.localPosition = Vector3.up * radius;
            transform.localScale = new Vector3(1, factor, factor);
            Transform point = transform.parent;
            float speed = Vector3.Dot(_body.GetPointVelocity(point.position), point.forward);
            _angle = (_angle + speed / radius * Mathf.Rad2Deg * Time.deltaTime) % 360f;
            transform.localRotation = Quaternion.AngleAxis(_angle, Vector3.right);
        }
    }
}
