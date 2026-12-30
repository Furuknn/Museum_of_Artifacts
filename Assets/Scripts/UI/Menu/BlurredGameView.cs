using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows a blurred still of what the camera saw at the moment this object was enabled.</summary>
[RequireComponent(typeof(RawImage))]
public class BlurredGameView : MonoBehaviour
{
    private RenderTexture picture;

    private void OnEnable()
    {
        Camera cam = Camera.main;
        var image = GetComponent<RawImage>();
        image.enabled = cam != null;
        if (cam == null) return;

        RenderTexture view = RenderTexture.GetTemporary(960, 960 * Screen.height / Mathf.Max(1, Screen.width), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture before = cam.targetTexture;
        cam.targetTexture = view;
        cam.Render();
        cam.targetTexture = before;

        // Halving a few times and scaling back up is a soft, cheap blur.
        RenderTexture current = view;
        for (int i = 0; i < 4; i++) current = Copy(current, current.width / 2, current.height / 2);
        for (int i = 0; i < 3; i++) current = Copy(current, current.width * 2, current.height * 2);
        picture = current;
        image.texture = picture;
    }

    private void OnDisable()
    {
        GetComponent<RawImage>().texture = null;
        if (picture != null) RenderTexture.ReleaseTemporary(picture);
        picture = null;
    }

    private static RenderTexture Copy(RenderTexture from, int width, int height)
    {
        from.filterMode = FilterMode.Bilinear;
        RenderTexture to = RenderTexture.GetTemporary(Mathf.Max(1, width), Mathf.Max(1, height), 0, from.format, RenderTextureReadWrite.sRGB);
        to.filterMode = FilterMode.Bilinear;
        Graphics.Blit(from, to);
        RenderTexture.ReleaseTemporary(from);
        return to;
    }
}
