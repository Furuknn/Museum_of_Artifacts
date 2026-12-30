using UnityEngine;

/// <summary>
/// Scales a 1920 x 1080 layout so that all of it stays on screen on wide and tall monitors.
/// The game canvas itself only follows the screen width.
/// </summary>
[ExecuteAlways]
public class FitToScreen : MonoBehaviour
{
    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();
    private void LateUpdate() => Fit();

    private void Fit()
    {
        if (transform.parent is not RectTransform parent) return;
        Vector2 room = parent.rect.size;
        if (room.x <= 0f || room.y <= 0f) return;
        float scale = Mathf.Min(room.x / 1920f, room.y / 1080f);
        var rect = (RectTransform)transform;
        Vector2 size = room / scale;
        if (Mathf.Approximately(rect.localScale.x, scale) && (rect.sizeDelta - size).sqrMagnitude < 0.01f) return;
        rect.localScale = new Vector3(scale, scale, 1f);
        rect.sizeDelta = size;
    }
}
