using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One upgrade of the skill tree. Hover and keyboard focus light it and show its card; a click buys it.</summary>
public class SkillNode : Button, ICanvasRaycastFilter
{
    public enum NodeState { Locked, TooExpensive, Available, Owned }

    [SerializeField] private Image fill;
    [SerializeField] private Image line;
    [SerializeField] private Image focusFrame;
    [SerializeField] private Image icon;
    [SerializeField] private Image costPlate;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Sprite thinLine;
    [SerializeField] private Sprite thickLine;
    [SerializeField] private Material lightText;
    [SerializeField] private Material darkText;

    public event Action<SkillNode> Lit, Unlit;

    public HeroCatalog.Upgrade Upgrade { get; private set; }
    public NodeState State { get; private set; }
    public int Cost { get; private set; }
    public Color FillColor => fill.color;
    public Color LineColor => line.color;
    public bool IsFocusShown => focusFrame.enabled;

    public void Show(HeroCatalog.Upgrade upgrade, int cost)
    {
        Upgrade = upgrade;
        Cost = cost;
        icon.sprite = upgrade.icon;
        costText.text = cost.ToString();
    }

    public void SetState(NodeState state)
    {
        State = state;
        DoStateTransition(currentSelectionState, true);
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        Select();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        MenuFocus.Clear(gameObject);
    }

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        Lit?.Invoke(this);
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        Unlit?.Invoke(this);
    }

    /// <summary>Only the diamond reacts, not the corners of its box.</summary>
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        var rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 point)) return false;
        point -= rect.rect.center;
        return Mathf.Abs(point.x) + Mathf.Abs(point.y) <= rect.rect.width * 0.5f;
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        if (fill == null || line == null || focusFrame == null || icon == null || costPlate == null || costText == null) return;

        bool canBuy = State == NodeState.Available, owned = State == NodeState.Owned, locked = State == NodeState.Locked;
        bool pressed = state == SelectionState.Pressed && canBuy;

        fill.color = pressed ? MenuPalette.Sky500 : MenuPalette.Ink900;
        line.sprite = owned ? thickLine : thinLine;
        line.color = pressed ? MenuPalette.Sky300 : owned ? MenuPalette.Gold400 : locked ? MenuPalette.Marble700 : MenuPalette.Marble100;
        icon.color = new Color(MenuPalette.Marble100.r, MenuPalette.Marble100.g, MenuPalette.Marble100.b, locked ? 0.3f : 1f);
        focusFrame.enabled = state is SelectionState.Highlighted or SelectionState.Selected or SelectionState.Pressed;
        focusFrame.color = pressed ? MenuPalette.Sky300 : MenuPalette.Marble100;

        costPlate.gameObject.SetActive(!owned && Cost > 0);
        costPlate.color = canBuy ? MenuPalette.Marble100 : MenuPalette.Ink500;
        costText.color = canBuy ? MenuPalette.Ink900 : MenuPalette.Marble300;
        if (lightText != null) costText.fontSharedMaterial = canBuy ? darkText : lightText;
    }
}
