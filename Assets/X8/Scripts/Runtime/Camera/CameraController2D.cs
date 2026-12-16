using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Port da câmera do Mega-Man-X8-16-bit (StateCamera.gd + X8Camera + CameraMode + modos).
///
/// O que faz:
///  - Segue o alvo (jogador) em X e Y independentemente, respeitando os limites.
///  - Limites vêm de zonas (CameraLimitZone) detectadas por colisores; zonas sobrepostas são unidas.
///  - Ao entrar/sair de uma zona, a câmera faz uma transição (translate) em vez de "pular".
///  - Modos por eixo: Follow, Translate (0.5s), ZoneTranslate (0.85s), DoorTranslate (1.9s), Transmission (instantâneo).
///  - Travar a câmera (porta de chefe), ignorar limites, offset suave (ex.: ride chaser) e screenshake.
///
/// SETUP:
///  - Coloque este script na Camera (ortográfica). Arraste o jogador em "target".
///  - zoneMask = layer das CameraLimitZone. O jogador NÃO precisa de nada especial: a posição dele
///    é testada contra as zonas (OverlapBox), sem Rigidbody.
///  - Tamanho da tela vem do próprio Camera (orthographicSize e aspect). O original usa 398x224 px.
///  - Tudo em unidades do Unity (y para cima).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController2D : MonoBehaviour
{
    public enum AxisMode { None, Follow, Translate, ZoneTranslate, DoorTranslate, Transmission }

    // ------------------------------------------------------------------ Configuração
    [Header("Alvo")]
    public Transform target;
    public Vector2 targetOffset;                 // deslocamento fixo do ponto seguido

    [Header("Zonas")]
    public LayerMask zoneMask;
    public bool ignoreLimits;
    [Tooltip("Tolerância (unid.) para considerar a câmera 'longe' do jogador e iniciar um translate")]
    public float tooFarDistance = 0.625f;        // 10 px em 16 PPU
    public float arriveDistance = 0.125f;        // 2 px em 16 PPU

    [Header("Tempos das transições (s)")]
    public float translateTime = 0.5f;
    public float zoneTranslateTime = 0.85f;
    public float doorTranslateTime = 1.9f;

    [Header("Shake")]
    public Vector2 maxShakeOffset = new Vector2(0.25f, 0.25f);   // original: (4,4) px, só Y era usado
    public float traumaDecay = 1f;
    public float traumaPower = 3f;
    public bool shakeX = false;

    [Header("Pixel perfect")]
    public bool snapToPixels = false;
    public float pixelsPerUnit = 16f;

    // ------------------------------------------------------------------ Estado público
    public bool IsLocked { get; private set; }
    public float LimitLeft   { get; set; } = -1e9f;
    public float LimitRight  { get; set; } =  1e9f;
    public float LimitBottom { get; set; } = -1e9f;
    public float LimitTop    { get; set; } =  1e9f;
    public bool IgnoreTranslate { get; set; }
    public Vector2 CameraOffset { get; private set; }
    public AxisMode ModeX => axisX.mode;
    public AxisMode ModeY => axisY.mode;

    public event Action TranslationStarted;
    public event Action TranslationFinished;

    // ------------------------------------------------------------------ Internos
    class Axis
    {
        public AxisMode mode;
        public float timer;
        public float initial;
        public bool reachedDestination;   // para Transmission
    }

    Camera cam;
    readonly Axis axisX = new Axis();
    readonly Axis axisY = new Axis();
    readonly List<CameraLimitZone> areas = new List<CameraLimitZone>();
    readonly HashSet<CameraLimitZone> overlapping = new HashSet<CameraLimitZone>();
    Vector2 logicalPos;
    float trauma;

    // offset suave
    Vector2 offsetFrom, offsetTo;
    float offsetTimer, offsetDuration;

    float HalfW => cam.orthographicSize * cam.aspect;
    float HalfH => cam.orthographicSize;

    // ================================================================== Unity
    void Awake()
    {
        cam = GetComponent<Camera>();
        if (!cam.orthographic) cam.orthographic = true;
        logicalPos = transform.position;
    }

    void Start()
    {
        GoToPlayer();
    }

    void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.deltaTime;

        PollZones();
        UpdateOffset(dt);

        Vector2 pos = logicalPos;
        pos.x = ProcessAxis(axisX, true, pos, dt);
        pos.y = ProcessAxis(axisY, false, pos, dt);
        logicalPos = pos;

        ApplyTransform(dt);
    }

    void ApplyTransform(float dt)
    {
        trauma = Mathf.Max(trauma - traumaDecay * dt, 0f);
        float amount = Mathf.Pow(trauma, traumaPower);
        Vector2 shake = new Vector2(
            shakeX ? maxShakeOffset.x * amount * UnityEngine.Random.Range(-1f, 1f) : 0f,
            maxShakeOffset.y * amount * UnityEngine.Random.Range(-1f, 1f));

        Vector2 p = logicalPos + shake;
        if (snapToPixels)
        {
            p.x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
            p.y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;
        }
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    // ================================================================== Zonas (colisores)
    void PollZones()
    {
        overlapping.Clear();
        Collider2D[] hits = Physics2D.OverlapBoxAll(PlayerPos(false), new Vector2(0.05f, 0.05f), 0f, zoneMask);
        foreach (var h in hits)
        {
            var z = h.GetComponentInParent<CameraLimitZone>();
            if (z != null) overlapping.Add(z);
        }

        // saiu
        for (int i = areas.Count - 1; i >= 0; i--)
        {
            if (!overlapping.Contains(areas[i]))
            {
                areas.RemoveAt(i);
                if (!IsDoorTranslating())
                {
                    UpdateAreaLimits();
                    if (!IgnoreTranslate) StartZoneTranslate(NearestPosition());
                }
            }
        }
        // entrou
        foreach (var z in overlapping)
        {
            if (z.disabled || areas.Contains(z)) continue;
            IncludeAreaLimit(z);
        }
    }

    void IncludeAreaLimit(CameraLimitZone z)
    {
        areas.Add(z);
        if (!IsDoorTranslating())
        {
            UpdateAreaLimits(z);
            if (!IgnoreTranslate) StartTranslate(NearestPosition());
        }
    }

    void RemoveDisabledAreas() => areas.RemoveAll(a => a == null || a.disabled);

    /// <summary>update_area_limits: une os limites da zona recente com as zonas ativas.</summary>
    public void UpdateAreaLimits(CameraLimitZone recent = null)
    {
        if (recent == null && areas.Count > 0) recent = areas[0];
        if (recent == null) return;

        float l = recent.Left, r = recent.Right, t = recent.Top, b = recent.Bottom;
        RemoveDisabledAreas();
        foreach (var a in areas)
        {
            l = Mathf.Min(l, a.Left);
            r = Mathf.Max(r, a.Right);
            t = Mathf.Max(t, a.Top);
            b = Mathf.Min(b, a.Bottom);
        }
        SetLimits(l, r, b, t);
    }

    public void SetLimits(float left, float right, float bottom, float top)
    {
        LimitLeft = left; LimitRight = right; LimitBottom = bottom; LimitTop = top;
    }

    public void ClearAreaLimits()
    {
        areas.Clear();
        SetLimits(-1e9f, 1e9f, -1e9f, 1e9f);
    }

    public void ForceUpdateLimits() => UpdateAreaLimits();

    // ================================================================== Posição / limites
    public Vector2 PlayerPos(bool withOffset = true)
    {
        Vector2 p = target ? (Vector2)target.position + targetOffset : (Vector2)transform.position;
        return withOffset ? p + CameraOffset : p;
    }

    public bool IsOverLeft(Vector2 pos)   => !ignoreLimits && pos.x - HalfW < LimitLeft;
    public bool IsOverRight(Vector2 pos)  => !ignoreLimits && pos.x + HalfW >= LimitRight;
    public bool IsOverTop(Vector2 pos)    => !ignoreLimits && pos.y + HalfH > LimitTop;
    public bool IsOverBottom(Vector2 pos) => !ignoreLimits && pos.y - HalfH < LimitBottom;

    public bool IsConstrainedHorizontally() => !ignoreLimits && LimitRight - LimitLeft <= HalfW * 2f;
    public bool IsConstrainedVertically()   => !ignoreLimits && LimitTop - LimitBottom <= HalfH * 2f;

    public float BoundaryLeft   => LimitLeft + HalfW;
    public float BoundaryRight  => LimitRight - HalfW;
    public float BoundaryTop    => LimitTop - HalfH;
    public float BoundaryBottom => LimitBottom + HalfH;

    bool IsTooFarX(float d) => Mathf.Abs(logicalPos.x - PlayerPos().x) > d;
    bool IsTooFarY(float d) => Mathf.Abs(logicalPos.y - PlayerPos().y) > d;
    bool NeedsTranslateX() { var p = PlayerPos(); return IsOverLeft(p) || IsOverRight(p) || IsTooFarX(tooFarDistance); }
    bool NeedsTranslateY() { var p = PlayerPos(); return IsOverTop(p) || IsOverBottom(p) || IsTooFarY(tooFarDistance); }

    /// <summary>get_nearest_position: onde a CÂMERA deve ficar para acompanhar o jogador dentro dos limites.</summary>
    public Vector2 NearestPosition(Vector2? pos = null)
    {
        Vector2 p = pos ?? PlayerPos();
        if (IsOverLeft(p)) p.x = LimitLeft + HalfW;
        else if (IsOverRight(p)) p.x = LimitRight - HalfW;
        if (IsOverTop(p)) p.y = LimitTop - HalfH;
        else if (IsOverBottom(p)) p.y = LimitBottom + HalfH;
        return p;
    }

    /// <summary>get_nearest_position_inside_camera: para objetos/inimigos não saírem da área.</summary>
    public Vector2 NearestPositionInsideLimits(Vector2 pos)
    {
        pos.x = Mathf.Clamp(pos.x, LimitLeft, LimitRight);
        pos.y = Mathf.Clamp(pos.y, LimitBottom, LimitTop);
        return pos;
    }

    /// <summary>Equivalente a GameManager.is_on_camera (margem de 64 px).</summary>
    public bool IsOnCamera(Vector2 worldPos, float marginPixels = 64f)
    {
        float m = marginPixels / pixelsPerUnit;
        return Mathf.Abs(worldPos.x - logicalPos.x) < HalfW + m && Mathf.Abs(worldPos.y - logicalPos.y) < HalfH + m;
    }

    // ================================================================== Modos
    float ProcessAxis(Axis a, bool isX, Vector2 pos, float dt)
    {
        float current = isX ? pos.x : pos.y;

        if (a.mode == AxisMode.None)
        {
            if (IsLocked) return current;
            SetMode(a, AxisMode.Follow, isX);
        }

        switch (a.mode)
        {
            case AxisMode.Follow: return Follow(isX, current);
            case AxisMode.Translate: return Translating(a, isX, translateTime, true, dt);
            case AxisMode.DoorTranslate: return Translating(a, isX, doorTranslateTime, true, dt);
            case AxisMode.ZoneTranslate: return Translating(a, isX, zoneTranslateTime, false, dt);
            case AxisMode.Transmission: return Transmission(a, isX, current);
        }
        return current;
    }

    void SetMode(Axis a, AxisMode mode, bool isX)
    {
        a.mode = mode;
        a.timer = 0.01f;
        a.initial = isX ? logicalPos.x : logicalPos.y;
        a.reachedDestination = false;
        if (mode == AxisMode.Translate || mode == AxisMode.ZoneTranslate || mode == AxisMode.DoorTranslate)
            TranslationStarted?.Invoke();
    }

    void Finish(Axis a)
    {
        bool wasTranslate = a.mode == AxisMode.Translate || a.mode == AxisMode.ZoneTranslate || a.mode == AxisMode.DoorTranslate;
        a.mode = AxisMode.None;
        if (wasTranslate) TranslationFinished?.Invoke();
    }

    // CameraFollowPlayer.gd
    float Follow(bool isX, float current)
    {
        Vector2 p = PlayerPos();
        if (isX)
        {
            if (IsConstrainedHorizontally()) return BoundaryRight;
            float x = p.x;
            if (IsOverRight(p)) x = BoundaryRight;
            else if (IsOverLeft(p)) x = BoundaryLeft;
            return x;
        }
        else
        {
            if (IsConstrainedVertically()) return BoundaryBottom;
            float y = p.y;
            if (IsOverTop(p)) y = BoundaryTop;
            else if (IsOverBottom(p)) y = BoundaryBottom;
            return y;
        }
    }

    // CameraDirectTranslate / CameraZoneTranslate / DoorTranslate: lerp linear até a posição "nearest"
    float Translating(Axis a, bool isX, float duration, bool endWhenArrived, float dt)
    {
        float weight = Mathf.Clamp01(a.timer / duration);
        Vector2 dest = NearestPosition();
        float value = Mathf.Lerp(a.initial, isX ? dest.x : dest.y, weight);
        a.timer += dt;

        bool arrived = endWhenArrived && (isX ? !IsTooFarX(arriveDistance) : !IsTooFarY(arriveDistance));
        if (arrived || a.timer >= duration) Finish(a);
        return value;
    }

    // InstantTransmission.gd: salta direto para dentro dos limites e desativa no frame seguinte
    float Transmission(Axis a, bool isX, float current)
    {
        if (a.reachedDestination) { Finish(a); return current; }
        a.reachedDestination = true;

        Vector2 p = logicalPos;
        if (isX)
        {
            if (IsOverRight(p)) return BoundaryRight;
            if (IsOverLeft(p)) return BoundaryLeft;
        }
        else
        {
            if (IsOverTop(p)) return BoundaryTop;
            if (IsOverBottom(p)) return BoundaryBottom;
        }
        return current;
    }

    // ================================================================== API de transição
    public void StartTranslate(Vector2 _)
    {
        if (NeedsTranslateX()) SetMode(axisX, AxisMode.Translate, true);
        if (NeedsTranslateY()) SetMode(axisY, AxisMode.Translate, false);
    }

    public void StartZoneTranslate(Vector2 _)
    {
        if (NeedsTranslateX()) SetMode(axisX, AxisMode.ZoneTranslate, true);
        if (NeedsTranslateY()) SetMode(axisY, AxisMode.ZoneTranslate, false);
    }

    /// <summary>start_door_translate: usa os limites da zona de destino e transiciona devagar nos dois eixos.</summary>
    public void StartDoorTranslate(CameraLimitZone postDoorLimits, bool shouldLock = false)
    {
        axisX.mode = AxisMode.None; axisY.mode = AxisMode.None;
        if (!areas.Contains(postDoorLimits)) areas.Add(postDoorLimits);
        IsLocked = shouldLock;
        UpdateAreaLimits(postDoorLimits);
        SetMode(axisX, AxisMode.DoorTranslate, true);
        SetMode(axisY, AxisMode.DoorTranslate, false);
    }

    public void StartTransmission()
    {
        SetMode(axisX, AxisMode.Transmission, true);
        SetMode(axisY, AxisMode.Transmission, false);
    }

    bool IsDoorTranslating() => axisX.mode == AxisMode.DoorTranslate;

    public void GoToPlayer() => GoToPosition(PlayerPos());

    public void GoToPosition(Vector2 pos)
    {
        axisX.mode = AxisMode.None; axisY.mode = AxisMode.None;
        PollZonesSilently();
        logicalPos = pos;
        logicalPos = NearestPosition(pos);
        transform.position = new Vector3(logicalPos.x, logicalPos.y, transform.position.z);
    }

    // entra nas zonas sem disparar translate (usado ao nascer/teleportar)
    void PollZonesSilently()
    {
        bool prev = IgnoreTranslate;
        IgnoreTranslate = true;
        PollZones();
        IgnoreTranslate = prev;
    }

    public void Lock() => IsLocked = true;
    public void Unlock() => IsLocked = false;
    public void SetLocked(bool v) => IsLocked = v;
    public void IgnoreLimits(bool v) => ignoreLimits = v;

    // ================================================================== Offset suave
    /// <summary>Equivalente a Event "camera_offset" (ex.: ride chaser: offset 64px por 1.5s).</summary>
    public void SetOffset(Vector2 offsetUnits, float duration = 0.5f)
    {
        if (offsetTo == offsetUnits) return;
        offsetFrom = CameraOffset;
        offsetTo = offsetUnits;
        offsetDuration = Mathf.Max(0.0001f, duration);
        offsetTimer = 0f;
    }

    public void SetHorizontalOffsetPixels(float pixels, int facing, float duration = 0.5f)
        => SetOffset(new Vector2(pixels * facing / pixelsPerUnit, 0f), duration);

    void UpdateOffset(float dt)
    {
        if (CameraOffset == offsetTo) return;
        offsetTimer += dt;
        float t = Mathf.Clamp01(offsetTimer / offsetDuration);
        float e = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; // ease in-out cubic
        CameraOffset = Vector2.LerpUnclamped(offsetFrom, offsetTo, e);
    }

    // ================================================================== Shake
    /// <summary>Equivalente a Event "screenshake" (1 = leve, 2 = forte).</summary>
    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp(Mathf.Min(trauma + amount, 1f), 0.1f, 1.5f);
    }

    // ================================================================== Limites animados
    /// <summary>Anima os limites (ex.: elevador de chefe: limite esquerdo/baixo se fechando). Use null para manter.</summary>
    public Coroutine TweenLimits(float? left, float? right, float? bottom, float? top, float duration)
        => StartCoroutine(TweenLimitsRoutine(left, right, bottom, top, duration));

    IEnumerator TweenLimitsRoutine(float? l, float? r, float? b, float? t, float duration)
    {
        float l0 = LimitLeft, r0 = LimitRight, b0 = LimitBottom, t0 = LimitTop;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float k = time / duration;
            if (l.HasValue) LimitLeft = Mathf.Lerp(l0, l.Value, k);
            if (r.HasValue) LimitRight = Mathf.Lerp(r0, r.Value, k);
            if (b.HasValue) LimitBottom = Mathf.Lerp(b0, b.Value, k);
            if (t.HasValue) LimitTop = Mathf.Lerp(t0, t.Value, k);
            yield return null;
        }
        if (l.HasValue) LimitLeft = l.Value;
        if (r.HasValue) LimitRight = r.Value;
        if (b.HasValue) LimitBottom = b.Value;
        if (t.HasValue) LimitTop = t.Value;
    }

    // ================================================================== Gizmos
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Vector3 c = new Vector3((LimitLeft + LimitRight) * 0.5f, (LimitBottom + LimitTop) * 0.5f, 0f);
        if (Mathf.Abs(LimitRight) < 1e8f)
            Gizmos.DrawWireCube(c, new Vector3(LimitRight - LimitLeft, LimitTop - LimitBottom, 0f));
    }
}
