/// <summary>
/// Gancho que o PlayerController2D usa para delegar o tiro a outra arma (ex.: WeaponSwitcher).
/// Quando OverrideActive é true, o controller NÃO atira o Buster; só acumula a carga e chama os métodos abaixo.
/// </summary>
public interface IShotOverride
{
    bool OverrideActive { get; }
    bool OnFireDown();                 // botão de tiro apertado
    bool OnFireRelease(int chargeLevel);   // botão solto com carga > 0
}
