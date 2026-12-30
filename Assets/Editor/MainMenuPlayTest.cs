using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays the main menu, settings, character select, HUD, skill tree and pause menu with a virtual mouse and keyboard and checks that every control works.
/// Command line: -batchmode -executeMethod MainMenuPlayTest.Run (without -quit). Screenshots go to Logs/MenuTest.
/// </summary>
[InitializeOnLoad]
public static partial class MainMenuPlayTest
{
    private const string Flag = "MainMenuPlayTest";
    private const string Folder = "Logs/MenuTest/";
    private const int Width = 1920, Height = 1080;

    private static readonly Stack<IEnumerator> Steps = new();
    private static readonly List<string> Failures = new();
    private static int passed, waitFrames;
    private static double deadline;
    private static Mouse mouse;
    private static Keyboard keyboard;
    private static RenderTexture target;
    private static string savedLanguage, savedAbility, only;
    private static readonly List<string> SavedUpgrades = new();

    static MainMenuPlayTest()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            Steps.Push(TestAll());
            deadline = EditorApplication.timeSinceStartup + 800;
            EditorApplication.update += Tick;
        };
    }

    [MenuItem("MOA/Test Main Menu UI")]
    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        // Saved before the game starts, so that the test also sees whether the game opens in the saved language.
        SessionState.SetString(Flag + ".Language", PlayerPrefs.GetString("Language", ""));
        PlayerPrefs.SetString("Language", "en"); // the checks read English; the Turkish tests look at the other language
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.EnterPlaymode();
    }

    private static int lastFrame;

    private static void Tick()
    {
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        if (EditorApplication.timeSinceStartup > deadline) { Check(false, "finished in time"); Finish(); return; }
        if (waitFrames-- > 0) return;
        waitFrames = 0;
        try
        {
            while (Steps.Count > 0)
            {
                if (!Steps.Peek().MoveNext()) { Steps.Pop(); continue; }
                if (Steps.Peek().Current is IEnumerator inner) { Steps.Push(inner); continue; }
                waitFrames = Steps.Peek().Current is int frames ? frames : 0;
                return;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Check(false, "no exception: " + e.Message);
        }

        Finish();
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        foreach (string key in Enum.GetNames(typeof(SettingId))) PlayerPrefs.DeleteKey("Test.Settings." + key);
        foreach (string key in Enum.GetNames(typeof(GameKey))) PlayerPrefs.DeleteKey("Test.Settings.Key." + key);
        if (!string.IsNullOrEmpty(savedLanguage)) PlayerPrefs.SetString("Language", savedLanguage);
        else PlayerPrefs.DeleteKey("Language");
        if (savedAbility != null) PlayerPrefs.SetString("SelectedAbility", savedAbility);
        else PlayerPrefs.DeleteKey("SelectedAbility");
        foreach (string id in UpgradeIds())
            if (SavedUpgrades.Contains(id)) PlayerPrefs.SetInt(id, 1);
            else PlayerPrefs.DeleteKey(id);
        PlayerPrefs.Save();
        Debug.Log($"[MenuTest] RESULT passed {passed}, failed {Failures.Count}\n" + string.Join("\n", Failures));
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (Application.isBatchMode)
        {
            int code = Failures.Count == 0 ? 0 : 1;
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.Exit(code); };
        }
        EditorApplication.ExitPlaymode();
    }

    #region Tests

    private static IEnumerator TestAll()
    {
        Directory.CreateDirectory(Folder);
        savedAbility = PlayerPrefs.HasKey("SelectedAbility") ? PlayerPrefs.GetString("SelectedAbility") : null;
        PlayerPrefs.DeleteKey("SelectedAbility");
        savedLanguage = SessionState.GetString(Flag + ".Language", "");
        SavedUpgrades.Clear();
        SavedUpgrades.AddRange(UpgradeIds().Where(id => PlayerPrefs.GetInt(id, 0) == 1));
        foreach (string id in UpgradeIds()) PlayerPrefs.DeleteKey(id);
        // A field of view from before its range was made smaller must not come back.
        PlayerPrefs.SetFloat("Test.Settings.FieldOfView", 98f);
        GameSettings.Load("Test.Settings.");
        Check(GameSettings.FieldOfView == 60f, "a saved field of view of 98 falls back to 60");
        for (int i = 0; i < 300 && Button("Btn_Play").GetComponentInChildren<TMPro.TMP_Text>().text != "PLAY"; i++) yield return 1;
        Check(Button("Btn_Play").GetComponentInChildren<TMPro.TMP_Text>().text == "PLAY", "the game opens in the saved language, English, on a Turkish computer");

        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        mouse = InputSystem.AddDevice<Mouse>("TestMouse");
        keyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard");
        mouse.MakeCurrent();
        keyboard.MakeCurrent();

        target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.targetTexture = target;
        yield return 60;

        // "-menuTest game" on the command line skips the main menu and settings while the game screens are being worked on.
        string[] args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-menuTest");
        only = flag >= 0 ? args[flag + 1] : "";
        if (only != "game")
        {
            yield return TestMenu();
            yield return TestTabs();
            yield return TestGameplay();
            yield return TestKeys();
            yield return TestAudio();
            yield return TestVideo();
            yield return TestGraphics();
            yield return TestRevertAndSave();
            yield return TestQuitDialog();
            yield return TestTurkishMenu();
        }

        yield return TestGame();
        yield return TestInGameMenus();
    }

    private static int FindObjectsBlur() => UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)
        .Count(v => v.enabled && v.sharedProfile != null && v.sharedProfile.TryGet(out DepthOfField blur) && blur.active);

    private static IEnumerator TestMenu()
    {
        MenuButton play = Button("Btn_Play"), settings = Button("Btn_Settings"), proceed = Button("Btn_Continue");
        yield return MoveTo(new Vector2(1500, 500));
        Shot("menu_default");
        var music = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Video.VideoPlayer>();
        Check(music.GetComponent<RawImage>().texture.name == "Backdrop_Menu", "menu shows the game scene, not the video");
        Check(FindObjectsBlur() == 0, "nothing blurs the menu picture");
        Check(music.isPlaying && music.audioTrackCount > 0 && music.targetTexture == null, "menu music plays on without the video picture");
        Check(Plate(play) == MenuPalette.Ink700, "PLAY default colour");
        Check(!proceed.interactable && Plate(proceed) == MenuPalette.Ink700, "CONTINUE disabled without a run");

        yield return MoveTo(play);
        Shot("menu_play_hover");
        Check(Plate(play) == MenuPalette.Marble100 && Focus(play), "PLAY hover");
        yield return Hold(true);
        Shot("menu_play_pressed");
        Check(Plate(play) == MenuPalette.Sky300, "PLAY pressed");
        yield return MoveTo(new Vector2(1500, 500));
        yield return Hold(false);
        Check(Plate(play) == MenuPalette.Ink700 && !Focus(play), "PLAY back to default when released outside");
        Check(SceneManager.GetActiveScene().name == "MainMenu", "release outside does not start the game");

        yield return MoveTo(proceed);
        Check(!Focus(proceed), "CONTINUE has no hover while disabled");
        yield return MoveTo(new Vector2(1500, 500));

        yield return Press(Key.DownArrow);
        Check(Focus(play), "keyboard: first arrow lights PLAY");
        yield return Press(Key.DownArrow);
        Check(Focus(settings) && !Focus(play), "keyboard: down moves to SETTINGS");
        yield return Press(Key.Enter);
        yield return 20;
        Check(Screen<SettingsScreen>() != null, "keyboard: Enter opens Settings");
        yield return Press(Key.Escape);
        Check(Screen<SettingsScreen>() == null && Button("Btn_Play") != null, "Esc goes back to the menu");
        yield return Click(Button("Btn_Settings"));
        Check(Screen<SettingsScreen>() != null, "mouse: SETTINGS opens Settings");
    }

    private static IEnumerator TestTabs()
    {
        Check(!Button("Btn_Revert").interactable, "REVERT disabled before any change");
        MenuButton audio = Button("Tab_AUDIO");
        yield return MoveTo(audio);
        Check(Plate(audio) == MenuPalette.Ink500, "tab hover");
        yield return Hold(true);
        Check(Plate(audio) == MenuPalette.Sky300, "tab pressed");
        yield return Hold(false);
        foreach (string name in new[] { "GAMEPLAY", "KEYBOARD + MOUSE", "AUDIO", "VIDEO", "GRAPHICS" })
        {
            yield return OpenTab(name);
            yield return MoveTo(new Vector2(1500, 500));
            Check(GameObject.Find("List_" + name) != null && Plate(Button("Tab_" + name)) == MenuPalette.Marble100, "tab " + name);
            Shot("settings_" + name.Replace(" + ", "_").ToLowerInvariant());
        }
    }

    private static IEnumerator TestGameplay()
    {
        yield return OpenTab("GAMEPLAY");
        yield return TestSlider("Field of View", SettingId.FieldOfView);
        yield return TestDisabledSlider("Camera Shake", SettingId.CameraShake);
        yield return TestToggle("Crosshair", SettingId.Crosshair);
        yield return TestToggle("Enemy Health Bars", SettingId.EnemyHealthBars);
        yield return TestOption("Language", SettingId.Language);
        yield return 30;
        string code = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code;
        Check(code.StartsWith(GameSettings.GetInt(SettingId.Language) == 1 ? "tr" : "en"), "language reaches the localization package: " + code);

        yield return MoveTo(Row<SliderRow>("Field of View").Handle);
        Shot("settings_row_hover");
        Check(Button("Btn_Revert").interactable, "REVERT enabled after a change");
    }

    private static IEnumerator TestKeys()
    {
        yield return OpenTab("KEYBOARD + MOUSE");
        yield return TestSlider("Mouse Sensitivity", SettingId.MouseSensitivity);
        yield return TestToggle("Invert Vertical Look", SettingId.InvertLook);

        KeyCap jump = Row<KeyRow>("Jump").Caps[0], sprint = Row<KeyRow>("Sprint").Caps[0], interact = Row<KeyRow>("Interact").Caps[0];
        yield return MoveTo(jump);
        yield return Hold(true);
        yield return Hold(false);
        Check(jump.IsListening && jump.Text == ". . .", "Jump listens after a click");
        Shot("settings_key_listening");
        yield return Press(Key.J);
        Check(!jump.IsListening && jump.Text == "J" && GameSettings.GetKey(GameKey.Jump) == "<Keyboard>/j", "Jump bound to J");

        yield return Click(sprint);
        yield return Press(Key.E);
        Check(sprint.Text == "E" && interact.Text == "Left Shift", $"a used key swaps: Sprint {sprint.Text}, Interact {interact.Text}");

        yield return Click(jump);
        yield return Press(Key.Escape);
        Check(jump.Text == "J" && Screen<SettingsScreen>() != null, "Esc cancels listening and stays in Settings");

        yield return Click(jump);
        yield return MoveTo(new Vector2(1500, 500));
        yield return ClickButton(MouseButton.Middle);
        Check(jump.Text == "Middle Mouse", "a mouse button can be bound");

        KeyCap[] move = Row<KeyRow>("Move").Caps;
        for (int i = 0; i < 4; i++)
        {
            yield return Click(move[i]);
            yield return Press(new[] { Key.UpArrow, Key.LeftArrow, Key.DownArrow, Key.RightArrow }[i]);
        }
        yield return Click(move[1]);
        yield return Press(Key.LeftCtrl);
        Check(GameSettings.GetKey(GameKey.MoveForward) == "<Keyboard>/upArrow" && GameSettings.GetKey(GameKey.MoveRight) == "<Keyboard>/rightArrow",
            "Move bound to the arrow keys: " + string.Join(" ", move.Select(m => m.Text)));
        foreach (string row in new[] { "Main Attack", "Secondary Ability", "Ultimate Ability", "Pause" })
        {
            KeyCap cap = Row<KeyRow>(row).Caps[0];
            yield return Click(cap);
            yield return Press(row == "Main Attack" ? Key.F : row == "Secondary Ability" ? Key.G : row == "Ultimate Ability" ? Key.Q : Key.P);
            Check(cap.Text.Length == 1, row + " bound to " + cap.Text);
        }
        yield return MoveTo(new Vector2(1500, 500));
        Shot("settings_keys_rebound");
    }

    private static IEnumerator TestAudio()
    {
        yield return OpenTab("AUDIO");
        yield return TestSlider("Master Volume", SettingId.MasterVolume);
        Check(Mathf.Approximately(AudioListener.volume, GameSettings.Get(SettingId.MasterVolume) / 100f), "master volume reaches the listener");
        yield return TestSlider("Music", SettingId.MusicVolume);
        yield return TestSlider("Effects", SettingId.EffectsVolume);
        yield return TestDisabledSlider("Interface", SettingId.InterfaceVolume);
        yield return TestToggle("Mute in Background", SettingId.MuteInBackground);
    }

    private static IEnumerator TestVideo()
    {
        yield return OpenTab("VIDEO");
        yield return TestOption("Display Mode", SettingId.DisplayMode);
        yield return TestOption("Resolution", SettingId.Resolution);
        OptionRow limit = Row<OptionRow>("Frame Rate Limit");
        Check(!limit.interactable, "Frame Rate Limit disabled while V-Sync is on");
        yield return TestToggle("V-Sync", SettingId.VSync);
        Check(limit.interactable && QualitySettings.vSyncCount == 0, "Frame Rate Limit enabled when V-Sync goes off");
        yield return TestOption("Frame Rate Limit", SettingId.FrameRateLimit);
        int expected = new[] { 60, 120, 144, -1 }[GameSettings.GetInt(SettingId.FrameRateLimit)];
        Check(Application.targetFrameRate == expected, "frame rate limit applied: " + Application.targetFrameRate);
        Shot("settings_video_changed");

        float before = Brightness();
        yield return TestSlider("Brightness", SettingId.Brightness);
        GameSettings.Set(SettingId.Brightness, 100);
        yield return 5;
        float after = Brightness();
        Check(after > before * 1.1f, $"brightness changes the picture: {before:0.000} -> {after:0.000}");
        GameSettings.Set(SettingId.Brightness, 60);
    }

    private static IEnumerator TestGraphics()
    {
        yield return OpenTab("GRAPHICS");
        yield return TestOption("Quality", SettingId.Quality);
        yield return TestOption("Shadows", SettingId.Shadows, false);
        yield return TestOption("Textures", SettingId.Textures);
        yield return TestOption("Anti-aliasing", SettingId.AntiAliasing);
        yield return TestToggle("Bloom", SettingId.Bloom);
        yield return TestToggle("Motion Blur", SettingId.MotionBlur);

        OptionRow quality = Row<OptionRow>("Quality");
        while (GameSettings.GetInt(SettingId.Quality) > 0) yield return Click(quality.PreviousArea);
        Check(QualitySettings.GetQualityLevel() == 0 && !Row<OptionRow>("Shadows").interactable && Row<OptionRow>("Shadows").ValueText == "Off",
            "Performant: quality level 0, Shadows off and disabled");
        Shot("settings_graphics_performant");
        while (GameSettings.GetInt(SettingId.Quality) < 2) yield return Click(quality.NextArea);
        Check(QualitySettings.GetQualityLevel() == 2 && UniversalRenderPipeline.asset.shadowDistance == 150f, "High Fidelity: level 2, shadows 150 m");
        yield return Click(Row<OptionRow>("Shadows").PreviousArea);
        Check(UniversalRenderPipeline.asset.mainLightShadowmapResolution == 2048, "Shadows Medium: 2048 map");
        yield return Click(Row<OptionRow>("Textures").PreviousArea);
        Check(QualitySettings.globalTextureMipmapLimit == 2 - GameSettings.GetInt(SettingId.Textures), "texture limit applied");
    }

    private static IEnumerator TestRevertAndSave()
    {
        GameSettings.Snapshot changed = GameSettings.TakeSnapshot();
        GameSettings.Load("Test.Settings.");
        Check(GameSettings.Matches(changed), "every value survives a restart");

        MenuButton revert = Button("Btn_Revert");
        yield return Click(revert);
        Check(!revert.interactable, "REVERT goes back to disabled");
        Check(GameSettings.FieldOfView == 60f && GameSettings.GetInt(SettingId.Quality) == 2 && GameSettings.GetInt(SettingId.Shadows) == 3
            && GameSettings.GetBool(SettingId.VSync) && GameSettings.GetKey(GameKey.Jump) == "<Keyboard>/space"
            && GameSettings.GetKey(GameKey.Interact) == "<Keyboard>/e", "REVERT restores values and keys");
        yield return Click(Button("Btn_Back"));
        Check(Screen<SettingsScreen>() == null && Button("Btn_Play") != null, "BACK returns to the menu");
    }

    private static IEnumerator TestQuitDialog()
    {
        MenuButton play = Button("Btn_Play");
        yield return Click(Button("Btn_Quit"));
        Check(GameObject.Find("QuitDialog") != null, "QUIT opens the dialog");
        yield return MoveTo(play);
        Check(!Focus(play) && Plate(play) == MenuPalette.Ink700, "the menu behind the dialog does not react");
        yield return MoveTo(Button("Btn_Cancel"));
        Shot("quit_dialog");
        yield return Click(Button("Btn_Cancel"));
        Check(GameObject.Find("QuitDialog") == null, "CANCEL closes the dialog");
        yield return Click(Button("Btn_Quit"));
        yield return Press(Key.Escape);
        Check(GameObject.Find("QuitDialog") == null, "Esc closes the dialog");
        yield return Click(Button("Btn_Quit"));
        yield return Press(Key.RightArrow);
        yield return Press(Key.RightArrow);
        Check(Focus(Button("Btn_ConfirmQuit")), "keyboard: arrows reach the dialog's QUIT");
        yield return Press(Key.Escape);
    }

    private static IEnumerator TestGame()
    {
        GameSettings.Set(SettingId.FieldOfView, 75);
        GameSettings.Set(SettingId.MouseSensitivity, 1.5f);
        GameSettings.Set(SettingId.InvertLook, 1);
        GameSettings.Set(SettingId.Crosshair, 0);
        GameSettings.Set(SettingId.EffectsVolume, 50);
        GameSettings.Set(SettingId.MusicVolume, 20);
        GameSettings.SetKey(GameKey.Jump, "<Keyboard>/j");
        yield return Click(Button("Btn_Play"));
        for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != "LIVE_SCENE"; i++) yield return 1;
        yield return 30;
        Check(SceneManager.GetActiveScene().name == "LIVE_SCENE", "PLAY loads LIVE_SCENE");

        var freeLook = UnityEngine.Object.FindFirstObjectByType<CinemachineFreeLook>(FindObjectsInactive.Include);
        Check(freeLook.m_Lens.FieldOfView == 75f, "in game: field of view " + freeLook.m_Lens.FieldOfView);
        Check(Mathf.Approximately(freeLook.m_XAxis.m_MaxSpeed, 0.15f), "in game: sensitivity " + freeLook.m_XAxis.m_MaxSpeed);
        Check(!freeLook.m_YAxis.m_InvertInput, "in game: vertical look inverted");
        // The HUD applies its settings when it appears; TestHud looks at them.
        var controller = UnityEngine.Object.FindFirstObjectByType<ThirdPersonController>();
        Check(controller.playerInputActions.Player.Jump.bindings[0].effectivePath == "<Keyboard>/j", "in game: Jump is J");
        float step = controller.stepSource.volume;
        Check(Mathf.Approximately(step, 0.35f), "in game: step sound at half of 0.7: " + step);

        bool jumped = false;
        controller.playerInputActions.Player.Enable();
        controller.playerInputActions.Player.Jump.performed += _ => jumped = true;
        yield return Press(Key.Space);
        Check(!jumped, "in game: Space no longer jumps");
        yield return Press(Key.J);
        Check(jumped, "in game: J jumps");

        // Sprint is polled by the character itself, so ask the character. Rebound to K to prove the setting is used.
        GameSettings.SetKey(GameKey.Sprint, "<Keyboard>/k");
        var sprinting = typeof(ThirdPersonController).GetField("isSprinting", BindingFlags.NonPublic | BindingFlags.Instance);
        typeof(ThirdPersonController).GetField("canMove", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(controller, true);
        foreach (Key key in new[] { Key.LeftShift, Key.K })
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            float until = Time.fixedTime + 0.2f;
            while (Time.fixedTime < until) yield return 1;
            bool runs = (bool)sprinting.GetValue(controller);
            Check(runs == (key == Key.K), $"in game: sprint bound to K, {key} held: sprinting {runs}");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return 5;
        }
    }

    #endregion

    #region Row tests

    private static IEnumerator TestSlider(string name, SettingId id)
    {
        SliderRow row = Row<SliderRow>(name);
        float min = GameSettings.Min(id), max = GameSettings.Max(id);
        yield return Click(PointOn(row.Track, 0.5f));
        Check(Mathf.Abs(GameSettings.Get(id) - (min + max) / 2f) <= (max - min) * 0.03f, $"{name}: click in the middle gives {row.ValueText}");
        string middle = row.ValueText;
        yield return MoveTo(row.Handle);
        yield return Hold(true);
        yield return MoveTo(PointOn(row.Track, 0.8f));
        Check(row.ValueText != middle, $"{name}: drag gives {row.ValueText}");
        yield return MoveTo(PointOn(row.Track, 1.4f));
        Check(GameSettings.Get(id) == max, $"{name}: drag past the end stops at {row.ValueText}");
        yield return MoveTo(PointOn(row.Track, 0.3f));
        yield return Hold(false);
        float value = GameSettings.Get(id);
        yield return MoveTo(PointOn(row.Track, 0.6f));
        Check(GameSettings.Get(id) == value, name + ": moving after release changes nothing");
        yield return Press(Key.RightArrow);
        Check(GameSettings.Get(id) > value, name + ": right arrow raises it");
    }

    private static IEnumerator TestDisabledSlider(string name, SettingId id)
    {
        SliderRow row = Row<SliderRow>(name);
        float value = GameSettings.Get(id);
        yield return Click(PointOn(row.Track, 0.3f));
        Check(!row.interactable && GameSettings.Get(id) == value, name + ": disabled, does not move");
    }

    private static IEnumerator TestToggle(string name, SettingId id)
    {
        ToggleRow row = Row<ToggleRow>(name);
        bool start = GameSettings.GetBool(id);
        yield return Click(row);
        Check(GameSettings.GetBool(id) != start && row.IsOn != start, name + ": click flips it");
        yield return Press(Key.Enter);
        Check(GameSettings.GetBool(id) == start && row.IsOn == start, name + ": Enter flips it back");
        yield return Click(row);
    }

    private static IEnumerator TestOption(string name, SettingId id, bool leaveChanged = true)
    {
        OptionRow row = Row<OptionRow>(name);
        int count = GameSettings.Options(id).Length;
        for (int i = 0; i < count + 1; i++) yield return Click(row.PreviousArea);
        Check(GameSettings.GetInt(id) == 0, $"{name}: left arrow stops at {row.ValueText}");
        var seen = new List<string> { row.ValueText };
        for (int i = 0; i < count; i++)
        {
            yield return Click(row.NextArea);
            if (!seen.Contains(row.ValueText)) seen.Add(row.ValueText);
        }
        Check(seen.Count == count, $"{name}: right arrow goes through {string.Join(", ", seen)}");
        yield return Press(Key.LeftArrow);
        Check(GameSettings.GetInt(id) == count - 2, name + ": left arrow key steps back");
        if (!leaveChanged) yield return Press(Key.RightArrow);
    }

    #endregion

    #region Helpers

    private static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else Failures.Add(what);
        Debug.Log($"[MenuTest] {(ok ? "PASS" : "FAIL")} {what}");
    }

    private static T Screen<T>() where T : MonoBehaviour => UnityEngine.Object.FindFirstObjectByType<T>();
    private static MenuButton Button(string name) =>
        UnityEngine.Object.FindObjectsByType<MenuButton>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name);
    private static T Row<T>(string name) where T : SettingRow =>
        UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).First(r => r.name == "Row_" + name);
    private static Color Plate(Component c) => c.transform.Find("Plate").GetComponent<Image>().color;
    private static bool Focus(Component c) => c.transform.Find("Focus").GetComponent<Image>().enabled;

    private static Vector2 PointOn(RectTransform rect, float t)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector3 world = Vector3.LerpUnclamped((corners[0] + corners[1]) / 2f, (corners[2] + corners[3]) / 2f, t);
        return RectTransformUtility.WorldToScreenPoint(rect.GetComponentInParent<Canvas>().rootCanvas.worldCamera, world);
    }

    private static IEnumerator OpenTab(string name) { yield return Click(Button("Tab_" + name)); }
    private static IEnumerator MoveTo(Component c) => MoveTo(PointOn((RectTransform)c.transform, 0.5f));

    private static Vector2 position;
    private static bool held;

    private static IEnumerator MoveTo(Vector2 to)
    {
        Vector2 delta = to - position;
        position = to;
        InputSystem.QueueStateEvent(mouse, State(delta));
        yield return 1;
        InputSystem.QueueStateEvent(mouse, State(Vector2.zero));
        yield return 1;
    }

    private static MouseState State(Vector2 delta) =>
        new MouseState { position = position, delta = delta }.WithButton(MouseButton.Left, held);

    private static IEnumerator Hold(bool down)
    {
        held = down;
        InputSystem.QueueStateEvent(mouse, State(Vector2.zero));
        yield return 2;
    }

    private static IEnumerator Click(Component c) => Click(PointOn((RectTransform)c.transform, 0.5f));

    private static IEnumerator Click(Vector2 point)
    {
        yield return MoveTo(point);
        yield return Hold(true);
        yield return Hold(false);
    }

    private static IEnumerator ClickButton(MouseButton button)
    {
        InputSystem.QueueStateEvent(mouse, State(Vector2.zero).WithButton(button));
        yield return 2;
        InputSystem.QueueStateEvent(mouse, State(Vector2.zero));
        yield return 3;
    }

    private static IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return 2;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return 15; // a submitted button stays pressed for a moment
    }

    private static Texture2D Capture()
    {
        RenderTexture.active = target;
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        return image;
    }

    private static void Shot(string name)
    {
        Texture2D image = Capture();
        File.WriteAllBytes(Folder + name + ".png", image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
    }

    /// <summary>Mean brightness of the right side of the picture, where only the background shows.</summary>
    private static float Brightness()
    {
        Texture2D image = Capture();
        float mean = image.GetPixels(1100, 300, 600, 500).Average(c => c.grayscale);
        UnityEngine.Object.DestroyImmediate(image);
        return mean;
    }

    #endregion
}
