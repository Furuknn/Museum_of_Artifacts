using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KeyCap : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private KeyRow row;
    [SerializeField] private GameKey key;
    [SerializeField] private Image cap;
    [SerializeField] private Image edge;
    [SerializeField] private TextMeshProUGUI label;

    private bool lit;
    private bool listening;

    public GameKey Key => key;
    public string Text => label.text;
    public bool IsListening => listening;

    public void SetLit(bool on)
    {
        lit = on;
        Refresh();
    }

    public void SetListening(bool on)
    {
        listening = on;
        if (on) lit = false;
        Refresh();
    }

    public void Refresh()
    {
        cap.color = listening ? MenuPalette.Sky300 : lit ? MenuPalette.Ink500 : MenuPalette.Ink900;
        edge.enabled = lit && !listening;
        label.color = listening ? MenuPalette.Ink900 : MenuPalette.Marble100;
        label.text = listening ? ". . ." : GameSettings.KeyText(key);
    }

    public void OnPointerEnter(PointerEventData eventData) => SetLit(true);
    public void OnPointerExit(PointerEventData eventData) => SetLit(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) row.Listen(this);
    }

    private void OnDisable()
    {
        lit = listening = false;
    }
}
