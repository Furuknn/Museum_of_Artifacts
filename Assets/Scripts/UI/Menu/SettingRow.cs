using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

/// <summary>One line of the settings list. Left and right arrows change its value.</summary>
public abstract class SettingRow : Selectable
{
    [SerializeField] protected Image plate;
    [SerializeField] protected Image edge;
    [SerializeField] protected TextMeshProUGUI label;
    [SerializeField] protected CanvasGroup content; // everything but the plate, dimmed while disabled
    [SerializeField] protected SettingId setting;

    public SettingId Setting => setting;

    public virtual void Refresh() => interactable = GameSettings.IsAvailable(setting);

    protected virtual void Adjust(int direction) { }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!Application.isPlaying) return;
        GameSettings.Changed += OnSettingChanged;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.Changed -= OnSettingChanged;
        if (Application.isPlaying) LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    // Any change can enable or disable another row, so every row looks again.
    private void OnSettingChanged(SettingId id) => Refresh();
    private void OnLocaleChanged(Locale locale) => Refresh();

    public override void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Adjust(-1);
        else if (eventData.moveDir == MoveDirection.Right) Adjust(1);
        else base.OnMove(eventData);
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
        if (plate == null || edge == null || content == null) return;
        bool lit = state is SelectionState.Highlighted or SelectionState.Selected or SelectionState.Pressed;
        Color fill = lit ? MenuPalette.Ink500 : MenuPalette.Ink700;
        fill.a = lit ? 0.97f : 0.9f;
        plate.color = fill;
        edge.enabled = lit;
        content.alpha = interactable ? 1f : 0.3f;
    }
}
