using UnityEngine;

/// <summary>
/// Liga uma porta às zonas de câmera (Objects/Door/CameraTranslator.gd).
/// Chame os métodos pelos eventos da sua porta (UnityEvent ou código):
///   OnPassing()   - jogador atravessando: ativa a zona seguinte, desativa a anterior e transiciona (trava no chefe).
///   OnExplosion() - porta explodiu: ativa as duas zonas + zona de explosão e faz zone translate.
///   OnClose()     - porta fechou depois de explodir: desativa anterior/explosão e transiciona para a próxima.
///   OnCheckpoint(id) - ao renascer em checkpoint, deixa as zonas no estado certo.
/// </summary>
public class CameraDoorLink : MonoBehaviour
{
    public CameraController2D cameraController;
    public CameraLimitZone previousLimit;
    public CameraLimitZone nextLimit;
    public CameraLimitZone explosionLimit;
    public bool bossDoor;
    public int associatedCheckpoint = -1;
    public bool exclusiveCheckpoint;
    public bool debugLogs;

    bool exploded;
    public bool doorAbleToOpen = true;

    void Awake()
    {
        if (cameraController == null) cameraController = FindObjectOfType<CameraController2D>();
    }

    void OnEnable()  { if (previousLimit) previousLimit.Accessed += LastZoneEntered; }
    void OnDisable() { if (previousLimit) previousLimit.Accessed -= LastZoneEntered; }

    // Ao entrar na zona anterior, a próxima fica desligada até a porta abrir
    void LastZoneEntered()
    {
        if (!exploded && doorAbleToOpen && previousLimit && nextLimit && !previousLimit.disabled && !nextLimit.disabled)
            nextLimit.Disable();
    }

    public void OnPassing()
    {
        Log("passing");
        Enable(nextLimit);
        Disable(previousLimit);
        if (nextLimit) cameraController.UpdateAreaLimits(nextLimit);
        DoorTranslate(nextLimit, bossDoor);
    }

    public void OnExplosion()
    {
        Log("explosion");
        exploded = true;
        Enable(explosionLimit);
        Enable(previousLimit);
        Enable(nextLimit);
        if (nextLimit) cameraController.UpdateAreaLimits(nextLimit);
        if (explosionLimit) cameraController.StartZoneTranslate(explosionLimit.Center);
    }

    public void OnClose()
    {
        if (!exploded) return;
        Log("close");
        Disable(previousLimit);
        Disable(explosionLimit);
        DoorTranslate(nextLimit, bossDoor);
    }

    public void OnCheckpoint(int checkpointId)
    {
        if (associatedCheckpoint == -1) return;
        bool apply = exclusiveCheckpoint ? checkpointId == associatedCheckpoint : checkpointId >= associatedCheckpoint;
        if (apply) { Enable(nextLimit); Disable(previousLimit); }
    }

    void DoorTranslate(CameraLimitZone zone, bool lockCamera)
    {
        if (zone) cameraController.StartDoorTranslate(zone, lockCamera);
    }

    static void Enable(CameraLimitZone z) { if (z) z.Enable(); }
    static void Disable(CameraLimitZone z) { if (z) z.Disable(); }
    void Log(string m) { if (debugLogs) Debug.Log($"{name}.CameraDoorLink: {m}"); }
}
