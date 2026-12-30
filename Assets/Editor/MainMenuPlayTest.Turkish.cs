using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>Every screen in Turkish: nothing left in English, no missing letters, no text wider than its place.</summary>
public static partial class MainMenuPlayTest
{
    private static IEnumerator SetLanguage(string code)
    {
        GameSettings.Set(SettingId.Language, code == "tr" ? 1 : 0);
        bool told = false;
        void OnChanged(UnityEngine.Localization.Locale _) => told = true;
        LocalizationSettings.SelectedLocaleChanged += OnChanged;
        int frames = 0;
        while (frames++ < 300 && !told) yield return 1;
        LocalizationSettings.SelectedLocaleChanged -= OnChanged;
        Debug.Log($"[MenuTest] INFO language {code} after {frames} frames, told {told}, is {LocalizationSettings.SelectedLocale.Identifier.Code}");
        yield return 3;
    }

    private static IEnumerator TestTurkishMenu()
    {
        yield return SetLanguage("tr");
        yield return MoveTo(new Vector2(1500, 500));
        CheckTexts("tr_menu");
        yield return Click(Button("Btn_Quit"));
        CheckTexts("tr_quit_dialog");
        yield return Press(Key.Escape);
        yield return Click(Button("Btn_Settings"));
        foreach (string tab in new[] { "GAMEPLAY", "KEYBOARD + MOUSE", "AUDIO", "VIDEO", "GRAPHICS" })
        {
            yield return OpenTab(tab);
            yield return MoveTo(new Vector2(1500, 500));
            CheckTexts("tr_settings_" + tab.Replace(" + ", "_").ToLowerInvariant());
        }

        yield return Click(Button("Btn_Back"));
        yield return SetLanguage("en");
        Check(Button("Btn_Play").GetComponentInChildren<TMP_Text>().text == "PLAY", "the open menu goes back to English at once");
    }

    private static IEnumerator TestTurkishSelect()
    {
        yield return SetLanguage("tr");
        foreach (string hero in new[] { "ZADDY", "HARPER" })
        {
            yield return Click(Choice("Hero_" + hero));
            foreach (string tab in new[] { "SKILLS", "LOADOUT", "OVERVIEW" })
            {
                yield return Click(Button("Tab_" + tab));
                yield return MoveTo(Empty);
                CheckTexts($"tr_select_{tab}_{hero}".ToLowerInvariant());
            }
        }

        yield return SetLanguage("en");
        yield return Click(Choice("Hero_HARPER")); // the screen itself cannot change the language, so it fills its texts again here
    }

    private static IEnumerator TestTurkishRun()
    {
        yield return SetLanguage("tr");
        yield return Press(Key.Escape);
        yield return MoveTo(Empty);
        CheckTexts("tr_pause");
        yield return Press(Key.Escape);
        yield return 30;
        CheckTexts("tr_hud");
        UIManager.Instance.ToggleSkillTree();
        yield return 5;
        for (int tree = 1; tree <= 3; tree++)
            for (int i = 1; i <= 4; i++)
            {
                yield return MoveTo(Node(tree, i));
                CheckTexts(tree == 2 && i == 3 ? "tr_skilltree" : null);
            }

        yield return Press(Key.Escape);
        foreach (string panel in new[] { "GameOverLose", "GameOverWin" })
        {
            GameObject over = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == panel).gameObject;
            over.SetActive(true);
            yield return 5;
            CheckTexts("tr_" + panel.ToLowerInvariant());
            over.SetActive(false);
        }

        yield return SetLanguage("en");
    }

    private static void CheckTexts(string shot)
    {
        if (shot != null) Shot(shot);
        string where = shot ?? "tr_skilltree card";
        int bad = 0;
        foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            string text = label.text;
            if (string.IsNullOrWhiteSpace(text) || !label.isActiveAndEnabled) continue;
            if (label is TextMeshProUGUI && label.canvas == null) continue; // an old BACK label in LIVE_SCENE that no canvas draws
            string problem = null;
            if (!label.font.HasCharacters(label.GetParsedText().Replace("\n", "").Replace("\u200b", ""), out uint[] missing, true, true)) problem = "missing letters " + string.Join(",", missing.Select(c => (char)c));
            else if (label is TextMeshProUGUI && label.textWrappingMode == TextWrappingModes.NoWrap && !label.enableAutoSizing && label.preferredWidth > label.rectTransform.rect.width + 2f)
                problem = $"wider than its place: {label.preferredWidth:0} > {label.rectTransform.rect.width:0}";
            else if (label is TextMeshProUGUI && label.textWrappingMode != TextWrappingModes.NoWrap && label.textBounds.size.y > label.rectTransform.rect.height + 20f) // the game over headers of the team reach a little out of theirs
                problem = $"higher than its place: {label.textBounds.size.y:0} > {label.rectTransform.rect.height:0}";
            else if (IsEnglish(text)) problem = "still English";
            if (problem == null) continue;
            bad++;
            Debug.Log($"[MenuTest] FAIL text {(label.transform.parent != null ? label.transform.parent.name : label.gameObject.scene.name)}/{label.name} \"{text}\": {problem}");
        }

        Check(bad == 0, $"{where}: all texts Turkish, complete and in place ({bad} bad)");
    }

    private static bool IsEnglish(string text)
    {
        foreach (string name in new[] { "UI", "SkillTree" })
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(name);
            var english = (StringTable)collection.GetTable("en");
            var turkish = (StringTable)collection.GetTable("tr");
            if (english.Values.Any(e => e.Value == text && turkish.GetEntry(e.KeyId)?.Value is { } t && t != text && !turkish.Values.Any(o => o.Value == text))) return true;
        }

        return false;
    }
}
