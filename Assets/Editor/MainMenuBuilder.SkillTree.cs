using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Skill tree screen, placed inside the SKILL_TREES object of UI.prefab.</summary>
public static partial class MainMenuBuilder
{
    // Centres of the nodes in the Figma frame, eight per ability.
    private static readonly Vector2[] NodeCentres =
    {
        new(130, 660), new(130, 530), new(130, 400), new(305, 660), new(305, 530), new(250, 400), new(250, 270), new(360, 400),
        new(560, 640), new(505, 465), new(610, 465), new(610, 290), new(760, 640), new(815, 465), new(710, 465), new(710, 290),
        new(1190, 660), new(1190, 530), new(1190, 400), new(1015, 660), new(1015, 530), new(1070, 400), new(1070, 270), new(960, 400),
    };

    private static readonly Vector2[] RootCentres = { new(250, 800), new(660, 800), new(1070, 800) };
    private static readonly int[] TallBranches = { -1, 0, 1, -1, 3, 4, 5, 4 }, WideBranches = { -1, 0, 0, 2, -1, 4, 4, 6 };

    #region Upgrades

    /// <summary>The texts belong to the effects in SkillTreeManager. An empty title means the game has no effect for it yet.</summary>
    private static void AddUpgrades(HeroCatalog catalog)
    {
        HeroCatalog.Hero harper = catalog.heroes[0], zaddy = catalog.heroes[1];
        harper.mainAttack.upgrades = Upgrades("BeamUpgrade", TallBranches,
            "Damage", "Damage", "+15%", "Increase the damage of the Main Attack by 15%",
            "Speed", "Projectile speed", "+20%", "Increase the projectile speed of the Main Attack by 20%",
            "Double", "Double damage", "20%", "Get an increased 20% chance of dealing double the damage with Main Attacks",
            "Cooldown", "Cooldown", "-10%", "Decrease the cooldown of the Main Attack by 10%",
            "Double", "Double damage", "35%", "Get an increased 35% chance of dealing double the damage with Main Attacks");
        harper.secondaries[0].upgrades = Upgrades("WideUpgrade", WideBranches,
            "Damage", "Damage", "+10%", "Increase the damage of the Expanding Beam by 10%",
            "Move", "Range", "+20%", "Increase the range of the Expanding Beam by 20%",
            "Area", "Surface area", "+15%", "Increase the surface area of the Expanding Beam by 15%",
            "", "", "", "",
            "Speed", "Projectile speed", "+10%", "Increase the projectile speed of the Expanding Beam by 10%",
            "Cooldown", "Cooldown", "-12%", "Decrease the cooldown of the Expanding Beam by 12%");
        harper.secondaries[1].upgrades = Upgrades("BombUpgrade", WideBranches,
            "Damage", "Damage", "+10%", "Increase the damage of the Light Bomb by 10%",
            "", "", "", "",
            "", "", "", "",
            "Duration", "Duration", "+20%", "Increase the duration of the Light Bomb by 20%",
            "Damage", "Damage", "+15%", "Increase the damage of the Light Bomb by 15%",
            "", "", "", "",
            "Cooldown", "Tick interval", "-8%", "Decrease the tick interval of the Light Bomb by 8%");
        harper.secondaries[2].upgrades = Upgrades("SaberUpgrade", WideBranches);
        harper.ultimate.upgrades = Upgrades("FlashUltUpgrade", TallBranches,
            "Damage", "Damage", "+10%", "Increase the damage of the Asteroid Destroyer by 10%",
            "Move", "Camera resistance", "-15%", "Decrease the camera resistance of the Asteroid Destroyer by 15%",
            "", "", "", "",
            "Speed", "Slow down", "-30%", "Decrease the slow down effect of the Asteroid Destroyer by 30%",
            "Cooldown", "Cooldown", "-18%", "Decrease the cooldown of the Asteroid Destroyer by 18%");

        zaddy.mainAttack.upgrades = Upgrades("StickUpgrade", TallBranches);
        zaddy.secondaries[0].upgrades = Upgrades("SmashGroundUpgrade", WideBranches,
            "Damage", "Damage", "+25%", "Increase the damage of the Power Smash by 25%",
            "Cooldown", "Cooldown", "-20%", "Decrease the cooldown of the Power Smash by 20%",
            "Area", "Radius", "+25%", "Increase the radius of the Power Smash by 25%",
            "Stun", "Stun time", "+30%", "Increase the stun time of the Power Smash by 30%");
        zaddy.secondaries[1].upgrades = Upgrades("SpinUpgrade", WideBranches,
            "Duration", "Duration", "+20%", "Increase the duration of the Judgement Call by 20%",
            "Speed", "Spin speed", "+15%", "Increase the spin speed of the Judgement Call by 15%",
            "Move", "Movement speed", "+100%", "Increase the movement speed during Judgement Call by 100%",
            "Heal", "Healing", "", "Regenerate health while Judgement Call is active");
        zaddy.secondaries[2].upgrades = Upgrades("DashUpgrade", WideBranches,
            "Damage", "Damage", "+30%", "Increase the damage of the Night-Dash by 30%",
            "Cooldown", "Cooldown", "-25%", "Decrease the cooldown of the Night-Dash by 25%",
            "Move", "Range", "+40%", "Increase the range of the Night-Dash by 40%",
            "Shield", "Immunity", "", "Take no damage while dashing");
        zaddy.ultimate.upgrades = Upgrades("StickUltUpgrade", TallBranches,
            "Duration", "Duration", "+50%", "Increase the duration of Access Denied by 50%",
            "Shield", "Deflect", "", "Deflect the damage dealt to the shield",
            "Cooldown", "Cooldown", "-30%", "Decrease the cooldown of Access Denied by 30%",
            "Speed", "Slow down", "-100%", "Remove the slow down effect of Access Denied");
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Four texts per upgrade: icon, title, value, description. What is missing up to eight is not ready yet.</summary>
    private static HeroCatalog.Upgrade[] Upgrades(string id, int[] needs, params string[] texts) => Enumerable.Range(0, 8).Select(i =>
    {
        bool isReady = texts.Length > 4 * i && texts[4 * i] != "";
        return new HeroCatalog.Upgrade
        {
            id = $"{id}_0{i + 1}",
            title = isReady ? texts[4 * i + 1] : "TBD",
            value = isReady ? texts[4 * i + 2] : "",
            description = isReady ? texts[4 * i + 3] : "",
            icon = LoadSprite("Upgrades/" + (isReady ? texts[4 * i] : "TBD")),
            needs = needs[i],
            isReady = isReady,
        };
    }).ToArray();

    #endregion

    private static GameObject CreateSkillNode()
    {
        GameObject root = NewRect(null, "SkillNode");
        Place((RectTransform)root.transform, 0, 0, 76, 76);
        Image focus = AddImage(root.transform, "Focus", -10, -10, 96, 96, MenuPalette.Marble100, LoadSprite("Hud/Diamond_Focus"));
        focus.enabled = false;
        Sprite thin = LoadSprite("Hud/Diamond_Line_2"), thick = LoadSprite("Hud/Diamond_Line_6");
        Image fill = AddImage(root.transform, "Fill", -1, -1, 78, 78, MenuPalette.Ink900, LoadSprite("Hud/Diamond"));
        Image line = AddImage(root.transform, "Line", -1, -1, 78, 78, MenuPalette.Marble100, thin);
        Image icon = AddImage(root.transform, "Icon", 20, 20, 36, 36, MenuPalette.Marble100);
        Image cost = AddImage(root.transform, "Cost", 54, -2, 24, 24, MenuPalette.Marble100);
        TextMeshProUGUI number = AddText(cost.transform, "Label", "1", chakra, 18, 0, 0, 24, 24, TextAlignmentOptions.Center);
        focus.raycastTarget = line.raycastTarget = icon.raycastTarget = cost.raycastTarget = false;

        var node = root.AddComponent<SkillNode>();
        node.transition = Selectable.Transition.None;
        node.targetGraphic = fill;
        Set(node, "fill", fill);
        Set(node, "line", line);
        Set(node, "focusFrame", focus);
        Set(node, "icon", icon);
        Set(node, "costPlate", cost);
        Set(node, "costText", number);
        Set(node, "thinLine", thin);
        Set(node, "thickLine", thick);
        Set(node, "lightText", chakra.material);
        Set(node, "darkText", DarkText(chakra));
        return root;
    }

    private static GameObject CreateSkillTree(HeroCatalog catalog, GameObject nodePrefab)
    {
        var jura = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Jura/Jura-Medium SDF.asset");
        GameObject root = Stretch(null, "SkillTreeScreen");
        Stretch(root.transform, "Base").AddComponent<Image>().color = MenuPalette.Ink900;
        AddBackdrop(root.transform, "Backdrop_Skills", Color.white);
        Image shade = Stretch(root.transform, "Shade").AddComponent<Image>();
        shade.color = WithAlpha(MenuPalette.Ink900, 0.7f); // 55% in the design; Unity blends in linear space
        shade.raycastTarget = false;

        Transform fit = AddFit(root.transform);
        Image hero = AddImage(fit, "HeroImage", 1254, 170, 600, 1227.5f, Color.white, catalog.heroes[0].portrait);
        hero.raycastTarget = false;
        Anchor(hero.rectTransform, BottomRight);
        AddText(fit, "Title", "SKILL TREE", jura, 64, 96, 60, 600, 72, TextAlignmentOptions.Left, 2f);

        RectTransform tree = (RectTransform)NewRect(fit, "Tree").transform;
        Place(tree, 0, 0, 1920, 1080);
        Anchor(tree, Center);

        // Lines first, then the things they join.
        Sprite line = LoadSprite("Hud/Line", 2);
        var branches = new Object[24];
        for (int i = 0; i < 24; i++)
        {
            int needs = (i / 8 == 1 ? WideBranches : TallBranches)[i % 8];
            Vector2 from = needs < 0 ? RootCentres[i / 8] : NodeCentres[i / 8 * 8 + needs], to = NodeCentres[i];
            Image branch = AddImage(tree, "Branch_" + (i + 1), 0, 0, 5, 5, MenuPalette.Marble700, line);
            branch.raycastTarget = false;
            RectTransform rect = branch.rectTransform;
            rect.pivot = Center;
            rect.anchoredPosition = new Vector2((from.x + to.x) / 2, -(from.y + to.y) / 2);
            rect.sizeDelta = new Vector2(Vector2.Distance(from, to), 5);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(from.y - to.y, to.x - from.x) * Mathf.Rad2Deg);
            branches[i] = branch;
        }

        var roots = new Object[3];
        var names = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            Vector2 c = RootCentres[i];
            Image back = AddImage(tree, "Root_" + (i + 1), c.x - 50, c.y - 50, 100, 100, MenuPalette.Ink900);
            Image art = AddImage(back.transform, "Art", 5, 5, 90, 90, Color.white);
            AddFrame(back.transform, "Line", 0, 0, 100, 100, 2f, MenuPalette.Marble100);
            back.raycastTarget = art.raycastTarget = false;
            roots[i] = art;
            names[i] = AddText(tree, "RootName_" + (i + 1), "ABILITY", exo, 22, c.x - 190, 866, 380, 32, TextAlignmentOptions.Center);
        }

        var nodes = new Object[24];
        for (int i = 0; i < 24; i++)
            nodes[i] = Add(nodePrefab, tree, "Node_" + (i / 8 + 1) + "_" + (i % 8 + 1), NodeCentres[i].x - 38, NodeCentres[i].y - 38, 76, 76).GetComponent<SkillNode>();

        Image band = AddImage(fit, "PointsBand", 1284, 76, 540, 60, MenuPalette.Gold400);
        band.raycastTarget = false;
        Anchor(band.rectTransform, TopRight);
        TextMeshProUGUI points = AddText(band.transform, "Points", "0  SKILL POINTS AVAILABLE", jura, 28, 0, 0, 540, 60, TextAlignmentOptions.Center, 3f);

        Image card = AddImage(fit, "Card", 1284, 76, 540, 200, MenuPalette.Ink900);
        card.raycastTarget = false;
        Anchor(card.rectTransform, TopRight);
        TextMeshProUGUI title = AddText(card.transform, "CardTitle", "Damage", exo, 28, 24, 18, 360, 36, TextAlignmentOptions.Left, 3f);
        TextMeshProUGUI value = AddText(card.transform, "CardValue", "+15%", chakra, 28, 384, 18, 132, 36, TextAlignmentOptions.Right, 3f);
        value.color = MenuPalette.Good;
        TextMeshProUGUI description = AddText(card.transform, "CardDescription", "", chakra, 22, 24, 66, 492, 84, TextAlignmentOptions.TopLeft);
        description.color = MenuPalette.Marble300;
        description.textWrappingMode = TextWrappingModes.Normal;
        TextMeshProUGUI costLabel = AddText(card.transform, "CostLabel", "Cost", chakra, 18, 24, 160, 56, 24, TextAlignmentOptions.Left);
        costLabel.color = MenuPalette.Marble500;
        TextMeshProUGUI cost = AddText(card.transform, "CardCost", "1", chakra, 18, 82, 160, 60, 24, TextAlignmentOptions.Left);
        TextMeshProUGUI left = AddText(card.transform, "CardPoints", "", chakra, 18, 316, 160, 200, 24, TextAlignmentOptions.Right); // the card covers the band
        card.gameObject.SetActive(false);

        MenuButton back2 = AddButton(fit, "Btn_Back", "BACK", 96, 944, BottomLeft);

        var screen = root.AddComponent<SkillTreeScreen>();
        Set(screen, "catalog", catalog);
        Set(screen, "heroImage", hero);
        Set(screen, "roots", roots);
        Set(screen, "rootNames", names);
        Set(screen, "nodes", nodes);
        Set(screen, "branches", branches);
        Set(screen, "pointsBand", band);
        Set(screen, "pointsText", points);
        Set(screen, "lightPoints", jura.material);
        Set(screen, "darkPoints", DarkText(jura));
        Set(screen, "backButton", back2);
        Set(screen, "card", card.gameObject);
        Set(screen, "cardTitle", title);
        Set(screen, "cardValue", value);
        Set(screen, "cardDescription", description);
        Set(screen, "cardCostLabel", costLabel.gameObject);
        Set(screen, "cardCost", cost);
        Set(screen, "cardPoints", left);
        return root;
    }

    /// <summary>AbilitySelectionManager stays on SKILL_TREES: it holds the chosen ability of the run.</summary>
    private static void PlaceSkillTree(GameObject ui, GameObject prefab)
    {
        var panel = (RectTransform)FindIn(ui, "SKILL_TREES");
        foreach (Transform child in panel.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.localScale = Vector3.one;
        PrefabUtility.InstantiatePrefab(prefab, panel);
    }
}
