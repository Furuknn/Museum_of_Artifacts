using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Name and health of the boss that is alive in the level.</summary>
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private CanvasGroup bar;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image fill;
    [SerializeField] private Image trail;

    private Component boss;

    public string BossName { get; private set; }
    public bool HasBoss => boss != null && Health() > 0f;
    public bool IsShown => bar.alpha > 0f;

    /// <summary>Looks for a boss. Called a few times per second.</summary>
    public void Look()
    {
        if (HasBoss) return;
        boss = null;
        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (enemy.isBoss && !enemy.isDead) boss = enemy;
        foreach (LyposBoss lypos in FindObjectsByType<LyposBoss>(FindObjectsSortMode.None))
            if (lypos._bossAwake) boss = lypos;

        if (boss == null) return;
        BossName = boss is LyposBoss ? "Lypos" : boss is ThrenosController ? "Threnos" : "Goblin King";
        nameText.text = GameText.Upper(GameText.Get("boss", BossName));
        fill.fillAmount = trail.fillAmount = 1f;
    }

    private void Update()
    {
        bar.alpha = HasBoss ? 1f : 0f;
        if (!HasBoss) return;
        float target = Health();
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, 2f * Time.deltaTime);
        trail.fillAmount = Mathf.Max(fill.fillAmount, Mathf.MoveTowards(trail.fillAmount, target, 0.25f * Time.deltaTime));
    }

    private float Health()
    {
        if (boss is EnemyBase enemy)
        {
            if (enemy.isDead) return 0f;
            // An enemy gets its health in Start, one frame after it appears.
            return enemy.didStart ? enemy.GetHealthPercent() : 1f;
        }

        return boss is LyposBoss lypos ? lypos.GetHealthPercent() : 0f;
    }
}
