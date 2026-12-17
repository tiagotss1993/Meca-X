# Etapa 3 — parte 2: gancho de comportamento + ThunderDancer + BlastLauncher

Extraia na raiz do projeto. **Substitui** `Weapons/WeaponSwitcher.cs` (3 acréscimos, abaixo) e `Editor/Builders/X8BossWeaponPrefabBuilder.cs`.

## 1 alteração manual no PlayerController2D (não substituí o arquivo para não apagar suas edições)
Adicione junto de `IsInvulnerable`:
```csharp
public void GrantInvulnerability(float seconds) { invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds); }
```
(O dash do ThunderDancer chama isso por SendMessage; sem o método ele só não fica invulnerável.)

## Se você editou o WeaponSwitcher
Os acréscimos são: (1) campo `Dictionary<string, X8WeaponBehavior> behaviors` + propriedades `Player`, `Audio`, `InfiniteAmmo`; (2) em `Awake`: `foreach (var b in GetComponentsInChildren<X8WeaponBehavior>(true)) { b.Init(this); behaviors[b.weaponName] = b; }`; (3) no início de `Shoot`: `if (behaviors.TryGetValue(w.Name, out var behavior) && behavior.TryFire(w, charged)) return true;`.

## Novos scripts (Runtime/Weapons/)
| Godot | C# |
|---|---|
| BossWeapon subclasses (XxxWeapon.gd) | **X8WeaponBehavior** (gancho; `TryFire` devolve true se tratou o tiro) |
| ThunderDancer.gd | X8ThunderDancer (raio, LineRenderer) |
| ThunderDancerCharged.gd | X8ThunderDancerStrike (impacto, dano só nos quadros 3–4) |
| ThunderDancerEnd.gd | X8ThunderDancerEnd |
| ThunderDancerWeapon.gd | X8ThunderDancerWeapon (dash carregado, 3 cargas em 1 s) — **adicione no Player**, `weaponName = ThunderDancer` |
| BlastLaunchProjectile.gd | X8BlastLaunchProjectile (quica 3x) |
| BlastLaunchCharged.gd | X8BlastLaunchCharged (míssil 0→540 px/s) |
| IntenseExplosion.gd | X8IntenseExplosion (dano contínuo) |
| platform.gd | X8BlastPlatform + X8PlatformTrigger (surfar no míssil) |

## Menu
`Tools > X8 > Criar prefabs das armas dos chefes (esqueleto)` agora também cria ThunderDancer (+Strike, End) e BlastLaunch (+Charged, IntenseExplosion) e liga em `Data/Weapons`. A plataforma de surf (X8BlastPlatform) não é montada automaticamente: crie o collider sólido + 2 triggers no prefab do míssil carregado.

## Limitações
- Animações (intro/loop/loop_end, strike) precisam do Animator com esses nomes de estado; `frameCount` do Strike e `introDuration` da explosão são aproximados (ajuste ao clip).
- Quique do BlastLaunch usa a normal do collider tocado (Collider2D.Distance); em quinas pode diferir do Godot.
- Luz (Light2D), `weapon_stasis` (congelar durante o dash) e o escurecimento do pitch-black não foram portados; o dash usa `ForceMovement/MoveX` do player.
- Sem teste na Unity (só balanço de chaves/parênteses).

## Próximas partes da Etapa 3
DriftDiamond, CrystalBouncer, OpticShield, FireDash, GigaCrash, XDrive; depois Weapon/Shot/PrimaryShot/AltFire/WeaponStasis e projéteis do Buster.
