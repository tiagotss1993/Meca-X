# Etapa 1 — parte 4: spawners, projéteis, efeitos e música

Extraia na raiz do projeto. **Substitui** `Core/X8GameEvents.cs` (novos eventos: CapsuleOpen/DialogueEnd, StageTeleport(End), StageRotate(End), DisableUnneededObjects) e `Actors/X8Actor.cs` (agora implementa `IDamageable`, então os tiros do lado Unity também causam dano em atores).

| Godot | C# | Pasta (Runtime/) |
|---|---|---|
| Spawner.gd | X8Spawner (+ IX8SpawnsChildren, IX8Deactivatable) | Actors/ |
| GenericProjectile.gd | X8GenericProjectile | Actors/ |
| WeaponShot.gd | X8WeaponShot | Actors/ |
| actual_center.gd | X8ActualCenter | Actors/ |
| SpriteEffect.gd | X8SpriteEffect | Effects/ |
| PhysicsParticle / Player Death / Remains / ShatterSprite / rotation_particle_disabler | X8PhysicsParticle / X8DeathParticle / X8Remains / X8ShatterSprite / X8RotationParticleDisabler (todos em X8Effects.cs) | Effects/ |
| ParticleCache.gd | X8ParticleCache (aquece shaders) | Effects/ |
| Song.gd / SongWithIntro.gd | X8Song (ScriptableObject intro+loop) | Audio/ |
| music_player.gd | X8MusicPlayer | Audio/ |
| Lemon.gd | já coberto por Projectile.cs | — |
| CollectiblesManager.gd, pisca_code.gd | vazios/comentados, ignorados | — |

## Pontos de atenção
- **Spawner:** o prefab precisa de `X8Actor` (eventos ZeroHealth/Death) para o respawn funcionar. Cria os objetos dentro de um GameObject chamado "Objects" (como o Godot) ou na raiz. `customVars` define campos/propriedades públicas por reflexão (nome + valor em texto).
- **DamageOnTouch** (o Area2D que chama `hit()`) ainda não foi portado (Etapa 3/4). Por enquanto, quem detectar o contato chama `projectile.Hit(go)` / `shot.HitTarget(go)`. Implemente `IX8Deactivatable` no componente de dano para `DisableDamage` funcionar.
- **Projéteis em px/s, y para baixo** (igual ao `X8Actor`).
- **X8SpriteEffect:** o objeto da cena é o emissor, com o SpriteRenderer **desligado**; arraste os sprites fatiados em `frames`.
- **Música:** volume em dB como no Godot; multiplica pelo volume "Music" das configurações (`X8Configurations`). A troca intro→loop acontece pelo tempo da intro (pode haver um pequeno vão; para emenda perfeita dá para trocar por `PlayScheduled`).
- **SpriteTrail.gd** (troca a textura de um Particles2D) não foi portado: use um Trail Renderer ou me diga onde é usado.

Sem teste na Unity (só balanço de chaves/parênteses).

## Etapa 1: o que sobrou
`Character.gd` (versão enxuta com a Ride Armor, Etapa 5), `Panda.gd`/`IdleWeak.gd`/`MeleeEnemyAttack.gd`/`KingCrabArmShot.gd`/`BossSpawner.gd`/`AlarmSpawner.gd`/`ConveyorBelt.gd`/`PrimroseRespawner.gd`/`SpawnerSwitcher.gd`/`RecordPlayer.gd`/`InstantTransmission.gd`/`IGTScreen.gd`/`_testinput.gd`/`node2D.gd`/`SpawnerSwitcher`: movidos para as etapas de inimigos/objetos/UI onde são usados.
