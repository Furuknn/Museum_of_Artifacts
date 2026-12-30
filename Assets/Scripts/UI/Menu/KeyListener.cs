using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Waits for the next key or mouse button and gives it to a KeyCap. Esc cancels, except for Pause, which may use it.
/// A clear blocker covers the screen meanwhile, so the press does nothing else.
/// </summary>
public class KeyListener : MonoBehaviour
{
    [SerializeField] private GameObject blocker;

    public bool IsListening { get; private set; }

    /// <summary>True when the mouse, not the keyboard, moved last.</summary>
    public bool MouseIsActive => Mouse.current != null && Mouse.current.delta.ReadValue() != Vector2.zero;

    public void Listen(KeyCap cap)
    {
        if (!IsListening) StartCoroutine(ListenRoutine(cap));
    }

    private IEnumerator ListenRoutine(KeyCap cap)
    {
        SetListening(cap, true);
        yield return null; // the press that started this is over

        string path = null;
        while (path == null)
        {
            path = PressedPath();
            if (path == null) yield return null;
        }

        if (path != "<Keyboard>/escape" || cap.Key == GameKey.Pause) GameSettings.SetKey(cap.Key, path);
        cap.SetListening(false);

        // Keep the interface quiet until the key is up again.
        while (AnythingHeld()) yield return null;
        yield return null;
        SetListening(cap, false);
    }

    private void SetListening(KeyCap cap, bool on)
    {
        IsListening = on;
        blocker.SetActive(on);
        cap.SetListening(on);
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = !on;
    }

    private void OnDisable()
    {
        if (!IsListening) return;
        StopAllCoroutines();
        IsListening = false;
        blocker.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true;
    }

    private static string PressedPath()
    {
        if (Keyboard.current != null)
            foreach (KeyControl key in Keyboard.current.allKeys)
                if (key != null && key.wasPressedThisFrame && key.keyCode != Key.IMESelected) return "<Keyboard>/" + key.name;

        Mouse mouse = Mouse.current;
        if (mouse == null) return null;
        foreach (ButtonControl button in new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton })
            if (button.wasPressedThisFrame) return "<Mouse>/" + button.name;
        return null;
    }

    private static bool AnythingHeld() =>
        (Keyboard.current != null && Keyboard.current.anyKey.isPressed) ||
        (Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed));
}
