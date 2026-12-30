using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A picture or card to choose from. Gold edge = chosen, ivory edge = hover, light blue = pressed.</summary>
public class ChoiceButton : Button
{
    [SerializeField] private Image plate;
    [SerializeField] private Image edge;
    [SerializeField] private Image focusFrame;
    [SerializeField] private Graphic picture; // dimmed until it is hovered or chosen
    [SerializeField] private Color pressedPlate = Color.white;
    [SerializeField] private Color lockedPlate = Color.white;
    [SerializeField] private float plateAlpha = 1f;

    private bool isChosen;

    public bool IsChosen
    {
        get => isChosen;
        set
        {
            isChosen = value;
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
        if (plate == null || edge == null || focusFrame == null) return;

        bool pressed = state == SelectionState.Pressed;
        bool lit = pressed || state is SelectionState.Highlighted or SelectionState.Selected;
        Color fill = lit || isChosen ? MenuPalette.Ink500 : MenuPalette.Ink700;
        if (pressed) fill = pressedPlate;
        fill.a = plateAlpha;
        plate.color = interactable ? fill : lockedPlate;

        edge.enabled = interactable && (lit || isChosen);
        edge.color = pressed ? MenuPalette.Sky300 : isChosen ? MenuPalette.Gold400 : MenuPalette.Marble100;
        edge.pixelsPerUnitMultiplier = 6f / (isChosen || pressed ? 4f : 2.5f); // line width in pixels
        focusFrame.enabled = interactable && isChosen && lit;
        if (picture != null && interactable) picture.color = new Color(1f, 1f, 1f, lit || isChosen ? 1f : 0.7f);
    }
}
