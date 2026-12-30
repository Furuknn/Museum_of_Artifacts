using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Applies GameSettings to the running game. Creates itself before the first scene and stays alive,
/// so every scene gets the player's settings without any setup.
/// </summary>
public class GameSettingsRuntime : MonoBehaviour
{
    private struct Look { public float SpeedX, SpeedY; public bool InvertY; }

    public static GameSettingsRuntime Instance { get; private set; }

    private readonly Dictionary<CinemachineFreeLook, Look> looks = new();
    private readonly Dictionary<AudioSource, float> sources = new();

    private ColorAdjustments colors;
    private Bloom bloom;
    private MotionBlur motionBlur;
    private float nextAudioScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        GameSettings.Load();
        var go = new GameObject("GAME_SETTINGS");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GameSettingsRuntime>();
    }

    private void Awake()
    {
        editorLevel = QualitySettings.GetQualityLevel();
        CreateOverrideVolume();

        ApplyQuality();
        ApplyFrameRate();
        ApplyBackground();
        if (!Application.isEditor) ApplyDisplay();
        if (GameSettings.HasSavedLanguage) ApplyLanguage();
    }

    private void OnEnable()
    {
        GameSettings.Changed += Apply;
        GameSettings.KeyChanged += OnKeyChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Apply;
        GameSettings.KeyChanged -= OnKeyChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerPrefs.Save();
        RestoreEditorState();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyAll();
    private void OnKeyChanged(GameKey key) => ApplyKeys();

    private void Update()
    {
        // Weapons and enemies bring their own audio sources while the game runs.
        if (Time.unscaledTime < nextAudioScan) return;
        ApplyVolumes();
    }

    private void OnApplicationFocus(bool focused)
    {
        bool mute = !focused && !Application.isEditor && GameSettings.GetBool(SettingId.MuteInBackground);
        AudioListener.volume = mute ? 0f : GameSettings.Get(SettingId.MasterVolume) / 100f;
    }

    public void ApplyAll()
    {
        ApplyCamera();
        ApplyRendering();
        ApplyVolumes();
        ApplyKeys();
    }

    private void Apply(SettingId id)
    {
        switch (id)
        {
            case SettingId.FieldOfView:
            case SettingId.MouseSensitivity:
            case SettingId.InvertLook:
                ApplyCamera();
                break;
            case SettingId.Language:
                ApplyLanguage();
                break;
            case SettingId.MasterVolume:
            case SettingId.MusicVolume:
            case SettingId.EffectsVolume:
                ApplyVolumes();
                break;
            case SettingId.MuteInBackground:
                ApplyBackground();
                break;
            case SettingId.DisplayMode:
            case SettingId.Resolution:
                ApplyDisplay();
                break;
            case SettingId.FrameRateLimit:
            case SettingId.VSync:
                ApplyFrameRate();
                break;
            case SettingId.Quality:
            case SettingId.Shadows:
            case SettingId.Textures:
                ApplyQuality();
                ApplyFrameRate(); // a quality level carries its own V-Sync value
                break;
            case SettingId.Brightness:
            case SettingId.AntiAliasing:
            case SettingId.Bloom:
            case SettingId.MotionBlur:
                ApplyRendering();
                break;
        }
    }

    #region Gameplay and controls

    private void ApplyCamera()
    {
        foreach (var cam in FindObjectsByType<CinemachineFreeLook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!looks.TryGetValue(cam, out Look look))
            {
                look = new Look { SpeedX = cam.m_XAxis.m_MaxSpeed, SpeedY = cam.m_YAxis.m_MaxSpeed, InvertY = cam.m_YAxis.m_InvertInput };
                looks[cam] = look;
            }

            float sensitivity = GameSettings.Get(SettingId.MouseSensitivity);
            cam.m_XAxis.m_MaxSpeed = look.SpeedX * sensitivity;
            cam.m_YAxis.m_MaxSpeed = look.SpeedY * sensitivity;
            cam.m_YAxis.m_InvertInput = look.InvertY ^ GameSettings.GetBool(SettingId.InvertLook);
            cam.m_Lens.FieldOfView = GameSettings.FieldOfView;
        }
    }

    private void ApplyLanguage()
    {
        LocalizationSettings.InitializationOperation.Completed += _ =>
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(GameSettings.GetInt(SettingId.Language) == 1 ? "tr" : "en");
            if (locale != null) LocalizationSettings.SelectedLocale = locale;
        };
    }

    /// <summary>Covers the shared action asset and the copy each PlayerInputActions object makes.</summary>
    private void ApplyKeys()
    {
        foreach (var asset in Resources.FindObjectsOfTypeAll<InputActionAsset>())
        {
            InputActionMap map = asset.FindActionMap("Player");
            if (map?.FindAction("MenuTrigger") == null) continue;

            InputAction move = map["Movement"];
            BindPart(move, "up", GameKey.MoveForward);
            BindPart(move, "left", GameKey.MoveLeft);
            BindPart(move, "down", GameKey.MoveBack);
            BindPart(move, "right", GameKey.MoveRight);
            Bind(map["Jump"], 0, GameKey.Jump);
            Bind(map["Sprint"], 0, GameKey.Sprint);
            Bind(map["Interact"], 0, GameKey.Interact);
            Bind(map["MainAttack"], 0, GameKey.MainAttack);
            Bind(map["SecondaryAttack"], 0, GameKey.SecondaryAttack);
            Bind(map["UltimateAttack"], 0, GameKey.UltimateAttack);
            Bind(map["MenuTrigger"], 0, GameKey.Pause);
        }
    }

    private static void BindPart(InputAction action, string part, GameKey key)
    {
        for (int i = 0; i < action.bindings.Count; i++)
            if (action.bindings[i].isPartOfComposite && action.bindings[i].name == part) Bind(action, i, key);
    }

    private static void Bind(InputAction action, int index, GameKey key)
    {
        string path = GameSettings.GetKey(key);
        if (action.bindings[index].effectivePath != path) action.ApplyBindingOverride(index, path);
    }

    #endregion

    #region Audio

    private void ApplyVolumes()
    {
        nextAudioScan = Time.unscaledTime + 1f;
        float master = GameSettings.Get(SettingId.MasterVolume) / 100f;
        float music = GameSettings.Get(SettingId.MusicVolume) / 100f;
        float effects = GameSettings.Get(SettingId.EffectsVolume) / 100f;

        AudioListener.volume = master;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!sources.TryGetValue(source, out float volume)) sources[source] = volume = source.volume;
            // Looping sources that start with the scene are its music and ambience.
            source.volume = volume * (source.loop && source.playOnAwake ? music : effects);
        }

        // The menu video plays its own track straight to the speakers, past the listener.
        foreach (var video in FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            for (ushort i = 0; i < video.audioTrackCount; i++) video.SetDirectAudioVolume(i, master * music);
    }

    private void ApplyBackground()
    {
        // In the editor this would change the project's player settings.
        if (!Application.isEditor) Application.runInBackground = !GameSettings.GetBool(SettingId.MuteInBackground);
    }

    #endregion

    #region Video and graphics

    private void ApplyDisplay()
    {
        FullScreenMode mode = GameSettings.GetInt(SettingId.DisplayMode) switch
        {
            0 => FullScreenMode.ExclusiveFullScreen,
            1 => FullScreenMode.FullScreenWindow,
            _ => FullScreenMode.Windowed
        };
        Vector2Int size = GameSettings.ResolutionSize();
        if (Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != mode)
            Screen.SetResolution(size.x, size.y, mode);
    }

    private void ApplyFrameRate()
    {
        bool vSync = GameSettings.GetBool(SettingId.VSync);
        QualitySettings.vSyncCount = vSync ? 1 : 0;
        int[] limits = { 60, 120, 144, -1 };
        Application.targetFrameRate = vSync ? -1 : limits[GameSettings.GetInt(SettingId.FrameRateLimit)];
    }

    private void ApplyQuality()
    {
        int level = GameSettings.GetInt(SettingId.Quality);
        if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        if (!levels.ContainsKey(level)) levels[level] = (QualitySettings.vSyncCount, QualitySettings.globalTextureMipmapLimit);
        QualitySettings.globalTextureMipmapLimit = 2 - GameSettings.GetInt(SettingId.Textures);

        UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
        if (pipeline == null) return;
        RememberPipeline(pipeline);
        int shadows = GameSettings.GetInt(SettingId.Shadows);
        pipeline.shadowDistance = new[] { 0f, 50f, 80f, 150f }[shadows];
        pipeline.mainLightShadowmapResolution = new[] { 1024, 1024, 2048, 4096 }[shadows];
    }

    private void CreateOverrideVolume()
    {
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1000f;
        volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        colors = volume.sharedProfile.Add<ColorAdjustments>();
        bloom = volume.sharedProfile.Add<Bloom>();
        motionBlur = volume.sharedProfile.Add<MotionBlur>();
        motionBlur.intensity.value = 0.5f;
    }

    private void ApplyRendering()
    {
        float brightness = GameSettings.Get(SettingId.Brightness);
        colors.postExposure.overrideState = brightness != 50f;
        colors.postExposure.value = (brightness - 50f) / 50f;

        // Bloom on leaves each level its own look; off overrides them all.
        bloom.intensity.overrideState = !GameSettings.GetBool(SettingId.Bloom);
        bloom.intensity.value = 0f;
        motionBlur.intensity.overrideState = true;
        motionBlur.intensity.value = GameSettings.GetBool(SettingId.MotionBlur) ? 0.5f : 0f;

        int mode = GameSettings.GetInt(SettingId.AntiAliasing);
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!cam.TryGetComponent(out UniversalAdditionalCameraData data) || !data.renderPostProcessing) continue;
            data.antialiasing = mode switch
            {
                1 => AntialiasingMode.FastApproximateAntialiasing,
                2 => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                3 => AntialiasingMode.TemporalAntiAliasing,
                _ => AntialiasingMode.None
            };
            cam.allowMSAA = mode is 1 or 2; // Off means off, and TAA does not work with MSAA
        }
    }

    #endregion

    #region Editor safety

    // In the editor, quality and pipeline values belong to the project: put them back when play mode ends.
    private readonly Dictionary<UniversalRenderPipelineAsset, (float distance, int size)> pipelines = new();
    private readonly Dictionary<int, (int vSync, int mipmaps)> levels = new();
    private int editorLevel;

    private void RememberPipeline(UniversalRenderPipelineAsset asset)
    {
        if (!pipelines.ContainsKey(asset)) pipelines[asset] = (asset.shadowDistance, asset.mainLightShadowmapResolution);
    }

    private void RestoreEditorState()
    {
        if (!Application.isEditor) return;
        foreach (var pair in pipelines)
        {
            pair.Key.shadowDistance = pair.Value.distance;
            pair.Key.mainLightShadowmapResolution = pair.Value.size;
        }

        foreach (var pair in levels)
        {
            QualitySettings.SetQualityLevel(pair.Key, true);
            QualitySettings.vSyncCount = pair.Value.vSync;
            QualitySettings.globalTextureMipmapLimit = pair.Value.mipmaps;
        }

        QualitySettings.SetQualityLevel(editorLevel, true);
    }

    #endregion
}
