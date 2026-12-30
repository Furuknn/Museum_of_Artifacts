using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The mark in the middle of the screen. The ticks close in and turn red over an enemy in reach, jump outward with
/// every attack, a cross appears for each hit, and corners replace the ticks over something to interact with.
/// </summary>
public class Crosshair : MonoBehaviour
{
    public enum Aim { Nothing, Enemy, Interactable }

    private const float Gap = 13f, EnemyGap = 11f, KickSize = 8f; // centre of the screen to the middle of a tick
    private const float HitTime = 0.22f;
    private const int SeenLayers = 1 << 0 | 1 << 3 | 1 << 6 | 1 << 7; // Default, Ground, Wall, Enemy: what the flashlight aims at

    [SerializeField] private CanvasGroup all;
    [SerializeField] private RectTransform[] ticks; // up, down, left, right
    [SerializeField] private Graphic[] coloured;
    [SerializeField] private CanvasGroup corners;
    [SerializeField] private CanvasGroup hitMark;
    [SerializeField] private GameObject interactionPrompt;

    private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
    private static readonly Color EnemyColor = new Color32(0xe0, 0x57, 0x4f, 255);

    private CanvasGroup tickGroup;
    private Camera cam;
    private float gap = Gap, kick, hitUntil;

    public Aim Current { get; private set; }
    public bool ShowsHit => Time.time < hitUntil;
    public float TickDistance => gap + kick;

    public bool IsOn
    {
        get => all.alpha > 0f;
        set => all.alpha = value ? 1f : 0f;
    }

    public void Kick() => kick = KickSize;

    private void Awake() => tickGroup = ticks[0].parent.GetComponent<CanvasGroup>();

    private void OnEnable()
    {
        CombatEvents.EnemyHit += OnHit;
        kick = hitUntil = 0f;
    }

    private void OnDisable() => CombatEvents.EnemyHit -= OnHit;

    private void OnHit() => hitUntil = Time.time + HitTime;

    private void LateUpdate()
    {
        Current = interactionPrompt.activeSelf ? Aim.Interactable : SeesEnemy() ? Aim.Enemy : Aim.Nothing;

        float dt = Time.deltaTime;
        gap = Mathf.MoveTowards(gap, Current == Aim.Enemy ? EnemyGap : Gap, 40f * dt);
        kick = Mathf.MoveTowards(kick, 0f, 45f * dt);
        for (int i = 0; i < ticks.Length; i++) ticks[i].anchoredPosition = Directions[i] * (gap + kick);

        Color color = Current == Aim.Enemy ? EnemyColor : MenuPalette.Marble100;
        foreach (Graphic line in coloured) line.color = color;

        bool isInteractable = Current == Aim.Interactable;
        corners.alpha = isInteractable ? 1f : 0f;
        tickGroup.alpha = isInteractable && kick <= 0f ? 0f : 1f;

        float hit = Mathf.Clamp01((hitUntil - Time.time) / HitTime);
        hitMark.alpha = hit > 0.4f ? 1f : hit / 0.4f;
        hitMark.transform.localScale = Vector3.one * (1f + 0.25f * hit);
    }

    private bool SeesEnemy()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || GameManager.Instance == null) return false;
        if (!Physics.Raycast(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f)), out RaycastHit hit, Reach(), SeenLayers, QueryTriggerInteraction.Ignore)) return false;
        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
        return target != null && target is not EnemyBase { isDead: true };
    }

    /// <summary>The nightstick hits what is close to the camera ray, the flashlight aims 50 m far.</summary>
    private static float Reach()
    {
        bool isNightstick = GameManager.Instance.currentHeroIndex == (int)GameManager.CharacterType.NIGHTSTICK;
        return isNightstick && WeaponStatsManager.Instance != null ? WeaponStatsManager.Instance.nightStickStatsRuntime.attackRange : 50f;
    }
}
