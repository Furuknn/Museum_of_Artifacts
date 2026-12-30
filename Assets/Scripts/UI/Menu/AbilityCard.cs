using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One ability: with its description and key (Skills), or with its numbers and a choice (Loadout).</summary>
public class AbilityCard : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private CanvasGroup iconGroup;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private TextMeshProUGUI[] statLabels;
    [SerializeField] private TextMeshProUGUI[] statValues;
    [SerializeField] private ChoiceButton button; // only in Loadout

    public ChoiceButton Button => button;
    public string Name => nameText.text;
    public string Key => keyText.text;

    public void ShowInfo(HeroCatalog.Hero hero, HeroCatalog.Ability ability, GameKey key)
    {
        icon.sprite = ability.icon;
        nameText.text = ability.Name;
        description.text = hero.Fill(ability.Description);
        keyText.text = GameSettings.KeyText(key);
    }

    public void ShowChoice(HeroCatalog.Hero hero, HeroCatalog.Ability ability, bool chosen)
    {
        icon.enabled = !ability.locked;
        icon.sprite = ability.icon;
        lockIcon.SetActive(ability.locked);
        iconGroup.alpha = ability.locked ? 0.55f : 1f;

        nameText.text = ability.Name;
        nameText.color = ability.locked ? MenuPalette.Marble700 : MenuPalette.Marble100;
        nameText.rectTransform.anchoredPosition = new Vector2(142, ability.locked ? -61 : -20);

        for (int i = 0; i < statLabels.Length; i++)
        {
            bool has = !ability.locked && i < ability.stats.Length;
            statLabels[i].text = has ? ability.stats[i].Label : "";
            statValues[i].text = has ? hero.Fill(ability.stats[i].value) : "";
        }

        button.interactable = !ability.locked;
        button.IsChosen = chosen;
    }
}
