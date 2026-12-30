using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Heads-up display. The health and XP bars and the level text are written by PlayerHealthManager and PlayerXpManagement;
/// everything else is read here from the running game.
/// </summary>
public class HudScreen : MonoBehaviour
{
    private const float NoticeTime = 3f, HurtTime = 0.45f, WorldInterval = 0.2f;

    [SerializeField] private HeroCatalog catalog;
    public const float BaseScale = 1.15f;
    public const float GroupScale = BaseScale * 0.8f; // the size chosen for the parts in the corners

    [SerializeField] private RectTransform[] scaledGroups; // each keeps its own screen corner

    [Header("Vitals")]
    [SerializeField] private Image portrait;
    [SerializeField] private Image healthFill;
    [SerializeField] private RectTransform healthEdge;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private CanvasGroup hurtEdges;
    [SerializeField] private GameObject notice;
    [SerializeField] private TextMeshProUGUI noticeText;

    [Header("Abilities")]
    [SerializeField] private AbilitySlot mainSlot;
    [SerializeField] private AbilitySlot secondarySlot;
    [SerializeField] private AbilitySlot ultimateSlot;
    [SerializeField] private Image sprintIcon;
    [SerializeField] private Image sprintPlate;
    [SerializeField] private TextMeshProUGUI sprintKey;

    [Header("World")]
    [SerializeField] private Crosshair crosshair;
    [SerializeField] private ObjectiveLabel objective;
    [SerializeField] private BossHealthBar bossBar;

    private Vector2[] groupPositions;
    private WeaponBase weapon;
    private float healthWidth;
    private int shownHero = -1, shownPoints = -1;
    private string shownAbility;
    private float shownHealth = -1f, shownMaxHealth = -1f;
    private float noticeUntil, hurtUntil, nextWorldLook;

    private void Awake()
    {
        healthWidth = healthEdge.sizeDelta.x;
        groupPositions = Array.ConvertAll(scaledGroups, g => g.anchoredPosition);
        foreach (AbilitySlot slot in new[] { mainSlot, secondarySlot, ultimateSlot }) slot.Fired += crosshair.Kick;
    }

    private void OnEnable()
    {
        GameSettings.Changed += OnSettingChanged;
        GameSettings.KeyChanged += OnKeyChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyScale();
        ShowKeys();
        crosshair.IsOn = GameSettings.GetBool(SettingId.Crosshair);

        // Points spent or earned while another screen was open are not news.
        shownPoints = -1;
        shownHealth = -1f;
        noticeUntil = hurtUntil = nextWorldLook = 0f;
        hurtEdges.alpha = 0f;
        notice.SetActive(false);
    }

    private void OnDisable()
    {
        GameSettings.Changed -= OnSettingChanged;
        GameSettings.KeyChanged -= OnKeyChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => nextWorldLook = 0f;

    private void OnSettingChanged(SettingId id)
    {
        if (id == SettingId.Crosshair) crosshair.IsOn = GameSettings.GetBool(id);
    }

    private void OnKeyChanged(GameKey key) => ShowKeys();

    private void Update()
    {
        ShowHero();
        ShowHealth();
        ShowSkillPoints();

        if (weapon == null && ThirdPersonController.Instance != null) weapon = ThirdPersonController.Instance.GetComponentInChildren<WeaponBase>();
        secondarySlot.IsInUse = weapon != null && weapon.IsSecondaryInUse;
        ultimateSlot.IsInUse = weapon != null && weapon.IsUltimateInUse;

        bool sprinting = GameSettings.IsKeyHeld(GameKey.Sprint);
        sprintIcon.color = sprinting ? MenuPalette.Sky300 : MenuPalette.Marble100;
        sprintPlate.color = HudColor.PlateColor(sprinting);
        sprintKey.color = sprinting ? MenuPalette.Ink900 : MenuPalette.Marble100;

        if (Time.unscaledTime < nextWorldLook) return;
        nextWorldLook = Time.unscaledTime + WorldInterval;
        bossBar.Look();
        objective.Look(bossBar);
    }

    private void ShowHero()
    {
        if (GameManager.Instance == null) return;
        int index = GameManager.Instance.currentHeroIndex;
        string ability = AbilitySelectionManager.SavedAbility;
        if (index == shownHero && ability == shownAbility) return;

        shownHero = index;
        shownAbility = ability;
        HeroCatalog.Hero hero = catalog.FindByGameIndex(index);
        if (hero == null) return;
        portrait.sprite = hero.portrait;
        mainSlot.Show(hero.mainAttack);
        secondarySlot.Show(Array.Find(hero.secondaries, a => a.key == ability && !a.locked));
        ultimateSlot.Show(hero.ultimate);
    }

    private void ShowHealth()
    {
        healthEdge.sizeDelta = new Vector2(healthWidth * healthFill.fillAmount, healthEdge.sizeDelta.y);
        PlayerHealthManager player = PlayerHealthManager.Instance;
        if (player != null)
        {
            float health = player.GetHealth(), max = player.GetMaxHealth();
            if (health != shownHealth || max != shownMaxHealth)
            {
                if (shownHealth >= 0f && health < shownHealth) hurtUntil = Time.time + HurtTime;
                shownHealth = health;
                shownMaxHealth = max;
                healthText.text = $"{Mathf.CeilToInt(health)} / {Mathf.CeilToInt(max)}";
            }
        }

        hurtEdges.alpha = Mathf.Clamp01((hurtUntil - Time.time) / HurtTime);
    }

    private void ShowSkillPoints()
    {
        if (SkillTreeManager.Instance == null) return;
        int points = SkillTreeManager.Instance.skillPoints;
        if (points > shownPoints && shownPoints >= 0)
        {
            int gained = points - shownPoints;
            noticeText.text = $"+{gained} " + GameText.Get("hud", gained == 1 ? "SKILL POINT" : "SKILL POINTS");
            noticeUntil = Time.time + NoticeTime;
        }

        shownPoints = points;
        bool isNews = Time.time < noticeUntil;
        if (notice.activeSelf != isNews) notice.SetActive(isNews);
        levelText.color = isNews ? MenuPalette.Xp : MenuPalette.Marble100;
    }

    private void ShowKeys()
    {
        mainSlot.ShowKey(GameSettings.ShortKeyText(GameKey.MainAttack));
        secondarySlot.ShowKey(GameSettings.ShortKeyText(GameKey.SecondaryAttack));
        ultimateSlot.ShowKey(GameSettings.ShortKeyText(GameKey.UltimateAttack));
        HudColor.FitPlate(sprintKey, sprintPlate, GameSettings.ShortKeyText(GameKey.Sprint), 56f);
    }

    private void ApplyScale()
    {
        for (int i = 0; i < scaledGroups.Length; i++)
        {
            scaledGroups[i].localScale = new Vector3(GroupScale, GroupScale, 1f);
            scaledGroups[i].anchoredPosition = groupPositions[i] * GroupScale;
        }
    }
}

public static class HudColor
{
    public static Color PlateColor(bool pressed)
    {
        Color color = pressed ? MenuPalette.Sky300 : MenuPalette.Ink900;
        color.a = pressed ? 1f : 0.75f;
        return color;
    }

    /// <summary>A key plate keeps its size for short names and grows, centred, for long ones.</summary>
    public static void FitPlate(TextMeshProUGUI label, Image plate, string text, float minWidth)
    {
        label.text = text;
        float width = Mathf.Max(minWidth, label.GetPreferredValues(text).x + 14f);
        plate.rectTransform.sizeDelta = new Vector2(width, plate.rectTransform.sizeDelta.y);
    }
}
