using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>Implemente em objetos que criam "filhos" que o spawner deve passar a acompanhar (signal spawned_child).</summary>
public interface IX8SpawnsChildren { event Action<GameObject, bool> SpawnedChild; }

/// <summary>Implemente em componentes que desligam o dano por toque (DamageOnTouch.deactivate()).</summary>
public interface IX8Deactivatable { void Deactivate(); }

/// <summary>
/// Porte de Spawner.gd: cria o prefab quando o jogador está perto mas o ponto está fora da tela, destrói
/// quando fica longe/fora da tela por muito tempo e recria depois de 'waitTimeBeforeRespawn'.
/// O objeto spawnado deve ter X8Actor (eventos ZeroHealth/Death) para o respawn funcionar.
/// </summary>
public class X8Spawner : MonoBehaviour
{
    [Serializable] public class CustomVar { public string name; public string value; }

    public bool active = true;
    public bool debugLogs;
    public GameObject objectToSpawn;
    public bool spawnAtStart;
    public bool preciseAreaSpawn;
    public bool makeChildOfThisObject;
    public float waitTimeBeforeRespawn = 6f;
    public bool setDirectionToRight = true;
    public bool startInverted;
    public bool despawnable = true;
    public bool connectTeleportEvents = true;
    public float activeTimeOffscreen = 8f;
    [Tooltip("Propriedades/campos públicos do objeto spawnado a definir (custom_vars). Valor em texto.")]
    public List<CustomVar> customVars = new List<CustomVar>();

    public event Action ObjectDeath, ActualEnemyDeath;

    bool hasSpawnedOnce, hasSpawned;
    float timer, timeOfDeath, timeOutsideScreen;
    GameObject spawned;
    string lastMessage;

    public GameObject SpawnedObject => spawned;

    void OnEnable()
    {
        if (connectTeleportEvents) { X8GameEvents.StageTeleport += Deactivate; X8GameEvents.StageTeleportEnd += Activate; }
    }
    void OnDisable()
    {
        X8GameEvents.StageTeleport -= Deactivate; X8GameEvents.StageTeleportEnd -= Activate;
    }

    void Start()
    {
        Log("Spawner Created. Active: " + active);
        if (active && spawnAtStart) Spawn();
    }

    public void Deactivate() { Log("Deactivating"); active = false; }
    public void Activate() { Log("Activating"); active = true; }

    void FixedUpdate()
    {
        if (GamePause.IsPaused || !active) return;
        float dt = Time.fixedDeltaTime;
        timer += dt;
        if (!hasSpawned)
        {
            if (MetSpawnConditions()) Spawn();
        }
        else if (spawned)
        {
            if (ShouldDespawn()) Despawn();
            else if (X8GameManager.IsOnScreen(spawned.transform.position)) timeOutsideScreen = 0f;
            else timeOutsideScreen += dt;
        }
        else hasSpawned = false;
    }

    bool MetSpawnConditions() => !ShouldWait() && ShouldSpawn() && timer >= 1f;

    bool ShouldSpawn()
    {
        bool onScreen = preciseAreaSpawn ? X8GameManager.PreciseIsOnScreen(transform.position) : X8GameManager.IsOnScreen(transform.position);
        return !onScreen && X8GameManager.IsPlayerNearby(transform);
    }

    bool ShouldWait() => waitTimeBeforeRespawn > 0f && hasSpawnedOnce && timer < timeOfDeath + waitTimeBeforeRespawn;

    bool ShouldDespawn() =>
        despawnable && !X8GameManager.IsPlayerNearby(transform) && !X8GameManager.IsOnScreen(spawned.transform.position) && timeOutsideScreen > activeTimeOffscreen;

    public void Despawn()
    {
        if (!spawned) return;
        Log("despawning " + spawned.name);
        var a = spawned.GetComponent<X8Actor>();
        if (a) a.DestroyActor(); else Destroy(spawned);
        hasSpawned = false;
    }

    public void Respawn() { Despawn(); Spawn(); }

    public void Spawn()
    {
        if (!objectToSpawn) { Debug.LogWarning(name + ": objectToSpawn vazio", this); return; }
        AddSpawnToScene();
        PositionSpawn();
        SetupCustomVariables();
        hasSpawned = true; hasSpawnedOnce = true;
        timeOutsideScreen = 0f;
        var children = spawned.GetComponent<IX8SpawnsChildren>();
        if (children != null) children.SpawnedChild += ObjectSpawnedChild;
        var actor = spawned.GetComponent<X8Actor>();
        if (actor)
        {
            actor.ZeroHealth += OnObjectDeath;
            actor.Death += () => ActualEnemyDeath?.Invoke();
        }
    }

    void AddSpawnToScene()
    {
        Transform parent = null;
        if (makeChildOfThisObject) parent = transform.parent;
        else { var objs = GameObject.Find("Objects"); if (objs) parent = objs.transform; }
        spawned = Instantiate(objectToSpawn, transform.position, transform.rotation, parent);
    }

    void PositionSpawn()
    {
        spawned.transform.SetPositionAndRotation(transform.position, transform.rotation);
        var s = spawned.transform.localScale; var mine = transform.lossyScale;
        spawned.transform.localScale = new Vector3(Mathf.Abs(s.x) * Mathf.Sign(mine.x), Mathf.Abs(s.y) * Mathf.Sign(mine.y), s.z);
        var actor = spawned.GetComponent<X8Actor>();
        if (actor) actor.SpawnerSetDirection(setDirectionToRight ? 1 : -1, true);
        if (startInverted) { var sc = spawned.transform.localScale; sc.y = -Mathf.Abs(sc.y); spawned.transform.localScale = sc; }
    }

    void SetupCustomVariables()
    {
        foreach (var v in customVars)
        {
            bool ok = false;
            foreach (var comp in spawned.GetComponents<MonoBehaviour>())
            {
                var t = comp.GetType();
                var f = t.GetField(v.name, BindingFlags.Public | BindingFlags.Instance);
                var p = t.GetProperty(v.name, BindingFlags.Public | BindingFlags.Instance);
                Type type = f != null ? f.FieldType : (p != null && p.CanWrite ? p.PropertyType : null);
                if (type == null) continue;
                try
                {
                    object val = type.IsEnum ? Enum.Parse(type, v.value) : Convert.ChangeType(v.value, type, System.Globalization.CultureInfo.InvariantCulture);
                    if (f != null) f.SetValue(comp, val); else p.SetValue(comp, val);
                    ok = true; break;
                }
                catch (Exception e) { Debug.LogWarning($"{name}: custom var '{v.name}' = '{v.value}' inválida ({e.Message})", this); }
            }
            if (!ok) Debug.LogWarning($"{name}: propriedade '{v.name}' não encontrada em {spawned.name}", this);
        }
    }

    void OnObjectDeath()
    {
        hasSpawned = false; timeOfDeath = timer; ObjectDeath?.Invoke();
    }

    void ObjectSpawnedChild(GameObject child, bool shouldDespawn)
    {
        despawnable = shouldDespawn;
        hasSpawned = true; spawned = child;
        var a = child.GetComponent<X8Actor>(); if (a) a.ZeroHealth += OnObjectDeath;
        timeOfDeath = 0f; timeOutsideScreen = 0f;
    }

    void Log(string msg)
    {
        if (!debugLogs || msg == lastMessage) return;
        Debug.Log(name + ": " + msg, this); lastMessage = msg;
    }
}
