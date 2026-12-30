using TMPro;
using UnityEngine;

/// <summary>Key and name of the thing in front of the player. ThirdPersonController switches this object on and off.</summary>
public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private RectTransform keyPlate;
    [SerializeField] private TextMeshProUGUI label;

    private string shownKey, shownName;

    public string Label => label.text;

    private void LateUpdate()
    {
        IInteractable target = ThirdPersonController.Instance != null ? ThirdPersonController.Instance.CurrentInteractable : null;
        string key = GameSettings.ShortKeyText(GameKey.Interact), what = GameText.Get("prompt", NameOf(target));
        if (key == shownKey && what == shownName) return;

        shownKey = key;
        shownName = what;
        keyText.text = key;
        label.text = what;
        float keyWidth = Mathf.Max(32f, keyText.GetPreferredValues(key).x + 14f);
        float labelWidth = label.GetPreferredValues(what).x;
        keyPlate.sizeDelta = new Vector2(keyWidth, 32f);
        label.rectTransform.anchoredPosition = new Vector2(keyWidth + 20f, label.rectTransform.anchoredPosition.y);
        label.rectTransform.sizeDelta = new Vector2(labelWidth, label.rectTransform.sizeDelta.y);
        ((RectTransform)transform).sizeDelta = new Vector2(keyWidth + labelWidth + 36f, 48f);
    }

    private static string NameOf(IInteractable target) => target switch
    {
        LevelObjectInteraction level => ObjectiveLabel.PlaceName(level.SceneToLoad),
        MuseumPortal => "Museum",
        TreeInteraction => "Skill Tree",
        MuseumEventManager => "Answer",
        CastlePuzzlePiece => "Take",
        CastlePuzzleSlot => "Place",
        EvilPuzzleSymbol => "Choose",
        EvilPuzzleManager => "Confirm",
        FloorPuzzleManager => "Show",
        FloorPuzzleButton => "Press",
        _ => "Interact",
    };
}
