using System;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// What the menus show about the heroes. Texts may hold {fields} of the hero's weapon stats,
/// so a balance change in the stats asset also changes the numbers on screen.
/// </summary>
public class HeroCatalog : ScriptableObject
{
    public Hero[] heroes;

    [Serializable]
    public class Hero
    {
        public string name;
        public int gameIndex; // place in GameManager.characters
        public int age;
        public string weapon;
        public Sprite portrait;
        public PlayerStatisticsSO stats;
        public ScriptableObject weaponStats;
        public Ability mainAttack;
        public Ability[] secondaries;
        public Ability ultimate;

        public string Weapon => GameText.Get("UI.heroWeapon.desc", weapon);

        public string Fill(string text) => Regex.Replace(text, @"\{(\w+)\}", match =>
        {
            FieldInfo field = weaponStats.GetType().GetField(match.Groups[1].Value);
            return field == null ? match.Value : Convert.ToSingle(field.GetValue(weaponStats)).ToString("0.##", CultureInfo.InvariantCulture);
        });
    }

    [Serializable]
    public class Ability
    {
        public string key; // value of the "SelectedAbility" pref
        public string nameKey; // the entry reads "Main Ability: Light Beam"
        public string name;
        public string description;
        public Sprite icon;
        public bool locked;
        public Stat[] stats;
        public Upgrade[] upgrades; // the eight nodes of its skill tree

        public string Name
        {
            get
            {
                string text = GameText.GetEntry("UI", nameKey, name);
                int colon = text.IndexOf(':');
                return colon < 0 ? text : text[(colon + 1)..].Trim();
            }
        }

        public string Description => GameText.GetEntry("UI", GameText.Key("ability", name), description);
    }

    [Serializable]
    public class Upgrade
    {
        public string id; // name in SkillTreeManager, which holds the cost and the effect
        public string title;
        public string value;
        public string description;
        public Sprite icon;
        public int needs = -1; // index of the upgrade before it, -1 for the first of a branch
        public bool isReady; // false: the game has no effect for it yet
        public string descriptionKey; // in the SkillTree table

        public string Title => GameText.Get("upgrade", title);
        public string Description => isReady ? GameText.GetEntry("SkillTree", descriptionKey, description) : "";
    }

    [Serializable]
    public class Stat
    {
        public string label;
        public string value;

        public string Label => GameText.Get("stat", label);
    }

    public Hero FindByGameIndex(int index) => Array.Find(heroes, h => h.gameIndex == index);
}
