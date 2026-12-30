using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Where the player is, how many exhibits are finished and what to do next. All of it comes from the level itself.</summary>
public class ObjectiveLabel : MonoBehaviour
{
    private const float DoneTime = 1.2f;

    [SerializeField] private TextMeshProUGUI locationText;
    [SerializeField] private Image[] exhibits; // Greed, Lypos, Threnos, Dolvaris
    [SerializeField] private GameObject strip;
    [SerializeField] private GameObject tick;
    [SerializeField] private TextMeshProUGUI objectiveText;
    [SerializeField] private TextMeshProUGUI countText;

    private string shownObjective, shownPlace;
    private float doneUntil;
    private bool hadBoss;

    public string Objective => strip.activeSelf ? objectiveText.text : "";
    public string Count => countText.text;
    public int ExhibitsDone { get; private set; }
    public bool IsTicked => tick.activeSelf;

    private void OnEnable()
    {
        shownObjective = shownPlace = null; // the language may be another one now
        doneUntil = 0f;
    }

    public void Look(BossHealthBar boss)
    {
        string place = PauseScreen.Location();
        if (place != shownPlace)
        {
            shownPlace = place;
            shownObjective = null;
            hadBoss = false;
            doneUntil = 0f;
            locationText.text = GameText.Upper(GameText.Get("place", place));
        }

        hadBoss |= boss.HasBoss;
        ShowExhibits();

        string next = NextObjective(place, boss, out string count);
        if (next != "") next = GameText.Get("objective", next);
        if (Time.unscaledTime < doneUntil) return;
        if (shownObjective != null && next != shownObjective && shownObjective != "")
        {
            // Tick the old objective for a moment before the next one appears.
            if (countText.text.Contains(" / ")) countText.text = FullCount(countText.text);
            tick.SetActive(true);
            doneUntil = Time.unscaledTime + DoneTime;
            shownObjective = "";
            return;
        }

        shownObjective = next;
        tick.SetActive(false);
        strip.SetActive(next != "");
        objectiveText.text = next;
        countText.text = count;
    }

    public static string PlaceName(string scene) =>
        string.IsNullOrEmpty(scene) ? "Enter" : char.ToUpperInvariant(scene[0]) + scene[1..].Replace("Scene", "");

    private static string FullCount(string count)
    {
        string total = count[(count.IndexOf('/') + 2)..];
        return total + " / " + total;
    }

    private string NextObjective(string place, BossHealthBar boss, out string count)
    {
        count = "";
        if (place == "Museum") return MuseumObjective();
        if (boss.HasBoss) return "Defeat " + (boss.BossName == "Goblin King" ? "the Goblin King" : boss.BossName);

        SubLevelManager level = SubLevelManager.Instance;
        if (hadBoss || (level != null && level.IsPortalOpen)) return "Enter the portal";

        if (level != null && level.EnemyTotal > 0)
        {
            if (level.EnemiesLeft == 0) return "Find the boss";
            count = $"{level.EnemyTotal - level.EnemiesLeft} / {level.EnemyTotal}";
            return "Defeat the enemies";
        }

        CastlePuzzleManager castle = CastlePuzzleManager.Instance;
        if (castle == null) return "";
        int placed = castle.slots.FindAll(s => s.isActivated).Count;
        if (placed == castle.slots.Count) return "Enter the castle";
        count = $"{placed} / {castle.slots.Count}";
        return "Open the castle gate";
    }

    private static string MuseumObjective()
    {
        MuseumEventManager museum = MuseumEventManager.Instance;
        if (museum == null) return "";
        if (!museum.callAnswered) return "Answer the phone";
        (GameObject door, Light light, string name)[] rooms = Rooms(museum);
        if (IsClosed(rooms[0].door)) return "Touch the apple tree";
        foreach (var room in rooms)
            if (!IsClosed(room.door) && !IsDone(room.door, room.light)) return $"Enter the {room.name} exhibit";
        return "";
    }

    private void ShowExhibits()
    {
        MuseumEventManager museum = MuseumEventManager.Instance;
        if (museum == null) return;
        ExhibitsDone = 0;
        (GameObject door, Light light, string)[] rooms = Rooms(museum);
        for (int i = 0; i < rooms.Length; i++)
        {
            bool done = IsDone(rooms[i].door, rooms[i].light);
            if (done) ExhibitsDone++;
            exhibits[i].color = done ? MenuPalette.Ink900 : MenuPalette.Marble300;
        }
    }

    private static (GameObject, Light, string)[] Rooms(MuseumEventManager m) => new[]
    {
        (m.greedDoor, m.greedLight, "Greed"), (m.lyposDoor, m.lyposLight, "Lypos"),
        (m.threnosDoor, m.threnosLight, "Threnos"), (m.dolvarisDoor, m.dolvarisLight, "Dolvaris"),
    };

    // MuseumEventManager opens a door for a room to visit and switches its light off again when the player comes back.
    private static bool IsClosed(GameObject door) => door != null && door.activeSelf;
    private static bool IsDone(GameObject door, Light light) => !IsClosed(door) && light != null && !light.gameObject.activeSelf;
}
