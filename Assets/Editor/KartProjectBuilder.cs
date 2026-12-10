using System.Collections.Generic;
using System.IO;
using SimulationCourse;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

[InitializeOnLoad]
public static class KartProjectBuilder
{
    private const string ScenePath = "Assets/Scenes/Karting.unity";
    private const string ConfigPath = "Assets/Generated/KartDefault.asset";
    static KartProjectBuilder()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("KartAcceptance",false)) return;
            SessionState.SetBool("KartAcceptance",false);
            new GameObject("Acceptance checks").AddComponent<KartAcceptanceRunner>();
        };
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(ConfigPath)) BuildScene();
        };
    }
    [MenuItem("Karting/1. Собрать сцену заново")]
    public static void BuildScene()
    {
        Directory.CreateDirectory("Assets/Generated");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        KartConfig config=AssetDatabase.LoadAssetAtPath<KartConfig>(ConfigPath);
        if(config==null) { config=ScriptableObject.CreateInstance<KartConfig>(); AssetDatabase.CreateAsset(config,ConfigPath); }
        InputActionAsset controls=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Resources/KartControls.inputactions");
        if(controls==null) throw new System.InvalidOperationException("Не импортирован KartControls.inputactions");
        KartController controller=KartSceneFactory.Create(config,controls);
        // Сохраняем созданные материалы/сетки/ссылки как настоящие ассеты.
        var seen=new HashSet<Object>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach(Material material in renderer.sharedMaterials)
                    SaveAsset(material,seen,"mat");
            foreach(MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                SaveAsset(filter.sharedMesh,seen,"asset");
            foreach(Collider collider in root.GetComponentsInChildren<Collider>(true))
                SaveAsset(collider.sharedMaterial,seen,"physicMaterial");
        }
        var serialized=new SerializedObject(controller);
        SaveAsset(serialized.FindProperty("_moveActionRef").objectReferenceValue,seen,"asset");
        SaveAsset(serialized.FindProperty("_handbrakeActionRef").objectReferenceValue,seen,"asset");
        PlayerSettings.companyName="SimulationCourse"; PlayerSettings.productName="Karting Physics Lab";
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input=settings.FindProperty("activeInputHandler");
        if(input!=null) { input.intValue=1; settings.ApplyModifiedPropertiesWithoutUndo(); }
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=controller.gameObject;
        Debug.Log("Картинг собран. Откройте Game и нажмите Play. Проверки: Karting / 2.");
    }
    private static void SaveAsset(Object asset,HashSet<Object> seen,string extension)
    {
        if(asset==null || !seen.Add(asset) || EditorUtility.IsPersistent(asset)) return;
        // Встроенные сетки примитивов и шрифт уже имеют путь Unity.
        if(!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset))) return;
        string safeName=asset.name.Replace('/','_').Replace(':','_');
        AssetDatabase.CreateAsset(asset,AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/"+safeName+"."+extension));
    }
    [MenuItem("Karting/2. Запустить проверки в Play Mode")]
    private static void Validate()
    {
        if(EditorApplication.isPlaying) { Debug.LogWarning("Сначала остановите Play Mode."); return; }
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("KartAcceptance",true);
        EditorApplication.EnterPlaymode();
    }
    public static void RebuildAndValidateBatch()
    {
        BuildScene();
        SessionState.SetBool("KartAcceptance", true);
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Karting/4. Сохранить превью")]
    public static void CapturePreview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Camera camera = Camera.main;
        Transform kart = Object.FindAnyObjectByType<KartController>().transform;
        Directory.CreateDirectory("Validation");
        CaptureCamera(camera, "Validation/GameplayPreview.png");
        Vector3 position = camera.transform.position;
        Quaternion rotation = camera.transform.rotation;
        camera.transform.position = kart.position + new Vector3(2.8f, 1.8f, 3.4f);
        camera.transform.LookAt(kart.position + Vector3.up * 0.35f);
        CaptureCamera(camera, "Validation/KartPreview.png");
        camera.transform.SetPositionAndRotation(position, rotation);
    }
    private static void CaptureCamera(Camera camera, string path)
    {
        RenderTexture target = new RenderTexture(1600, 900, 24);
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = previous;
        Object.DestroyImmediate(image);
        target.Release();
        Object.DestroyImmediate(target);
    }
    [MenuItem("Karting/3. Собрать Windows-версию")]
    public static void BuildWindows()
    {
        string destination=EditorUtility.SaveFolderPanel("Куда сохранить игру?","", "KartingBuild");
        if(string.IsNullOrEmpty(destination)) return;
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},Path.Combine(destination,"Karting.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("Результат сборки: "+report.summary.result);
    }
}
