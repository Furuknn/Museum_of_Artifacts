using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// The settings screen. Changes work at once; Revert goes back to how things were when the screen opened.
/// Self-contained: enable the object to open it from any menu.
/// </summary>
public class SettingsScreen : MonoBehaviour
{
    [SerializeField] private MenuButton[] tabs;
    [SerializeField] private GameObject[] lists;
    [SerializeField] private MenuButton backButton;
    [SerializeField] private MenuButton revertButton;
    [SerializeField] private KeyListener keyListener;

    public event Action Closed;

    private GameSettings.Snapshot opened;
    private int currentTab;

    public int CurrentTab => currentTab;

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => ShowTab(index));
        }

        backButton.onClick.AddListener(Close);
        revertButton.onClick.AddListener(Revert);
    }

    private void OnEnable()
    {
        opened = GameSettings.TakeSnapshot();
        GameSettings.Changed += OnChanged;
        GameSettings.KeyChanged += OnKeyChanged;
        ShowTab(0);
        UpdateRevert();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= OnChanged;
        GameSettings.KeyChanged -= OnKeyChanged;
        PlayerPrefs.Save();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !keyListener.IsListening) Close();
    }

    public void ShowTab(int index)
    {
        currentTab = index;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].IsCurrentTab = i == index;
            lists[i].SetActive(i == index);
        }
    }

    public void Close()
    {
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    private void Revert()
    {
        GameSettings.Restore(opened);
        UpdateRevert();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void OnChanged(SettingId id) => UpdateRevert();
    private void OnKeyChanged(GameKey key) => UpdateRevert();
    private void UpdateRevert() => revertButton.interactable = !GameSettings.Matches(opened);
}
