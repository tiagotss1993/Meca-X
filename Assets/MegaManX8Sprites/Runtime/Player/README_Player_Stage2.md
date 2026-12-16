# Etapa 2 (parte 1): valores e regras do Player.tscn / scripts de habilidade

Todos os números abaixo vêm do `Player.tscn` (que sobrescreve os defaults dos scripts). Se o seu PlayerController2D já está numa cena, os valores SERIALIZADOS antigos continuam: use **Reset** no componente (⋮ > Reset) ou digite os novos.

| Campo | Godot (Player.tscn) | Antes no Unity |
|---|---|---|
| minimumChargeTime / level3 / level4 | 0.75 / 2.0 / 3.0 | 0.5 / 1.75 / 2.75 |
| invulnerabilityTime | 1.75 | 1.5 |
| knockbackHorizontal / Vertical | 45 / 190 | 90 / 320 |
| wallJumpStartDelay | 0.116 | 0.128 |
| wallJumpMoveAwayDuration (WallJump) | 0.15 | 0.08 |
| dashWallJumpMoveAwayDuration | 0.134 | (igual ao WallJump) |
| wallJumpMinUpwardsTime | 0.235 | (usava start+moveaway) |
| airJumpFullSpeedProportion | 0.3 (AirJump) | 0.19 |

## Regras novas
- **Charge:** nível 3 (super) só com `upgradedCannon = true` (braço Hermes/Icarus); `chargeTimeReduction` (Icarus head = 0).
- **Damage:** dano arredondado `round(dano * (1 - damageReduction/100))`; `preventKnockbacks` (corpo Icarus) = sem knockback, só pausa de 0.15 s; knockback termina na parede só se o jogador apertar a direção da parede; ignora dano durante cutscene (`InputLocked`). `Kill()` mata direto.
- **Death (`PlayerDeath.cs`):** 0.5 s de pausa, sprite some, explosão (se morreu fora da câmera, é puxado para dentro e não explode), clarão após 1.5 s, `PlayerEvents.DeathFinished` aos 5 s.
- **Recolor:** flash ao levar dano; o piscar de invencibilidade só começa depois do knockback; cor da carga = cor da arma (nível 3 = `superChargeColor`).
- **Forced.gd:** já coberto por `ForceMovement/StopForcedMovement` + `CutsceneDeactivate`.

## Parte 2: módulos de combate (`Runtime/Player/Combat/`)
| Arquivo | Godot | Notas |
|---|---|---|
| `X8LifeSteal.cs` | `LifeSteal.gd` | desativado por padrão; Hermes body liga. Cura 1 por acerto (mín. 0,33 s), decai -1 após 1,5 s e depois a cada 0,65 s. Fontes: `PlayerEvents.HitEnemy/EnemyKill/XDrive/CollectedHealth` e `X8Subtanks.HealthRestored`. HUD: `X8HudEvents.RaiseHealableAmount`. |
| `X8JumpDamage.cs` | `JumpDamage.gd` + `IcarusHeadArea.gd` | desativado por padrão; Icarus head liga. Escudo ao pular: 5 de dano, uma vez por inimigo (`IDamageable`). Cápsula 80x84 px (do .tscn, posição não confirmada). |
| `PlayerCrushCheck.cs` | `CrushCheck.gd` | 2 raios opostos acertando o cenário = `Kill()`. Raios 15 px vertical, 7 px horizontal a 8 px acima da origem. Defina `mask` com a camada do cenário. |
| `PlayerHurtboxRelay.cs` | `Enemy Collision Detector.gd` | filho do player com Collider2D; repassa `TakeDamage`; desliga ao morrer. |
| `X8PlayerArmor.cs` | `Player.gd equip_*_parts`, `is_full_armor`, `Armor.gd` (lógica) | Hermes/Icarus: cabeça, corpo, braços, pernas (valores na descrição da classe). `Equip("hermes_legs")`. |

Mudanças no `PlayerController2D`: `VerticalSpeed/HorizontalSpeed`, `dashInvulnerability`, `SetAirLimits()`, `Damaged` agora passa o valor de `reduced_health` (inclui a "última chance").

### Não portado nesta etapa (fica para as etapas seguintes)
- `Armor.gd` visual: sincronizar as animações das peças por camada (head/body/arms/cannon/legs_armor), `turn_yellow_over_time`, `ArmorPart.gd`. Precisa dos sprites de armadura por camada.
- `Ride.gd` e Ride Armor: etapa 5 (Props/RideArmor, 29 scripts).
- `AltFire.gd`, `WeaponStasis.gd`, `Talk.gd`, `trail.gd` (afterimage), `MovementRecorder.gd`, `CheatEngine.gd`, `NewStateMachine/*` (usada por inimigos/chefes): vão junto com armas, inimigos e chefes.
