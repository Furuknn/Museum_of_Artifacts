using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Pause menu with the state of the run, Settings and the quit dialog.</summary>
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private HeroCatalog catalog;
    [SerializeField] private CanvasGroup menu;
    [SerializeField] private Image heroImage;
    [SerializeField] private TextMeshProUGUI heroName;
    [SerializeField] private TextMeshProUGUI locationText;
    [SerializeField] private TextMeshProUGUI weaponText;
    [SerializeField] private TextMeshProUGUI abilityText;
    [SerializeField] private TextMeshProUGUI skillPointsText;
    [SerializeField] private MenuButton resumeButton;
    [SerializeField] private MenuButton settingsButton;
    [SerializeField] private MenuButton quitToMenuButton;
    [SerializeField] private MenuButton quitToDesktopButton;
    [SerializeField] private SettingsScreen settingsScreen;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private MenuButton cancelQuitButton;
    [SerializeField] private MenuButton confirmQuitButton;

    private int closedFrame; // the Esc that closes Settings or the dialog must not also resume

    /// <summary>Settings or the quit dialog is open, so the pause key must not resume the run.</summary>
    public bool IsSubScreenOpen => settingsScreen.gameObject.activeSelf || quitDialog.activeSelf;

    private void Awake()
    {
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(OpenSettings);
        quitToMenuButton.onClick.AddListener(() => GameManager.Instance.ToMainMenu());
        quitToDesktopButton.onClick.AddListener(() => ShowQuitDialog(true));
        cancelQuitButton.onClick.AddListener(() => ShowQuitDialog(false));
        confirmQuitButton.onClick.AddListener(Application.Quit);
        settingsScreen.Closed += () =>
        {
            closedFrame = Time.frameCount;
            menu.gameObject.SetActive(true);
            ShowRun(); // the language may be another one now
        };
    }

    private void OnEnable()
    {
        closedFrame = Time.frameCount;
        settingsScreen.gameObject.SetActive(false);
        quitDialog.SetActive(false);
        menu.gameObject.SetActive(true);
        menu.interactable = true;
        ShowRun();
    }

    private void OnDisable()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (quitDialog.activeSelf) ShowQuitDialog(false);
            // Esc also resumes when Pause is bound to another key. When it is Esc itself, UIManager has already resumed.
            else if (!IsSubScreenOpen && closedFrame != Time.frameCount) Resume();
        }

        MenuFocus.LightFirstOnArrow(this);
    }

    private void ShowRun()
    {
        HeroCatalog.Hero hero = catalog.FindByGameIndex(GameManager.Instance.currentHeroIndex);
        if (hero == null) return;
        heroImage.sprite = hero.portrait;
        heroName.text = hero.name;
        locationText.text = GameText.Get("place", Location());
        weaponText.text = hero.Weapon;

        string key = AbilitySelectionManager.SavedAbility;
        HeroCatalog.Ability ability = System.Array.Find(hero.secondaries, a => a.key == key);
        abilityText.text = ability != null ? ability.Name : GameText.Get("pauseMenu", "None");
        skillPointsText.text = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.skillPoints.ToString() : "0";
    }

    /// <summary>A level is loaded on top of the museum scene: greedScene is Greed.</summary>
    public static string Location()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            string scene = SceneManager.GetSceneAt(i).name;
            if (scene.EndsWith("Scene")) return char.ToUpperInvariant(scene[0]) + scene[1..^5];
        }

        return "Museum";
    }

    private static void Resume()
    {
        if (GameManager.Instance.gameState == EGameState.PAUSE) GameManager.Instance.ContinueGame();
    }

    private void OpenSettings()
    {
        menu.gameObject.SetActive(false);
        settingsScreen.gameObject.SetActive(true);
    }

    private void ShowQuitDialog(bool show)
    {
        if (!show) closedFrame = Time.frameCount;
        menu.interactable = !show;
        quitDialog.SetActive(show);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
