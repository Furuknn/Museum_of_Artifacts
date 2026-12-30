using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ToggleRow : SettingRow, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private Image box;
    [SerializeField] private Image boxEdge;
    [SerializeField] private Image tick;

    public bool IsOn => tick.enabled;

    public override void Refresh()
    {
        base.Refresh();
        bool on = GameSettings.GetBool(setting);
        box.color = on ? MenuPalette.Marble100 : MenuPalette.Ink900;
        boxEdge.color = on ? MenuPalette.Marble100 : MenuPalette.Marble300;
        tick.enabled = on;
    }

    protected override void Adjust(int direction) => GameSettings.Set(setting, direction > 0 ? 1f : 0f);

    private void Flip()
    {
        if (IsInteractable()) GameSettings.Set(setting, GameSettings.GetBool(setting) ? 0f : 1f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Flip();
    }

    public void OnSubmit(BaseEventData eventData) => Flip();
}
