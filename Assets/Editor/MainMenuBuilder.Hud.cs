using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD and crosshair. Built straight into the HUD object of UI.prefab: LIVE_SCENE points at its health, XP and
/// cooldown objects, so those are kept and only moved into the new layout.
/// </summary>
public static partial class MainMenuBuilder
{
    private static readonly Vector2 TopRight = new(1, 1), TopCenter = new(0.5f, 1);
    private static Sprite square, ring80, ring120;

    private static readonly string[] KeptHudObjects =
    {
        "HeroName", "HealthBarFade", "HealthBarForground", "XpBarForground", "LevelPointUI",
        "MainAttack_Cooldown", "SecondaryAttack_Cooldown", "UltimateAttack_Cooldown",
        "main_cooldown_text", "secondary_cooldown_text", "ultimate_cooldown_text",
        "CursorOnCenter", "InteractionIndicator",
    };

    private static void BuildHud(GameObject ui, HeroCatalog catalog)
    {
        square = LoadSprite("Hud/Square");
        ring80 = LoadSprite("Hud/Ring_80");
        ring120 = LoadSprite("Hud/Ring_120");

        // Lift the kept objects out, empty the panel, build again.
        var hud = (RectTransform)FindIn(ui, "HUD");
        Transform store = NewRect(hud.parent, "Store").transform;
        var kept = new Dictionary<string, RectTransform>();
        foreach (string name in KeptHudObjects)
        {
            var part = (RectTransform)FindIn(ui, name);
            part.SetParent(store, false);
            part.localRotation = Quaternion.identity;
            kept[name] = part;
        }

        foreach (RectTransform part in kept.Values)
            foreach (Transform child in part.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        foreach (Transform child in hud.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        foreach (MonoBehaviour old in hud.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(old);
        hud.anchorMin = Vector2.zero;
        hud.anchorMax = Vector2.one;
        hud.offsetMin = hud.offsetMax = Vector2.zero;
        hud.localScale = Vector3.one;

        Transform fit = AddFit(hud);
        var screen = hud.gameObject.AddComponent<HudScreen>();
        Set(screen, "catalog", catalog);

        CreateHurtEdges(fit, screen);
        RectTransform vitals = CreateVitals(fit, screen, kept, catalog);
        RectTransform abilities = CreateAbilityBar(fit, screen, kept);
        RectTransform objective = CreateObjective(fit, screen);
        RectTransform boss = CreateBossBar(fit, screen);
        RectTransform prompt = CreatePrompt(fit, kept["InteractionIndicator"]);
        CreateCrosshair(fit, screen, kept["CursorOnCenter"], prompt.gameObject);
        Set(screen, "scaledGroups", new Object[] { vitals, abilities, objective, boss });

        // GameManager writes the hero's name here when a run starts. The new HUD does not show it.
        kept["HeroName"].SetParent(fit, false);
        kept["HeroName"].GetComponent<TextMeshProUGUI>().enabled = false;

        foreach (Graphic graphic in hud.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        if (store.childCount > 0) throw new System.InvalidOperationException(store.GetChild(0).name + " has no place in the HUD");
        Object.DestroyImmediate(store.gameObject);
    }

    private static Transform FindIn(GameObject ui, string name) => ui.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    private static RectTransform Group(Transform parent, string name, float x, float y, float width, float height, Vector2 anchor)
    {
        var rect = (RectTransform)NewRect(parent, name).transform;
        Place(rect, x, y, width, height);
        Anchor(rect, anchor);
        return rect;
    }

    /// <summary>Moves a kept object to its new place and gives its image the new look.</summary>
    private static Image Reuse(RectTransform part, Transform parent, float x, float y, float width, float height, Color color)
    {
        part.SetParent(parent, false);
        part.gameObject.SetActive(true);
        Place(part, x, y, width, height);
        var image = part.GetComponent<Image>();
        image.enabled = true;
        image.material = null;
        MakeBar(image, color);
        return image;
    }

    private static void MakeBar(Image image, Color color)
    {
        image.sprite = square; // a filled image needs a sprite
        image.color = color;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = 0;
        image.preserveAspect = false;
    }

    private static TextMeshProUGUI Reuse(RectTransform part, Transform parent, float size, float x, float y, float width, float height, TextAlignmentOptions align)
    {
        part.SetParent(parent, false);
        part.gameObject.SetActive(true);
        Place(part, x, y, width, height);
        var text = part.GetComponent<TextMeshProUGUI>();
        text.enabled = true;
        text.font = chakra;
        text.fontSharedMaterial = chakra.material;
        text.fontStyle = FontStyles.Normal;
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.characterSpacing = 0f;
        text.margin = Vector4.zero;
        text.alignment = align;
        text.color = MenuPalette.Marble100;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.text = "";
        return text;
    }

    private static void CreateHurtEdges(Transform fit, HudScreen screen)
    {
        GameObject edges = Stretch(fit, "HurtEdges");
        var group = edges.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        for (int i = 0; i < 4; i++)
        {
            var rect = (RectTransform)Stretch(edges.transform, "Edge_" + (i + 1)).transform;
            bool vertical = i < 2;
            float side = i % 2;
            rect.anchorMin = vertical ? new Vector2(side, 0) : new Vector2(0, side);
            rect.anchorMax = vertical ? new Vector2(side, 1) : new Vector2(1, side);
            rect.pivot = vertical ? new Vector2(side, 0.5f) : new Vector2(0.5f, side);
            rect.sizeDelta = vertical ? new Vector2(14, 0) : new Vector2(0, 14);
            rect.gameObject.AddComponent<Image>().color = MenuPalette.Blood;
        }

        Set(screen, "hurtEdges", group);
    }

    private static RectTransform CreateVitals(Transform fit, HudScreen screen, Dictionary<string, RectTransform> kept, HeroCatalog catalog)
    {
        RectTransform group = Group(fit, "Vitals", 96, 896, 380, 112, BottomLeft);

        Image mask = AddImage(group, "Portrait", 0, 40, 56, 72, MenuPalette.Ink500, LoadSprite("Hud/Portrait_Mask"));
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Image hero = AddImage(mask.transform, "Hero", -21.7f, 8.4f, 112.9f, 231f, WithAlpha(Color.white, 0.85f), catalog.heroes[0].portrait);
        AddImage(group, "Portrait_Line", 0, 40, 56, 72, MenuPalette.Marble100, LoadSprite("Hud/Portrait_Line"));

        AddImage(group, "Panel", 64, 48, 316, 64, WithAlpha(MenuPalette.Ink900, 0.65f));
        TextMeshProUGUI level = Reuse(kept["LevelPointUI"], group, 20, 76, 50, 78, 26, TextAlignmentOptions.Left);
        AddImage(group, "XpTrack", 156, 58, 212, 10, WithAlpha(MenuPalette.Ink900, 0.75f));
        Reuse(kept["XpBarForground"], group, 156, 58, 212, 10, MenuPalette.Xp).fillAmount = 0f;
        AddImage(group, "HealthTrack", 66, 78, 312, 32, WithAlpha(MenuPalette.Ink900, 0.85f));
        Reuse(kept["HealthBarFade"], group, 66, 78, 312, 32, MenuPalette.LostHealth);
        Image health = Reuse(kept["HealthBarForground"], group, 66, 78, 312, 32, MenuPalette.Blood);
        Image edge = AddImage(group, "HealthEdge", 66, 78, 312, 3, MenuPalette.BloodLight);
        TextMeshProUGUI value = AddText(group, "HealthText", "120 / 120", chakra, 22, 66, 79, 312, 32, TextAlignmentOptions.Center);

        Color line = WithAlpha(MenuPalette.Marble100, 0.55f);
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 == 1, bottom = i > 1;
            float x = right ? 383 : 61, y = bottom ? 115 : 45;
            AddImage(group, "Corner_" + (i + 1), right ? x - 12 : x, bottom ? y - 2 : y, 12, 2, line);
            AddImage(group, "CornerSide_" + (i + 1), right ? x - 2 : x, bottom ? y - 12 : y + 2, 2, 10, line);
        }

        Image notice = AddImage(group, "SkillPointNotice", 64, 0, 316, 30, MenuPalette.Gold400);
        TextMeshProUGUI noticeText = DarkLabel(AddText(notice.transform, "Text", "+1 SKILL POINT", chakra, 18, 0, 0, 316, 30, TextAlignmentOptions.Center), MenuPalette.Ink900);
        notice.gameObject.SetActive(false);

        Set(screen, "portrait", hero);
        Set(screen, "healthFill", health);
        Set(screen, "healthEdge", edge.rectTransform);
        Set(screen, "healthText", value);
        Set(screen, "levelText", level);
        Set(screen, "notice", notice.gameObject);
        Set(screen, "noticeText", noticeText);
        return group;
    }

    private static RectTransform CreateAbilityBar(Transform fit, HudScreen screen, Dictionary<string, RectTransform> kept)
    {
        RectTransform group = Group(fit, "Abilities", 1448, 820, 376, 188, BottomRight);
        Image sprint = AddImage(group, "SprintIcon", 5, 112, 46, 46, MenuPalette.Marble100, LoadSprite("Hud/Sprint"));
        Image plate = AddKeyPlate(group, "SprintKey", 28, 175, 56, "Shift", out TextMeshProUGUI key);
        Set(screen, "sprintIcon", sprint);
        Set(screen, "sprintPlate", plate);
        Set(screen, "sprintKey", key);

        Set(screen, "mainSlot", CreateSlot(group, "Slot_Main", GameKey.MainAttack, 72, 46, 80, "M1", kept["MainAttack_Cooldown"], kept["main_cooldown_text"]));
        Set(screen, "secondarySlot", CreateSlot(group, "Slot_Secondary", GameKey.SecondaryAttack, 164, 46, 80, "M2", kept["SecondaryAttack_Cooldown"], kept["secondary_cooldown_text"]));
        Set(screen, "ultimateSlot", CreateSlot(group, "Slot_Ultimate", GameKey.UltimateAttack, 256, 0, 120, "R", kept["UltimateAttack_Cooldown"], kept["ultimate_cooldown_text"]));
        return group;
    }

    /// <summary>Plate and label share their centre, so a long key name grows to both sides.</summary>
    private static Image AddKeyPlate(Transform parent, string name, float centerX, float centerY, float width, string text, out TextMeshProUGUI label)
    {
        Image plate = AddImage(parent, name, centerX - width / 2, centerY - 13, width, 26, WithAlpha(MenuPalette.Ink900, 0.75f));
        plate.rectTransform.pivot = Center;
        plate.rectTransform.anchoredPosition = new Vector2(centerX, -centerY);
        label = AddText(plate.transform, "Label", text, chakra, 20, 0, 0, width, 26, TextAlignmentOptions.Center);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return plate;
    }

    private static AbilitySlot CreateSlot(Transform parent, string name, GameKey key, float x, float y, float size, string keyText,
        RectTransform cooldown, RectTransform cooldownText)
    {
        bool isUltimate = size > 100;
        float top = isUltimate ? 38 : 32, inset = isUltimate ? 11 : 8, line = isUltimate ? 7 : 5, inner = size - 2 * inset;
        GameObject root = NewRect(parent, name);
        Place((RectTransform)root.transform, x, y, size, isUltimate ? 188 : 142);

        var tile = (RectTransform)NewRect(root.transform, "Tile").transform;
        Place(tile, 0, top, size, size);
        tile.pivot = Center;
        tile.anchoredPosition = new Vector2(size / 2, -top - size / 2);
        Image outer = AddImage(tile, "Fill", 4, 4, size - 8, size - 8, WithAlpha(MenuPalette.Ink500, 0.7f));
        AddFrame(tile, "Outline", -2, -2, size + 4, size + 4, 2f, MenuPalette.Ink900);
        Image frameImage = AddImage(tile, "Frame", 0, 0, size, size, MenuPalette.Marble100, isUltimate ? ring120 : ring80);
        Image charge = AddImage(tile, "Charge", 0, 0, size, size, MenuPalette.Marble300, isUltimate ? ring120 : ring80);
        charge.type = Image.Type.Filled;
        charge.fillMethod = Image.FillMethod.Radial360;
        charge.fillOrigin = (int)Image.Origin360.Top;
        charge.fillClockwise = true;
        charge.enabled = false;
        AddFrame(tile, "InnerOutline", line, line, size - 2 * line, size - 2 * line, 1f, WithAlpha(MenuPalette.Ink900, 0.7f));
        Image innerFill = AddImage(tile, "Inner", inset, inset, inner, inner, WithAlpha(MenuPalette.Ink900, 0.95f));
        Image art = AddImage(tile, "Art", inset, inset, inner, inner, Color.white);
        Image tint = AddImage(tile, "Press", inset, inset, inner, inner, WithAlpha(MenuPalette.Sky300, 0.45f));
        tint.enabled = false;
        Image innerLine = AddFrame(tile, "InnerLine", inset, inset, inner, inner, 2f, WithAlpha(MenuPalette.Marble100, 0.18f));

        Image keyPlate = AddKeyPlate(root.transform, "Key", size / 2, top + size + 17, isUltimate ? 32 : 40, keyText, out TextMeshProUGUI label);
        Image timer = isUltimate
            ? AddImage(root.transform, "Timer", 30, 0, 60, 34, WithAlpha(MenuPalette.Ink900, 0.88f))
            : AddImage(root.transform, "Timer", 16, 0, 48, 28, WithAlpha(MenuPalette.Ink900, 0.88f));

        // HUDManager counts down in these two. The image only holds the number, the text is shown.
        cooldown.SetParent(root.transform, false);
        Place(cooldown, 0, top, size, size);
        var source = cooldown.GetComponent<Image>();
        source.enabled = false;
        source.type = Image.Type.Filled;
        source.fillAmount = 0f;
        TextMeshProUGUI seconds = Reuse(cooldownText, timer.transform, isUltimate ? 30 : 24, 0, 0, isUltimate ? 60 : 48, isUltimate ? 34 : 28, TextAlignmentOptions.Center);
        timer.gameObject.SetActive(false);

        var slot = root.AddComponent<AbilitySlot>();
        var so = new SerializedObject(slot);
        so.FindProperty("key").intValue = (int)key;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(slot, "outerFill", outer);
        Set(slot, "frame", frameImage);
        Set(slot, "chargeLine", charge);
        Set(slot, "innerFill", innerFill);
        Set(slot, "art", art);
        Set(slot, "pressTint", tint);
        Set(slot, "innerLine", innerLine);
        Set(slot, "keyPlate", keyPlate);
        Set(slot, "keyText", label);
        Set(slot, "timerPlate", timer.gameObject);
        Set(slot, "cooldownSource", source);
        Set(slot, "cooldownText", seconds);
        return slot;
    }

    private static RectTransform CreateObjective(Transform fit, HudScreen screen)
    {
        RectTransform group = Group(fit, "Objective", 1504, 72, 320, 82, TopRight);
        AddImage(group, "Placard", 0, 0, 320, 40, MenuPalette.Marble100);
        TextMeshProUGUI place = DarkLabel(AddText(group, "Location", "MUSEUM", exo, 22, 14, 5, 180, 30, TextAlignmentOptions.Left), MenuPalette.Ink900);
        Sprite arch = LoadSprite("Hud/Exhibit");
        var exhibits = new Object[4];
        for (int i = 0; i < 4; i++) exhibits[i] = AddImage(group, "Exhibit_" + (i + 1), 209 + 26 * i, 9, 19, 22, MenuPalette.Marble300, arch);

        Image strip = AddImage(group, "Strip", 0, 40, 320, 42, MenuPalette.Ink900);
        AddFrame(strip.transform, "Box", 14, 12, 18, 18, 2f, MenuPalette.Marble100);
        Image mark = AddImage(strip.transform, "Tick", 14, 12, 18, 18, MenuPalette.Marble100, tick);
        mark.gameObject.SetActive(false);
        TextMeshProUGUI text = AddText(strip.transform, "Text", "", chakra, 18, 42, 9, 200, 24, TextAlignmentOptions.Left);
        TextMeshProUGUI count = AddText(strip.transform, "Count", "", chakra, 18, 226, 9, 80, 24, TextAlignmentOptions.Right);

        var label = group.gameObject.AddComponent<ObjectiveLabel>();
        Set(label, "locationText", place);
        Set(label, "exhibits", exhibits);
        Set(label, "strip", strip.gameObject);
        Set(label, "tick", mark.gameObject);
        Set(label, "objectiveText", text);
        Set(label, "countText", count);
        Set(screen, "objective", label);
        return group;
    }

    private static RectTransform CreateBossBar(Transform fit, HudScreen screen)
    {
        RectTransform group = Group(fit, "BossHealth", 640, 64, 640, 54, TopCenter);
        var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        TextMeshProUGUI name = AddText(group, "BossName", "GOBLIN KING", exo, 22, 0, 0, 640, 28, TextAlignmentOptions.Center);
        AddImage(group, "Track", 0, 32, 640, 22, MenuPalette.Ink900);
        Image trail = AddImage(group, "Trail", 4, 36, 632, 14, Color.white);
        MakeBar(trail, MenuPalette.Marble300);
        Image fill = AddImage(group, "Fill", 4, 36, 632, 14, Color.white);
        MakeBar(fill, MenuPalette.Blood);

        var bar = group.gameObject.AddComponent<BossHealthBar>();
        Set(bar, "bar", canvasGroup);
        Set(bar, "nameText", name);
        Set(bar, "fill", fill);
        Set(bar, "trail", trail);
        Set(screen, "bossBar", bar);
        return group;
    }

    private static RectTransform CreatePrompt(Transform fit, RectTransform prompt)
    {
        foreach (MonoBehaviour old in prompt.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(old);
        prompt.SetParent(fit, false);
        Place(prompt, 880, 612, 160, 48);
        prompt.anchorMin = prompt.anchorMax = Center;
        prompt.pivot = Vector2.zero; // up and to the right of the crosshair; a longer name grows to the right
        prompt.anchoredPosition = new Vector2(34, 30);
        prompt.localScale = new Vector3(0.85f, 0.85f, 1f);
        prompt.gameObject.AddComponent<Image>().color = WithAlpha(MenuPalette.Ink900, 0.88f);
        Image cap = AddImage(prompt, "Key", 8, 8, 32, 32, MenuPalette.Marble100);
        TextMeshProUGUI key = DarkLabel(AddText(cap.transform, "Label", "E", chakra, 22, 0, 0, 32, 32, TextAlignmentOptions.Center), MenuPalette.Ink900);
        key.rectTransform.anchorMin = Vector2.zero;
        key.rectTransform.anchorMax = Vector2.one;
        key.rectTransform.offsetMin = key.rectTransform.offsetMax = Vector2.zero;
        TextMeshProUGUI label = AddText(prompt, "Name", "Interact", chakra, 22, 52, 9, 92, 30, TextAlignmentOptions.Left);

        var behaviour = prompt.gameObject.AddComponent<InteractionPrompt>();
        Set(behaviour, "keyText", key);
        Set(behaviour, "keyPlate", cap.rectTransform);
        Set(behaviour, "label", label);
        prompt.gameObject.SetActive(false);
        return prompt;
    }

    #region Crosshair

    private static void CreateCrosshair(Transform fit, HudScreen screen, RectTransform root, GameObject prompt)
    {
        foreach (MonoBehaviour old in root.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(old);
        root.SetParent(fit, false);
        root.gameObject.SetActive(true);
        root.anchorMin = root.anchorMax = root.pivot = Center;
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(80, 80);
        root.localScale = new Vector3(HudScreen.BaseScale, HudScreen.BaseScale, 1f);
        var all = root.GetComponent<CanvasGroup>();
        if (all == null) all = root.gameObject.AddComponent<CanvasGroup>();

        var coloured = new List<Object>();
        RectTransform ticks = Part(root, "Ticks", 0, 0, 80, 80);
        ticks.gameObject.AddComponent<CanvasGroup>();
        var tickParts = new Object[4];
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        for (int i = 0; i < 4; i++)
        {
            bool upright = i < 2;
            RectTransform part = Part(ticks, "Tick_" + (i + 1), directions[i].x * 13, directions[i].y * 13, 0, 0);
            coloured.Add(Bar(part, upright ? 3 : 10, upright ? 10 : 3));
            tickParts[i] = part;
        }

        // Corners of a square, for things to interact with. Shades first, so that they never cover a line.
        RectTransform corners = Part(root, "Corners", 0, 0, 80, 80);
        corners.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? 1 : -1, grow = layer == 0 ? 3 : 0;
                Color color = layer == 0 ? MenuPalette.Ink900 : MenuPalette.Marble100;
                Block(corners, "Corner", sx * 12, sy * 15, 9 + grow, 3 + grow, color);
                Block(corners, "Corner", sx * 15, sy * 12, 3 + grow, 9 + grow, color);
            }

        RectTransform hit = Part(root, "HitMark", 0, 0, 80, 80);
        var hitGroup = hit.gameObject.AddComponent<CanvasGroup>();
        hitGroup.alpha = 0f;
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? 1 : -1;
            RectTransform part = Part(hit, "Hit_" + (i + 1), sx * 14, sy * 14, 0, 0);
            Bar(part, 11, 3);
            part.localRotation = Quaternion.Euler(0, 0, sx * sy * 45);
        }

        RectTransform dot = Part(root, "Dot", 0, 0, 0, 0);
        coloured.Add(Bar(dot, 4, 4));

        var crosshair = root.gameObject.AddComponent<Crosshair>();
        Set(crosshair, "all", all);
        Set(crosshair, "ticks", tickParts);
        Set(crosshair, "coloured", coloured.ToArray());
        Set(crosshair, "corners", corners.GetComponent<CanvasGroup>());
        Set(crosshair, "hitMark", hitGroup);
        Set(crosshair, "interactionPrompt", prompt);
        Set(screen, "crosshair", crosshair);
    }

    private static RectTransform Part(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = (RectTransform)NewRect(parent, name).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Center;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    /// <summary>A light line with a dark rim, so that it can be seen on any background.</summary>
    private static Image Bar(Transform parent, float width, float height)
    {
        Block(parent, "Shade", 0, 0, width + 3, height + 3, WithAlpha(MenuPalette.Ink900, 0.88f));
        return Block(parent, "Line", 0, 0, width, height, MenuPalette.Marble100);
    }

    private static Image Block(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Part(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    #endregion

    /// <summary>The small bars above the enemies get the colours of the HUD.</summary>
    private static void RestyleEnemyBars()
    {
        foreach (string path in new[] { "goblin/Enemy_Goblin_REDONE", "trasur/Trasur_Enemy_REDONE" })
        {
            string file = "Assets/ENEMIES/" + path + ".prefab";
            GameObject enemy = PrefabUtility.LoadPrefabContents(file);
            var parts = enemy.GetComponent<EnemyBase>();
            foreach (Image image in parts.healthBarRoot.GetComponentsInChildren<Image>(true))
            {
                image.color = image == parts.healthBarFill ? MenuPalette.Blood : image == parts.healthBarDelayedFill ? MenuPalette.Marble300 : MenuPalette.Ink900;
                if (image == parts.healthBarFill || image == parts.healthBarDelayedFill) image.sprite = square;
            }

            PrefabUtility.SaveAsPrefabAsset(enemy, file);
            PrefabUtility.UnloadPrefabContents(enemy);
        }
    }
}
