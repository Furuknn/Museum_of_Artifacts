using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>One key, or the four movement keys. Click a key, or press Enter on the row, then press the new key.</summary>
public class KeyRow : SettingRow, ISubmitHandler
{
    [SerializeField] private KeyCap[] caps;
    [SerializeField] private KeyListener listener;

    private int focus;

    public KeyCap[] Caps => caps;

    public override void Refresh()
    {
        interactable = true;
        foreach (KeyCap cap in caps) cap.Refresh();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (Application.isPlaying) GameSettings.KeyChanged += OnKeyChanged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.KeyChanged -= OnKeyChanged;
    }

    private void OnKeyChanged(GameKey key) => Refresh();

    public void Listen(KeyCap cap) => listener.Listen(cap);

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        // With the keyboard the key that Enter would change is lit; the mouse lights the one under it.
        ShowFocus(eventData is not PointerEventData && !(listener != null && listener.MouseIsActive));
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        ShowFocus(false);
    }

    protected override void Adjust(int direction)
    {
        focus = Mathf.Clamp(focus + direction, 0, caps.Length - 1);
        ShowFocus(true);
    }

    public void OnSubmit(BaseEventData eventData) => Listen(caps[focus]);

    private void ShowFocus(bool on)
    {
        for (int i = 0; i < caps.Length; i++) caps[i].SetLit(on && i == focus);
    }
}
