using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using XRFaceFilter;

public static class FaceFilterSceneBuilder
{
    private const string LaptopScenePath = "Assets/Scenes/LaptopWebcamFaceFilter.unity";

    [MenuItem("XR Face Filter/Build Laptop Webcam Scene")]
    public static void BuildLaptopWebcamScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before building the laptop webcam scene.");
            return;
        }

        Directory.CreateDirectory("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "LaptopWebcamFaceFilter";

        RenderSettings.ambientLight = Color.white;
        RenderSettings.skybox = null;

        var camera = CreateCamera();
        var preview = CreateWebcamPreview(camera);
        var faceAnchor = CreateFaceAnchor();
        CreateWebcamTracker(preview, faceAnchor, camera);

        EditorSceneManager.SaveScene(scene, LaptopScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(LaptopScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("Laptop Webcam Camera");
        var camera = cameraObject.AddComponent<Camera>();
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.orthographicSize = 1f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 30f;
        cameraObject.AddComponent<AudioListener>();
        return camera;
    }

    private static RawImage CreateWebcamPreview(Camera camera)
    {
        var canvasObject = new GameObject("Webcam Preview Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = -100;

        var canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(3.56f, 2f);
        canvasObject.transform.position = new Vector3(0f, 0f, 1.6f);

        var previewObject = new GameObject("Laptop Camera Feed");
        previewObject.transform.SetParent(canvasObject.transform, false);

        var previewRect = previewObject.AddComponent<RectTransform>();
        previewRect.anchorMin = Vector2.zero;
        previewRect.anchorMax = Vector2.one;
        previewRect.offsetMin = Vector2.zero;
        previewRect.offsetMax = Vector2.zero;

        var preview = previewObject.AddComponent<RawImage>();
        preview.color = Color.white;
        return preview;
    }

    private static Transform CreateFaceAnchor()
    {
        var anchor = new GameObject("Tracked 2D Face Filter");
        anchor.transform.localPosition = Vector3.zero;
        anchor.transform.localScale = Vector3.one * 0.82f;

        var mask = new GameObject("Round 2D Face Mask");
        mask.transform.SetParent(anchor.transform, false);
        mask.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        mask.transform.localScale = Vector3.one * 1.35f;
        mask.AddComponent<SpriteRenderer>();
        mask.AddComponent<ProceduralBlueMaskFilter>();

        return anchor.transform;
    }

    private static void CreateWebcamTracker(RawImage preview, Transform faceAnchor, Camera camera)
    {
        var trackerObject = new GameObject("Laptop Webcam Face Tracker");
        var tracker = trackerObject.AddComponent<LaptopWebcamFaceTracker>();
        var serialized = new SerializedObject(tracker);
        serialized.FindProperty("cameraPreview").objectReferenceValue = preview;
        serialized.FindProperty("faceAnchor").objectReferenceValue = faceAnchor;
        serialized.FindProperty("sceneCamera").objectReferenceValue = camera;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
