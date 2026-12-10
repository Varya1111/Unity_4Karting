using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public struct WheelState
    {
        public float VLong, VLat, Fx, Fy, NormalForce;
        public bool Saturated;
    }

    [RequireComponent(typeof(Rigidbody), typeof(KartEngine))]
    public sealed class KartController : MonoBehaviour
    {
        public const int FrontLeft = 0, FrontRight = 1, RearLeft = 2, RearRight = 3;
        [SerializeField] private KartConfig _config;
        [SerializeField] private Transform _frontLeftWheel, _frontRightWheel, _rearLeftWheel, _rearRightWheel;
        [SerializeField] private KartEngine _engine;
        [SerializeField] private InputActionReference _moveActionRef, _handbrakeActionRef;
        private Rigidbody _rb;
        private Quaternion _frontLeftInitialLocalRot, _frontRightInitialLocalRot;
        private readonly float[] _normalForce = new float[4];
        private readonly WheelState[] _wheels = new WheelState[4];
        private float _throttleInput, _steerInput;
        private bool _handbrake;
        private KartConfig _runtimeConfig;
        public WheelState[] Wheels => _wheels;
        public KartEngine Engine => _engine;
        public KartConfig Config => _runtimeConfig != null ? _runtimeConfig : _config;
        public float ForwardSpeed { get; private set; }
        public float Speed => _rb == null ? 0 : _rb.linearVelocity.magnitude;
        public float EngineTorque { get; private set; }
        public bool HandbrakeActive => _handbrake;
        public bool ExternalInput { get; set; }
        public bool CanChangeDrivetrain => Speed < 0.1f;

        // Новую передачу и радиус задаём на стоящем картинге, без скачка скорости.
        public bool TrySetDrivetrain(float maxRpm, float gearRatio, float wheelRadius)
        {
            if (!CanChangeDrivetrain) return false;
            Config.maxRpm = Mathf.Clamp(maxRpm, 5000f, 10000f);
            Config.revLimiterRpm = Config.maxRpm - 500f;
            Config.gearRatio = Mathf.Clamp(gearRatio, 8f, 16f);
            Config.wheelRadius = Mathf.Clamp(wheelRadius, 0.2f, 0.4f);
            return true;
        }

        public void Configure(KartConfig config, Transform[] points, InputActionReference move, InputActionReference handbrake)
        {
            _config = config;
            _frontLeftWheel = points[0]; _frontRightWheel = points[1];
            _rearLeftWheel = points[2]; _rearRightWheel = points[3];
            _engine = GetComponent<KartEngine>();
            _moveActionRef = move; _handbrakeActionRef = handbrake;
        }
        private void Awake()
        {
            // Копия для настройки во время игры: исходный ассет не перезаписывается.
            _runtimeConfig = Instantiate(_config);
            _rb = GetComponent<Rigidbody>();
            _rb.mass = Config.mass;
            _rb.centerOfMass = Config.centerOfMass;
            _engine.Configure(Config);
            _frontLeftInitialLocalRot = _frontLeftWheel.localRotation;
            _frontRightInitialLocalRot = _frontRightWheel.localRotation;
            ComputeStaticWheelLoads();
        }
        private void OnEnable() { _moveActionRef.action.Enable(); _handbrakeActionRef.action.Enable(); }
        private void OnDisable() { _moveActionRef.action.Disable(); _handbrakeActionRef.action.Disable(); }
        private void OnDestroy() { if (_runtimeConfig != null) Destroy(_runtimeConfig); }
        public void SetInput(float steer, float throttle, bool handbrake)
        {
            _steerInput = Mathf.Clamp(steer, -1, 1);
            _throttleInput = Mathf.Clamp(throttle, -1, 1);
            _handbrake = handbrake;
        }
        private void Update()
        {
            if (!ExternalInput)
            {
                Vector2 move = _moveActionRef.action.ReadValue<Vector2>();
                SetInput(move.x, move.y, _handbrakeActionRef.action.IsPressed());
            }
            RotateFrontWheels();
        }
        private void RotateFrontWheels()
        {
            Quaternion steer = Quaternion.Euler(0, Config.maxSteerAngle * _steerInput, 0);
            _frontLeftWheel.localRotation = _frontLeftInitialLocalRot * steer;
            _frontRightWheel.localRotation = _frontRightInitialLocalRot * steer;
        }
        private void FixedUpdate()
        {
            RotateFrontWheels();
            ComputeStaticWheelLoads();
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            EngineTorque = _engine.Simulate(Mathf.Max(0, _throttleInput), ForwardSpeed,
                Config.gearRatio, Config.wheelRadius, Time.fixedDeltaTime);
            float wheelTorque = EngineTorque * Config.gearRatio * Config.drivetrainEfficiency * 0.5f;
            float brake = Mathf.Max(0, -_throttleInput);
            ApplyWheelForces(FrontLeft, _frontLeftWheel, 0, brake, Config.frontLateralStiffness, Config.rollingResistance);
            ApplyWheelForces(FrontRight, _frontRightWheel, 0, brake, Config.frontLateralStiffness, Config.rollingResistance);
            float rearStiffness = _handbrake ? 0 : Config.rearLateralStiffness;
            float rearRolling = _handbrake ? Config.handbrakeRollingResistance : Config.rollingResistance;
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, rearStiffness, rearRolling);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, rearStiffness, rearRolling);
        }
        private void ComputeStaticWheelLoads()
        {
            float weight = _rb.mass * Mathf.Abs(Physics.gravity.y);
            _normalForce[0] = _normalForce[1] = weight * Config.frontAxleShare * 0.5f;
            _normalForce[2] = _normalForce[3] = weight * (1 - Config.frontAxleShare) * 0.5f;
        }
        private void ApplyWheelForces(int index, Transform wheel, float driveTorque, float brake,
            float lateralStiffness, float rollingResistance)
        {
            Vector3 position = wheel.position;
            Vector3 velocity = _rb.GetPointVelocity(position);
            float vLong = Vector3.Dot(velocity, wheel.forward);
            float vLat = Vector3.Dot(velocity, wheel.right);
            float fx = driveTorque / Config.wheelRadius - rollingResistance * vLong
                - Mathf.Clamp(vLong, -1, 1) * Config.brakeForce * brake;
            float fy = -lateralStiffness * vLat;
            float grip = Config.frictionCoefficient * _normalForce[index];
            Vector2 force = Vector2.ClampMagnitude(new Vector2(fx, fy), grip);
            _rb.AddForceAtPosition(wheel.forward * force.x + wheel.right * force.y, position, ForceMode.Force);
            _wheels[index] = new WheelState { VLong = vLong, VLat = vLat,
                Fx = force.x, Fy = force.y, NormalForce = _normalForce[index],
                Saturated = fx * fx + fy * fy > grip * grip };
        }
        public void ResetKart()
        {
            Vector3 start = new Vector3(35,0,0);
            _rb.position = start; _rb.rotation = Quaternion.identity;
            transform.SetPositionAndRotation(start, Quaternion.identity);
            _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero;
            _engine.ResetEngine(); ForwardSpeed = EngineTorque = 0;
            System.Array.Clear(_wheels, 0, 4);
        }
        private void OnDrawGizmosSelected()
        {
            Transform[] points = {_frontLeftWheel, _frontRightWheel, _rearLeftWheel, _rearRightWheel};
            for (int i = 0; i < 4; i++) if (points[i] != null)
            {
                Gizmos.color = i < 2 ? Color.cyan : Color.yellow;
                Gizmos.DrawSphere(points[i].position, 0.06f);
                if (Application.isPlaying) Gizmos.DrawRay(points[i].position,
                    (points[i].forward * _wheels[i].Fx + points[i].right * _wheels[i].Fy) * 0.003f);
            }
        }
    }
}
