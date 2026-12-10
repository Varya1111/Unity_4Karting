using System.Collections;
using System.IO;
using UnityEngine;

namespace SimulationCourse
{
    // Испытания используют настоящий Rigidbody и те же методы, что игра.
    public sealed class KartAcceptanceRunner : MonoBehaviour
    {
        [System.Serializable] private class Results
        {
            public float speedAt12Seconds, rpmAt12Seconds, maxObservedRpm;
            public float yawIn1_5Seconds, speedAfter4SecondsBraking, speedAfter6SecondsBraking;
            public float rearSlipWithoutHandbrake, rearSlipWithHandbrake, rearSlipDifference;
            public float gateWidth, gateHeight, minimumUprightDot = 1;
            public bool accelerationPass, steeringPass, brakingPass, handbrakePass, oneEngineStepPass;
            public bool timerResetPass, wheelRadiusPass, stationarySettingsPass, movingSettingsBlocked;
            public bool rpmCouplingPass, gateSizePass, uprightPass, frictionCirclePass = true;
            public bool AllPassed => accelerationPass && steeringPass && brakingPass && handbrakePass &&
                oneEngineStepPass && timerResetPass && wheelRadiusPass && stationarySettingsPass &&
                movingSettingsBlocked && rpmCouplingPass && gateSizePass && uprightPass && frictionCirclePass;
        }
        private KartController _kart;
        private Rigidbody _body;
        private Results _results;
        private readonly WaitForFixedUpdate _step = new WaitForFixedUpdate();
        private void FixedUpdate()
        {
            if (_results == null || _body == null) return;
            float upright = Vector3.Dot(_body.rotation * Vector3.up, Vector3.up);
            _results.minimumUprightDot = Mathf.Min(_results.minimumUprightDot, upright);
            foreach (WheelState wheel in _kart.Wheels)
                if (new Vector2(wheel.Fx, wheel.Fy).magnitude >
                    _kart.Config.frictionCoefficient * wheel.NormalForce + 0.01f)
                    _results.frictionCirclePass = false;
        }
        private IEnumerator Drive(float seconds, float steer, float throttle, bool handbrake)
        {
            _kart.SetInput(steer, throttle, handbrake);
            for (int i = 0; i < Mathf.RoundToInt(seconds / Time.fixedDeltaTime); i++) yield return _step;
        }
        private IEnumerator Start()
        {
            _kart = FindAnyObjectByType<KartController>();
            _body = _kart.GetComponent<Rigidbody>();
            GateCourse course = FindAnyObjectByType<GateCourse>();
            _kart.ExternalInput = true;
            Results r = _results = new Results();
            _kart.ResetKart(); course.ResetCourse();
            yield return Drive(1, 0, 0, false);
            r.timerResetPass = course.Elapsed < 0.001f && course.Passed == 0;

            r.stationarySettingsPass = _kart.TrySetDrivetrain(8000, 12, 0.4f);
            yield return null; yield return null;
            r.wheelRadiusPass = true;
            foreach (KartWheelSpin wheel in _kart.GetComponentsInChildren<KartWheelSpin>())
                r.wheelRadiusPass &= Mathf.Abs(wheel.transform.localPosition.y - 0.4f) < 0.001f &&
                    Mathf.Abs(wheel.transform.Find("Wheel").GetComponent<Renderer>().bounds.size.y * 0.5f - 0.4f) < 0.01f;
            _kart.TrySetDrivetrain(8000, 12, 0.3f);
            yield return null; yield return null;

            Transform gate = course.gates[0];
            Transform left = gate.Find("Left post"), right = gate.Find("Right post"), top = gate.Find("Top bar");
            r.gateWidth = right.localPosition.x - right.localScale.x * 0.5f -
                (left.localPosition.x + left.localScale.x * 0.5f);
            r.gateHeight = gate.position.y + top.localPosition.y - top.localScale.y * 0.5f;
            r.gateSizePass = Mathf.Abs(r.gateWidth - 10) < 0.001f && Mathf.Abs(r.gateHeight - 3) < 0.001f;

            _kart.ResetKart();
            int before = _kart.Engine.SimulationSteps;
            _kart.SetInput(0, 1, false);
            for (int i = 0; i < 600; i++)
            { yield return _step; r.maxObservedRpm = Mathf.Max(r.maxObservedRpm, _kart.Engine.CurrentRpm); }
            r.oneEngineStepPass = _kart.Engine.SimulationSteps - before == 600;
            r.speedAt12Seconds = _kart.Speed; r.rpmAt12Seconds = _kart.Engine.CurrentRpm;
            r.accelerationPass = r.speedAt12Seconds > 12 && r.speedAt12Seconds < 25 &&
                r.rpmAt12Seconds > 4000 && r.maxObservedRpm <= _kart.Engine.MaxRpm + 1;
            bool accepted = _kart.TrySetDrivetrain(5000, 16, 0.2f);
            r.movingSettingsBlocked = !accepted && Mathf.Abs(_kart.Config.maxRpm - 8000) < 1 &&
                Mathf.Abs(_kart.Config.gearRatio - 12) < 0.001f && Mathf.Abs(_kart.Config.wheelRadius - 0.3f) < 0.001f;
            float requiredRpm = Mathf.Abs(_kart.ForwardSpeed) * 60 / (2 * Mathf.PI * _kart.Config.wheelRadius) * _kart.Config.gearRatio;
            r.rpmCouplingPass = _kart.Engine.CurrentRpm + 2 >= requiredRpm;

            yield return Drive(4, 0, -1, false);
            r.speedAfter4SecondsBraking = _kart.Speed;
            yield return Drive(2, 0, -1, false);
            r.speedAfter6SecondsBraking = _kart.Speed;
            r.brakingPass = r.speedAfter4SecondsBraking < 1 && _kart.Speed < 0.1f &&
                Vector3.Dot(_body.linearVelocity, _kart.transform.forward) > -0.001f;

            _kart.ResetKart(); yield return Drive(3, 0, 1, false);
            float initial = _body.rotation.eulerAngles.y;
            yield return Drive(1.5f, 1, 0, false);
            r.yawIn1_5Seconds = Mathf.Abs(Mathf.DeltaAngle(initial, _body.rotation.eulerAngles.y));
            r.steeringPass = r.yawIn1_5Seconds > 15;
            _kart.ResetKart(); yield return Drive(3, 0, 1, false);
            _kart.SetInput(0.65f, 0, false);
            for (int i = 0; i < 75; i++)
            { yield return _step; r.rearSlipWithoutHandbrake = Mathf.Max(r.rearSlipWithoutHandbrake, RearSlip()); }
            _kart.ResetKart(); yield return Drive(3, 0, 1, false);
            _kart.SetInput(0.65f, 0, true);
            for (int i = 0; i < 75; i++)
            { yield return _step; r.rearSlipWithHandbrake = Mathf.Max(r.rearSlipWithHandbrake, RearSlip()); }
            r.rearSlipDifference = r.rearSlipWithHandbrake - r.rearSlipWithoutHandbrake;
            r.handbrakePass = r.rearSlipDifference >= 1.5f;
            r.uprightPass = r.minimumUprightDot > 0.7f;

            _kart.SetInput(0, 0, false); _kart.ResetKart(); course.ResetCourse();
            yield return Drive(1, 0, 0, false);
            r.timerResetPass &= course.Elapsed < 0.001f && course.Passed == 0;
            string json = JsonUtility.ToJson(r, true);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../AcceptanceResults.json")), json);
            Debug.Log("Проверки картинга завершены:\n" + json);
            _kart.ExternalInput = false;
            Destroy(gameObject);
#if UNITY_EDITOR
            if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(r.AllPassed ? 0 : 2);
#endif
        }
        private float RearSlip() => (Mathf.Abs(_kart.Wheels[2].VLat) + Mathf.Abs(_kart.Wheels[3].VLat)) * 0.5f;
    }
}
