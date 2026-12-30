using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pause menu and Character Select, from the same Figma file. They go into Assets/UI/UI.prefab,
/// inside the PauseMenuUI and CharacterSelectionUI objects that UIManager switches on and off.
/// </summary>
public static partial class MainMenuBuilder
{
    private const string GameUIPath = "Assets/UI/UI.prefab";
    private const string CatalogPath = "Assets/UI/Menu/HeroCatalog.asset";

    private static Sprite lockSprite;

    [MenuItem("MOA/Rebuild In-Game UI")]
    public static void BuildInGame()
    {
        LoadShared();
        lockSprite = LoadSprite("Lock");
        buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "MenuButton.prefab");
        var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "SettingsScreen.prefab");

        HeroCatalog catalog = CreateFullCatalog();
        MenuTexts.Write(catalog);
        GameObject pause = SavePrefab(Connected(CreatePauseScreen(catalog, settingsPrefab), "pauseMenu", "mainMenu", "dialog"));
        GameObject heroTile = SavePrefab(CreateHeroTile());
        GameObject infoCard = SavePrefab(CreateAbilityCard("AbilityCard_Info", false));
        GameObject choiceCard = SavePrefab(CreateAbilityCard("AbilityCard_Choice", true));
        GameObject smallTab = CreateButton("SmallTab", 220, 52, 22, 3f, true);
        Set(smallTab.GetComponent<MenuButton>(), "noIdleLine", true);
        smallTab = SavePrefab(smallTab);
        GameObject select = SavePrefab(Connected(CreateCharacterSelect(catalog, heroTile, smallTab, infoCard, choiceCard), "select", "settings", "Btn"));

        GameObject skillTree = SavePrefab(Connected(CreateSkillTree(catalog, SavePrefab(CreateSkillNode())), "skillTree", "skillCard", "Btn"));

        GameObject ui = PrefabUtility.LoadPrefabContents(GameUIPath);
        foreach (Transform panel in ui.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("GameOver"))) MenuTexts.Connect(panel.gameObject, "gameOver");
        Replace(ui, "PauseMenuUI", pause);
        Replace(ui, "CharacterSelectionUI", select, "Disclaimer");
        BuildHud(ui, catalog);
        PlaceSkillTree(ui, skillTree);
        PrefabUtility.SaveAsPrefabAsset(ui, GameUIPath);
        PrefabUtility.UnloadPrefabContents(ui);
        RestyleEnemyBars();
        AssetDatabase.SaveAssets();
        Debug.Log("MainMenuBuilder: in-game menus done");
    }

    private static GameObject Connected(GameObject screen, params string[] areas)
    {
        MenuTexts.Connect(screen, areas);
        return screen;
    }

    /// <summary>Swaps what is inside a panel of UI.prefab. The panel itself stays, because UIManager points at it.</summary>
    private static void Replace(GameObject ui, string panelName, GameObject prefab, string keep = null)
    {
        Transform panel = ui.GetComponentsInChildren<Transform>(true).First(t => t.name == panelName);
        foreach (Transform child in panel.Cast<Transform>().ToArray())
        {
            // The developer build note belongs to the team: kept, but switched off because it covers the new screen.
            if (child.name == keep) child.gameObject.SetActive(false);
            else Object.DestroyImmediate(child.gameObject);
        }

        panel.localScale = Vector3.one; // the old pause panel was 1% too large
        foreach (MonoBehaviour old in panel.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(old);
        var screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, panel);
        screen.transform.SetAsFirstSibling();
    }

    #region Heroes

    private static HeroCatalog CreateFullCatalog()
    {
        HeroCatalog catalog = CreateCatalog();
        AddUpgrades(catalog);
        for (int i = 0; i < 2; i++)
        {
            HeroCatalog.Hero hero = catalog.heroes[i];
            string weapon = hero.weapon.ToLowerInvariant();
            hero.mainAttack.nameKey = "UI.heroMainAbility." + weapon;
            hero.ultimate.nameKey = "UI.heroUltimateAbility." + weapon;
            for (int j = 0; j < hero.secondaries.Length; j++) hero.secondaries[j].nameKey = $"UI.heroSecondaryAbility0{j + 1}.{weapon}";
            foreach (HeroCatalog.Upgrade upgrade in hero.secondaries.Prepend(hero.mainAttack).Append(hero.ultimate).SelectMany(a => a.upgrades))
                upgrade.descriptionKey = $"skillTree.{weapon}." + char.ToLowerInvariant(upgrade.id[0]) + upgrade.id[1..].Replace("Upgrade_", "Upg");
        }

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        return catalog;
    }

    private static HeroCatalog CreateCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<HeroCatalog>(CatalogPath);
        bool isNew = catalog == null;
        if (isNew) catalog = ScriptableObject.CreateInstance<HeroCatalog>();

        catalog.heroes = new[]
        {
            new HeroCatalog.Hero
            {
                name = "HARPER", gameIndex = 1, age = 24, weapon = "Flashlight",
                portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Harper_Image.png"),
                stats = AssetDatabase.LoadAssetAtPath<PlayerStatisticsSO>("Assets/CHARACTERS/HARPER/HarperStats.asset"),
                weaponStats = AssetDatabase.LoadAssetAtPath<FlashlightStatsBase>("Assets/CHARACTERS/HARPER/FlashlightStatsBase.asset"),
                mainAttack = NewAbility("", "Light Beam", "Continuously shoot blue light beams. Deals low single target damage."),
                secondaries = new[]
                {
                    NewAbility("WideBeam", "Expanding Beam", "Fire a beam that widens as it travels, piercing all and dealing AoE damage.",
                        "DAMAGE", "{wideDamage}", "DURATION", "{wideLifetime}s", "COOLDOWN", "{wideCooldown}s"),
                    NewAbility("LightBomb", "Light Bomb", "Hold to aim, release to launch a bomb. Explodes on impact, dealing AoE damage every {bombTick}s.",
                        "DAMAGE", "{bombDamage}", "DURATION", "{bombLifetime}s", "COOLDOWN", "{bombCooldown}s"),
                    new HeroCatalog.Ability { key = "LightSaber", name = "Light Saber", description = "", locked = true, stats = new HeroCatalog.Stat[0] },
                },
                ultimate = NewAbility("", "Asteroid Destroyer", "Unleash a strong, heavy red beam that lasts {ultimateDuration} seconds and deals high AoE damage over time."),
            },
            new HeroCatalog.Hero
            {
                name = "ZADDY", gameIndex = 0, age = 32, weapon = "Nightstick",
                portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Zaddy_Image.png"),
                stats = AssetDatabase.LoadAssetAtPath<PlayerStatisticsSO>("Assets/CHARACTERS/ZADDY/ZaddyStats.asset"),
                weaponStats = AssetDatabase.LoadAssetAtPath<NightStickStatsBase>("Assets/CHARACTERS/ZADDY/NightstickStats.asset"),
                mainAttack = NewAbility("", "Punishing Bonk", "Sway the nightstick left and right. Deals medium AoE damage."),
                secondaries = new[]
                {
                    NewAbility("SmashGround", "Power Smash", "Leap into the air and slam down, dealing AoE damage and stunning enemies in range for {smashGroundStunTime}s.",
                        "DAMAGE", "{smashGroundDamage}", "RADIUS", "{smashGroundRadius}m", "COOLDOWN", "{smashGroundCooldown}s"),
                    NewAbility("Spin", "Judgement Call", "Rapidly spin with the nightstick, gaining movement speed and dealing continuous AoE damage.",
                        "DAMAGE", "{spinDamage}", "DURATION", "{spinDuration}s", "COOLDOWN", "{spinCooldown}s"),
                    NewAbility("Dash", "Night-Dash", "Dash {dashRange}m forward, knocking back enemies in your path and dealing AoE damage.",
                        "DAMAGE", "{dashDamage}", "DASH RANGE", "{dashRange}m", "COOLDOWN", "{dashCooldown}s"),
                },
                ultimate = NewAbility("", "Access Denied", "Cast a SWAT shield with your other hand. Grants immunity for {shieldDuration} seconds."),
            },
            new HeroCatalog.Hero
            {
                name = "EVA", gameIndex = 2, age = 28,
                portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Eva_Image.png"),
                secondaries = new HeroCatalog.Ability[0],
            },
        };

        if (isNew) AssetDatabase.CreateAsset(catalog, CatalogPath);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        return catalog;
    }

    private static HeroCatalog.Ability NewAbility(string key, string name, string description, params string[] stats) => new()
    {
        key = key, name = name, description = description,
        icon = LoadSprite("Abilities/" + name.Replace(' ', '_').Replace('-', '_')),
        stats = Enumerable.Range(0, stats.Length / 2).Select(i => new HeroCatalog.Stat { label = stats[2 * i], value = stats[2 * i + 1] }).ToArray(),
    };

    #endregion

    #region Pause

    private static GameObject CreatePauseScreen(HeroCatalog catalog, GameObject settingsPrefab)
    {
        GameObject root = Stretch(null, "PauseScreen");
        Stretch(root.transform, "Base").AddComponent<Image>().color = MenuPalette.Ink900;
        var view = Stretch(root.transform, "GameView").AddComponent<RawImage>();
        view.raycastTarget = false;
        view.gameObject.AddComponent<BlurredGameView>();
        Image dim = Stretch(root.transform, "Dim").AddComponent<Image>();
        dim.color = WithAlpha(MenuPalette.Ink900, 0.82f); // 62% in the design; Unity blends in linear space
        dim.raycastTarget = false;

        Transform fit = AddFit(root.transform);
        GameObject menu = Stretch(fit, "Menu");
        var group = menu.AddComponent<CanvasGroup>();
        Vector2 left = new(0, 0.5f);

        Image hero = AddImage(menu.transform, "Hero", 170, 250, 440, 900, Color.white, catalog.heroes[0].portrait);
        hero.preserveAspect = true;
        hero.raycastTarget = false;
        Anchor(hero.rectTransform, left);
        RectTransform label = AddImage(menu.transform, "RunLabel", 170, 816, 440, 200, MenuPalette.Ink700).rectTransform;
        Anchor(label, left);
        AddFrame(label, "Edge", 0, 0, 440, 200, 1.5f, MenuPalette.Marble500); // same plate and line as the buttons
        TextMeshProUGUI heroName = AddText(label, "PausedHeroName", "HARPER", exo, 36, 28, 20, 384, 40, TextAlignmentOptions.Left, 2.8f);
        var values = new TextMeshProUGUI[4];
        string[] fields = { "Location", "Weapon", "Ability", "Skill points" };
        for (int i = 0; i < fields.Length; i++)
        {
            AddText(label, "Label_" + fields[i], fields[i], chakra, 18, 28, 66 + 29 * i, 140, 23, TextAlignmentOptions.Left).color = MenuPalette.Marble500;
            values[i] = AddText(label, "Value_" + fields[i], "", chakra, 18, 172, 66 + 29 * i, 240, 23, TextAlignmentOptions.Right);
        }

        TextMeshProUGUI title = AddText(menu.transform, "Title", "PAUSED", exo, 64, 770, 300, 480, 64, TextAlignmentOptions.Left, 3.1f);
        Anchor(title.rectTransform, Center);
        MenuButton resume = AddButton(menu.transform, "Btn_Resume", "RESUME", 770, 404, Center);
        MenuButton settings = AddButton(menu.transform, "Btn_Settings", "SETTINGS", 770, 488, Center);
        MenuButton toMenu = AddButton(menu.transform, "Btn_QuitToMenu", "QUIT TO MENU", 770, 572, Center);
        MenuButton toDesktop = AddButton(menu.transform, "Btn_QuitToDesktop", "QUIT TO DESKTOP", 770, 656, Center);

        var settingsScreen = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, fit);
        settingsScreen.name = "SettingsScreen";
        settingsScreen.SetActive(false);
        GameObject dialog = AddQuitDialog(fit, out MenuButton cancel, out MenuButton confirm);

        var screen = root.AddComponent<PauseScreen>();
        Set(screen, "catalog", catalog);
        Set(screen, "menu", group);
        Set(screen, "heroImage", hero);
        Set(screen, "heroName", heroName);
        Set(screen, "locationText", values[0]);
        Set(screen, "weaponText", values[1]);
        Set(screen, "abilityText", values[2]);
        Set(screen, "skillPointsText", values[3]);
        Set(screen, "resumeButton", resume);
        Set(screen, "settingsButton", settings);
        Set(screen, "quitToMenuButton", toMenu);
        Set(screen, "quitToDesktopButton", toDesktop);
        Set(screen, "settingsScreen", settingsScreen.GetComponent<SettingsScreen>());
        Set(screen, "quitDialog", dialog);
        Set(screen, "cancelQuitButton", cancel);
        Set(screen, "confirmQuitButton", confirm);
        return root;
    }

    private static TextMeshProUGUI DarkLabel(TextMeshProUGUI text, Color color)
    {
        text.color = color;
        text.fontSharedMaterial = DarkText(text.font);
        return text;
    }

    private static Transform AddFit(Transform root)
    {
        GameObject fit = NewRect(root, "Fit");
        var rect = (RectTransform)fit.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Center;
        rect.sizeDelta = new Vector2(1920, 1080);
        fit.AddComponent<FitToScreen>();
        return fit.transform;
    }

    #endregion

    #region Character Select

    private static GameObject CreateCharacterSelect(HeroCatalog catalog, GameObject tilePrefab, GameObject smallTab, GameObject infoCard, GameObject choiceCard)
    {
        GameObject root = Stretch(null, "CharacterSelectScreen");
        Stretch(root.transform, "Base").AddComponent<Image>().color = MenuPalette.Ink900;

        AddBackdrop(root.transform, "Backdrop_Select", new Color(0.62f, 0.62f, 0.66f));

        Transform fit = AddFit(root.transform);
        Image hero = AddImage(fit, "HeroImage", 1070, 96, 600, 1227.5f, Color.white, catalog.heroes[0].portrait);
        hero.raycastTarget = false;
        Anchor(hero.rectTransform, BottomRight);

        var tiles = new Object[catalog.heroes.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            HeroCatalog.Hero h = catalog.heroes[i];
            GameObject tile = Add(tilePrefab, fit, "Hero_" + h.name, 96 + 160 * i, 72, 140, 140);
            var portrait = tile.transform.Find("Mask/Portrait").GetComponent<Image>();
            portrait.sprite = h.portrait;
            if (h.name == "HARPER") Place(portrait.rectTransform, -49.8f, -1.6f, 271.4f, 555.3f);
            else if (h.name == "ZADDY") Place(portrait.rectTransform, -63.8f, 10.9f, 283.1f, 533.6f);
            else
            {
                Place(portrait.rectTransform, -70, 4.7f, 283.9f, 531.2f);
                portrait.color = MenuPalette.Ink900; // a silhouette
                tile.transform.Find("Lock").gameObject.SetActive(true);
            }
            tiles[i] = tile.GetComponent<ChoiceButton>();
        }

        TextMeshProUGUI heroName = AddText(fit, "SelectedHeroName", "HARPER", exo, 52, 96, 232, 700, 52, TextAlignmentOptions.Left, 3.8f);

        string[] names = { "OVERVIEW", "SKILLS", "LOADOUT" };
        var tabs = new Object[3];
        var pages = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject tab = Add(smallTab, fit, "Tab_" + names[i], 96 + 250 * i, 314, 220, 52);
            tab.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = names[i];
            tabs[i] = tab.GetComponent<MenuButton>();
            GameObject page = NewRect(fit, "Page_" + names[i]);
            Place((RectTransform)page.transform, 96, 400, 720, 500);
            page.SetActive(i == 0);
            pages[i] = page;
        }

        string[] fields = { "Age", "Weapon", "Health", "Main Attack", "Secondary Ability", "Ultimate Ability" };
        var values = new Object[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            Image plate = AddImage(((GameObject)pages[0]).transform, "Field_" + fields[i], 0, 76 * i, 720, 64, WithAlpha(MenuPalette.Ink700, 0.9f));
            AddText(plate.transform, "Label", fields[i], exo, 22, 26, 0, 320, 64, TextAlignmentOptions.Left).color = MenuPalette.Marble300;
            values[i] = AddText(plate.transform, "Value", "", exo, 22, 352, 0, 340, 64, TextAlignmentOptions.Right);
        }

        var skills = new Object[3];
        var loadout = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            skills[i] = Add(infoCard, ((GameObject)pages[1]).transform, "Skill_" + (i + 1), 0, 172 * i, 720, 156).GetComponent<AbilityCard>();
            loadout[i] = Add(choiceCard, ((GameObject)pages[2]).transform, "Choice_" + (i + 1), 0, 172 * i, 720, 156).GetComponent<AbilityCard>();
        }

        MenuButton back = AddButton(fit, "Btn_Back", "BACK", 96, 944, BottomLeft);
        MenuButton start = AddButton(fit, "Btn_StartRun", "START RUN", 1180, 944, BottomRight);

        var screen = root.AddComponent<CharacterSelectScreen>();
        Set(screen, "catalog", catalog);
        Set(screen, "heroTiles", tiles);
        Set(screen, "heroImage", hero);
        Set(screen, "heroName", heroName);
        Set(screen, "tabs", tabs);
        Set(screen, "pages", pages);
        Set(screen, "overviewValues", values);
        Set(screen, "skillCards", skills);
        Set(screen, "loadoutCards", loadout);
        Set(screen, "backButton", back);
        Set(screen, "startButton", start);
        return root;
    }

    /// <summary>A picture from MenuBackdrops, darkened by the tint. It fills any aspect ratio.</summary>
    private static void AddBackdrop(Transform root, string picture, Color tint)
    {
        var scene = Stretch(root, "Backdrop").AddComponent<Image>();
        scene.sprite = LoadSprite(picture);
        scene.color = tint;
        scene.raycastTarget = false;
        var filler = scene.gameObject.AddComponent<AspectRatioFitter>();
        filler.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        filler.aspectRatio = 1920f / 1080f;
    }

    private static GameObject Add(GameObject prefab, Transform parent, string name, float x, float y, float width, float height)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        Place((RectTransform)go.transform, x, y, width, height);
        return go;
    }

    private static GameObject CreateHeroTile()
    {
        GameObject root = NewRect(null, "HeroTile");
        Place((RectTransform)root.transform, 0, 0, 140, 140);
        Image focus = AddFrame(root.transform, "Focus", -7, -7, 154, 154, 3f, MenuPalette.Marble100);
        Image plate = AddImage(root.transform, "Plate", 0, 0, 140, 140, MenuPalette.Ink700);
        GameObject mask = NewRect(root.transform, "Mask");
        Place((RectTransform)mask.transform, 0, 0, 140, 140);
        mask.AddComponent<RectMask2D>();
        Image portrait = AddImage(mask.transform, "Portrait", 0, 0, 280, 540, Color.white);
        portrait.raycastTarget = false;
        Image padlock = AddImage(root.transform, "Lock", 94, 94, 34, 34, Color.white, lockSprite);
        padlock.raycastTarget = false;
        padlock.gameObject.SetActive(false);
        Image edge = AddFrame(root.transform, "Edge", 0, 0, 140, 140, 4f, MenuPalette.Gold400);
        SetUpChoice(root, plate, edge, focus, portrait, MenuPalette.Sky300, MenuPalette.Ink500, 1f);
        return root;
    }

    private static ChoiceButton SetUpChoice(GameObject root, Image plate, Image edge, Image focus, Image picture, Color pressed, Color locked, float alpha)
    {
        focus.enabled = edge.enabled = false;
        var button = root.AddComponent<ChoiceButton>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = plate;
        Set(button, "plate", plate);
        Set(button, "edge", edge);
        Set(button, "focusFrame", focus);
        Set(button, "picture", picture);
        Set(button, "pressedPlate", pressed);
        Set(button, "lockedPlate", locked);
        Set(button, "plateAlpha", alpha);
        return button;
    }

    private static GameObject CreateAbilityCard(string name, bool isChoice)
    {
        GameObject root = NewRect(null, name);
        Place((RectTransform)root.transform, 0, 0, 720, 156);
        Image focus = isChoice ? AddFrame(root.transform, "Focus", -7, -7, 734, 170, 3f, MenuPalette.Marble100) : null;
        Image plate = AddImage(root.transform, "Plate", 0, 0, 720, 156, WithAlpha(MenuPalette.Ink700, 0.96f));

        GameObject icon = NewRect(root.transform, "Icon");
        Place((RectTransform)icon.transform, 30, 36, 84, 84);
        var iconGroup = icon.AddComponent<CanvasGroup>();
        AddImage(icon.transform, "Back", 0, 0, 84, 84, MenuPalette.Ink900).raycastTarget = false;
        Image art = AddImage(icon.transform, "Art", 4, 4, 76, 76, Color.white);
        art.raycastTarget = false;
        Image padlock = AddImage(icon.transform, "Lock", 17, 17, 50, 50, Color.white, lockSprite);
        padlock.raycastTarget = false;
        padlock.gameObject.SetActive(false);
        AddFrame(icon.transform, "Line", 0, 0, 84, 84, 2f, MenuPalette.Marble100);

        TextMeshProUGUI title = AddText(root.transform, "Name", "Ability", exo, 26, 142, 20, 390, 34, TextAlignmentOptions.TopLeft, 3f);
        var card = root.AddComponent<AbilityCard>();
        Set(card, "icon", art);
        Set(card, "lockIcon", padlock.gameObject);
        Set(card, "iconGroup", iconGroup);
        Set(card, "nameText", title);

        if (isChoice)
        {
            var labels = new Object[3];
            var values = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                TextMeshProUGUI label = AddText(root.transform, "StatLabel_" + (i + 1), "STAT", chakra, 18, 142 + 180 * i, 68, 170, 23, TextAlignmentOptions.Left);
                label.color = MenuPalette.Marble300;
                labels[i] = label;
                values[i] = AddText(root.transform, "StatValue_" + (i + 1), "0", chakra, 28, 142 + 180 * i, 92, 170, 31, TextAlignmentOptions.Left, 3f);
            }

            Image edge = AddFrame(root.transform, "Edge", 0, 0, 720, 156, 4f, MenuPalette.Gold400);
            ChoiceButton button = SetUpChoice(root, plate, edge, focus, null, MenuPalette.Ink500, WithAlpha(MenuPalette.Ink900, 0.8f), 0.96f);
            Set(card, "statLabels", labels);
            Set(card, "statValues", values);
            Set(card, "button", button);
        }
        else
        {
            TextMeshProUGUI description = AddText(root.transform, "Description", "Description", chakra, 20, 142, 60, 548, 80, TextAlignmentOptions.TopLeft);
            description.color = MenuPalette.Marble300;
            description.textWrappingMode = TextWrappingModes.Normal;
            Image cap = AddImage(root.transform, "Key", 540, 18, 150, 36, MenuPalette.Ink900);
            TextMeshProUGUI key = AddText(cap.transform, "Label", "Key", chakra, 18, 6, 0, 138, 36, TextAlignmentOptions.Center);
            key.enableAutoSizing = true;
            key.fontSizeMin = 12;
            key.fontSizeMax = 18;
            Set(card, "description", description);
            Set(card, "keyText", key);
        }

        return root;
    }

    #endregion
}
