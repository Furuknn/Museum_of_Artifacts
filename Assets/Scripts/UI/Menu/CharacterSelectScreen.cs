using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Choose a hero and a secondary ability, then start the run.</summary>
public class CharacterSelectScreen : MonoBehaviour
{
    [SerializeField] private HeroCatalog catalog;
    [SerializeField] private ChoiceButton[] heroTiles;
    [SerializeField] private Image heroImage;
    [SerializeField] private TextMeshProUGUI heroName;
    [SerializeField] private MenuButton[] tabs;
    [SerializeField] private GameObject[] pages;
    [SerializeField] private TextMeshProUGUI[] overviewValues;
    [SerializeField] private AbilityCard[] skillCards;
    [SerializeField] private AbilityCard[] loadoutCards;
    [SerializeField] private MenuButton backButton;
    [SerializeField] private MenuButton startButton;

    private readonly Dictionary<HeroCatalog.Hero, HeroCatalog.Ability> chosen = new();
    private HeroCatalog.Hero hero;

    public HeroCatalog.Hero CurrentHero => hero;
    public HeroCatalog.Ability CurrentAbility => chosen[hero];

    private void Awake()
    {
        for (int i = 0; i < heroTiles.Length; i++)
        {
            int index = i;
            heroTiles[i].onClick.AddListener(() => ShowHero(catalog.heroes[index]));
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => ShowTab(index));
        }

        for (int i = 0; i < loadoutCards.Length; i++)
        {
            int index = i;
            loadoutCards[i].Button.onClick.AddListener(() => ChooseAbility(index));
        }

        backButton.onClick.AddListener(() => GameManager.Instance.ToMainMenu());
        startButton.onClick.AddListener(StartRun);
    }

    private void OnEnable()
    {
        // Open on the hero and ability of the last run.
        string last = AbilitySelectionManager.SavedAbility;
        HeroCatalog.Hero first = null;
        for (int i = 0; i < catalog.heroes.Length; i++)
        {
            HeroCatalog.Hero h = catalog.heroes[i];
            heroTiles[i].interactable = IsPlayable(h);
            if (!IsPlayable(h)) continue;

            HeroCatalog.Ability used = Array.Find(h.secondaries, a => a.key == last && !a.locked);
            chosen[h] = used ?? Array.Find(h.secondaries, a => !a.locked);
            if (first == null || used != null) first = h;
        }

        ShowHero(first);
        ShowTab(0);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GameManager.Instance.ToMainMenu();
        else MenuFocus.LightFirstOnArrow(this);
    }

    /// <summary>A hero without a character prefab is still in the works.</summary>
    private static bool IsPlayable(HeroCatalog.Hero h) => GameManager.Instance.characters[h.gameIndex].characterPrefab != null;

    private void ShowHero(HeroCatalog.Hero next)
    {
        hero = next;
        for (int i = 0; i < heroTiles.Length; i++) heroTiles[i].IsChosen = catalog.heroes[i] == hero;

        heroName.text = hero.name;
        heroImage.sprite = hero.portrait;
        float width = heroImage.rectTransform.sizeDelta.x;
        heroImage.rectTransform.sizeDelta = new Vector2(width, width * hero.portrait.rect.height / hero.portrait.rect.width);
        ShowDetails();
    }

    private void ShowTab(int index)
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].IsCurrentTab = i == index;
            pages[i].SetActive(i == index);
        }
    }

    private void ChooseAbility(int index)
    {
        chosen[hero] = hero.secondaries[index];
        ShowDetails();
    }

    private void ShowDetails()
    {
        HeroCatalog.Ability secondary = chosen[hero];

        overviewValues[0].text = hero.age.ToString();
        overviewValues[1].text = hero.Weapon;
        overviewValues[2].text = hero.stats.maxHealth.ToString("0");
        overviewValues[3].text = hero.mainAttack.Name;
        overviewValues[4].text = secondary.Name;
        overviewValues[5].text = hero.ultimate.Name;

        skillCards[0].ShowInfo(hero, hero.mainAttack, GameKey.MainAttack);
        skillCards[1].ShowInfo(hero, secondary, GameKey.SecondaryAttack);
        skillCards[2].ShowInfo(hero, hero.ultimate, GameKey.UltimateAttack);

        for (int i = 0; i < loadoutCards.Length; i++)
            loadoutCards[i].ShowChoice(hero, hero.secondaries[i], hero.secondaries[i] == secondary);
    }

    private void StartRun()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        GameManager.Instance.SetHeroIndex(hero.gameIndex);
        AbilitySelectionManager.Instance.ChooseBeforeRun(chosen[hero].key);
        GameManager.Instance.InGame();
    }
}
