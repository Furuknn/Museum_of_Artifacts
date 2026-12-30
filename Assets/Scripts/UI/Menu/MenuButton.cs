using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Flat menu button and settings tab. Default, hover, pressed, selected and disabled are painted here.
/// Mouse hover and keyboard focus are the same state, so only one button is ever lit.
/// </summary>
public class MenuButton : Button
{
    [SerializeField] private Image plate;
    [SerializeField] private Image edge;
    [SerializeField] private Image focusFrame;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Material lightText;
    [SerializeField] private Material darkText; // slightly heavier: dark on light looks thinner than light on dark
    [SerializeField] private bool isTab;
    [SerializeField] private bool noIdleLine; // the small tabs of Character Select have no outline at rest

    private bool isCurrentTab;

    public string Label
    {
        get => label.text;
        set => label.text = value;
    }

    public bool IsCurrentTab
    {
        get => isCurrentTab;
        set
        {
            isCurrentTab = value;
            DoStateTransition(currentSelectionState, true);
        }
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (IsInteractable()) Select();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        MenuFocus.Clear(gameObject);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        if (plate == null || label == null) return;

        // A dialog on top blocks the menu through its CanvasGroup; the buttons should not look disabled then.
        if (state == SelectionState.Disabled && interactable) state = SelectionState.Normal;

        bool focused = state is SelectionState.Highlighted or SelectionState.Selected;
        bool pressed = state == SelectionState.Pressed;
        Color fill = MenuPalette.Ink700, text = MenuPalette.Marble100, line = MenuPalette.Marble500;

        if (state == SelectionState.Disabled)
        {
            text = MenuPalette.DisabledText;
            line = Color.clear;
        }
        else if (pressed)
        {
            fill = MenuPalette.Sky300;
            text = MenuPalette.Ink900;
            line = Color.clear;
        }
        else if (isCurrentTab || (focused && !isTab))
        {
            fill = MenuPalette.Marble100;
            text = MenuPalette.Ink900;
            line = Color.clear;
        }
        else if (focused)
        {
            fill = MenuPalette.Ink500;
            line = MenuPalette.Marble100;
        }

        plate.color = fill;
        label.color = text;
        if (lightText != null) label.fontSharedMaterial = text == MenuPalette.Ink900 ? darkText : lightText;
        if (noIdleLine && line == MenuPalette.Marble500) line = Color.clear;
        if (edge != null) edge.color = line;
        if (focusFrame != null) focusFrame.enabled = (focused || pressed) && (!isTab || isCurrentTab);
    }
}

public static class MenuFocus
{
    /// <summary>Drops keyboard focus from an object the mouse has just left.</summary>
    public static void Clear(GameObject go)
    {
        EventSystem system = EventSystem.current;
        if (system != null && system.currentSelectedGameObject == go && !system.alreadySelecting)
            system.SetSelectedGameObject(null);
    }

    /// <summary>Nothing is lit until the keyboard is used: the first arrow press lights the first control.</summary>
    public static void LightFirstOnArrow(Component screen)
    {
        EventSystem system = EventSystem.current;
        Keyboard keys = Keyboard.current;
        if (system == null || keys == null || system.currentSelectedGameObject != null || !system.sendNavigationEvents) return;
        if (!keys.upArrowKey.wasPressedThisFrame && !keys.downArrowKey.wasPressedThisFrame &&
            !keys.leftArrowKey.wasPressedThisFrame && !keys.rightArrowKey.wasPressedThisFrame) return;

        foreach (Selectable control in screen.GetComponentsInChildren<Selectable>())
        {
            if (!control.IsInteractable()) continue;
            control.Select();
            return;
        }
    }
}
