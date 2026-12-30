using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One ability of the HUD: ready, pressed, in use, cooling down or empty.
/// Its line is gold only while the ability can be used; the main attack has no cooldown and stays ivory.
/// HUDManager keeps writing its cooldown into a (hidden) image and a text; this slot reads them.
/// </summary>
public class AbilitySlot : MonoBehaviour
{
    private const float PressTime = 0.12f;

    [SerializeField] private GameKey key;
    [SerializeField] private Image outerFill;
    [SerializeField] private Image frame;
    [SerializeField] private Image chargeLine;
    [SerializeField] private Image innerFill;
    [SerializeField] private Image art;
    [SerializeField] private Image pressTint;
    [SerializeField] private Image innerLine;
    [SerializeField] private Image keyPlate;
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private GameObject timerPlate;
    [SerializeField] private Image cooldownSource;
    [SerializeField] private TextMeshProUGUI cooldownText;

    private bool isEmpty, isCooling;
    private float lastFill, firedAt = -10f, keyWidth;

    /// <summary>The ability has just been used.</summary>
    public event Action Fired;

    public bool IsCooling => isCooling;
    public bool IsInUse { get; set; }
    public bool IsEmpty => isEmpty;
    public string KeyLabel => keyText.text;

    public void Show(HeroCatalog.Ability ability)
    {
        isEmpty = ability == null || ability.icon == null;
        art.sprite = isEmpty ? null : ability.icon;
        Paint();
    }

    public void ShowKey(string text)
    {
        if (keyWidth == 0f) keyWidth = keyPlate.rectTransform.sizeDelta.x;
        HudColor.FitPlate(keyText, keyPlate, text, keyWidth);
    }

    private void OnEnable()
    {
        lastFill = cooldownSource.fillAmount;
        Paint();
    }

    private void Update()
    {
        float left = cooldownSource.fillAmount;
        if (left > lastFill + 0.01f)
        {
            firedAt = Time.time;
            Fired?.Invoke();
            // The text holds whole seconds. A main attack that is ready again within a second only flashes.
            isCooling = int.TryParse(cooldownText.text, out int seconds) && seconds > 1;
        }

        if (left <= 0f) isCooling = false;

        lastFill = left;
        Paint();
    }

    private void Paint()
    {
        bool pressed = !isEmpty && !isCooling && (GameSettings.IsKeyHeld(key) || Time.time - firedAt < PressTime);
        Color ready = key == GameKey.MainAttack ? MenuPalette.Marble100 : MenuPalette.Gold400;

        art.enabled = !isEmpty;
        pressTint.enabled = pressed;
        if (timerPlate.activeSelf != isCooling) timerPlate.SetActive(isCooling);
        chargeLine.enabled = isCooling;
        chargeLine.color = MenuPalette.Marble300;
        chargeLine.fillAmount = 1f - cooldownSource.fillAmount;

        outerFill.color = Alpha(pressed ? MenuPalette.Sky500 : isCooling || isEmpty ? MenuPalette.Ink900 : MenuPalette.Ink500, 0.7f);
        innerFill.color = Alpha(pressed ? MenuPalette.Sky300 : MenuPalette.Ink900, isEmpty ? 0.7f : 0.95f);
        frame.color = isCooling || isEmpty || IsInUse ? MenuPalette.Ink500 : ready;
        art.color = new Color(1f, 1f, 1f, isCooling ? 0.38f : 1f);
        innerLine.color = pressed ? Alpha(MenuPalette.Ink900, 0.25f) : Alpha(MenuPalette.Marble100, isCooling ? 0.06f : 0.18f);
        keyPlate.color = HudColor.PlateColor(pressed);
        keyText.color = pressed ? MenuPalette.Ink900 : isCooling || isEmpty ? MenuPalette.Marble300 : MenuPalette.Marble100;
    }

    private static Color Alpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
