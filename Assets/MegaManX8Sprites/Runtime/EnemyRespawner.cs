using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Respawn de inimigos (Actors/Enemies/Respawner.gd + RespawnMark.gd).
///
/// Como funciona no original:
///  1. Os inimigos são FILHOS do Respawner. Ao iniciar, todos são removidos e cada um ganha uma "marca de respawn"
///     na posição inicial.
///  2. A marca (área de 90x80 px) só fica ativa depois de minimumDeathDuration (3 s). Quando uma marca ativa ENTRA
///     na tela, o inimigo nasce ali (uma cópia nova do original) e a marca some.
///  3. Se o inimigo morre, ganha uma marca nova (3 s). Se fica fora da tela por onExitDespawnAfter (10 s) vivo,
///     é removido e ganha uma marca (minimumExitDuration = 0 s: renasce na próxima vez que a posição entrar na tela).
///  4. Checkpoints: OnCheckpoint(id) desliga este respawner se id > nextCheckpoint, e se id == nextCheckpoint - 1
///     faz nascer os "starters" (inimigos com SpawnAtStart).
///
/// Uso: crie um objeto vazio "Respawner" com este script e ponha os inimigos como filhos
/// (cada um precisa de um componente que implemente IRespawnable, ex.: SmallBat). O script guarda uma cópia
/// inativa de cada inimigo (equivalente ao PackedScene.pack do Godot) e usa a cópia para renascer.
/// </summary>
public class EnemyRespawner : MonoBehaviour
{
    public bool active = true;
    public float minimumDeathDuration = 3f;
    public float onExitDespawnAfter = 10f;
    public float minimumExitDuration = 0f;
    public int nextCheckpoint = -8;

    [Header("Tela")]
    public Camera cam;                                   // padrão: Camera.main
    public float pixelsPerUnit = 16f;
    public Vector2 markSizePixels = new Vector2(90f, 80f);        // RespawnMark: rect 10x10 * escala (9, 8)
    public Vector2 enemyNotifierSizePixels = new Vector2(20f, 20f); // VisibilityNotifier do inimigo

    public event Action<GameObject> Respawned;
    public event Action Despawned;

    class Watched
    {
        public GameObject obj;
        public IRespawnable resp;
        public GameObject template;
        public Transform parent;
        public Vector3 position;
        public string baseName;
        public float outsideSince = -1f;
        public bool startsAtStart;
    }

    class Mark
    {
        public Watched w;
        public Vector3 position;
        public float createdAt, activateAt;
        public bool active, wasVisible, firstFrameDone;
    }

    readonly List<Watched> enemies = new List<Watched>();
    readonly List<Watched> starters = new List<Watched>();
    readonly List<GameObject> extras = new List<GameObject>();
    readonly List<Mark> marks = new List<Mark>();
    bool deactivatedByCheckpoints;

    // ================================================================== Início
    void Awake()
    {
        if (cam == null) cam = Camera.main;
        InitializeWatchedList();
        DespawnAll();
        MarkAllForRespawn();
        Invoke(nameof(FirstCheckpointSpawn), 0.1f);
    }

    void InitializeWatchedList()
    {
        var children = new List<GameObject>();
        foreach (Transform t in transform) children.Add(t.gameObject);

        foreach (var child in children)
        {
            var resp = child.GetComponent<IRespawnable>();
            if (resp == null) { extras.Add(child); continue; }

            // cópia inativa = "PackedScene" do original
            bool wasActive = child.activeSelf;
            child.SetActive(false);
            var template = Instantiate(child, transform);
            template.name = child.name + "_template";
            template.SetActive(false);
            child.SetActive(wasActive);

            var w = new Watched
            {
                obj = child,
                resp = resp,
                template = template,
                parent = transform,
                position = child.transform.position,
                baseName = child.name,
                startsAtStart = resp.SpawnAtStart
            };
            (w.startsAtStart ? starters : enemies).Add(w);
            Connect(w);
        }
    }

    void Connect(Watched w)
    {
        if (w.resp != null) w.resp.Died += () => OnEnemyDied(w);
    }

    // ================================================================== Loop
    void Update()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        UpdateMarks();
        UpdateOutsideTimers(enemies);
        UpdateOutsideTimers(starters);
    }

    // Marcas: respawn quando uma marca ATIVA entra na tela (transição fora -> dentro)
    void UpdateMarks()
    {
        for (int i = marks.Count - 1; i >= 0; i--)
        {
            var m = marks[i];
            if (!m.active && Time.time >= m.activateAt) m.active = true;

            bool visible = IsVisible(m.position, markSizePixels);
            bool entered = visible && !m.wasVisible;
            m.wasVisible = visible;

            if (!m.firstFrameDone)
            {
                if (Time.time - m.createdAt > 0.02f) m.firstFrameDone = true;
                continue;                                    // ignore_first_frame
            }
            if (entered && m.active)
            {
                marks.RemoveAt(i);
                Respawn(m.w);
            }
        }
    }

    void UpdateOutsideTimers(List<Watched> list)
    {
        if (!active) return;
        foreach (var w in list)
        {
            if (!IsValid(w) || !w.resp.IsAlive) { w.outsideSince = -1f; continue; }
            if (IsVisible(w.obj.transform.position, enemyNotifierSizePixels)) { w.outsideSince = -1f; continue; }

            if (w.outsideSince < 0f) w.outsideSince = Time.time;
            else if (Time.time - w.outsideSince >= onExitDespawnAfter)
            {
                w.outsideSince = -1f;
                DespawnAndMarkForRespawn(w);
            }
        }
    }

    // ================================================================== Ações (nomes do original)
    void OnEnemyDied(Watched w) => MarkForRespawn(w, minimumDeathDuration);

    void DespawnAndMarkForRespawn(Watched w)
    {
        if (!active || !IsValid(w)) return;
        Despawn(w);
        MarkForRespawn(w, minimumExitDuration);
    }

    void Despawn(Watched w)
    {
        if (!IsValid(w)) return;
        Destroy(w.obj);
        w.obj = null; w.resp = null;
        Despawned?.Invoke();
    }

    void MarkForRespawn(Watched w, float deathDuration)
    {
        if (!active) return;
        marks.Add(new Mark
        {
            w = w,
            position = w.position,
            createdAt = Time.time,
            activateAt = Time.time + Mathf.Max(0f, deathDuration)
        });
    }

    void Respawn(Watched w)
    {
        if (!active) return;
        if (IsValid(w) && w.resp != null && w.resp.IsAlive) return;          // já existe um vivo

        var go = Instantiate(w.template, w.parent);
        go.name = w.baseName;
        go.transform.position = w.position;
        go.SetActive(true);
        w.obj = go;
        w.resp = go.GetComponent<IRespawnable>();
        w.outsideSince = -1f;
        Connect(w);
        Respawned?.Invoke(go);
    }

    public void Activate() => active = true;

    public void Deactivate()
    {
        DespawnAll();
        DestroyExtras();
        active = false;
    }

    void DespawnAll()
    {
        foreach (var w in enemies) if (IsValid(w)) Despawn(w);
    }

    void DestroyExtras()
    {
        foreach (var e in extras) if (e != null) Destroy(e);
        extras.Clear();
    }

    void MarkAllForRespawn()
    {
        foreach (var w in enemies) MarkForRespawn(w, minimumDeathDuration);
        foreach (var w in starters) MarkForRespawn(w, minimumDeathDuration);
    }

    // ================================================================== Checkpoints
    /// <summary>Chame quando o jogador começa/renasce num checkpoint (moved_player_to_checkpoint).</summary>
    public void OnCheckpoint(int checkpointId)
    {
        if (checkpointId > nextCheckpoint)
        {
            Deactivate();
            deactivatedByCheckpoints = true;
        }
        else if (checkpointId == nextCheckpoint - 1)
        {
            Invoke(nameof(SpawnStarters), 0f);
        }
    }

    void FirstCheckpointSpawn()
    {
        const int checkpoint = 0;
        if (!deactivatedByCheckpoints && checkpoint == nextCheckpoint - 1) SpawnStarters();
    }

    public void SpawnStarters()
    {
        foreach (var w in starters) Respawn(w);
    }

    // ================================================================== Util
    static bool IsValid(Watched w) => w.obj != null && w.obj.activeSelf;

    bool IsVisible(Vector2 center, Vector2 sizePixels)
    {
        float h = cam.orthographicSize, wv = h * cam.aspect;
        Vector2 c = cam.transform.position;
        var view = new Rect(c.x - wv, c.y - h, wv * 2f, h * 2f);
        Vector2 size = sizePixels / pixelsPerUnit;
        return view.Overlaps(new Rect(center - size * 0.5f, size));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        foreach (var m in marks) Gizmos.DrawWireCube(m.position, markSizePixels / pixelsPerUnit);
    }
}
