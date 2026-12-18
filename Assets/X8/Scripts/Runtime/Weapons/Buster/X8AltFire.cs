using UnityEngine;

/// <summary>
/// Porte de AltFire.gd + os nós AltFire do Player.tscn: segundo botão de tiro (alt_fire = tecla F / botão 3 do joystick).
/// Dispara um tiro nível 0 (Lemon; com os braços Icarus, o Icarus Lemon) respeitando um limite de tiros vivos (3).
/// Só funciona quando o jogador tem controle. Coloque no Player e arraste os prefabs.
/// </summary>
public class X8AltFire : MonoBehaviour
{
    public PlayerController2D player;
    public X8PlayerArmor armor;
    public Projectile lemon;
    public Projectile icarusLemon;
    public KeyCode key = KeyCode.F;
    public string button = "";                      // botão do Input Manager (opcional)
    public int maxShotsAlive = 3;
    int alive;
    bool icarus;

    void Awake()
    {
        if (!player) player = GetComponent<PlayerController2D>();
        if (!armor) armor = GetComponentInChildren<X8PlayerArmor>();
        if (armor) armor.Equipped += OnEquip;
    }

    void OnDestroy() { if (armor) armor.Equipped -= OnEquip; }

    void OnEquip(string piece)
    {
        // switch_to_icarus / switch_to_hermes: vale o conjunto de braços equipado agora
        icarus = armor && armor.currentArmor.Contains("icarus_arms");
    }

    void Update()
    {
        if (!player || player.InputLocked || player.ForcedMovement || GamePause.IsPaused) return;
        bool pressed = Input.GetKeyDown(key) || (!string.IsNullOrEmpty(button) && Input.GetButtonDown(button));
        if (pressed && alive < maxShotsAlive) Fire();
    }

    void Fire()
    {
        var prefab = icarus && icarusLemon ? icarusLemon : lemon;
        if (!prefab) return;
        var p = Instantiate(prefab, player.ShotOrigin, Quaternion.identity);
        p.Launch(player.Facing, player.pixelsPerUnit);
        alive++;
        p.Destroyed += _ => alive = Mathf.Max(0, alive - 1);
        player.NotifyShot(p, 0);
    }
}
