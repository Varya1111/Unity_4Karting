using UnityEngine;

namespace SimulationCourse
{
    public sealed class KartEngine : MonoBehaviour
    {
        [SerializeField] private KartConfig _config;
        public float CurrentRpm { get; private set; }
        public float CurrentTorque { get; private set; }
        public float SmoothedThrottle { get; private set; }
        public float RevLimiterFactor { get; private set; } = 1;
        public float MaxRpm => _config.maxRpm;
        public int SimulationSteps { get; private set; }

        public void Configure(KartConfig config) { _config = config; ResetEngine(); }
        private void Awake() { if (_config != null) ResetEngine(); }
        public void ResetEngine()
        {
            CurrentRpm = _config.idleRpm;
            CurrentTorque = SmoothedThrottle = 0;
            RevLimiterFactor = 1;
            SimulationSteps = 0;
        }

        // Единственное место, изменяющее состояние двигателя за физический шаг.
        public float Simulate(float throttleInput, float forwardSpeed, float gearRatio,
            float wheelRadius, float deltaTime)
        {
            SimulationSteps++;
            SmoothedThrottle = Mathf.MoveTowards(SmoothedThrottle,
                Mathf.Clamp01(throttleInput), _config.throttleResponse * deltaTime);
            float wheelRpm = Mathf.Abs(forwardSpeed) * 60f /
                (2f * Mathf.PI * Mathf.Max(wheelRadius, 0.0001f));
            float minimumRpm = Mathf.Max(_config.idleRpm, wheelRpm * gearRatio);
            CurrentRpm = Mathf.Max(CurrentRpm, minimumRpm);
            float limiterStart = Mathf.Min(_config.revLimiterRpm, _config.maxRpm - 1);
            RevLimiterFactor = Mathf.Clamp01((_config.maxRpm - CurrentRpm) /
                (_config.maxRpm - limiterStart));
            float drive = Mathf.Max(0, _config.torqueCurve.Evaluate(CurrentRpm)) *
                SmoothedThrottle * RevLimiterFactor;
            float friction = _config.engineFrictionCoeff * CurrentRpm;
            float load = _config.loadTorqueCoeff * Mathf.Abs(forwardSpeed);
            // J * dω/dt = Mdrive - Mfriction - Mload; rpm = ω * 60/(2π).
            float rpmChange = (drive - friction - load) * 60f /
                (2f * Mathf.PI * Mathf.Max(_config.flywheelInertia, 0.0001f));
            CurrentRpm = Mathf.Clamp(Mathf.Max(minimumRpm, CurrentRpm + rpmChange * deltaTime),
                _config.idleRpm, _config.maxRpm);
            CurrentTorque = drive;
            return drive;
        }
    }
}
