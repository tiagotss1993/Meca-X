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
