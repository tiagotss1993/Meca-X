# Etapa 1 — parte 3: Atores e habilidades (Assets/X8/Scripts/Runtime/Actors/)

| Godot | C# |
|---|---|
| Actor.gd | X8Actor |
| AbilityUser.gd | X8AbilityUser |
| BaseAbility.gd / Ability.gd | X8BaseAbility / X8Ability |
| Movement.gd / Attack.gd | X8Movement / X8Attack |
| Command / CommandList / AddVectorCMD / AddToVector2CMD | X8Command, X8CommandList, X8AddVectorCmd, X8AddBonusSpeedCmd |

Também atualizados (substituir): `Core/Input/X8Input.cs` (novos `IsActionDown/IsActionUp`, ações jump/dash/shot) e `Core/X8GameEvents.cs` (evento `CameraOffset`).

## Convenção central (leia)
A API de velocidade dos atores usa **os números do Godot**: px/s, **y para baixo** (gravidade 900, queda máx 375, pulo = negativo).
O código das habilidades de inimigos/chefes se traduz linha a linha; a conversão (÷16, y invertido) fica só dentro de `X8Actor`.
Offsets de posição local: `X8Actor.PxToUnity(Vector2 godotPx)`.
O jogador (`PlayerController2D`) NÃO usa isto: ele já tem a máquina de estados própria em unidades Unity.

## Como montar um ator (inimigo)
1. GameObject com `Rigidbody2D` (Dynamic, Gravity Scale 0), um Collider2D e o seu script (herda de `X8AbilityUser` ou `X8Actor`).
2. Filho "animatedSprite" com SpriteRenderer + Animator (estados com o nome das animações do Godot, o importador Aseprite já faz isso). Arraste em `sprite`.
3. Filhos diretos com habilidades (`X8Ability`/`X8Movement`/`X8Attack`...). O **nome do GameObject** da habilidade é o nome usado em conflitos (`conflictingMoves`: "Anything"/"Nothing"/nomes).
4. Ajuste `groundMask` para a camada do cenário.

## Como o Godot foi mapeado
- `_physics_process` → `FixedUpdate`; cadeia de herança: `X8Actor.FixedUpdate` chama `PhysicsProcess(dt)`, que as subclasses estendem (`base.PhysicsProcess`), na mesma ordem do Godot.
- `move_and_slide_with_snap` → `Rigidbody2D.linearVelocity` (Unity 6). Contatos (`IsOnFloor/Ceiling/Wall`) vêm de `Collider2D.Cast` no início de cada passo; `FloorVelocity` vem do Rigidbody2D sob os pés (plataformas móveis).
- Sinais → eventos C#: `Damaged`, `ZeroHealth`, `Death`, `NewDirection`, `AbilityEnd`, `AnimationFinished`.
- `damage()` só emite `Damaged`; quem ouve (script do inimigo) reduz a vida, igual ao original.
- Animações: `PlayAnimation(nome, frame)` usa `Animator.Play`; `AnimationFinished` dispara para clips sem loop.
- `X8AbilityUser.GetActionPressed/JustPressed/...` retornam falso (inimigos não têm input). O personagem controlável (ride armor, etapa 5) sobrescreve com `X8Input`.

## Limitações / pendente
- `Character.gd` (wallcasts do jogador, headbump, land etc.) não foi portado: o jogador já cobre isso. Uma versão enxuta (`X8Character`) entra com a Ride Armor (Etapa 5).
- Snap de chão do Godot não existe (Rigidbody2D); em rampas íngremes a descida pode "quicar" — me avise se aparecer.
- `PlayAnimationBackwards` apenas pula para o último quadro (Animator não toca ao contrário sem clip invertido).
- Sem teste na Unity; só balanço de chaves/parênteses.
