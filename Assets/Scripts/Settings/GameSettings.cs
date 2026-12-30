using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering.Universal;

public enum SettingId
{
    // Gameplay
    FieldOfView, CameraShake, Crosshair, EnemyHealthBars, Language,
    // Keyboard + Mouse
    MouseSensitivity, InvertLook,
    // Audio
    MasterVolume, MusicVolume, EffectsVolume, InterfaceVolume, MuteInBackground,
    // Video
    DisplayMode, Resolution, FrameRateLimit, VSync, Brightness,
    // Graphics
    Quality, Shadows, Textures, AntiAliasing, Bloom, MotionBlur
}

public enum GameKey
{
    MoveForward, MoveLeft, MoveBack, MoveRight,
    Jump, Sprint, Interact, MainAttack, SecondaryAttack, UltimateAttack, Pause
}

/// <summary>
/// Every player setting: its value, limits and storage (PlayerPrefs).
/// GameSettingsRuntime listens to Changed and applies the values to the game.
/// Defaults keep the game as it was before the settings menu existed.
/// </summary>
public static class GameSettings
{
    private class Definition
    {
        public float Default, Min, Max = 1f;
        public float Step = 1f;      // dragging
        public float KeyStep = 1f;   // arrow keys
        public string Format = "0";
        public string[] Options;
    }

    private static Definition Percent(float value, float min = 0f) =>
        new Definition { Default = value, Min = min, Max = 100f, Step = 1f, KeyStep = 5f };
    private static Definition Toggle(bool on) => new Definition { Default = on ? 1f : 0f };
    private static Definition Choice(int value, params string[] options) =>
        new Definition { Default = value, Max = options.Length - 1, Options = options };

    private static readonly Dictionary<SettingId, Definition> Definitions = new()
    {
        [SettingId.FieldOfView] = new Definition { Default = 60f, Min = 50f, Max = 80f },
        [SettingId.CameraShake] = Percent(100f),
        [SettingId.Crosshair] = Toggle(true),
        [SettingId.EnemyHealthBars] = Toggle(true),
        [SettingId.Language] = Choice(0, "English", "Türkçe"),
        [SettingId.MouseSensitivity] = new Definition { Default = 1f, Min = 0.1f, Max = 2f, Step = 0.1f, KeyStep = 0.1f, Format = "0.0" },
        [SettingId.InvertLook] = Toggle(false),
        [SettingId.MasterVolume] = Percent(100f),
        [SettingId.MusicVolume] = Percent(100f),
        [SettingId.EffectsVolume] = Percent(100f),
        [SettingId.InterfaceVolume] = Percent(100f),
        [SettingId.MuteInBackground] = Toggle(true),
        [SettingId.DisplayMode] = Choice(1, "Fullscreen", "Borderless", "Windowed"),
        [SettingId.Resolution] = Choice(0, "1920 x 1080"), // filled from the monitor in Load
        [SettingId.FrameRateLimit] = Choice(3, "60", "120", "144", "Unlimited"),
        [SettingId.VSync] = Toggle(true),
        [SettingId.Brightness] = Percent(50f),
        [SettingId.Quality] = Choice(2, "Performant", "Balanced", "High Fidelity"),
        [SettingId.Shadows] = Choice(3, "Off", "Low", "Medium", "High"),
        [SettingId.Textures] = Choice(2, "Low", "Medium", "High"),
        [SettingId.AntiAliasing] = Choice(2, "Off", "FXAA", "SMAA", "TAA"),
        [SettingId.Bloom] = Toggle(true),
        [SettingId.MotionBlur] = Toggle(false),
    };

    private static readonly string[] DefaultKeys =
    {
        "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d",
        "<Keyboard>/space", "<Keyboard>/leftShift", "<Keyboard>/e",
        "<Mouse>/leftButton", "<Mouse>/rightButton", "<Keyboard>/r", "<Keyboard>/escape"
    };

    public class Snapshot
    {
        public float[] Values;
        public string[] Keys;
    }

    public static event Action<SettingId> Changed;
    public static event Action<GameKey> KeyChanged;

    private static float[] values;
    private static string[] keys;
    private static string prefix = "Settings.";

    public static bool HasSavedLanguage => PlayerPrefs.HasKey("Language");

    #region Values

    public static float Get(SettingId id)
    {
        EnsureLoaded();
        return values[(int)id];
    }

    public static int GetInt(SettingId id) => Mathf.RoundToInt(Get(id));
    public static bool GetBool(SettingId id) => Get(id) > 0.5f;
    public static float Min(SettingId id) => Definitions[id].Min;
    public static float Max(SettingId id) => Definitions[id].Max;
    public static float KeyStep(SettingId id) => Definitions[id].KeyStep;
    public static string[] Options(SettingId id) => Definitions[id].Options;

    public static float FieldOfView => Get(SettingId.FieldOfView);
    public static bool EnemyHealthBars => GetBool(SettingId.EnemyHealthBars);

    public static string Text(SettingId id)
    {
        Definition d = Definitions[id];
        return d.Options != null
            ? d.Options[GetInt(id)]
            : Get(id).ToString(d.Format, CultureInfo.InvariantCulture);
    }

    public static void Set(SettingId id, float value)
    {
        EnsureLoaded();
        Definition d = Definitions[id];
        value = Mathf.Clamp(Mathf.Round(value / d.Step) * d.Step, d.Min, d.Max);
        if (Mathf.Approximately(value, values[(int)id])) return;

        values[(int)id] = value;
        Save(id);

        // A quality level is a preset for the two rows under it.
        if (id == SettingId.Quality)
        {
            Set(SettingId.Shadows, new[] { 0f, 1f, 3f }[(int)value]);
            Set(SettingId.Textures, new[] { 1f, 2f, 2f }[(int)value]);
        }

        Changed?.Invoke(id);
    }

    /// <summary>False while the setting has nothing to act on; its row is shown disabled.</summary>
    public static bool IsAvailable(SettingId id)
    {
        switch (id)
        {
            // Nothing in the game shakes the camera or plays interface sounds yet.
            case SettingId.CameraShake:
            case SettingId.InterfaceVolume:
                return false;
            // V-Sync decides the frame rate while it is on.
            case SettingId.FrameRateLimit:
                return !GetBool(SettingId.VSync);
            // The Performant pipeline has no shadows.
            case SettingId.Shadows:
                return UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.supportsMainLightShadows;
            default:
                return true;
        }
    }

    public static Vector2Int ResolutionSize()
    {
        string[] parts = Text(SettingId.Resolution).Split('x');
        return new Vector2Int(int.Parse(parts[0]), int.Parse(parts[1]));
    }

    #endregion

    #region Keys

    public static string GetKey(GameKey key)
    {
        EnsureLoaded();
        return keys[(int)key];
    }

    /// <summary>Binds a control path. If another action already uses it, the two swap.</summary>
    public static void SetKey(GameKey key, string path)
    {
        EnsureLoaded();
        string old = keys[(int)key];
        if (old == path) return;

        int other = Array.IndexOf(keys, path);
        keys[(int)key] = path;
        PlayerPrefs.SetString(prefix + "Key." + key, path);
        if (other >= 0)
        {
            keys[other] = old;
            PlayerPrefs.SetString(prefix + "Key." + (GameKey)other, old);
            KeyChanged?.Invoke((GameKey)other);
        }

        KeyChanged?.Invoke(key);
    }

    public static bool IsKeyHeld(GameKey key) => AnyButton(key, button => button.isPressed);
    public static bool WasKeyPressed(GameKey key) => AnyButton(key, button => button.wasPressedThisFrame);

    // Looks at every connected keyboard and mouse, not only the first one.
    private static bool AnyButton(GameKey key, Func<ButtonControl, bool> test)
    {
        using InputControlList<ButtonControl> buttons = InputSystem.FindControls<ButtonControl>(GetKey(key));
        foreach (ButtonControl button in buttons)
            if (test(button)) return true;
        return false;
    }

    /// <summary>Short name for the small key plates of the HUD: M1, M2, Shift.</summary>
    public static string ShortKeyText(GameKey key)
    {
        string text = KeyName(key);
        return text switch
        {
            "Left Mouse" => "M1",
            "Right Mouse" => "M2",
            "Middle Mouse" => "M3",
            "Mouse 4" => "M4",
            "Mouse 5" => "M5",
            "Left Shift" => "Shift",
            "Left Control" => "Ctrl",
            "Left Alt" => "Alt",
            _ => GameText.Get("key", text),
        };
    }

    public static string KeyText(GameKey key) => GameText.Get("key", KeyName(key));

    private static string KeyName(GameKey key)
    {
        string path = GetKey(key);
        switch (path)
        {
            case "<Mouse>/leftButton": return "Left Mouse";
            case "<Mouse>/rightButton": return "Right Mouse";
            case "<Mouse>/middleButton": return "Middle Mouse";
            case "<Mouse>/forwardButton": return "Mouse 5";
            case "<Mouse>/backButton": return "Mouse 4";
            case "<Keyboard>/escape": return "Esc";
            case "<Keyboard>/space": return "Space";
            case "<Keyboard>/upArrow": return "Up";
            case "<Keyboard>/downArrow": return "Down";
            case "<Keyboard>/leftArrow": return "Left";
            case "<Keyboard>/rightArrow": return "Right";
        }

        string text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        // Single characters follow the player's own keyboard layout.
        if (InputSystem.FindControl(path) is KeyControl control && control.displayName is { Length: 1 } name)
            text = name.ToUpperInvariant();
        return text;
    }

    #endregion

    #region Snapshot and storage

    public static Snapshot TakeSnapshot()
    {
        EnsureLoaded();
        return new Snapshot { Values = (float[])values.Clone(), Keys = (string[])keys.Clone() };
    }

    public static bool Matches(Snapshot s) =>
        s != null && s.Values.SequenceEqual(values) && s.Keys.SequenceEqual(keys);

    public static void Restore(Snapshot s)
    {
        // Enum order puts Quality before the rows it presets, so their own values win.
        for (int i = 0; i < values.Length; i++) Set((SettingId)i, s.Values[i]);
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] == s.Keys[i]) continue;
            keys[i] = s.Keys[i];
            PlayerPrefs.SetString(prefix + "Key." + (GameKey)i, keys[i]);
            KeyChanged?.Invoke((GameKey)i);
        }
    }

    /// <summary>Loads the settings again, optionally from another set of PlayerPrefs keys (used by the tests).</summary>
    public static void Load(string newPrefix = null)
    {
        prefix = newPrefix ?? prefix;

        Definition resolution = Definitions[SettingId.Resolution];
        resolution.Options = Screen.resolutions
            .Select(r => new Vector2Int(r.width, r.height))
            .Append(new Vector2Int(Display.main.systemWidth, Display.main.systemHeight))
            .Where(r => r.x >= 1024 && r.y >= 720)
            .Distinct().OrderBy(r => r.x).ThenBy(r => r.y)
            .Select(r => $"{r.x} x {r.y}").ToArray();
        if (resolution.Options.Length == 0) resolution.Options = new[] { $"{Screen.width} x {Screen.height}" };
        resolution.Max = resolution.Options.Length - 1;
        resolution.Default = Mathf.Max(0, Array.IndexOf(resolution.Options, $"{Display.main.systemWidth} x {Display.main.systemHeight}"));

        // Same first choice as the localization package: the language of the system.
        Definitions[SettingId.Language].Default = Application.systemLanguage == SystemLanguage.Turkish ? 1f : 0f;

        values = new float[Definitions.Count];
        foreach (var pair in Definitions)
        {
            Definition d = pair.Value;
            float value = PlayerPrefs.GetFloat(prefix + pair.Key, d.Default);
            if (pair.Key == SettingId.Resolution)
            {
                int index = Array.IndexOf(d.Options, PlayerPrefs.GetString(prefix + pair.Key, ""));
                value = index >= 0 ? index : d.Default;
            }
            else if (pair.Key == SettingId.Language && HasSavedLanguage)
            {
                value = PlayerPrefs.GetString("Language") == "tr" ? 1f : 0f;
            }

            // A value from outside the range was saved when the range was another one.
            values[(int)pair.Key] = value < d.Min || value > d.Max ? d.Default : value;
        }

        keys = new string[DefaultKeys.Length];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = PlayerPrefs.GetString(prefix + "Key." + (GameKey)i, DefaultKeys[i]);
    }

    private static void EnsureLoaded()
    {
        if (values == null) Load();
    }

    private static void Save(SettingId id)
    {
        if (id == SettingId.Resolution) PlayerPrefs.SetString(prefix + id, Text(id));
        else if (id == SettingId.Language) PlayerPrefs.SetString("Language", GetInt(id) == 1 ? "tr" : "en");
        else PlayerPrefs.SetFloat(prefix + id, Get(id));
    }

    #endregion
}
