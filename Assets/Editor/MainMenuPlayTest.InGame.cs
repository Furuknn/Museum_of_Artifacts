using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The part of the test that needs LIVE_SCENE: Character Select, the pause menu and the way between all screens.</summary>
public static partial class MainMenuPlayTest
{
    private static IEnumerator TestInGameMenus()
    {
        Application.logMessageReceived += OnLog;
        GameSettings.Set(SettingId.Crosshair, 1);
        GameSettings.SetKey(GameKey.Jump, "<Keyboard>/space");
        GameSettings.SetKey(GameKey.Sprint, "<Keyboard>/leftShift");

        SeeGameCanvas();
        yield return 5;
        yield return TestTurkishSelect();
        yield return TestCharacterSelect();
        yield return TestHud();
        yield return TestSkillTree();
        yield return TestPause();
        yield return TestGreed();
        yield return TestSecondRun();
        yield return TestTurkishRun();
        Application.logMessageReceived -= OnLog;
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Exception) Check(false, "no exception: " + message + " " + stack.Split('\n')[0]);
    }

    private static IEnumerator TestCharacterSelect()
    {
        GameManager game = GameManager.Instance;
        CharacterSelectScreen screen = Screen<CharacterSelectScreen>();
        Check(game.gameState == EGameState.CHARACTERSELECTION && screen != null, "PLAY leads to Character Select");
        ChoiceButton harper = Choice("Hero_HARPER"), zaddy = Choice("Hero_ZADDY"), eva = Choice("Hero_EVA");
        yield return MoveTo(Empty);
        Shot("select_overview_harper");
        Check(harper.IsChosen && Text("SelectedHeroName") == "HARPER", "Harper is chosen first");
        Check(Field("Age") == "24" && Field("Weapon") == "Flashlight" && Field("Health") == "120" && Field("Main Attack") == "Light Beam"
            && Field("Ultimate Ability") == "Asteroid Destroyer", "Harper's overview");
        Check(EdgeColor(harper) == MenuPalette.Gold400, "chosen hero has the gold edge");

        yield return MoveTo(zaddy);
        Check(Plate(zaddy) == MenuPalette.Ink500 && EdgeColor(zaddy) == MenuPalette.Marble100, "Zaddy hover");
        Shot("select_hero_hover");
        yield return Hold(true);
        Check(Plate(zaddy) == MenuPalette.Sky300, "Zaddy pressed");
        Shot("select_hero_pressed");
        yield return MoveTo(Empty);
        yield return Hold(false);
        Check(harper.IsChosen && EdgeColor(zaddy) == Color.clear, "release outside keeps Harper");
        yield return Click(eva);
        Check(!eva.interactable && !eva.IsChosen && EdgeColor(eva) == Color.clear, "Eva is locked and does not react");

        yield return Click(zaddy);
        Check(zaddy.IsChosen && !harper.IsChosen && Text("SelectedHeroName") == "ZADDY" && Field("Age") == "32" && Field("Health") == "100"
            && Field("Secondary Ability") == "Power Smash" && Field("Ultimate Ability") == "Access Denied", "click on Zaddy shows Zaddy");
        yield return MoveTo(Empty);
        Shot("select_overview_zaddy");

        MenuButton skills = Button("Tab_SKILLS");
        yield return MoveTo(skills);
        Check(Plate(skills) == MenuPalette.Ink500, "small tab hover");
        yield return Hold(true);
        Check(Plate(skills) == MenuPalette.Sky300, "small tab pressed");
        yield return Hold(false);
        yield return MoveTo(Empty);
        AbilityCard[] cards = Cards("Skill_");
        Check(Plate(skills) == MenuPalette.Marble100 && cards.Length == 3, "SKILLS opens");
        Check(cards[0].Name == "Punishing Bonk" && cards[1].Name == "Power Smash" && cards[1].Key == "Right Mouse" && cards[2].Key == "R", "skills with their keys");
        Check(cards.All(c => !c.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.text.Contains("{"))), "every number in the descriptions is filled in");
        Shot("select_skills_zaddy");
        yield return Click(harper);
        Check(cards[0].Name == "Light Beam" && Button("Tab_SKILLS").IsCurrentTab, "changing hero stays on SKILLS");
        yield return MoveTo(Empty);
        Shot("select_skills_harper");

        yield return Click(Button("Tab_LOADOUT"));
        cards = Cards("Choice_");
        Check(cards.Length == 3 && cards[0].Button.IsChosen && !cards[2].Button.interactable, "LOADOUT: first ability chosen, Light Saber locked");
        yield return MoveTo(cards[1]);
        Check(EdgeColor(cards[1]) == MenuPalette.Marble100, "ability hover");
        Shot("select_loadout_hover");
        yield return Hold(true);
        Check(EdgeColor(cards[1]) == MenuPalette.Sky300, "ability pressed");
        yield return Hold(false);
        Check(cards[1].Button.IsChosen && !cards[0].Button.IsChosen && screen.CurrentAbility.key == "LightBomb", "click chooses Light Bomb");
        yield return Click(cards[2]);
        Check(screen.CurrentAbility.key == "LightBomb", "Light Saber cannot be chosen");
        yield return MoveTo(Empty);
        Shot("select_loadout_harper");
        yield return Click(Button("Tab_OVERVIEW"));
        Check(Field("Secondary Ability") == "Light Bomb", "OVERVIEW shows the new choice");
        yield return Click(zaddy);
        yield return Click(harper);
        Check(Field("Secondary Ability") == "Light Bomb", "the choice survives looking at another hero");

        yield return MoveTo(Empty);
        yield return Press(Key.DownArrow);
        yield return Press(Key.RightArrow);
        Check(Focus(zaddy) == false && EdgeColor(zaddy) == MenuPalette.Marble100, "keyboard: right moves to Zaddy");
        yield return Press(Key.Enter);
        Check(zaddy.IsChosen && Focus(zaddy), "keyboard: Enter chooses Zaddy");
        yield return Click(harper);

        MenuButton start = Button("Btn_StartRun");
        yield return MoveTo(start);
        Check(Focus(start), "START RUN hover");
        yield return Hold(true);
        Check(Plate(start) == MenuPalette.Sky300, "START RUN pressed");
        Shot("select_start_pressed");
        yield return Hold(false);
        yield return 10;
        Check(game.gameState == EGameState.INGAME && Screen<CharacterSelectScreen>() == null, "START RUN starts the run");
        var weapon = Object.FindFirstObjectByType<FlashlightWeapon>();
        Check(game.currentHeroIndex == 1 && weapon != null, "Harper is in the game");
        Check(Shooter(weapon, "bombShooter") && !Shooter(weapon, "wideShooter"), "with Light Bomb");
    }

    private static IEnumerator TestPause()
    {
        GameManager game = GameManager.Instance;
        // Without a focused window Unity may refuse to lock the cursor; then only its visibility can be checked.
        Cursor.lockState = CursorLockMode.Locked;
        yield return 1;
        bool canLock = Cursor.lockState == CursorLockMode.Locked;
        Debug.Log("[MenuTest] INFO this window can lock the cursor: " + canLock);
        yield return Press(Key.Escape);
        Check(game.gameState == EGameState.PAUSE && Screen<PauseScreen>() != null, "Esc pauses");
        Check(Cursor.lockState == CursorLockMode.None && Cursor.visible, "the cursor is free while paused");
        yield return MoveTo(Empty);
        Shot("pause_default");
        Check(Text("PausedHeroName") == "HARPER" && Text("Value_Location") == "Museum" && Text("Value_Weapon") == "Flashlight"
            && Text("Value_Ability") == "Light Bomb" && Text("Value_Skill points") == SkillTreeManager.Instance.skillPoints.ToString(), "the label shows the run");

        foreach (string name in new[] { "Btn_Resume", "Btn_Settings", "Btn_QuitToMenu", "Btn_QuitToDesktop" })
        {
            MenuButton button = Button(name);
            yield return MoveTo(button);
            Check(Focus(button) && Plate(button) == MenuPalette.Marble100, name + " hover");
            if (name == "Btn_Resume") Shot("pause_hover");
            yield return Hold(true);
            Check(Plate(button) == MenuPalette.Sky300, name + " pressed");
            if (name == "Btn_Settings") Shot("pause_pressed");
            yield return MoveTo(Empty);
            yield return Hold(false);
            Check(Plate(button) == MenuPalette.Ink700, name + " back to default");
        }

        yield return Press(Key.Escape);
        Check(game.gameState == EGameState.INGAME, "Esc resumes");
        SkillTreeManager.Instance.IncreaseSkillPoint(3);
        yield return Press(Key.Escape);
        Check(Text("Value_Skill points") == SkillTreeManager.Instance.skillPoints.ToString(), "skill points follow the game: " + Text("Value_Skill points"));
        yield return Press(Key.DownArrow);
        yield return Press(Key.DownArrow);
        Check(Focus(Button("Btn_Settings")), "keyboard: arrows move through the pause menu");
        yield return Click(Button("Btn_Resume"));
        Check(game.gameState == EGameState.INGAME && !Cursor.visible && (!canLock || Cursor.lockState == CursorLockMode.Locked), "RESUME resumes and takes the cursor away");

        // Settings from the pause menu
        yield return Press(Key.Escape);
        yield return Click(Button("Btn_Settings"));
        Check(Screen<SettingsScreen>() != null && Button("Btn_Resume") == null, "SETTINGS opens over the pause menu");
        yield return MoveTo(Row<SliderRow>("Field of View").Handle);
        Shot("pause_settings");
        yield return TestSlider("Field of View", SettingId.FieldOfView);
        var freeLook = Object.FindFirstObjectByType<Cinemachine.CinemachineFreeLook>(FindObjectsInactive.Include);
        Check(freeLook.m_Lens.FieldOfView == GameSettings.FieldOfView, "a change in the pause menu reaches the game camera");
        yield return Press(Key.Escape);
        Check(Screen<SettingsScreen>() == null && Button("Btn_Resume") != null && game.gameState == EGameState.PAUSE, "Esc closes Settings but stays paused");

        yield return Click(Button("Btn_Settings"));
        yield return OpenTab("KEYBOARD + MOUSE");
        yield return Click(Row<KeyRow>("Pause").Caps[0]);
        yield return Press(Key.P);
        Check(Row<KeyRow>("Pause").Caps[0].Text == "P" && Screen<SettingsScreen>() != null, "Pause bound to P while paused");
        yield return Press(Key.P);
        Check(game.gameState == EGameState.PAUSE && Screen<SettingsScreen>() != null, "P does not resume behind Settings");
        yield return Click(Button("Btn_Back"));
        Check(Button("Btn_Resume") != null && game.gameState == EGameState.PAUSE, "BACK returns to the pause menu");
        yield return Press(Key.P);
        Check(game.gameState == EGameState.INGAME, "P resumes");
        yield return Press(Key.P);
        Check(game.gameState == EGameState.PAUSE, "P pauses");
        yield return Press(Key.Escape);
        Check(game.gameState == EGameState.INGAME, "Esc still resumes from the pause menu");
        GameSettings.SetKey(GameKey.Pause, "<Keyboard>/escape");

        // Quit dialog
        yield return Press(Key.Escape);
        yield return Click(Button("Btn_QuitToDesktop"));
        Check(GameObject.Find("QuitDialog") != null, "QUIT TO DESKTOP asks first");
        yield return MoveTo(Button("Btn_ConfirmQuit"));
        Shot("pause_quit_dialog");
        yield return Click(Button("Btn_Cancel"));
        Check(GameObject.Find("QuitDialog") == null && game.gameState == EGameState.PAUSE, "CANCEL goes back to the pause menu");
        yield return Click(Button("Btn_QuitToDesktop"));
        yield return Press(Key.Escape);
        Check(GameObject.Find("QuitDialog") == null && game.gameState == EGameState.PAUSE, "Esc closes the dialog but stays paused");
        yield return Press(Key.Escape);

        // Another place
        Application.logMessageReceived -= OnLog; // the level itself is not what is tested here
        AsyncOperation load = SceneManager.LoadSceneAsync("greedScene", LoadSceneMode.Additive);
        while (!load.isDone) yield return 1;
        yield return Press(Key.Escape);
        Check(Text("Value_Location") == "Greed", "the label follows the level: " + Text("Value_Location"));
    }

    private static IEnumerator TestSecondRun()
    {
        yield return Click(Button("Btn_QuitToMenu"));
        yield return WaitFor("MainMenu");
        Check(Screen<MainMenuScreen>() != null, "QUIT TO MENU leads to the main menu");
        Check(Object.FindFirstObjectByType<GameManager>() == null, "nothing of the old run is left");

        yield return Click(Button("Btn_Play"));
        yield return WaitFor("LIVE_SCENE");
        SeeGameCanvas();
        yield return 5;
        CharacterSelectScreen screen = Screen<CharacterSelectScreen>();
        Check(screen != null && screen.CurrentHero.name == "HARPER" && screen.CurrentAbility.key == "LightBomb", "Character Select remembers the last hero and ability");
        yield return Click(Button("Btn_Back"));
        yield return WaitFor("MainMenu");
        Check(Screen<MainMenuScreen>() != null, "BACK leads to the main menu");

        yield return Click(Button("Btn_Play"));
        yield return WaitFor("LIVE_SCENE");
        SeeGameCanvas();
        yield return Press(Key.Escape);
        yield return WaitFor("MainMenu");
        Check(Screen<MainMenuScreen>() != null, "Esc leaves Character Select too");

        yield return Click(Button("Btn_Play"));
        yield return WaitFor("LIVE_SCENE");
        SeeGameCanvas();
        yield return 5;
        yield return Click(Choice("Hero_ZADDY"));
        yield return Click(Button("Tab_LOADOUT"));
        yield return Click(Cards("Choice_")[2]);
        yield return MoveTo(Empty);
        Shot("select_loadout_zaddy");
        yield return Click(Button("Btn_StartRun"));
        yield return 10;
        NightStickStatsBase stats = WeaponStatsManager.Instance.nightStickStatsRuntime;
        float dashDamage = stats.dashDamage;
        Check(Object.FindFirstObjectByType<NightstickWeapon>() != null && stats.isDashActive && !stats.isSmashActive && !stats.isSpinActive, "second run: Zaddy with Night-Dash only");
        yield return Press(Key.Escape);
        yield return MoveTo(Empty);
        Check(Text("PausedHeroName") == "ZADDY" && Text("Value_Weapon") == "Nightstick" && Text("Value_Ability") == "Night-Dash" && Text("Value_Location") == "Museum", "second run: pause shows Zaddy");
        Shot("pause_zaddy");
        yield return Press(Key.Escape);

        SeeWorld();
        yield return 20;
        Shot("hud_zaddy");
        Check(Slot("Secondary").transform.Find("Tile/Art").GetComponent<Image>().sprite == AbilityOf(0, "Dash").icon, "second run: the HUD shows Night-Dash");

        // The skill tree must not ask for the ability again.
        UIManager.Instance.ToggleSkillTree();
        yield return 5;
        Check(GameManager.Instance.gameState == EGameState.INSKILLTREE && GameObject.Find("Skill_Selection_Panel") == null, "the skill tree opens without asking for the ability again");
        Check(Text("RootName_1") == "PUNISHING BONK" && Text("RootName_2") == "NIGHT-DASH" && Text("RootName_3") == "ACCESS DENIED", "second run: Zaddy's trees");
        SkillTreeManager.Instance.skillPoints = 50;
        yield return Click(Node(1, 1));
        Check(Node(1, 1).State == SkillNode.NodeState.Locked && SkillTreeManager.Instance.skillPoints == 50, "Zaddy's main attack has no upgrades in the game yet: not for sale");
        yield return Click(Node(2, 1));
        Check(Node(2, 1).State == SkillNode.NodeState.Owned && Mathf.Approximately(stats.dashDamage / dashDamage, 1.3f), "Night-Dash damage upgrade reaches the game");
        yield return Click(Node(3, 1));
        yield return Click(Node(3, 2));
        Check(stats.damageDeflect && Node(3, 2).State == SkillNode.NodeState.Owned, "Access Denied deflect upgrade reaches the game");
        yield return MoveTo(Node(2, 3));
        Shot("skilltree_zaddy");
        yield return Press(Key.Escape);
        Check(GameManager.Instance.gameState == EGameState.INGAME, "Esc closes the skill tree");
    }

    #region Helpers

    private static readonly Vector2 Empty = new(900, 960);

    /// <summary>The game canvas is drawn straight to the window; for the test a camera of its own draws it into the picture.</summary>
    private static void SeeGameCanvas()
    {
        var cam = new GameObject("TestUICamera").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, -5000, 0);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.farClipPlane = 10;
        cam.targetTexture = target;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        Canvas canvas = UIManagerCanvas();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5;
    }

    private static Canvas UIManagerCanvas() =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == "PauseMenuUI").GetComponentInParent<Canvas>(true).rootCanvas;

    private static IEnumerator WaitFor(string scene)
    {
        for (int i = 0; i < 900 && SceneManager.GetActiveScene().name != scene; i++) yield return 1;
        if (scene == "MainMenu")
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.targetTexture = target;
        yield return 30;
    }

    private static ChoiceButton Choice(string name) => Object.FindObjectsByType<ChoiceButton>(FindObjectsSortMode.None).First(c => c.name == name);
    private static AbilityCard[] Cards(string prefix) =>
        Object.FindObjectsByType<AbilityCard>(FindObjectsSortMode.None).Where(c => c.name.StartsWith(prefix)).OrderBy(c => c.name).ToArray();
    private static string Text(string name) => GameObject.Find(name).GetComponent<TextMeshProUGUI>().text;
    private static string Field(string name)
    {
        // The overview page may be closed; its values are kept up to date anyway.
        return Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(t => t.name == "Value" && t.transform.parent.name == "Field_" + name).text;
    }

    private static Color EdgeColor(Component c)
    {
        Image edge = c.transform.Find("Edge").GetComponent<Image>();
        return edge.enabled ? edge.color : Color.clear;
    }

    private static bool Shooter(FlashlightWeapon weapon, string field) =>
        ((Component)typeof(FlashlightWeapon).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(weapon)).gameObject.activeSelf;

    #endregion
}
