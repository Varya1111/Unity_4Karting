using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public sealed class KartSceneBootstrap : MonoBehaviour
    {
        public InputActionAsset controls;
        private void Awake()
        {
            if(controls == null) controls = Resources.Load<InputActionAsset>("KartControls");
            // Резервный запуск, если автоматическая сборка в Editor была отключена.
            if (FindAnyObjectByType<KartController>() == null)
                KartSceneFactory.Create(ScriptableObject.CreateInstance<KartConfig>(),controls);
            Destroy(gameObject);
        }
    }
}
