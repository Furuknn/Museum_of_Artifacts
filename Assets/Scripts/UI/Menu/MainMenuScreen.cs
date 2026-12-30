using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Main menu, its quit dialog, and the way into Settings.</summary>
public class MainMenuScreen : MonoBehaviour
{
    [SerializeField] private MainMenuManager manager;
    [SerializeField] private CanvasGroup menu;
    [SerializeField] private MenuButton continueButton;
    [SerializeField] private MenuButton playButton;
    [SerializeField] private MenuButton settingsButton;
    [SerializeField] private MenuButton quitButton;
    [SerializeField] private SettingsScreen settingsScreen;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private MenuButton cancelQuitButton;
    [SerializeField] private MenuButton confirmQuitButton;

    private void Awake()
    {
        // The game does not save runs yet, so there is never one to continue.
        continueButton.interactable = false;

        playButton.onClick.AddListener(manager.PlayButton);
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(() => ShowQuitDialog(true));
        cancelQuitButton.onClick.AddListener(() => ShowQuitDialog(false));
        confirmQuitButton.onClick.AddListener(manager.QuitGame);
        settingsScreen.Closed += () => menu.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (quitDialog.activeSelf && Keyboard.current.escapeKey.wasPressedThisFrame) ShowQuitDialog(false);

        MenuFocus.LightFirstOnArrow(this);
    }

    private void OpenSettings()
    {
        menu.gameObject.SetActive(false);
        settingsScreen.gameObject.SetActive(true);
    }

    private void ShowQuitDialog(bool show)
    {
        menu.interactable = !show;
        quitDialog.SetActive(show);
        EventSystem.current.SetSelectedGameObject(null);
    }
}
