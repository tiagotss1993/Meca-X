# Etapa 3 — parte 1: armas dos chefes (base + Squeeze Bomb + Dark Arrow) e DamageOnTouch

Extraia na raiz do projeto. **Substitui** `Weapons/Projectile.cs` (métodos agora `virtual`/`protected`) e `Core/X8GameEvents.cs` (eventos `Gigacrash`, `XDrive`).

## Novos scripts
| Godot | C# | Pasta (Runtime/) |
|---|---|---|
| DamageOnTouch.gd | X8DamageOnTouch | Actors/ |
| GenericProjectile + SimplePlayerProjectile | X8PlayerProjectile (herda de `Projectile`) | Weapons/ |
| Deflectable.gd | IX8Deflectable, X8SqueezeBombDeflectable | Weapons/ |
| Tracker.gd | X8TargetTracker | Weapons/ |
| SqueezeBomb.gd | X8SqueezeBomb | Weapons/Boss/ |
| DarkArrow.gd / DarkArrowCharged.gd | X8DarkArrow / X8DarkArrowCharged | Weapons/Boss/ |
| (editor) | X8BossWeaponPrefabBuilder | Editor/Builders/ |

## Como funciona
- Os projéteis herdam de `Projectile`, então o `BossWeapon.Fire` / `WeaponSwitcher` que você já tem instancia direto (campos `regularShot`/`chargedShot` do `X8WeaponData`).
- `X8PlayerProjectile` mantém a **velocidade em px/s com y para baixo** (números do Godot) e converte na hora de mover; assim o código das armas segue o original.
- Dano: `X8Actor.Damage()` (inimigos portados) ou `IDamageable.TakeDamage()`. Multiplicadores `damage_to_bosses`/`damage_to_weakness` ainda **não** aplicados (entram com os inimigos/chefes, Etapa 4/7).
- `X8DamageOnTouch` vai no objeto com o Collider2D "Is Trigger" (área de dano) de inimigos/chefes; `damageMask` = camada do jogador. Implementa `IX8Deactivatable`.

## Passo a passo para testar
1. `Tools > X8 > Criar armas dos chefes` (já existia) e depois `Tools > X8 > Criar prefabs das armas dos chefes (esqueleto)`: cria prefabs de DarkArrow, DarkArrowCharged e SqueezeBomb com colliders/trackers nos tamanhos do Godot e liga nos assets de Data/Weapons.
2. Importe os sprites com o importador Aseprite (`dark_arrow.png/json`, `squeeze_bomb.png/json` em `src/Actors/Player/BossWeapons/...` do repo Godot) e arraste o sprite/Animator nos prefabs (a SqueezeBomb precisa do estado de animação `expire`).
3. Em cada prefab ajuste `hitMask` (camada dos inimigos) e `groundMask` (cenário); nos trackers, `targetMask` = inimigos.

## Limitações
- `HasHitScenery` vem do trigger tocar o cenário (não do move_and_slide). Pode diferir em quinas.
- Sprites/animações/partículas (remains_particles, line2D de rastro) não estão nos prefabs.
- A bomba escuta `X8GameEvents.Gigacrash` (disparado pela GigaCrash, próxima parte).
- Sem teste na Unity (balanço de chaves/parênteses apenas).

## Próximas partes da Etapa 3
BlastLauncher, CrystalBouncer, DriftDiamond, ThunderDancer, OpticShield, FireDash, GigaCrash, XDrive; depois Weapon/Shot/PrimaryShot/AltFire/WeaponStasis e os projéteis do Buster (Medium/Charged/Laser/Triple).
