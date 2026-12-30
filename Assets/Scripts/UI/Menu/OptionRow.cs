using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OptionRow : SettingRow, IPointerClickHandler
{
    [SerializeField] private Image previous;
    [SerializeField] private Image next;
    [SerializeField] private RectTransform previousArea;
    [SerializeField] private RectTransform nextArea;
    [SerializeField] private TextMeshProUGUI valueText;

    public RectTransform PreviousArea => previousArea;
    public RectTransform NextArea => nextArea;
    public string ValueText => valueText.text;

    public override void Refresh()
    {
        base.Refresh();
        int value = GameSettings.GetInt(setting);
        valueText.text = GameText.Get("option", GameSettings.Text(setting));
        SetArrow(previous, value > 0);
        SetArrow(next, value < GameSettings.Options(setting).Length - 1);
    }

    private static void SetArrow(Image arrow, bool usable)
    {
        Color color = MenuPalette.Marble100;
        color.a = usable ? 1f : 0.15f;
        arrow.color = color;
    }

    protected override void Adjust(int direction) =>
        GameSettings.Set(setting, GameSettings.GetInt(setting) + direction);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;
        if (Hits(previousArea, eventData)) Adjust(-1);
        else if (Hits(nextArea, eventData)) Adjust(1);
    }

    private static bool Hits(RectTransform area, PointerEventData eventData) =>
        RectTransformUtility.RectangleContainsScreenPoint(area, eventData.position, eventData.pressEventCamera);
}
