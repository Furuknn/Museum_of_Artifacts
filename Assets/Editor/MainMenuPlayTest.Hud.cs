using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>The HUD with its crosshair and the skill tree, each checked against the running game.</summary>
public static partial class MainMenuPlayTest
{
    private static IEnumerator TestHud()
    {
        SeeWorld();
        yield return 30;
        HudScreen hud = Screen<HudScreen>();
        PlayerHealthManager health = PlayerHealthManager.Instance;
        Crosshair crosshair = Screen<Crosshair>();
        ObjectiveLabel objective = Screen<ObjectiveLabel>();
        AbilitySlot main = Slot("Main"), secondary = Slot("Secondary"), ultimate = Slot("Ultimate");

        Check(hud != null && Text("HealthText") == "120 / 120" && Text("LevelPointUI") == "Lv: 0", "HUD shows Harper's health and level: " + Text("HealthText"));
        Check(Part(main, "Tile/Art").sprite == AbilityOf(1, null).icon && Part(secondary, "Tile/Art").sprite == AbilityOf(1, "LightBomb").icon, "HUD shows the abilities of this run");
        Check(main.KeyLabel == "M1" && secondary.KeyLabel == "M2" && ultimate.KeyLabel == "R" && LabelIn("SprintKey") == "Shift", "key labels");
        Check(Text("Location") == "MUSEUM" && objective.Objective == "Answer the phone" && objective.ExhibitsDone == 0, "first objective: " + objective.Objective);
        Shot("hud_default");

        // Settings
        GameSettings.SetKey(GameKey.MainAttack, "<Keyboard>/f");
        GameSettings.SetKey(GameKey.Sprint, "<Keyboard>/leftCtrl");
        Check(main.KeyLabel == "F" && LabelIn("SprintKey") == "Ctrl", "key labels follow rebinding");
        GameSettings.SetKey(GameKey.MainAttack, "<Mouse>/leftButton");
        GameSettings.SetKey(GameKey.Sprint, "<Keyboard>/leftShift");
        Check(main.KeyLabel == "M1", "and back");
        var vitals = (RectTransform)GameObject.Find("Vitals").transform;
        Check(Mathf.Approximately(vitals.localScale.x, HudScreen.GroupScale), "the HUD has its fixed size");
        GameSettings.Set(SettingId.Crosshair, 0);
        Check(!crosshair.IsOn, "crosshair off");
        GameSettings.Set(SettingId.Crosshair, 1);
        Check(crosshair.IsOn, "crosshair on");

        // Sprint key
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
        yield return 4;
        Check(GameObject.Find("SprintKey").GetComponent<Image>().color == MenuPalette.Sky300, "sprint lights while Shift is held");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return 4;

        // Health, XP and level
        health.ModifyHealth(-48);
        yield return 2;
        Check(Text("HealthText") == "72 / 120" && GameObject.Find("HurtEdges").GetComponent<CanvasGroup>().alpha > 0.5f, "damage: number and red edges");
        yield return Seconds(0.2f);
        Shot("hud_hurt");
        yield return Seconds(0.6f);
        Check(Mathf.Abs(GameObject.Find("HealthBarForground").GetComponent<Image>().fillAmount - 0.6f) < 0.01f && GameObject.Find("HurtEdges").GetComponent<CanvasGroup>().alpha == 0f, "damage: bar at 60%, edges gone");
        int points = SkillTreeManager.Instance.skillPoints;
        for (int i = 0; i < 1000 && PlayerXpManagement.Instance.GetLevelPoint() == 0; i++) PlayerXpManagement.Instance.ModifyXp(10);
        yield return 3;
        Check(Text("LevelPointUI") == "Lv: 1" && SkillTreeManager.Instance.skillPoints == points + 1 && GameObject.Find("SkillPointNotice") != null, "level up: level, skill point and notice");
        PlayerXpManagement.Instance.ModifyXp(30);
        yield return Seconds(0.5f);
        Check(GameObject.Find("XpBarForground").GetComponent<Image>().fillAmount > 0f, "XP bar fills");
        Shot("hud_level_up");
        yield return Seconds(3f);
        Check(GameObject.Find("SkillPointNotice") == null, "the notice goes away");

        // Abilities, with the real keys
        int kicks = 0;
        main.Fired += () => kicks++;
        yield return Hold(true);
        yield return 1;
        float distance = crosshair.TickDistance;
        Check(Part(main, "Tile/Press").enabled && kicks == 1 && distance > 14f, $"main attack: slot lights and crosshair opens ({kicks} shots, {distance})");
        Shot("hud_main_attack");
        yield return Hold(false);
        yield return Seconds(0.5f);
        Check(!Part(main, "Tile/Press").enabled && !main.IsCooling, "main attack: back to ready without a timer");

        yield return ClickButton(MouseButton.Right);
        yield return Seconds(0.7f);
        Image charge = Part(secondary, "Tile/Charge");
        Check(secondary.IsCooling && charge.enabled && Text("secondary_cooldown_text") != "", "Light Bomb cools down: " + (secondary.IsCooling ? Text("secondary_cooldown_text") : "no"));
        float before = charge.fillAmount;
        yield return Seconds(0.5f);
        Check(charge.fillAmount > before && charge.color != MenuPalette.Gold400, "the line grows, and it is not gold");
        HUDManager.hudManager.StartCooldown(2.4f, 2);
        yield return Seconds(1.2f);
        Check(ultimate.IsCooling && Text("ultimate_cooldown_text") == "2" && Part(ultimate, "Tile/Frame").color == MenuPalette.Ink500 && Part(ultimate, "Tile/Art").color.a > 0.3f, "ultimate cools down, symbol still visible");
        Shot("hud_cooldowns");
        for (int i = 0; i < 400 && ultimate.IsCooling; i++) yield return 1;
        yield return 3;
        Transform tile = ultimate.transform.Find("Tile");
        Check(tile.localScale.x == 1f && Part(ultimate, "Tile/Frame").color == MenuPalette.Gold400 && !ultimate.IsCooling, "ultimate full again: gold, without a shake");
        Shot("hud_ultimate_ready");
        yield return Seconds(1f);
        Check(tile.localScale.x == 1f && tile.localRotation == Quaternion.identity, "the slot stays still");

        // Crosshair on an enemy
        CinemachineBrain brain = Object.FindFirstObjectByType<CinemachineBrain>();
        brain.enabled = false;
        Transform cam = Camera.main.transform;
        yield return 2;
        Check(crosshair.Current == Crosshair.Aim.Nothing, "crosshair: nothing in sight, " + crosshair.Current);
        var goblin = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ENEMIES/goblin/Enemy_Goblin_REDONE.prefab"), cam.position + new Vector3(0, 300, 0), Quaternion.identity);
        var enemy = goblin.GetComponent<EnemyBase>();
        goblin.GetComponent<NavMeshAgent>().enabled = false;
        yield return 2;
        enemy.enabled = false;
        (Vector3 camPosition, Quaternion camRotation) = (cam.position, cam.rotation);
        cam.position = goblin.transform.position + new Vector3(0, 1.3f, -5f);
        cam.rotation = Quaternion.LookRotation(goblin.GetComponentInChildren<Collider>().bounds.center - cam.position);
        goblin.transform.rotation = Quaternion.Euler(0, 180, 0);
        Physics.SyncTransforms();
        yield return Seconds(0.3f);
        Image tick1 = crosshair.transform.Find("Ticks/Tick_1/Line").GetComponent<Image>();
        Check(crosshair.Current == Crosshair.Aim.Enemy && tick1.color.r > 0.8f && tick1.color.g < 0.4f && crosshair.TickDistance < 12f, "crosshair: red and closed on an enemy");
        Shot("crosshair_enemy");
        enemy.TakeDamage(enemy.maxHealth * 0.4f);
        yield return 2;
        Check(crosshair.ShowsHit && crosshair.transform.Find("HitMark").GetComponent<CanvasGroup>().alpha > 0f, "crosshair: a hit shows the cross");
        Shot("crosshair_hit");
        yield return Seconds(0.4f);
        Check(!crosshair.ShowsHit, "crosshair: the cross goes away");
        Object.Destroy(goblin);
        (cam.position, cam.rotation) = (camPosition, camRotation);
        yield return 3;
        Check(crosshair.Current != Crosshair.Aim.Enemy, "crosshair: back to normal without the enemy");

        // Interaction: the phone, then the tree. The game itself decides what is in reach.
        MuseumEventManager museum = MuseumEventManager.Instance;
        yield return StandInFrontOf(museum);
        Check(crosshair.Current == Crosshair.Aim.Interactable && GameObject.Find("InteractionIndicator") != null && Screen<InteractionPrompt>().Label == "Answer", "phone: prompt and corners");
        yield return LookStraight("hud_interact_phone");
        yield return Press(Key.E);
        Check(museum.callAnswered, "E answers the phone");
        yield return Seconds(0.4f);
        Check(objective.IsTicked && objective.Objective == "Answer the phone", "the finished objective is ticked");
        Shot("hud_objective_done");
        yield return Seconds(1.5f);
        Check(objective.Objective == "Touch the apple tree", "next objective: " + objective.Objective);

        yield return StandInFrontOf(Object.FindFirstObjectByType<TreeInteraction>());
        Check(Screen<InteractionPrompt>() != null && Screen<InteractionPrompt>().Label == "Skill Tree", "tree: prompt");
        yield return LookStraight("hud_interact_tree");
        yield return Press(Key.E);
        Check(GameManager.Instance.gameState == EGameState.INSKILLTREE && Screen<SkillTreeScreen>() != null, "E at the tree opens the skill tree");
        yield return Press(Key.Escape);
        yield return Seconds(1.8f);
        Check(objective.Objective == "Enter the Greed exhibit", "next objective: " + objective.Objective);
        brain.enabled = true;
    }

    private static IEnumerator TestSkillTree()
    {
        SkillTreeManager skills = SkillTreeManager.Instance;
        FlashlightStatsBase stats = WeaponStatsManager.Instance.flashlightStatsRuntime;
        skills.skillPoints = 0;
        UIManager.Instance.ToggleSkillTree();
        yield return 5;
        SkillTreeScreen screen = Screen<SkillTreeScreen>();
        yield return MoveTo(Nowhere);
        Check(Text("RootName_1") == "LIGHT BEAM" && Text("RootName_2") == "LIGHT BOMB" && Text("RootName_3") == "ASTEROID DESTROYER", "skill tree: Harper's three trees");
        Check(screen.PointsLabel == "0  SKILL POINTS AVAILABLE" && Node(1, 1).State == SkillNode.NodeState.TooExpensive && Node(1, 2).State == SkillNode.NodeState.Locked, "no points: nothing can be bought");
        Shot("skilltree_no_points");
        yield return Click(Node(1, 1));
        Check(Node(1, 1).State == SkillNode.NodeState.TooExpensive && skills.skillPoints == 0, "a click without points buys nothing");

        skills.skillPoints = 4;
        yield return 2;
        Check(screen.PointsLabel == "4  SKILL POINTS AVAILABLE" && Node(1, 1).State == SkillNode.NodeState.Available && Node(2, 5).State == SkillNode.NodeState.Available, "4 points: first upgrades open");
        yield return MoveTo(Nowhere);
        Check(!screen.IsCardShown, "no card without a lit upgrade");
        Shot("skilltree_default");
        SkillNode first = Node(1, 1);
        yield return MoveTo(first);
        Check(first.IsFocusShown && screen.IsCardShown && screen.CardTitle == "Damage" && screen.CardValue == "+15%" && first.LineColor == MenuPalette.Marble100, "hover: ivory frame and card");
        Shot("skilltree_hover");
        yield return MoveTo(PointOn((RectTransform)first.transform, 0.5f) + new Vector2(32, 32));
        Check(!first.IsFocusShown && !screen.IsCardShown, "the corner outside the diamond does not react");
        yield return MoveTo(first);
        yield return Hold(true);
        Check(first.FillColor == MenuPalette.Sky500, "pressed: blue");
        Shot("skilltree_pressed");
        yield return MoveTo(Nowhere);
        yield return Hold(false);
        Check(first.State == SkillNode.NodeState.Available && skills.skillPoints == 4, "release outside buys nothing");

        float damage = stats.narrowDamage;
        yield return Click(first);
        Check(first.State == SkillNode.NodeState.Owned && first.LineColor == MenuPalette.Gold400 && skills.skillPoints == 3 && screen.PointsLabel == "3  SKILL POINTS AVAILABLE", "click buys: gold, one point less");
        Check(Mathf.Approximately(stats.narrowDamage / damage, 1.15f), "and the main attack does 15% more damage");
        Check(Node(1, 2).State == SkillNode.NodeState.Available, "the next upgrade opens");
        yield return Click(first);
        Check(skills.skillPoints == 3, "an owned upgrade is not sold twice");
        yield return Click(Node(1, 3));
        Check(Node(1, 3).State == SkillNode.NodeState.Locked && skills.skillPoints == 3, "a locked upgrade cannot be bought");

        yield return MoveTo(first);
        Check(screen.CardPoints == "Points  3", "the card shows the points left: " + screen.CardPoints);
        yield return MoveTo(Nowhere);
        yield return Press(Key.DownArrow);
        SkillNode lit = Nodes().FirstOrDefault(n => n.IsFocusShown);
        Check(lit != null && screen.IsCardShown, "keyboard: an arrow lights an upgrade: " + (lit != null ? lit.name : "none"));
        yield return Press(Key.RightArrow);
        SkillNode second = Nodes().FirstOrDefault(n => n.IsFocusShown);
        Check(second != null && second != lit, "keyboard: arrows move: " + (second != null ? second.name : "none"));
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(Node(1, 2).gameObject);
        yield return Press(Key.Enter);
        Check(Node(1, 2).State == SkillNode.NodeState.Owned && skills.skillPoints == 2, "keyboard: Enter buys");
        yield return Click(Node(3, 1));
        Check(screen.PointsLabel == "1  SKILL POINT AVAILABLE", "singular: " + screen.PointsLabel);
        Check(Node(1, 3).State == SkillNode.NodeState.TooExpensive, "an upgrade for 2 points stays dim with 1 point");
        yield return MoveTo(Node(1, 3));
        Shot("skilltree_some_owned");

        // Everything that can be bought
        skills.skillPoints = 60;
        yield return 2;
        for (int round = 0; round < 8; round++)
            foreach (SkillNode node in Nodes())
                if (node.State == SkillNode.NodeState.Available) yield return Click(node);
        Check(Nodes().All(n => (n.State == SkillNode.NodeState.Owned) == n.Upgrade.isReady), "every finished upgrade can be bought, no unfinished one: " + Nodes().Count(n => n.State == SkillNode.NodeState.Owned));
        int spent = Nodes().Where(n => n.State == SkillNode.NodeState.Owned).Sum(n => n.Cost);
        Check(60 - skills.skillPoints + 3 == spent, $"the points match the costs: {spent}");
        yield return MoveTo(Node(1, 6));
        Check(screen.CardTitle == "TBD", "an unfinished upgrade says TBD");
        yield return MoveTo(Nowhere);
        Shot("skilltree_all_owned");

        MenuButton back = Button("Btn_Back");
        yield return MoveTo(back);
        Check(Focus(back), "BACK hover");
        yield return Click(back);
        Check(GameManager.Instance.gameState == EGameState.INGAME && Screen<HudScreen>() != null, "BACK returns to the game");
        yield return 5;
        Check(GameObject.Find("SkillPointNotice") == null, "no notice for points that were spent");
        UIManager.Instance.ToggleSkillTree();
        yield return 5;
        Check(Node(1, 1).State == SkillNode.NodeState.Owned, "owned upgrades stay owned");
        yield return Press(Key.Escape);
        Check(GameManager.Instance.gameState == EGameState.INGAME, "Esc closes the skill tree");
        skills.skillPoints = 0;
    }

    /// <summary>TestPause has loaded the first exhibit and left the game paused.</summary>
    private static IEnumerator TestGreed()
    {
        yield return Press(Key.Escape);
        yield return Seconds(1.8f);
        ObjectiveLabel objective = Screen<ObjectiveLabel>();
        SubLevelManager level = SubLevelManager.Instance;
        int total = level.EnemyTotal;
        Check(Text("Location") == "GREED" && objective.Objective == "Defeat the enemies" && objective.Count == $"0 / {total}" && total > 0, $"Greed: {objective.Objective} {objective.Count}");
        foreach (EnemyBase enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Take(2).ToArray()) enemy.TakeDamage(100000);
        yield return Seconds(0.4f);
        Check(objective.Count == $"{total - level.EnemiesLeft} / {total}" && level.EnemiesLeft < total, "the count follows the kills: " + objective.Count);

        BossHealthBar bar = Screen<BossHealthBar>();
        Check(!bar.IsShown, "no boss bar without a boss");
        var trigger = Object.FindFirstObjectByType<BossTriggerManager>(FindObjectsInactive.Include);
        typeof(BossTriggerManager).GetMethod("SpawnBoss", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(trigger, null);
        yield return Seconds(0.6f);
        EnemyBase boss = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).First(e => e.isBoss);
        Check(bar.IsShown && Text("BossName") == "GOBLIN KING", "the boss bar appears");
        boss.TakeDamage(boss.maxHealth * 0.35f);
        CinemachineBrain brain = Object.FindFirstObjectByType<CinemachineBrain>();
        brain.enabled = false;
        Transform cam = Camera.main.transform;
        Bounds body = boss.GetComponentInChildren<Collider>().bounds;
        cam.position = body.center + boss.transform.forward * 9f + Vector3.up * 2f;
        cam.rotation = Quaternion.LookRotation(body.center - cam.position);
        yield return Seconds(0.8f);
        float fill = bar.transform.Find("Fill").GetComponent<Image>().fillAmount;
        Check(Mathf.Abs(fill - boss.GetHealthPercent()) < 0.02f && fill < 0.7f, "the boss bar follows the damage: " + fill);
        Check(objective.Objective == "Defeat the Goblin King" || objective.IsTicked, "objective: " + objective.Objective);
        Shot("hud_boss");
        boss.TakeDamage(100000);
        yield return Seconds(2f);
        Check(!bar.IsShown && objective.Objective == "Enter the portal", "after the boss: " + objective.Objective);
        brain.enabled = true;
        MuseumEventManager.Instance.greedLight.gameObject.SetActive(false); // what the game does when the player returns from Greed
        yield return Seconds(0.4f);
        Check(objective.ExhibitsDone == 1 && GameObject.Find("Exhibit_1").GetComponent<Image>().color == MenuPalette.Ink900, "a finished exhibit fills its arch");
        yield return Press(Key.Escape);
        Application.logMessageReceived += OnLog;
    }

    #region Helpers

    private static readonly Vector2 Nowhere = new(900, 40);

    private static IEnumerable<string> UpgradeIds() =>
        from prefix in new[] { "Beam", "Wide", "Bomb", "Saber", "FlashUlt", "Stick", "SmashGround", "Spin", "Dash", "StickUlt" }
        from number in Enumerable.Range(1, 8)
        select $"{prefix}Upgrade_0{number}";

    /// <summary>Puts the game behind the canvas, as the player sees it.</summary>
    private static void SeeWorld()
    {
        Camera ui = UIManagerCanvas().worldCamera, main = Camera.main;
        main.targetTexture = target;
        ui.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
        main.GetUniversalAdditionalCameraData().cameraStack.Add(ui);
    }

    private static object Seen(ThirdPersonController player) =>
        typeof(ThirdPersonController).GetField("currentInteractable", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(player);

    private static IEnumerator Seconds(float time)
    {
        float until = Time.unscaledTime + time;
        while (Time.unscaledTime < until) yield return 1;
    }

    private static AbilitySlot Slot(string name) => GameObject.Find("Slot_" + name).GetComponent<AbilitySlot>();
    private static Image Part(Component root, string path) => root.transform.Find(path).GetComponent<Image>();
    private static string LabelIn(string name) => GameObject.Find(name).GetComponentInChildren<TMPro.TextMeshProUGUI>().text;
    private static SkillNode Node(int tree, int number) => GameObject.Find($"Node_{tree}_{number}").GetComponent<SkillNode>();
    private static SkillNode[] Nodes() => Object.FindObjectsByType<SkillNode>(FindObjectsSortMode.None).OrderBy(n => n.name).ToArray();

    private static HeroCatalog.Ability AbilityOf(int gameIndex, string key)
    {
        HeroCatalog catalog = AssetDatabase.FindAssets("t:HeroCatalog").Select(g => AssetDatabase.LoadAssetAtPath<HeroCatalog>(AssetDatabase.GUIDToAssetPath(g))).First();
        HeroCatalog.Hero hero = catalog.FindByGameIndex(gameIndex);
        return key == null ? hero.mainAttack : hero.secondaries.First(a => a.key == key);
    }

    /// <summary>
    /// Tries places around the thing until the character sees it. The camera sits at the character's eyes and is turned
    /// so that the game's own ray (middle of the window, which is not the size of the test picture) meets the target.
    /// </summary>
    private static IEnumerator StandInFrontOf(MonoBehaviour thing)
    {
        ThirdPersonController player = ThirdPersonController.Instance;
        Transform cam = Camera.main.transform;
        var body = player.GetComponent<CharacterController>();
        Vector3 aim = thing.GetComponentInChildren<Collider>().bounds.center;
        for (int i = 0; i < 24; i++)
        {
            float reach = i < 8 ? 1.5f : i < 16 ? 2.2f : 3f;
            Vector3 side = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
            Vector3 stand = aim + side * reach;
            stand.y = player.transform.position.y;
            body.enabled = false;
            player.transform.position = stand;
            player.transform.rotation = Quaternion.LookRotation(-side);
            cam.position = stand + Vector3.up * 1.6f - side * 0.6f;
            Camera view = Camera.main;
            for (int turn = 0; turn < 3; turn++)
            {
                Vector3 now = view.ScreenPointToRay(new Vector3(UnityEngine.Screen.width / 2f, UnityEngine.Screen.height / 2f)).direction;
                cam.rotation = Quaternion.FromToRotation(now, aim - cam.position) * cam.rotation;
            }

            Physics.SyncTransforms();
            yield return 4;
            if (ReferenceEquals(Seen(player), thing)) break;
        }

        Debug.Log($"[MenuTest] INFO {thing.name}: player sees {Seen(player)}, window {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
        yield return 5;
    }

    /// <summary>A picture with the thing in the middle, then back to where the game's ray meets it.</summary>
    private static IEnumerator LookStraight(string shot)
    {
        ThirdPersonController player = ThirdPersonController.Instance;
        Transform cam = Camera.main.transform;
        Quaternion old = cam.rotation;
        Vector3 place = cam.position;
        Vector3 aim = ((Component)Seen(player)).GetComponentInChildren<Collider>().bounds.center;
        player.enabled = false;
        cam.rotation = Quaternion.LookRotation(aim - cam.position);
        cam.position -= cam.forward * 1.5f - cam.right * 0.7f - Vector3.up * 0.2f;
        yield return 3;
        Shot(shot);
        (cam.position, cam.rotation) = (place, old);
        player.enabled = true;
        yield return 4;
    }

    #endregion
}
