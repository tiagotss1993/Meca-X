using UnityEngine;

/// <summary>
/// Faz os limites da câmera acompanharem um elevador (Levels/JakobElevator/CameraManipulator.gd).
/// Ative com Activate() quando o elevador começar a se mover.
/// </summary>
public class ElevatorCameraLimits : MonoBehaviour
{
    public CameraController2D cameraController;
    public Transform elevator;
    public float offsetTopPixels = 226f;      // quanto acima do elevador fica o limite de cima
    public float offsetBottomPixels = 0f;     // quanto abaixo do elevador fica o limite de baixo
    public bool active;

    void Awake()
    {
        if (cameraController == null) cameraController = FindObjectOfType<CameraController2D>();
    }

    public void Activate() => active = true;
    public void Deactivate() => active = false;

    void FixedUpdate()
    {
        if (!active || cameraController == null || elevator == null) return;
        float ppu = cameraController.pixelsPerUnit;
        cameraController.LimitTop = elevator.position.y + offsetTopPixels / ppu;
        cameraController.LimitBottom = elevator.position.y - offsetBottomPixels / ppu;
    }
}
