using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public sealed class KartTelemetry : MonoBehaviour
    {
        public KartController kart;
        public GateCourse course;
        private bool _settings;
        private GUIStyle _text, _small, _box;
        private void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.tabKey.wasPressedThisFrame) _settings = !_settings;
            if (Keyboard.current.rKey.wasPressedThisFrame) { kart.ResetKart(); course.ResetCourse(); }
        }
        private void InitStyles()
        {
            _text = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            _small = new GUIStyle(_text) { fontSize = 14 };
            _box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10,10,8,8) };
        }
        private void OnGUI()
        {
            if (kart == null || kart.Engine == null) return;
            if (_text == null) InitStyles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            WheelState[] w = kart.Wheels;
            KartEngine engine = kart.Engine;
            GUILayout.BeginArea(new Rect(10,10,490,310), _box);
            GUILayout.Label("Картинг", _text);
            GUILayout.Label($"Скорость: {kart.Speed:0.0} м/с ({kart.Speed * 3.6f:0.0} км/ч)", _text);
            GUILayout.Label($"Обороты: {engine.CurrentRpm:0} / {engine.MaxRpm:0} об/мин", _text);
            GUILayout.Label($"Момент двигателя: {kart.EngineTorque:0.0} Н·м", _text);
            GUILayout.Label($"Fx задней оси: {w[2].Fx + w[3].Fx:0} Н", _text);
            GUILayout.Label($"Fy передней оси: {w[0].Fy + w[1].Fy:0} Н", _text);
            GUILayout.Label($"v_lat передних: {w[0].VLat:0.00}; {w[1].VLat:0.00} м/с", _text);
            GUILayout.Label($"v_lat задних: {w[2].VLat:0.00}; {w[3].VLat:0.00} м/с", _text);
            GUILayout.Label($"Ручник: {(kart.HandbrakeActive ? "включён" : "выключен")}", _text);
            if (course != null)
                GUILayout.Label($"Ворота: {course.Passed}/{course.Total}. Время: {course.Elapsed:0.0} с" +
                    (course.Finished ? " — круг пройден" : ""), _text);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(10,620,740,90));
            GUILayout.Label("W — газ, S — тормоз, A/D — руль, Space — ручник", _small);
            GUILayout.Label("R — на старт, C — камера. Геймпад: левый стик и нижняя кнопка.", _small);
            if (GUILayout.Button("Настройки (Tab)", GUILayout.Width(160))) _settings = !_settings;
            GUILayout.EndArea();
            if (_settings) DrawSettings();
        }
        private void DrawSettings()
        {
            GUILayout.BeginArea(new Rect(900,10,370,520), _box);
            GUILayout.Label("Параметры картинга", _text);
            GUILayout.Label("Изменения действуют в текущем запуске", _small);
            KartConfig c = kart.Config;
            c.frictionCoefficient = Slider("Сцепление μ", c.frictionCoefficient,0.2f,1.8f);
            c.frontLateralStiffness = Slider("Жёсткость передних шин",c.frontLateralStiffness,100,1000);
            c.rearLateralStiffness = Slider("Жёсткость задних шин",c.rearLateralStiffness,100,1000);
            c.maxSteerAngle = Slider("Угол руля, °",c.maxSteerAngle,10,40);
            c.flywheelInertia = Slider("Инерция маховика, кг·м²",c.flywheelInertia,0.05f,1);
            bool editable = kart.CanChangeDrivetrain;
            GUI.enabled = editable;
            float maxRpm = Slider("Предельные обороты",c.maxRpm,5000,10000);
            float ratio = Slider("Передаточное число",c.gearRatio,8,16);
            float radius = Slider("Радиус колеса, м",c.wheelRadius,0.2f,0.4f);
            GUI.enabled = true;
            if (editable) kart.TrySetDrivetrain(maxRpm, ratio, radius);
            GUILayout.Label("Обороты, передача и радиус меняются\nпосле остановки картинга.",_small);
            GUILayout.EndArea();
        }
        private float Slider(string label, float value, float min, float max)
        {
            GUILayout.Label($"{label}: {value:0.##}", _small);
            return GUILayout.HorizontalSlider(value,min,max);
        }
    }
}
