using UnityEngine;

namespace SimulationCourse
{
    // Визуальная модель из стандартных кубов и цилиндров Unity.
    public static class KartVisualBuilder
    {
        private static GameObject Part(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        public static void BuildBody(Transform kart, Material body, Material seat, Material metal)
        {
            Part("Chassis", PrimitiveType.Cube, kart,
                new Vector3(0, 0.17f, 0), new Vector3(1.1f, 0.3f, 1.8f), body);
            Part("Seat", PrimitiveType.Cube, kart,
                new Vector3(0, 0.37f, -0.25f), new Vector3(0.45f, 0.12f, 0.45f), seat);
            Part("Seat back", PrimitiveType.Cube, kart,
                new Vector3(0, 0.57f, -0.5f), new Vector3(0.45f, 0.4f, 0.1f), seat);
            Part("Engine", PrimitiveType.Cube, kart,
                new Vector3(0.37f, 0.4f, -0.65f), new Vector3(0.25f, 0.2f, 0.3f), metal);
            GameObject steering = Part("Steering wheel", PrimitiveType.Cylinder, kart,
                new Vector3(0, 0.65f, 0.25f), new Vector3(0.3f, 0.025f, 0.3f), seat);
            steering.transform.localRotation = Quaternion.Euler(55, 0, 0);
        }

        public static void BuildWheel(Transform point, int outerSide, Material tyre, Material metal, float radius)
        {
            Transform spin = new GameObject("Wheel spin").transform;
            spin.SetParent(point, false);
            spin.localPosition = Vector3.up * radius;
            spin.localScale = new Vector3(1, radius / 0.3f, radius / 0.3f);
            spin.gameObject.AddComponent<KartWheelSpin>();
            GameObject wheel = Part("Wheel", PrimitiveType.Cylinder, spin,
                Vector3.zero, new Vector3(0.6f, 0.1f, 0.6f), tyre);
            wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
            GameObject hub = Part("Hub", PrimitiveType.Cylinder, spin,
                new Vector3(outerSide * 0.105f, 0, 0), new Vector3(0.2f, 0.012f, 0.2f), metal);
            hub.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }
    }
}
