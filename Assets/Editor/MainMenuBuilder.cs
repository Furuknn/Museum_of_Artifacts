using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the main menu and settings screen from the measurements of the Figma file (1920 x 1080, top-left origin).
/// Running it again replaces the generated prefabs and the menu inside MainMenu.unity.
/// </summary>
public static partial class MainMenuBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SpriteFolder = "Assets/UI/Menu/Sprites/";
    private const string PrefabFolder = "Assets/UI/Menu/Prefabs/";

    private static readonly Vector2 TopLeft = new(0, 1), BottomLeft = new(0, 0), BottomRight = new(1, 0), Center = new(0.5f, 0.5f);

    private static TMP_FontAsset chakra, exo;
    private static Sprite frame, handle, tick, chevron, logo;
    private static GameObject buttonPrefab, tabPrefab, sliderPrefab, togglePrefab, optionPrefab, keyPrefab, movePrefab;

    [MenuItem("MOA/Rebuild Main Menu UI")]
    public static void Build()
    {
        LoadShared();
        MenuTexts.Write(CreateFullCatalog());
        buttonPrefab = SavePrefab(CreateButton("MenuButton", 380, 64, 28, 3f, false));
        tabPrefab = SavePrefab(CreateButton("SettingsTab", 328, 56, 24, 0f, true));
        sliderPrefab = SavePrefab(CreateSliderRow());
        togglePrefab = SavePrefab(CreateToggleRow());
        optionPrefab = SavePrefab(CreateOptionRow());
        keyPrefab = SavePrefab(CreateKeyRow("Row_Key", 160));
        movePrefab = SavePrefab(CreateKeyRow("Row_Move", 56, 56, 56, 56));
        GameObject settingsPrefab = SavePrefab(CreateSettingsScreen());

        BuildScene(settingsPrefab);
        AssetDatabase.SaveAssets();
        Debug.Log("MainMenuBuilder: done");
    }

    private static void LoadShared()
    {
        chakra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Chakra/ChakraPetch-Medium SDF.asset");
        exo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Exo2/Exo2-Medium SDF.asset");
        frame = LoadSprite("Frame", 6);
        handle = LoadSprite("Slider_Handle");
        tick = LoadSprite("Tick");
        chevron = LoadSprite("Chevron");
        logo = LoadSprite("Logo");
    }

    #region Scene

    private static void BuildScene(GameObject settingsPrefab)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject canvas = scene.GetRootGameObjects().First(g => g.name == "MainMenu_Canvas");
        foreach (string old in new[] { "Logo", "Buttons", "Settings_Panel", "Menu", "SettingsScreen", "QuitDialog" })
        {
            Transform child = canvas.transform.Find(old);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Main menu
        GameObject menu = Stretch(canvas.transform, "Menu");
        var menuGroup = menu.AddComponent<CanvasGroup>();
        Image logoImage = AddImage(menu.transform, "Logo", 96, 108, 622, 267, Color.white, logo);
        logoImage.raycastTarget = false;
        AddText(menu.transform, "Wordmark", "MUSEUM OF ARTIFACTS", exo, 38, 96, 392, 660, 46, TextAlignmentOptions.Left, 31f);
        MenuButton continueButton = AddButton(menu.transform, "Btn_Continue", "CONTINUE", 96, 560, TopLeft);
        MenuButton play = AddButton(menu.transform, "Btn_Play", "PLAY", 96, 644, TopLeft);
        MenuButton settings = AddButton(menu.transform, "Btn_Settings", "SETTINGS", 96, 728, TopLeft);
        MenuButton quit = AddButton(menu.transform, "Btn_Quit", "QUIT", 96, 812, TopLeft);
        TextMeshProUGUI version = AddText(menu.transform, "Version", "Version 4.0 Beta", chakra, 18, 96, 984, 300, 23, TextAlignmentOptions.Left);
        version.color = MenuPalette.Marble500;
        Anchor(version.rectTransform, BottomLeft);
        Set(continueButton, "m_Interactable", false);

        // Settings
        var settingsScreen = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas.transform);
        settingsScreen.name = "SettingsScreen";
        settingsScreen.SetActive(false);

        // Quit dialog
        GameObject dialog = AddQuitDialog(canvas.transform, out MenuButton cancel, out MenuButton confirm);
        MenuTexts.Connect(canvas, "mainMenu", "dialog");

        // Behaviour
        var manager = Object.FindFirstObjectByType<MainMenuManager>();
        Set(manager, "settingsPanel", settingsScreen);
        var screen = canvas.GetComponent<MainMenuScreen>();
        if (screen == null) screen = canvas.AddComponent<MainMenuScreen>();
        Set(screen, "manager", manager);
        Set(screen, "menu", menuGroup);
        Set(screen, "continueButton", continueButton);
        Set(screen, "playButton", play);
        Set(screen, "settingsButton", settings);
        Set(screen, "quitButton", quit);
        Set(screen, "settingsScreen", settingsScreen.GetComponent<SettingsScreen>());
        Set(screen, "quitDialog", dialog);
        Set(screen, "cancelQuitButton", cancel);
        Set(screen, "confirmQuitButton", confirm);

        // Same input module as LIVE_SCENE
        var events = Object.FindFirstObjectByType<EventSystem>();
        var oldModule = events.GetComponent<StandaloneInputModule>();
        if (oldModule != null) Object.DestroyImmediate(oldModule);
        if (events.GetComponent<InputSystemUIInputModule>() == null)
            events.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        SetMenuBackdrop(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Puts the pictures from MenuBackdrops into the main menu and the in-game screens.</summary>
    public static void BuildBackdrops()
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        SetMenuBackdrop(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        BuildInGame();
    }

    private static void SetMenuBackdrop(UnityEngine.SceneManagement.Scene scene)
    {
        var background = scene.GetRootGameObjects().First(g => g.name == "Background_Canvas").GetComponentInChildren<RawImage>();
        background.texture = LoadSprite("Backdrop_Menu").texture;
        background.color = Color.white;
        background.raycastTarget = false;
        if (!background.TryGetComponent(out AspectRatioFitter filler)) filler = background.gameObject.AddComponent<AspectRatioFitter>();
        filler.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        filler.aspectRatio = 1920f / 1080f;

        // This volume holds nothing but the depth of field that blurred the video.
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true)).First(v => v.name == "GlobalVolume").enabled = false;

        // The menu music is the sound track of the old menu video, so the player stays, without its picture.
        var music = background.GetComponent<UnityEngine.Video.VideoPlayer>();
        music.targetTexture = null;
        music.renderMode = UnityEngine.Video.VideoRenderMode.APIOnly;
    }

    private static GameObject AddQuitDialog(Transform parent, out MenuButton cancel, out MenuButton confirm)
    {
        GameObject dialog = Stretch(parent, "QuitDialog");
        dialog.AddComponent<Image>().color = WithAlpha(MenuPalette.Ink900, 0.96f);
        RectTransform box = AddImage(dialog.transform, "Dialog", 518, 424, 884, 232, MenuPalette.Ink700).rectTransform;
        Anchor(box, Center);
        AddText(box, "Heading", "QUIT THE GAME?", exo, 36, 52, 40, 780, 40, TextAlignmentOptions.Left, 2.8f);
        cancel = AddButton(box, "Btn_Cancel", "CANCEL", 50, 116, TopLeft);
        confirm = AddButton(box, "Btn_ConfirmQuit", "QUIT", 454, 116, TopLeft);
        dialog.SetActive(false);
        return dialog;
    }

    private static MenuButton AddButton(Transform parent, string name, string text, float x, float y, Vector2 anchor)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, parent);
        go.name = name;
        Place((RectTransform)go.transform, x, y, 380, 64);
        if (anchor != TopLeft) Anchor((RectTransform)go.transform, anchor);
        go.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = text;
        return go.GetComponent<MenuButton>();
    }

    #endregion

    #region Settings screen

    private const float RowWidth = 1200;

    private static GameObject CreateSettingsScreen()
    {
        GameObject root = Stretch(null, "SettingsScreen");
        ((RectTransform)root.transform).sizeDelta = Vector2.zero;
        Image shade = Stretch(root.transform, "Shade").AddComponent<Image>();
        shade.color = WithAlpha(MenuPalette.Ink900, 0.56f);

        var listener = root.AddComponent<KeyListener>();
        var screen = root.AddComponent<SettingsScreen>();

        string[] names = { "GAMEPLAY", "KEYBOARD + MOUSE", "AUDIO", "VIDEO", "GRAPHICS" };
        var tabs = new Object[names.Length];
        var lists = new Object[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            var tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, root.transform);
            tab.name = "Tab_" + names[i];
            Place((RectTransform)tab.transform, 96 + 350 * i, 72, 328, 56);
            tab.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = names[i];
            tabs[i] = tab.GetComponent<MenuButton>();
        }

        for (int i = 0; i < names.Length; i++)
        {
            GameObject list = NewRect(root.transform, "List_" + names[i]);
            lists[i] = list;
            list.SetActive(i == 0);
        }

        Transform List(int i) => ((GameObject)lists[i]).transform;
        AddRow(List(0), sliderPrefab, "Field of View", SettingId.FieldOfView);
        AddRow(List(0), sliderPrefab, "Camera Shake", SettingId.CameraShake);
        AddRow(List(0), togglePrefab, "Crosshair", SettingId.Crosshair);
        AddRow(List(0), togglePrefab, "Enemy Health Bars", SettingId.EnemyHealthBars);
        AddRow(List(0), optionPrefab, "Language", SettingId.Language);

        AddRow(List(1), sliderPrefab, "Mouse Sensitivity", SettingId.MouseSensitivity);
        AddRow(List(1), togglePrefab, "Invert Vertical Look", SettingId.InvertLook);
        AddKeyRow(List(1), movePrefab, "Move", listener, GameKey.MoveForward, GameKey.MoveLeft, GameKey.MoveBack, GameKey.MoveRight);
        AddKeyRow(List(1), keyPrefab, "Jump", listener, GameKey.Jump);
        AddKeyRow(List(1), keyPrefab, "Sprint", listener, GameKey.Sprint);
        AddKeyRow(List(1), keyPrefab, "Interact", listener, GameKey.Interact);
        AddKeyRow(List(1), keyPrefab, "Main Attack", listener, GameKey.MainAttack);
        AddKeyRow(List(1), keyPrefab, "Secondary Ability", listener, GameKey.SecondaryAttack);
        AddKeyRow(List(1), keyPrefab, "Ultimate Ability", listener, GameKey.UltimateAttack);
        AddKeyRow(List(1), keyPrefab, "Pause", listener, GameKey.Pause);

        AddRow(List(2), sliderPrefab, "Master Volume", SettingId.MasterVolume);
        AddRow(List(2), sliderPrefab, "Music", SettingId.MusicVolume);
        AddRow(List(2), sliderPrefab, "Effects", SettingId.EffectsVolume);
        AddRow(List(2), sliderPrefab, "Interface", SettingId.InterfaceVolume);
        AddRow(List(2), togglePrefab, "Mute in Background", SettingId.MuteInBackground);

        AddRow(List(3), optionPrefab, "Display Mode", SettingId.DisplayMode);
        AddRow(List(3), optionPrefab, "Resolution", SettingId.Resolution);
        AddRow(List(3), optionPrefab, "Frame Rate Limit", SettingId.FrameRateLimit);
        AddRow(List(3), togglePrefab, "V-Sync", SettingId.VSync);
        AddRow(List(3), sliderPrefab, "Brightness", SettingId.Brightness);

        AddRow(List(4), optionPrefab, "Quality", SettingId.Quality);
        AddRow(List(4), optionPrefab, "Shadows", SettingId.Shadows);
        AddRow(List(4), optionPrefab, "Textures", SettingId.Textures);
        AddRow(List(4), optionPrefab, "Anti-aliasing", SettingId.AntiAliasing);
        AddRow(List(4), togglePrefab, "Bloom", SettingId.Bloom);
        AddRow(List(4), togglePrefab, "Motion Blur", SettingId.MotionBlur);

        // Centred from left to right; every list starts at the same height, however many rows it has.
        for (int i = 0; i < lists.Length; i++)
        {
            var list = (RectTransform)List(i);
            float height = 70 * list.childCount - 10;
            Place(list, (1920 - RowWidth) / 2, 176, RowWidth, height);
            Anchor(list, TopCenter);
        }

        MenuButton back = AddButton(root.transform, "Btn_Back", "BACK", 96, 944, BottomLeft);
        MenuButton revert = AddButton(root.transform, "Btn_Revert", "REVERT", 500, 944, BottomLeft);
        TextMeshProUGUI title = AddText(root.transform, "Title", "SETTINGS", exo, 64, 1324, 944, 500, 64, TextAlignmentOptions.Right, 3.1f);
        Anchor(title.rectTransform, BottomRight);

        GameObject blocker = Stretch(root.transform, "KeyListenBlocker");
        blocker.AddComponent<Image>().color = Color.clear;
        blocker.SetActive(false);
        Set(listener, "blocker", blocker);

        Set(screen, "tabs", tabs);
        Set(screen, "lists", lists);
        Set(screen, "backButton", back);
        Set(screen, "revertButton", revert);
        Set(screen, "keyListener", listener);
        MenuTexts.Connect(root, "settings", "mainMenu", "Btn");
        return root;
    }

    private static GameObject AddRow(Transform list, GameObject prefab, string text)
    {
        var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, list);
        row.name = "Row_" + text;
        Place((RectTransform)row.transform, 0, 70 * (list.childCount - 1), RowWidth, 60);
        row.transform.Find("Content/Label").GetComponent<TextMeshProUGUI>().text = text;
        return row;
    }

    private static void AddRow(Transform list, GameObject prefab, string text, SettingId id)
    {
        var row = AddRow(list, prefab, text).GetComponent<SettingRow>();
        var so = new SerializedObject(row);
        so.FindProperty("setting").intValue = (int)id;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddKeyRow(Transform list, GameObject prefab, string text, KeyListener listener, params GameKey[] keys)
    {
        var row = AddRow(list, prefab, text).GetComponent<KeyRow>();
        Set(row, "listener", listener);
        KeyCap[] caps = row.GetComponentsInChildren<KeyCap>();
        for (int i = 0; i < keys.Length; i++)
        {
            var so = new SerializedObject(caps[i]);
            so.FindProperty("key").intValue = (int)keys[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    #endregion

    #region Prefabs

    private static GameObject CreateButton(string name, float width, float height, float fontSize, float spacing, bool isTab)
    {
        GameObject root = NewRect(null, name);
        Place((RectTransform)root.transform, 0, 0, width, height);
        Image focus = AddFrame(root.transform, "Focus", -7, -7, width + 14, height + 14, 3f, MenuPalette.Marble100);
        focus.enabled = false;
        Image plate = AddImage(root.transform, "Plate", 0, 0, width, height, MenuPalette.Ink700);
        Image edge = AddFrame(root.transform, "Edge", 0, 0, width, height, 1.5f, MenuPalette.Marble500);
        TextMeshProUGUI label = isTab
            ? AddText(root.transform, "Label", "TAB", chakra, fontSize, 8, 0, width - 16, height, TextAlignmentOptions.Center, spacing)
            : AddText(root.transform, "Label", "BUTTON", chakra, fontSize, 26, 0, width - 52, height, TextAlignmentOptions.Left, spacing);

        var button = root.AddComponent<MenuButton>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = plate;
        Set(button, "plate", plate);
        Set(button, "edge", edge);
        Set(button, "focusFrame", focus);
        Set(button, "label", label);
        Set(button, "lightText", chakra.material);
        Set(button, "darkText", DarkText(chakra));
        Set(button, "isTab", isTab);
        return root;
    }

    /// <summary>Dark letters on a light plate look thinner than light ones on dark, so they are drawn a little bolder.</summary>
    private static Material DarkText(TMP_FontAsset font)
    {
        string path = "Assets/UI/Menu/" + font.name.Replace(" SDF", "") + " Dark Text.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(font.material);
        material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.14f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static T CreateRow<T>(string name, out Transform content) where T : SettingRow
    {
        GameObject root = NewRect(null, name);
        Place((RectTransform)root.transform, 0, 0, RowWidth, 60);
        Image plate = AddImage(root.transform, "Plate", 0, 0, RowWidth, 60, WithAlpha(MenuPalette.Ink700, 0.9f));
        GameObject inner = Stretch(root.transform, "Content");
        var group = inner.AddComponent<CanvasGroup>();
        content = inner.transform;
        TextMeshProUGUI label = AddText(content, "Label", "Setting", chakra, 22, 26, 0, 420, 60, TextAlignmentOptions.Left);
        Image edge = AddFrame(root.transform, "Edge", 0, 0, RowWidth, 60, 1.5f, MenuPalette.Marble100);
        edge.enabled = false;

        var row = root.AddComponent<T>();
        row.transition = Selectable.Transition.None;
        row.targetGraphic = plate;
        Set(row, "plate", plate);
        Set(row, "edge", edge);
        Set(row, "label", label);
        Set(row, "content", group);
        return row;
    }

    private static GameObject CreateSliderRow()
    {
        var row = CreateRow<SliderRow>("Row_Slider", out Transform content);
        Image track = AddImage(content, "Track", RowWidth - 640, 28, 500, 4, MenuPalette.Ink900);
        Image fill = AddImage(track.transform, "Fill", 0, 0, 150, 4, MenuPalette.Marble300);
        Image knob = AddImage(track.transform, "Handle", 134, -14, 32, 32, Color.white, handle);
        knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0, 0.5f);
        knob.rectTransform.pivot = Center;
        knob.rectTransform.anchoredPosition = new Vector2(150, 0);
        track.raycastTarget = fill.raycastTarget = knob.raycastTarget = false;
        TextMeshProUGUI value = AddText(content, "Value", "50", chakra, 22, RowWidth - 116, 0, 96, 60, TextAlignmentOptions.Right);
        Set(row, "track", track.rectTransform);
        Set(row, "fill", fill.rectTransform);
        Set(row, "handle", knob.rectTransform);
        Set(row, "valueText", value);
        return row.gameObject;
    }

    private static GameObject CreateToggleRow()
    {
        var row = CreateRow<ToggleRow>("Row_Toggle", out Transform content);
        Image box = AddImage(content, "Box", RowWidth - 56, 14, 32, 32, MenuPalette.Marble100);
        Image edge = AddFrame(box.transform, "Edge", 0, 0, 32, 32, 2.5f, MenuPalette.Marble100);
        Image mark = AddImage(box.transform, "Tick", 0, 0, 32, 32, MenuPalette.Ink900, tick);
        box.raycastTarget = mark.raycastTarget = false;
        Set(row, "box", box);
        Set(row, "boxEdge", edge);
        Set(row, "tick", mark);
        return row.gameObject;
    }

    private static GameObject CreateOptionRow()
    {
        var row = CreateRow<OptionRow>("Row_Option", out Transform content);
        Image previous = AddImage(content, "Previous", RowWidth - 630.5f, 14, 32, 32, MenuPalette.Marble100, chevron);
        Image next = AddImage(content, "Next", RowWidth - 61.5f, 14, 32, 32, MenuPalette.Marble100, chevron);
        next.rectTransform.pivot = Center;
        next.rectTransform.anchoredPosition = new Vector2(RowWidth - 45.5f, -30);
        next.rectTransform.localScale = new Vector3(-1, 1, 1);
        previous.raycastTarget = next.raycastTarget = false;
        GameObject previousArea = NewRect(content, "PreviousArea");
        Place((RectTransform)previousArea.transform, RowWidth - 640, 0, 60, 60);
        GameObject nextArea = NewRect(content, "NextArea");
        Place((RectTransform)nextArea.transform, RowWidth - 80, 0, 60, 60);
        TextMeshProUGUI value = AddText(content, "Value", "Value", chakra, 22, RowWidth - 580, 0, 500, 60, TextAlignmentOptions.Center);
        Set(row, "previous", previous);
        Set(row, "next", next);
        Set(row, "previousArea", previousArea.transform);
        Set(row, "nextArea", nextArea.transform);
        Set(row, "valueText", value);
        return row.gameObject;
    }

    private static GameObject CreateKeyRow(string name, params float[] widths)
    {
        var row = CreateRow<KeyRow>(name, out Transform content);
        var caps = new Object[widths.Length];
        float x = RowWidth - 20 - widths.Sum() - 8 * (widths.Length - 1);
        for (int i = 0; i < widths.Length; i++)
        {
            Image cap = AddImage(content, "Key_" + (i + 1), x, 9, widths[i], 42, MenuPalette.Ink900);
            Image edge = AddFrame(cap.transform, "Edge", 0, 0, widths[i], 42, 1.5f, MenuPalette.Marble100);
            edge.enabled = false;
            TextMeshProUGUI label = AddText(cap.transform, "Label", "KEY", chakra, 22, 4, 0, widths[i] - 8, 42, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            if (widths[i] < 100) label.textWrappingMode = TextWrappingModes.Normal; // "Left Shift" takes two lines
            label.fontSizeMax = 22;
            var key = cap.gameObject.AddComponent<KeyCap>();
            Set(key, "row", row);
            Set(key, "cap", cap);
            Set(key, "edge", edge);
            Set(key, "label", label);
            caps[i] = key;
            x += widths[i] + 8;
        }

        Set(row, "caps", caps);
        return row.gameObject;
    }

    private static GameObject SavePrefab(GameObject go)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    #endregion

    #region Helpers

    private static Sprite LoadSprite(string name, int border = 0)
    {
        string path = SpriteFolder + name + ".png";
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = Vector4.one * border;
        importer.mipmapEnabled = border == 0;
        importer.alphaIsTransparency = true;
        bool isPicture = name.StartsWith("Backdrop_");
        importer.maxTextureSize = isPicture ? 4096 : 2048;
        importer.textureCompression = isPicture ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.ignoreMipmapLimit = true; // the Textures setting must not blur the interface
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject NewRect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject Stretch(Transform parent, string name)
    {
        GameObject go = NewRect(parent, name);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return go;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = TopLeft;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    /// <summary>Keeps the 1920 x 1080 position but holds on to another part of the screen on other aspect ratios.</summary>
    private static void Anchor(RectTransform rect, Vector2 anchor)
    {
        Vector2 fromTopLeft = rect.anchoredPosition;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = fromTopLeft - new Vector2(1920 * anchor.x, 1080 * (anchor.y - 1));
    }

    private static Image AddImage(Transform parent, string name, float x, float y, float width, float height, Color color, Sprite sprite = null)
    {
        GameObject go = NewRect(parent, name);
        Place((RectTransform)go.transform, x, y, width, height);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        return image;
    }

    private static Image AddFrame(Transform parent, string name, float x, float y, float width, float height, float thickness, Color color)
    {
        Image image = AddImage(parent, name, x, y, width, height, color, frame);
        image.type = Image.Type.Sliced;
        image.fillCenter = false;
        image.pixelsPerUnitMultiplier = 6f / thickness;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI AddText(Transform parent, string name, string text, TMP_FontAsset font, float size,
        float x, float y, float width, float height, TextAlignmentOptions align, float spacing = 0f)
    {
        GameObject go = NewRect(parent, name);
        Place((RectTransform)go.transform, x, y, width, height);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = size;
        tmp.text = text;
        tmp.color = MenuPalette.Marble100;
        tmp.alignment = align;
        tmp.characterSpacing = spacing;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) throw new System.ArgumentException($"{target.GetType().Name}.{field} not found");
        if (value is Object[] many)
        {
            property.arraySize = many.Length;
            for (int i = 0; i < many.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = many[i];
        }
        else if (value is bool flag) property.boolValue = flag;
        else if (value is float number) property.floatValue = number;
        else if (value is Color color) property.colorValue = color;
        else property.objectReferenceValue = (Object)value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion
}
