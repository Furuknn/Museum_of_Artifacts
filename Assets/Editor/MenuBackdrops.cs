using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Photographs the game's own levels in violet haze for the menu screens. The level scenes are opened, never saved.
/// Command line: -executeMethod MenuBackdrops.Render, or MenuBackdrops.Preview for a small sheet in Logs.
/// </summary>
public static class MenuBackdrops
{
    private const string Folder = "Assets/UI/Menu/Sprites/";

    private class View
    {
        public string Name, Scene;
        public Vector3 At, To; // At.y counts from the ground
        public float Fov = 50, Fog = 0.011f;
        public float LeftShade = 1f; // how much light is left behind the logo and the buttons
        public string Hide = "";     // object of the level that does not belong in the picture
        public (float right, float ahead, float size)[] Trees = { };
    }

    private static readonly View[] Views =
    {
        new()
        {
            Name = "Backdrop_Menu", Scene = "greedScene", At = new(-128, 1.8f, -52), To = new(-178, 34, 31), Fog = 0.0105f, LeftShade = 0.6f,
            Trees = new[] { (-9.5f, 13f, 1.9f), (-17f, 24f, 2.1f), (10.5f, 13f, 2f), (15f, 21f, 1.8f), (21f, 36f, 2f), (-9f, 40f, 1.6f), (6f, 48f, 1.3f) },
        },
        new()
        {
            Name = "Backdrop_Select", Scene = "greedScene", At = new(-100, 1.8f, -230), To = new(-112, 23, -150), Fog = 0.013f,
            Trees = new[] { (-10f, 14f, 1.8f), (-6f, 30f, 1.7f), (16f, 26f, 2f), (4f, 44f, 1.6f) },
        },
        new()
        {
            Name = "Backdrop_Skills", Scene = "lyposScene", At = new(-33, 1.5f, -80), To = new(-20, 6, 40), Fov = 46, Fog = 0.0085f, Hide = "LYPOS_AREA",
        },
    };

    [MenuItem("MOA/Render Menu Backdrops")]
    public static void Render()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (View view in Views) File.WriteAllBytes(Folder + view.Name + ".png", Photograph(view, 2560, 1440).EncodeToPNG());
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    public static void Preview()
    {
        const int w = 960, h = 540;
        Color[][] shots = Views.Select(v => Photograph(v, w, h).GetPixels()).ToArray();
        var sheet = new Texture2D(w, h * shots.Length, TextureFormat.RGB24, false);
        for (int i = 0; i < shots.Length; i++) sheet.SetPixels(0, (shots.Length - 1 - i) * h, w, h, shots[i]);
        File.WriteAllBytes("Logs/backdrop_sheet.jpg", sheet.EncodeToJPG(88));
    }

    private static Texture2D Photograph(View view, int width, int height)
    {
        EditorSceneManager.OpenScene($"Assets/Scenes/LevelScenes/{view.Scene}.unity");
        Physics.SyncTransforms();
        if (view.Hide != "") GameObject.Find(view.Hide).SetActive(false);
        bool hasGround = view.Scene == "greedScene";
        Vector3 at = view.At;
        if (hasGround) at.y += Ground(at);
        Vector3 forward = Vector3.ProjectOnPlane(view.To - at, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);

        // The level's own trees, moved into the picture as a frame.
        if (view.Trees.Length > 0)
        {
            GameObject[] kinds = Terrain.activeTerrain.terrainData.treePrototypes.Select(p => p.prefab).ToArray();
            Debug.Log("[Backdrop] trees: " + string.Join(", ", kinds.Select(k => k.name)));
            foreach (var (side, ahead, size) in view.Trees)
            {
                // The pine is the narrowest of the kinds for its height.
                GameObject kind = kinds.OrderByDescending(k => Slimness(k)).First();
                Vector3 spot = at + right * side + forward * ahead;
                spot.y = Ground(spot) - 0.2f;
                GameObject tree = Object.Instantiate(kind, spot, Quaternion.Euler(0, side * 47, 0));
                tree.transform.localScale *= size;
            }
        }

        var haze = new Color(0.80f, 0.70f, 0.90f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = haze;
        RenderSettings.fogDensity = view.Fog;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.20f, 0.19f, 0.36f);
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Directional)
            {
                // Low and behind the scene: shapes stand dark against the haze.
                light.color = new Color(0.86f, 0.74f, 1f);
                light.intensity = 0.8f;
                light.transform.rotation = Quaternion.LookRotation(-forward + right * 0.6f + Vector3.down * 0.5f);
            }

        var cam = new GameObject("Backdrop Camera").AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(view.To - at));
        cam.fieldOfView = view.Fov;
        cam.farClipPlane = 1000;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        cam.targetTexture = picture;

        // Two exposures, black and white behind the level: their difference tells where the sky is.
        Color[] dark = Expose(cam, Color.black), light2 = Expose(cam, Color.white);
        var result = new Texture2D(width, height, TextureFormat.RGB24, false);
        var pixels = new Color[dark.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = (i % width + 0.5f) / width, y = (i / width + 0.5f) / height;
            float sky = Mathf.Clamp01(light2[i].g - dark[i].g);
            Color level = dark[i];

            // Shadows go to night blue, so that the green of the grass stays in the family of the menu colours.
            float value = level.grayscale;
            level = Color.Lerp(level, new Color(value * 0.92f, value * 0.90f, value * 1.35f), 0.62f * (1f - Mathf.SmoothStep(0f, 1f, (value - 0.3f) / 0.35f))); // what the haze has swallowed keeps its colour
            Color heaven = Color.Lerp(new Color(0.86f, 0.77f, 0.94f), new Color(0.46f, 0.36f, 0.68f), Mathf.SmoothStep(0f, 1f, (y - 0.42f) / 0.58f));
            Color c = level + heaven * sky;

            float floor = Mathf.Lerp(0.42f, 1f, Mathf.SmoothStep(0f, 1f, y / 0.5f));
            float edge = 1f - 0.45f * Mathf.SmoothStep(0f, 1f, (new Vector2((x - 0.5f) * 1.15f, y - 0.5f).magnitude - 0.35f) / 0.45f);
            c *= floor * edge * Mathf.Lerp(view.LeftShade, 1f, Mathf.SmoothStep(0f, 1f, (x - 0.22f) / 0.38f));
            c.a = 1f;
            pixels[i] = c;
        }

        result.SetPixels(pixels);
        result.Apply();
        return result;
    }

    private static Color[] Expose(Camera cam, Color behind)
    {
        cam.backgroundColor = behind;
        cam.Render();
        RenderTexture picture = cam.targetTexture;
        RenderTexture.active = picture;
        var texture = new Texture2D(picture.width, picture.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
        RenderTexture.active = null;
        Color[] pixels = texture.GetPixels();
        Object.DestroyImmediate(texture);
        return pixels;
    }

    private static float Ground(Vector3 at) => Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;

    private static float Slimness(GameObject tree)
    {
        Bounds b = tree.GetComponentInChildren<Renderer>().bounds;
        return b.size.y / Mathf.Max(b.size.x, b.size.z);
    }
}
