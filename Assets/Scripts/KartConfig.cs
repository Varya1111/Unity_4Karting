using UnityEngine;

namespace SimulationCourse
{
    [CreateAssetMenu(menuName = "Simulation Course/Kart Config")]
    public sealed class KartConfig : ScriptableObject
    {
        [Header("Шасси")]
        [Min(1)] public float mass = 220f;
        [Range(0.1f, 0.9f)] public float frontAxleShare = 0.45f;
        public Vector3 centerOfMass = new Vector3(0, 0.15f, 0);
        [Header("Шины, Н·с/м")]
        [Range(0.1f, 2)] public float frictionCoefficient = 1;
        [Range(50, 1500)] public float frontLateralStiffness = 400;
        [Range(50, 1500)] public float rearLateralStiffness = 500;
        [Min(0)] public float rollingResistance = 2;
        [Min(0)] public float brakeForce = 500;
        [Min(0)] public float handbrakeRollingResistance = 40;
        [Range(5, 45)] public float maxSteerAngle = 30;
        [Header("Двигатель и передача")]
        public AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(1000,25), new Keyframe(3000,38), new Keyframe(5000,40),
            new Keyframe(6500,35), new Keyframe(8000,15));
        [Min(0.01f)] public float flywheelInertia = 0.2f;
        [Min(0.1f)] public float throttleResponse = 5;
        [Min(0)] public float engineFrictionCoeff = 0.003f;
        [Min(0)] public float loadTorqueCoeff = 1;
        [Min(100)] public float idleRpm = 1000;
        [Min(1500)] public float maxRpm = 8000;
        [Min(1000)] public float revLimiterRpm = 7500;
        [Min(1)] public float gearRatio = 12;
        [Range(0.1f,1)] public float drivetrainEfficiency = 0.9f;
        [Min(0.05f)] public float wheelRadius = 0.3f;
    }
}
