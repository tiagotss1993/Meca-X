# Etapa 1 — parte 2 (Configurações, Conquistas, Input)

Extraia na raiz do projeto (já nas pastas novas). **Substitui** `X8Save.cs` e `PlayerController2D.cs` entregues antes.

| Godot | C# | Onde |
|---|---|---|
| Configurations (GlobalVariables.gd) | X8Configurations | Core/ |
| InputManager.gd | X8Input | Core/Input/ |
| InputPressCombo.gd | X8InputCombo | Core/Input/ |
| AchievementManager.gd | X8Achievements | Runtime/Achievements/ |
| Achievement.gd / AchievementOrder.gd | X8Achievement / X8AchievementOrder (ScriptableObjects) | idem |
| AchievementUnlocker.gd | X8AchievementUnlocker | idem |
| Popup.gd | X8AchievementPopup (UGUI) | idem |

## Como usar
- **Conquistas:** menu `Tools > X8 > Criar conquistas` cria os 66 assets (ids iguais ao Godot, na ordem original) em `Assets/X8/Data/Achievements` e `Assets/X8/Resources/X8AchievementOrder.asset`. Desbloquear: `X8Achievements.Unlock("BEATINTRO")`. Ícones: coloque sprites em `Assets/X8/Art/UI/Achievements` com o nome do ícone Godot (`achievicon_default`, ...) e rode o menu de novo. Textos: `X8Achievements.Translate = key => ...` (chaves `<ID>_TITLE` / `<ID>_DISC`). O popup precisa de um painel UGUI com os campos arrastados.
- **Configurações:** `X8Configurations.Set("Fullscreen", true)`; Fullscreen, Vsync e FPS já são aplicados ao motor. As demais (CRT, ShowDebug, SkipDialog, VileRespawn, DashCommand, ChargeFadeOut, volumes) só ficam gravadas; quem usa lê com `Get*`.
- **Input:** o `PlayerController2D` agora lê tudo por `X8Input` (continua usando os nomes Horizontal/Vertical/Jump/Fire1/Fire3 do Input Manager). Sem rebind nada muda. Rebind: `X8Input.SetNewActionKey("jump", KeyCode.K)` (grava no save); conflito dispara `X8Input.DoubleDetected`. `PollAnyKey()` ajuda na tela "pressione uma tecla". Dash por toque duplo: `X8Configurations.Set("DashCommand", true)`.

## Diferenças do Godot
- Rebind só de **teclado** (KeyCode). Botões de controle seguem o Input Manager da Unity; se quiser rebind de joystick, o ideal é migrar para o novo Input System (me avise).
- Conquistas: a data é texto "yyyy-MM-dd HH:mm:ss"; o estado fica no save, não no asset.
- Não testado na Unity (só balanço de chaves/parênteses).

## Ainda na Etapa 1
Actor / Character / AbilityUser / BaseAbility / Ability, Spawner, GenericProjectile, WeaponShot, SpriteEffect, ParticleCache, efeitos (src/Effects), Music/Song.
