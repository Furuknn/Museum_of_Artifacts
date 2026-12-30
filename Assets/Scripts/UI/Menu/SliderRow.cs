using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class SliderRow : SettingRow, IDragHandler, IInitializePotentialDragHandler
{
    private const float HandleSize = 24f;

    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform handle;
    [SerializeField] private TextMeshProUGUI valueText;

    private bool dragging;

    public RectTransform Handle => handle;
    public RectTransform Track => track;
    public string ValueText => valueText.text;

    public override void Refresh()
    {
        base.Refresh();
        float t = Mathf.InverseLerp(GameSettings.Min(setting), GameSettings.Max(setting), GameSettings.Get(setting));
        float x = HandleSize / 2f + t * (track.rect.width - HandleSize);
        handle.anchoredPosition = new Vector2(x, handle.anchoredPosition.y);
        fill.sizeDelta = new Vector2(x, fill.sizeDelta.y);
        valueText.text = GameSettings.Text(setting);
    }

    protected override void Adjust(int direction) =>
        GameSettings.Set(setting, GameSettings.Get(setting) + direction * GameSettings.KeyStep(setting));

    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        dragging = false;
        if (!IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;

        // Only the track takes the mouse, with some room around it; the label does not.
        dragging = LocalPoint(eventData, out Vector2 point)
            && point.x > -HandleSize && point.x < track.rect.width + HandleSize;
        if (dragging) SetFrom(point);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragging && LocalPoint(eventData, out Vector2 point)) SetFrom(point);
    }

    private bool LocalPoint(PointerEventData eventData, out Vector2 point)
    {
        bool hit = RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out point);
        point.x -= track.rect.xMin;
        return hit;
    }

    private void SetFrom(Vector2 point)
    {
        float t = Mathf.Clamp01((point.x - HandleSize / 2f) / (track.rect.width - HandleSize));
        GameSettings.Set(setting, Mathf.Lerp(GameSettings.Min(setting), GameSettings.Max(setting), t));
    }
}
