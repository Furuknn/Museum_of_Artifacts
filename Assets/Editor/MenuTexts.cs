using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

/// <summary>
/// Texts of the interface in English and Turkish. Entries that a table already has are left as they are,
/// so translations can be changed in Window > Asset Management > Localization Tables.
/// </summary>
public static class MenuTexts
{
    /// <summary>Area, then English and Turkish in turn. The key is made by GameText.Key.</summary>
    private static readonly (string area, string[] texts)[] Interface =
    {
        ("mainMenu", new[] { "CONTINUE", "DEVAM ET", "Version 4.0 Beta", "Sürüm 4.0 Beta" }),
        ("dialog", new[] { "QUIT THE GAME?", "OYUNDAN ÇIKILSIN MI?", "CANCEL", "VAZGEÇ" }),
        ("settings", new[]
        {
            "GAMEPLAY", "OYNANIŞ", "KEYBOARD + MOUSE", "KLAVYE + FARE", "AUDIO", "SES", "VIDEO", "GÖRÜNTÜ", "GRAPHICS", "GRAFİK", "REVERT", "GERİ AL",
            "Field of View", "Görüş Açısı", "Camera Shake", "Kamera Sarsıntısı", "Crosshair", "Nişangah",
            "Enemy Health Bars", "Düşman Can Barları", "Language", "Dil",
            "Mouse Sensitivity", "Fare Hassasiyeti", "Invert Vertical Look", "Dikey Bakışı Ters Çevir", "Move", "Hareket", "Jump", "Zıpla",
            "Sprint", "Koş", "Interact", "Etkileşim", "Main Attack", "Ana Saldırı", "Secondary Ability", "İkincil Yetenek", "Ultimate Ability", "Ulti", "Pause", "Duraklat",
            "Master Volume", "Ana Ses", "Music", "Müzik", "Effects", "Efektler", "Interface", "Arayüz", "Mute in Background", "Arka Planda Sesi Kapat",
            "Display Mode", "Görüntü Modu", "Resolution", "Çözünürlük", "Frame Rate Limit", "Kare Hızı Sınırı", "V-Sync", "Dikey Eşitleme", "Brightness", "Parlaklık",
            "Quality", "Kalite", "Shadows", "Gölgeler", "Textures", "Kaplamalar", "Anti-aliasing", "Kenar Yumuşatma", "Bloom", "Işık Parlaması", "Motion Blur", "Hareket Bulanıklığı",
        }),
        ("option", new[]
        {
            "Fullscreen", "Tam Ekran", "Borderless", "Kenarlıksız", "Windowed", "Pencere", "Unlimited", "Sınırsız",
            "Performant", "Performans", "Balanced", "Dengeli", "High Fidelity", "Yüksek Kalite", "Off", "Kapalı", "Low", "Düşük", "Medium", "Orta", "High", "Yüksek",
        }),
        ("key", new[]
        {
            "Left Mouse", "Sol Tık", "Right Mouse", "Sağ Tık", "Middle Mouse", "Orta Tık", "Mouse 4", "Fare 4", "Mouse 5", "Fare 5",
            "Space", "Boşluk", "Up", "Yukarı", "Down", "Aşağı", "Left", "Sol", "Right", "Sağ",
            "Left Shift", "Sol Shift", "Right Shift", "Sağ Shift", "Left Control", "Sol Ctrl", "Right Control", "Sağ Ctrl", "Left Alt", "Sol Alt", "Right Alt", "Sağ Alt",
        }),
        ("select", new[] { "OVERVIEW", "GENEL", "SKILLS", "YETENEKLER", "LOADOUT", "DONANIM", "START RUN", "BAŞLA", "Age", "Yaş", "Weapon", "Silah", "Health", "Can" }),
        ("stat", new[] { "DAMAGE", "HASAR", "DURATION", "ETKİ SÜRESİ", "COOLDOWN", "BEKLEME SÜRESİ", "RADIUS", "ETKİ ALANI", "DASH RANGE", "ATILMA MESAFESİ" }),
        ("pauseMenu", new[] { "PAUSED", "DURAKLATILDI", "QUIT TO DESKTOP", "MASAÜSTÜNE DÖN", "Location", "Konum", "Weapon", "Silah", "Ability", "Yetenek", "Skill points", "Yetenek puanı", "None", "Yok" }),
        ("skillCard", new[] { "Cost", "Bedel", "Points", "Puan" }),
        ("upgrade", new[]
        {
            "Damage", "Hasar", "Projectile speed", "Mermi hızı", "Double damage", "Çift hasar", "Cooldown", "Bekleme süresi", "Range", "Menzil", "Surface area", "Yüzey alanı",
            "Duration", "Etki süresi", "Tick interval", "Hasar aralığı", "Camera resistance", "Kamera direnci", "Slow down", "Yavaşlama", "Radius", "Etki alanı",
            "Stun time", "Sersemletme süresi", "Spin speed", "Dönüş hızı", "Movement speed", "Hareket hızı", "Healing", "İyileşme", "Immunity", "Dokunulmazlık", "Deflect", "Yansıtma",
        }),
        ("hud", new[] { "Lv", "Sv", "SKILL POINT", "YETENEK PUANI", "SKILL POINTS", "YETENEK PUANI" }),
        ("place", new[] { "Museum", "Müze" }),
        ("boss", new[] { "Goblin King", "Goblin Kralı" }),
        ("prompt", new[]
        {
            "Museum", "Müze", "Skill Tree", "Yetenek Ağacı", "Answer", "Cevapla", "Take", "Al", "Place", "Yerleştir", "Choose", "Seç", "Confirm", "Onayla",
            "Show", "Göster", "Press", "Bas", "Interact", "Etkileşim", "Enter", "Gir",
        }),
        ("objective", new[]
        {
            "Answer the phone", "Telefonu cevapla", "Touch the apple tree", "Elma ağacına dokun",
            "Enter the Greed exhibit", "Greed sergisine gir", "Enter the Lypos exhibit", "Lypos sergisine gir",
            "Enter the Threnos exhibit", "Threnos sergisine gir", "Enter the Dolvaris exhibit", "Dolvaris sergisine gir",
            "Defeat the enemies", "Düşmanları yen", "Find the boss", "Boss'u bul", "Defeat the Goblin King", "Goblin Kralı'nı yen", "Defeat Lypos", "Lypos'u yen", "Defeat Threnos", "Threnos'u yen",
            "Enter the portal", "Portala gir", "Open the castle gate", "Kale kapısını aç", "Enter the castle", "Kaleye gir",
        }),
        ("gameOver", new[] { "YOU DIED", "ÖLDÜN", "End of Demo\nThanks for Playing", "Demonun Sonu\nOynadığın İçin Teşekkürler" }),
        ("dolvaris", new[]
        {
            "Choose your character", "Karakterini seç", "Restart", "Yeniden Başla", "- YOU LOST -", "- KAYBETTİN -", "~ YOU WON ~", "~ KAZANDIN ~",
            "Skip Turn (+1 Move)", "Turu Geç (+1 Hamle)", "Zaddy: 1.2x Defence Bonus", "Zaddy: 1.2x Savunma Bonusu", "Harper: 1.2x Damage Bonus", "Harper: 1.2x Hasar Bonusu",
            "ACTION", "AKSİYON", "FATE", "KADER",
            "L E T ' S   S T A R T", "B A Ş L I Y O R U Z", "Cards over! Shuffling new deck...", "Kartlar bitti! Yeni deste karılıyor...",
            "COUNTDOWNS DESTROYED!", "GERİ SAYIMLAR YOK EDİLDİ!", "Moves", "Hamle", "Cards", "Kart", "Max Defense!", "Tam Savunma!", "Defense", "Savunma",
            "Max Heal!", "Tam İyileşme!", "Heal", "İyileşme", "BLOCKED!", "ENGELLENDİ!", "COMBO DAMAGE!", "KOMBO HASARI!", "True Damage!", "Gerçek Hasar!", "Damage", "Hasar",
        }),
    };

    /// <summary>What an ability does, on its card in Character Select. The numbers in braces come from the weapon stats.</summary>
    private static readonly string[] Abilities =
    {
        "Light Beam", "Durmaksızın mavi ışınlar gönderir. Tek hedefe düşük hasar verir.",
        "Expanding Beam", "İlerledikçe genişleyen bir ışın fırlatır. Her şeyi delip geçer, alan hasarı verir.",
        "Light Bomb", "Basılı tutarak nişan al, bırakarak fırlat. Çarpınca patlar, {bombTick} saniyede bir alan hasarı verir.",
        "Asteroid Destroyer", "{ultimateDuration} saniye süren güçlü bir kırmızı ışın ateşler. Zamanla yüksek alan hasarı verir.",
        "Punishing Bonk", "Copu sağa sola savurur. Orta düzey alan hasarı verir.",
        "Power Smash", "Havaya sıçrayıp copu yere indirir. Alan hasarı verir, düşmanları {smashGroundStunTime} saniye sersemletir.",
        "Judgement Call", "Copla kendi etrafında döner. Hareket hızı kazandırır, sürekli alan hasarı verir.",
        "Night-Dash", "{dashRange}m ileri atılır. Yoldaki düşmanları savurur, alan hasarı verir.",
        "Access Denied", "Diğer elle bir SWAT kalkanı açar. {shieldDuration} saniye boyunca hasar almazsın.",
    };

    private static readonly Dictionary<string, string> Upgrades = new()
    {
        ["smashGroundUpg01"] = "Yıkıcı Darbe'nin hasarını %25 artır",
        ["smashGroundUpg02"] = "Yıkıcı Darbe'nin bekleme süresini %20 azalt",
        ["smashGroundUpg03"] = "Yıkıcı Darbe'nin etki alanını %25 artır",
        ["smashGroundUpg04"] = "Yıkıcı Darbe'nin sersemletme süresini %30 artır",
        ["spinUpg01"] = "Topaç'ın etki süresini %20 artır",
        ["spinUpg02"] = "Topaç'ın dönüş hızını %15 artır",
        ["spinUpg03"] = "Topaç sırasındaki hareket hızını %100 artır",
        ["spinUpg04"] = "Topaç aktifken canın yenilenir",
        ["dashUpg01"] = "İçinden Geç yeteneğinin hasarını %30 artır",
        ["dashUpg02"] = "İçinden Geç yeteneğinin bekleme süresini %25 azalt",
        ["dashUpg03"] = "İçinden Geç yeteneğinin menzilini %40 artır",
        ["dashUpg04"] = "Atılırken hasar almazsın",
        ["stickUltUpg01"] = "Erişim Engellendi yeteneğinin etki süresini %50 artır",
        ["stickUltUpg02"] = "Kalkana gelen hasarı geri yansıt",
        ["stickUltUpg03"] = "Erişim Engellendi yeteneğinin bekleme süresini %30 azalt",
        ["stickUltUpg04"] = "Erişim Engellendi yeteneğinin yavaşlatma etkisini kaldır",
    };

    /// <summary>The riddles on the doors of Lypos are written in Turkish in the scene. Turkish, then English.</summary>
    private static readonly string[] Doors =
    {
        "Sağdaki kapı doğru söylüyorsa, sağdaki doğru kapıdır.", "If the door on the right tells the truth, the right one is the correct door.",
        "Soldaki yalan söylüyorsa, doğru kapı benim.", "If the one on the left is lying, I am the correct door.",
        "Sağdaki kapı yalan söylüyor.", "The door on the right is lying.",
        "Soldaki kapı doğru söylüyorsa, doğru kapı benim.", "If the door on the left tells the truth, I am the correct door.",
        "Sarı kapı doğru söylüyorsa, doğru kapı benim.", "If the yellow door tells the truth, I am the correct door.",
        "Mavi kapı yalan söylüyor.", "The blue door is lying.",
        "Kırmızı kapıdan geç.", "Go through the red door.",
        "Soldaki kapı doğru söylüyor.", "The door on the left tells the truth.",
        "Soldaki kapı yalan söylüyor.", "The door on the left is lying.",
        "Ortadaki kapı yalan söylüyor.", "The door in the middle is lying.",
        "Mavi kapıdan geç.", "Go through the blue door.",
        "Ortadaki kapı doğru söylüyor.", "The door in the middle tells the truth.",
        "Kırmızı yalan söylüyorsa ben doğru kapıyım.", "If the red one is lying, I am the correct door.",
        "Mavi doğru söylüyor", "The blue one tells the truth.",
        "Ben doğru kapıyım.", "I am the correct door.",
        "Yeşil kapıdan geç.", "Go through the green door.",
        "Doğru kapı ikinci olanımız.", "The correct door is the second one of us.",
        "Sarı kapı doğru söylüyor.", "The yellow door tells the truth.",
        "Doğru kapı kırmızıdır.", "The correct door is the red one.",
        "Sarı kapı doğru söylüyorsa, sağdaki kapı da doğru söylüyordur.", "If the yellow door tells the truth, the door on the right does too.",
        "İkinci kapı doğru söylüyor.", "The second door tells the truth.",
        "Doğru kapı kırmızı.", "The correct door is red.",
        "Mavi kapı doğru söylüyor.", "The blue door tells the truth.",
        "Yeşil kapı yalan söylüyor.", "The green door is lying.",
        "Doğru kapı sarı.", "The correct door is yellow.",
        "Yeşil kapı doğru söylüyor.", "The green door tells the truth.",
        "Turuncu kapı yalan söylüyor.", "The orange door is lying.",
        "Turuncu kapı doğru söylüyor.", "The orange door tells the truth.",
        "Doğru kapı benim.", "I am the correct door.",
        "Doğru kapı turuncu.", "The correct door is orange.",
        "Sarı kapı yalan söylüyor.", "The yellow door is lying.",
        "Doğru kapı kırmızı değil.", "The correct door is not red.",
    };

    public static void Write(HeroCatalog catalog)
    {
        foreach (var (area, texts) in Interface)
            for (int i = 0; i < texts.Length; i += 2) Add("UI", GameText.Key(area, texts[i]), texts[i], texts[i + 1]);
        for (int i = 0; i < Doors.Length; i += 2) Add("UI", GameText.Key("door", Doors[i]), Doors[i + 1], Doors[i]);
        Add("SkillTree", "skillTree.pointAvailable", "SKILL POINT AVAILABLE", "YETENEK PUANIN MEVCUT");

        foreach (HeroCatalog.Ability ability in AbilitiesOf(catalog).Where(a => a.description != ""))
            Add("UI", GameText.Key("ability", ability.name), ability.description, Abilities[System.Array.IndexOf(Abilities, ability.name) + 1]);
        foreach (HeroCatalog.Upgrade upgrade in AbilitiesOf(catalog).Where(a => a.upgrades != null).SelectMany(a => a.upgrades).Where(u => u.isReady))
            if (Upgrades.TryGetValue(upgrade.descriptionKey.Split('.').Last(), out string turkish)) Add("SkillTree", upgrade.descriptionKey, upgrade.description, turkish);

        // Slips of the pen in two older entries.
        Correct("SkillTree", "skillTree.flashlight.wideUpg05", "artıt", "artır");
        Correct("SkillTree", "skillTree.flashlight.bombUpg04", "etki süresinin", "etki süresini");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Connects every fixed label under the root whose English text belongs to one of the areas.</summary>
    public static void Connect(GameObject root, params string[] areas)
    {
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.GetComponent<LocalizedLabel>() != null) continue;
            (string table, string key) = areas.Select(a => FindKey(a + ".", label.text)).FirstOrDefault(k => k.key != null);
            if (key == null) continue;
            var so = new SerializedObject(label.gameObject.AddComponent<LocalizedLabel>());
            so.FindProperty("table").stringValue = table;
            so.FindProperty("key").stringValue = key;
            so.FindProperty("otherwise").stringValue = label.text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static (string table, string key) FindKey(string area, string english)
    {
        foreach (string table in new[] { "UI", "SkillTree" })
            foreach (StringTableEntry entry in Table(table, "en").Values)
                if (entry.Value == english && entry.Key.StartsWith(area)) return (table, entry.Key);
        return default;
    }

    /// <summary>Command line: every riddle and Dolvaris text has both languages, and its font has the letters.</summary>
    public static void CheckLevels()
    {
        int bad = 0, seen = 0;
        void Look(string what, string area, string text, TMP_FontAsset font)
        {
            seen++;
            string key = GameText.Key(area, text);
            foreach (string code in new[] { "en", "tr" })
            {
                string value = Table("UI", code).GetEntry(key)?.Value;
                if (!string.IsNullOrEmpty(value) && font.HasCharacters(value, out uint[] _, true, true)) continue;
                bad++;
                Debug.Log($"[MenuTexts] BAD {what} {code}: {text} = {value} ({font.name})");
            }
        }

        EditorSceneManager.OpenScene("Assets/Scenes/LevelScenes/lyposScene.unity");
        var doors = Object.FindFirstObjectByType<DoorPuzzleManager>(FindObjectsInactive.Include);
        foreach (string hint in new[] { doors.doubleHints, doors.tripleHints, doors.quadraHints, doors.pentaHints }.SelectMany(g => g).SelectMany(g => g.doors))
            Look("door", "door", hint, doors.doors[0].hint.font);

        EditorSceneManager.OpenScene("Assets/Scenes/LevelScenes/dolvarisScene.unity");
        foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (Table("UI", "en").GetEntry(GameText.Key("dolvaris", label.text)) != null) Look(label.name, "dolvaris", label.text, label.font);
            else Debug.Log($"[MenuTexts] not translated in Dolvaris: {label.transform.parent.name}/{label.name} = {label.text}");
        var game = Object.FindFirstObjectByType<CardGameManager>(FindObjectsInactive.Include);
        foreach (string text in Interface.First(i => i.area == "dolvaris").texts.Where((_, i) => i % 2 == 0)) Look("card effect", "dolvaris", text, game.cardEffect.font);
        Debug.Log($"[MenuTexts] RESULT {seen} texts, {bad} bad");
    }

    private static IEnumerable<HeroCatalog.Ability> AbilitiesOf(HeroCatalog catalog) =>
        catalog.heroes.Where(h => h.secondaries.Length > 0).SelectMany(h => h.secondaries.Prepend(h.mainAttack).Append(h.ultimate));

    private static StringTable Table(string name, string code) => (StringTable)LocalizationEditorSettings.GetStringTableCollection(name).GetTable(code);

    private static void Add(string table, string key, string english, string turkish)
    {
        foreach (var (code, text) in new[] { ("en", english), ("tr", turkish) })
        {
            StringTable strings = Table(table, code);
            if (!string.IsNullOrEmpty(strings.GetEntry(key)?.Value)) continue;
            strings.AddEntry(key, text);
            EditorUtility.SetDirty(strings);
            EditorUtility.SetDirty(strings.SharedData);
        }
    }

    private static void Correct(string table, string key, string wrong, string right)
    {
        StringTable strings = Table(table, "tr");
        StringTableEntry entry = strings.GetEntry(key);
        if (entry == null || !entry.Value.Contains(wrong)) return;
        entry.Value = entry.Value.Replace(wrong, right);
        EditorUtility.SetDirty(strings);
    }
}
