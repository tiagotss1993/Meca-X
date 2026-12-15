using System.Collections;
using UnityEngine;

/// <summary>
/// PlayerDeath.gd (Death). Coloque no player. Sequência original:
///  0.0 s  player_death; jogo pausado ("PlayerDeath"); player congelado, sem colisão, vida = 0
///  0.5 s  despausa; sprite some; toca o som de morte; clarão aparece; explosões (ou, se o X morreu fora da tela, ele é
///         puxado para a posição mais próxima DENTRO da câmera e não explode)
///  1.5 s  o clarão branco começa a crescer (alpha += 2/s)
///  5.0 s  GameManager.on_death() -> evento PlayerEvents.DeathFinished (recarregue a fase / respawn no checkpoint)
/// Ligação: ouve PlayerController2D.Died. Para matar por buraco/espinho use player.Kill().
/// </summary>
public class PlayerDeath : MonoBehaviour
{
    public PlayerController2D player;
    public Camera cam;                                   // padrão: Camera.main
    public SpriteRenderer[] spritesToHide;               // vazio = todos os SpriteRenderer filhos
    public AudioClip deathClip;                          // deixe vazio se o PlayerAudio já toca "X Die" (senão toca duas vezes)
    [Range(0f, 1f)] public float volume = 0.316f;
    public GameObject explosionPrefab;                   // "X Death Particles" (opcional): instanciado na posição da morte
    public float pauseDuration = 0.5f;
    public float lightStart = 1.5f;
    public float finishTime = 5f;
    public Color lightColor = Color.white;
    public int lightSortingOrder = 100;
    public float cameraMargin = 0.5f;                    // unidades de folga ao puxar para dentro da câmera

    public bool IsDead { get; private set; }

    SpriteRenderer lightSprite;
    AudioSource audioSrc;

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!cam) cam = Camera.main;
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        if (spritesToHide == null || spritesToHide.Length == 0) spritesToHide = GetComponentsInChildren<SpriteRenderer>(true);
    }

    void OnEnable() { if (player) player.Died += OnDied; }
    void OnDisable() { if (player) player.Died -= OnDied; }

    void OnDied() { if (!IsDead) StartCoroutine(Sequence()); }

    IEnumerator Sequence()
    {
        IsDead = true;
        PlayerEvents.RaisePlayerDeath();

        Vector3 deathPos = transform.position;
        GamePause.Pause("PlayerDeath");
        player.CutsceneDeactivate();
        player.ForceMovement();                          // stop_all_movement
        player.DisableCollision();

        float t = 0f;
        while (t < pauseDuration) { t += Time.unscaledDeltaTime; transform.position = deathPos; yield return null; }

        GamePause.Unpause("PlayerDeath");
        foreach (var r in spritesToHide) if (r) r.enabled = false;
        if (deathClip) audioSrc.PlayOneShot(deathClip, volume);
        CreateLight();

        Vector3 inCam = NearestInsideCamera(deathPos);
        if ((inCam - deathPos).sqrMagnitude > 0.0001f) deathPos = inCam;           // morreu fora da tela: sem explosão
        else if (explosionPrefab) Instantiate(explosionPrefab, deathPos, Quaternion.identity);

        float alpha = 0f;
        while (t < finishTime)
        {
            t += Time.deltaTime;
            transform.position = deathPos;
            if (t > lightStart) { alpha += Time.deltaTime * 2f; SetLight(alpha); }
            yield return null;
        }
        PlayerEvents.RaiseDeathFinished();
    }

    Vector3 NearestInsideCamera(Vector3 p)               // Camera.get_nearest_position_inside_camera
    {
        if (!cam) return p;
        float h = cam.orthographicSize, w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        p.x = Mathf.Clamp(p.x, c.x - w + cameraMargin, c.x + w - cameraMargin);
        p.y = Mathf.Clamp(p.y, c.y - h + cameraMargin, c.y + h - cameraMargin);
        return p;
    }

    void CreateLight()                                   // background_light (Sprite escalado 100x40 -> 400x160, z_index 100)
    {
        var go = new GameObject("DeathLight");
        go.transform.position = new Vector3(transform.position.x, transform.position.y, 0f);
        go.transform.localScale = new Vector3(100f, 40f, 1f);
        lightSprite = go.AddComponent<SpriteRenderer>();
        var tex = Texture2D.whiteTexture;
        lightSprite.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
        lightSprite.sortingOrder = lightSortingOrder;
        SetLight(0f);
    }

    void SetLight(float a)
    {
        if (!lightSprite) return;
        var c = lightColor; c.a = Mathf.Clamp01(a);
        lightSprite.color = c;
        if (a > 0f) lightSprite.transform.localScale = new Vector3(400f, 160f, 1f);
    }

    void OnDestroy() { if (lightSprite) Destroy(lightSprite.gameObject); }
}
