using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    // Собирает те же обычные объекты, которые можно создать вручную в редакторе.
    public static class KartSceneFactory
    {
        private static Material Material(string name, Color color)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name; material.color = color;
            material.SetFloat("_Glossiness",0f);
            return material;
        }
        private static GameObject Shape(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, Material material, bool collider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent,false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        private static GameObject Ring(string name, float inner, float outer, Material material)
        {
            GameObject road = new GameObject(name);
            float radius = (inner + outer) * 0.5f;
            const int count = 32;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * Mathf.PI / count;
                GameObject section = Shape("Road section", PrimitiveType.Cube, road.transform,
                    new Vector3(radius * Mathf.Cos(angle), 0.008f, radius * Mathf.Sin(angle)),
                    new Vector3(outer - inner, 0.01f, 2 * Mathf.PI * radius / count + 0.2f), material);
                section.transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)));
            }
            return road;
        }
        public static KartController Create(KartConfig config, InputActionAsset controls)
        {
            Time.fixedDeltaTime = 0.02f;
            Physics.gravity = new Vector3(0,-9.81f,0);
            RenderSettings.ambientLight = new Color(0.65f,0.65f,0.65f);
            RenderSettings.fog = false; RenderSettings.fogColor = new Color(0.63f,0.76f,0.85f);
            RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0025f;
            Material grass = Material("Ground",new Color(0.30f,0.38f,0.29f));
            Material asphalt = Material("Road",new Color(0.25f,0.25f,0.25f));
            Material white = Material("White",Color.white);
            Material cyan = Material("Gates",new Color(0.85f,0.55f,0.15f));
            Material red = Material("Body",new Color(0.28f,0.42f,0.62f));
            Material black = Material("Rubber",new Color(0.08f,0.08f,0.08f));
            Material steel = Material("Steel",new Color(0.5f,0.5f,0.5f));
            Shape("Ground 400 x 400",PrimitiveType.Cube,null,new Vector3(0,-0.5f,0),new Vector3(400,1,400),grass,true);
            Shape("Straight test area ground",PrimitiveType.Cube,null,new Vector3(35,-0.5f,400),new Vector3(100,1,400),grass,true);
            Shape("Test straight",PrimitiveType.Cube,null,new Vector3(35,0.008f,180),new Vector3(12,0.006f,360),asphalt);
            for(int side=-1;side<=1;side+=2)
                Shape("Straight edge",PrimitiveType.Cube,null,new Vector3(35+side*5.8f,0.013f,180),new Vector3(0.12f,0.004f,360),white);
            Ring("Circular road",28.5f,41.5f,asphalt);
            Shape("Start line",PrimitiveType.Cube,null,new Vector3(35,0.02f,0),new Vector3(12,0.005f,0.2f),white);

            GameObject kart = new GameObject("Kart"); kart.SetActive(false);
            kart.transform.position = new Vector3(35,0,0);
            Rigidbody rb = kart.AddComponent<Rigidbody>(); rb.mass = config.mass;
            rb.linearDamping=0; rb.angularDamping=0.5f; rb.interpolation=RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.centerOfMass=config.centerOfMass;
            BoxCollider box = kart.AddComponent<BoxCollider>();
            box.center=new Vector3(0,0.17f,0); box.size=new Vector3(1.1f,0.3f,1.8f);
            PhysicsMaterial frictionless = new PhysicsMaterial("Frictionless") {
                dynamicFriction=0, staticFriction=0, bounciness=0,
                frictionCombine=PhysicsMaterialCombine.Minimum, bounceCombine=PhysicsMaterialCombine.Minimum};
            box.sharedMaterial=frictionless;
            KartVisualBuilder.BuildBody(kart.transform, red, black, steel);
            string[] names={"FrontLeft","FrontRight","RearLeft","RearRight"};
            Transform[] points=new Transform[4];
            for(int i=0;i<4;i++)
            {
                points[i]=new GameObject(names[i]).transform; points[i].SetParent(kart.transform,false);
                points[i].localPosition=new Vector3(i%2==0?-0.65f:0.65f,0,i<2?0.65f:-0.65f);
                KartVisualBuilder.BuildWheel(points[i], i % 2 == 0 ? -1 : 1, black, steel, config.wheelRadius);
            }
            KartEngine engine=kart.AddComponent<KartEngine>(); engine.Configure(config);
            KartController controller=kart.AddComponent<KartController>();
            controller.Configure(config,points,InputActionReference.Create(controls.FindAction("Kart/Move",true)),
                InputActionReference.Create(controls.FindAction("Kart/Handbrake",true)));
            GameObject courseObject=new GameObject("Gate Course");
            GateCourse course=courseObject.AddComponent<GateCourse>(); course.kart=kart.transform;
            course.gates=new Transform[8];
            for(int i=0;i<8;i++)
            {
                float a=(i+1)*Mathf.PI/4;
                Transform gate=new GameObject("Gate "+(i+1)).transform;
                gate.SetParent(courseObject.transform); gate.position=new Vector3(35*Mathf.Cos(a),1.5f,35*Mathf.Sin(a));
                gate.rotation=Quaternion.LookRotation(new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a)));
                Shape("Left post",PrimitiveType.Cube,gate,new Vector3(-5.1f,0.1f,0),new Vector3(0.2f,3.2f,0.2f),cyan);
                Shape("Right post",PrimitiveType.Cube,gate,new Vector3(5.1f,0.1f,0),new Vector3(0.2f,3.2f,0.2f),cyan);
                Shape("Top bar",PrimitiveType.Cube,gate,new Vector3(0,1.6f,0),new Vector3(10.4f,0.2f,0.2f),cyan);
                var textGo=new GameObject("Gate number",typeof(TextMesh)); textGo.transform.SetParent(gate,false);
                textGo.transform.localPosition=new Vector3(0,1.85f,0); textGo.transform.localRotation=Quaternion.identity;
                TextMesh text=textGo.GetComponent<TextMesh>(); text.text=(i+1).ToString("00");
                text.characterSize=0.12f; text.fontSize=48; text.anchor=TextAnchor.MiddleCenter; text.color=Color.white;
                course.gates[i]=gate;
            }
            GameObject cameraGo=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(KartCamera));
            cameraGo.tag="MainCamera"; cameraGo.transform.position=kart.transform.position+new Vector3(0,2.6f,-4.7f);
            cameraGo.transform.LookAt(kart.transform.position+Vector3.up*0.4f);
            Camera camera=cameraGo.GetComponent<Camera>(); camera.fieldOfView=52; camera.farClipPlane=500;
            camera.backgroundColor=new Color(0.63f,0.76f,0.85f); camera.clearFlags=CameraClearFlags.SolidColor;
            cameraGo.GetComponent<KartCamera>().target=kart.transform;
            var lightGo=new GameObject("Sun",typeof(Light)); lightGo.transform.rotation=Quaternion.Euler(45,-25,0);
            Light light=lightGo.GetComponent<Light>(); light.type=LightType.Directional; light.intensity=1f; light.shadows=LightShadows.Soft;
            KartTelemetry telemetry=new GameObject("Telemetry HUD").AddComponent<KartTelemetry>();
            telemetry.kart=controller; telemetry.course=course;
            kart.SetActive(true);
            return controller;
        }
    }
}
