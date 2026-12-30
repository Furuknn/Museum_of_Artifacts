using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

/// <summary>A label whose text never changes, except with the language.</summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedLabel : MonoBehaviour
{
    [SerializeField] private string table = "UI";
    [SerializeField] private string key;
    [SerializeField] private string otherwise; // shown when the table has no such entry

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        Refresh();
    }

    private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

    private void OnLocaleChanged(Locale locale) => Refresh();

    private void Refresh()
    {
        if (!string.IsNullOrEmpty(key)) GetComponent<TMP_Text>().text = GameText.GetEntry(table, key, otherwise);
    }

    /// <summary>Gives a label a text that follows the language.</summary>
    public static void Show(TMP_Text label, string area, string text)
    {
        if (!label.TryGetComponent(out LocalizedLabel localized)) localized = label.gameObject.AddComponent<LocalizedLabel>();
        localized.key = GameText.Key(area, text);
        localized.otherwise = text;
        localized.Refresh();
    }

    /// <summary>Does this for every label of a scene that the area has an entry for.</summary>
    public static void ShowAll(Scene scene, string area)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                if (GameText.Has(area, label.text)) Show(label, area, label.text);
    }
}
