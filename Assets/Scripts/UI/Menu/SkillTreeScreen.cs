using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Skill tree of the current hero: main attack, chosen secondary ability and ultimate, eight upgrades each.
/// Points, costs and effects belong to SkillTreeManager.
/// </summary>
public class SkillTreeScreen : MonoBehaviour
{
    [SerializeField] private HeroCatalog catalog;
    [SerializeField] private Image heroImage;
    [SerializeField] private Image[] roots;
    [SerializeField] private TextMeshProUGUI[] rootNames;
    [SerializeField] private SkillNode[] nodes; // 8 per root
    [SerializeField] private Image[] branches; // the line below each node
    [SerializeField] private Image pointsBand;
    [SerializeField] private TextMeshProUGUI pointsText;
    [SerializeField] private Material lightPoints;
    [SerializeField] private Material darkPoints;
    [SerializeField] private MenuButton backButton;

    [Header("Card of the lit upgrade")]
    [SerializeField] private GameObject card;
    [SerializeField] private TextMeshProUGUI cardTitle;
    [SerializeField] private TextMeshProUGUI cardValue;
    [SerializeField] private TextMeshProUGUI cardDescription;
    [SerializeField] private GameObject cardCostLabel;
    [SerializeField] private TextMeshProUGUI cardCost;
    [SerializeField] private TextMeshProUGUI cardPoints;

    private int shownPoints = -1;

    public string PointsLabel => pointsText.text;
    public bool IsCardShown => card.activeSelf;
    public string CardTitle => cardTitle.text;
    public string CardValue => cardValue.text;
    public string CardPoints => cardPoints.GetParsedText();

    private void Awake()
    {
        backButton.onClick.AddListener(Close);
        foreach (SkillNode node in nodes)
        {
            SkillNode n = node;
            n.onClick.AddListener(() => Buy(n));
            n.Lit += ShowCard;
            n.Unlit += _ => card.SetActive(false);
        }
    }

    private void OnEnable()
    {
        SkillTreeManager.OnUpgradeUnlocked += OnUpgradeUnlocked;
        card.SetActive(false);
        ShowHero();
    }

    private void OnDisable()
    {
        SkillTreeManager.OnUpgradeUnlocked -= OnUpgradeUnlocked;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Update()
    {
        if (SkillTreeManager.Instance != null && SkillTreeManager.Instance.skillPoints != shownPoints) Refresh();
        // Esc also closes the screen when Pause is bound to another key. When it is Esc itself, UIManager has already closed it.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        MenuFocus.LightFirstOnArrow(this);
    }

    private static void Close()
    {
        if (GameManager.Instance.gameState == EGameState.INSKILLTREE) UIManager.Instance.ToggleSkillTree();
    }

    private void ShowHero()
    {
        // The panel is also switched on for a moment while the scene loads.
        if (GameManager.Instance == null || SkillTreeManager.Instance == null) return;
        HeroCatalog.Hero hero = catalog.FindByGameIndex(GameManager.Instance.currentHeroIndex);
        if (hero == null || hero.secondaries.Length == 0) return;

        heroImage.sprite = hero.portrait;
        string key = AbilitySelectionManager.SavedAbility;
        HeroCatalog.Ability secondary = Array.Find(hero.secondaries, a => a.key == key) ?? hero.secondaries[0];
        HeroCatalog.Ability[] abilities = { hero.mainAttack, secondary, hero.ultimate };
        for (int i = 0; i < abilities.Length; i++)
        {
            roots[i].sprite = abilities[i].icon;
            rootNames[i].text = GameText.Upper(abilities[i].Name);
            for (int j = 0; j < 8; j++)
            {
                HeroCatalog.Upgrade upgrade = abilities[i].upgrades[j];
                UpgradeDefinition definition = SkillTreeManager.Instance.GetUpgrade(upgrade.id);
                nodes[i * 8 + j].Show(upgrade, definition != null ? definition.cost : 0);
            }
        }

        Refresh();
    }

    private void Refresh()
    {
        SkillTreeManager manager = SkillTreeManager.Instance;
        shownPoints = manager.skillPoints;
        bool any = shownPoints > 0;
        pointsText.text = shownPoints + "  " + (shownPoints == 1
            ? GameText.GetEntry("SkillTree", "skillTree.pointAvailable", "SKILL POINT AVAILABLE")
            : GameText.GetEntry("SkillTree", "skillTree.pointsAvailable", "SKILL POINTS AVAILABLE"));
        cardPoints.text = $"<color=#{ColorUtility.ToHtmlStringRGB(MenuPalette.Marble500)}>{GameText.Get("skillCard", "Points")}</color>  {shownPoints}";
        pointsText.color = any ? MenuPalette.Ink900 : MenuPalette.Marble300;
        pointsText.fontSharedMaterial = any ? darkPoints : lightPoints;
        pointsBand.color = any ? MenuPalette.Gold400 : MenuPalette.Ink700;

        for (int i = 0; i < nodes.Length; i++)
        {
            SkillNode node = nodes[i];
            if (node.Upgrade == null) return;
            // An upgrade without an effect cannot be bought, so it must not block the ones behind it either.
            int first = i / 8 * 8, needs = node.Upgrade.needs;
            while (needs >= 0 && !nodes[first + needs].Upgrade.isReady) needs = nodes[first + needs].Upgrade.needs;
            bool isOpen = needs < 0 || SkillTreeManager.IsUnlocked(nodes[first + needs].Upgrade.id);
            bool isReady = node.Upgrade.isReady && manager.GetUpgrade(node.Upgrade.id) != null;
            node.SetState(
                isReady && SkillTreeManager.IsUnlocked(node.Upgrade.id) ? SkillNode.NodeState.Owned :
                !isReady || !isOpen ? SkillNode.NodeState.Locked :
                node.Cost > shownPoints ? SkillNode.NodeState.TooExpensive : SkillNode.NodeState.Available);
            branches[i].color = node.State == SkillNode.NodeState.Owned ? MenuPalette.Gold400 : MenuPalette.Marble700;
        }
    }

    private void Buy(SkillNode node)
    {
        if (node.State == SkillNode.NodeState.Available) SkillTreeManager.Instance.UpgradeStat(node.Upgrade.id);
    }

    private void OnUpgradeUnlocked(string id) => Refresh();

    private void ShowCard(SkillNode node)
    {
        if (node.Upgrade == null) return;
        card.SetActive(true);
        cardTitle.text = node.Upgrade.Title;
        cardValue.text = node.Upgrade.value;
        cardDescription.text = node.Upgrade.Description;
        cardCostLabel.SetActive(node.Cost > 0);
        cardCost.text = node.Cost > 0 ? node.Cost.ToString() : "";
    }
}
