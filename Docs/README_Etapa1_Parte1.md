# Etapa 1 — parte 1 (Núcleo) — destino: Assets/X8/Scripts/Runtime/Core/

| Godot | C# | Observação |
|---|---|---|
| GameManager.gd | X8GameManager | Cria-se sozinho (RuntimeInitializeOnLoad), DontDestroyOnLoad. Estado estático. |
| Event.gd (não-jogador) | X8GameEvents | `X8GameEvents.StageStart += ...`; disparar com `EmitXxx()`. Eventos do jogador seguem em PlayerEvents. |
| Savefile.gd | X8Save | PlayerPrefs "x8_save" (JSON). Version 0.4 como no Godot. |
| GlobalVariables.gd | X8GlobalVariables | Set/Get/Add/Exists + evento ValueChanged. |
| BossRNG.gd | X8BossRng | `X8BossRng.Rng` (System.Random), mesma lógica de seed. |
| IGT.gd / IGTimer.gd | X8Igt / X8IgtTimer | Timer é componente; para em BeatSeraphLumine. |
| Tools.gd | X8Tools | Timer/Tween viram corrotinas; distâncias em unidades (px/16). |
| Log.gd | X8Log | |
| CheckpointSettings.gd | X8Checkpoint | `lastDoorName` no lugar de NodePath. |
| StageInfo (resource) | X8StageInfo | ScriptableObject. |

Também: `GamePause.ForceUnpause()` adicionado em DoorEvents.cs (arquivo em World/Door).

## Ligações com a cena
- `X8GameManager.OnLevelStart()` roda sozinho a cada cena carregada: acha o PlayerController2D, a câmera, equipa coletáveis (via SendMessage "EquipParts"/"FinishedEquipping", opcional) e posiciona no checkpoint.
- Quem toca o fade-out deve chamar `X8GameManager.FinishedFadeOut()`.
- Nomes de cena em `X8GameManager` (Stage_<Nome>, StageSelect, WeaponGet...). Ajuste se usar outros.
- Teclas: fullscreen no F11 (era a ação "fullscreen").

## Não portado nesta parte (próximas partes da Etapa 1)
Configurations, Achievements, InputManager/InputPressCombo, ParticleCache, Actor/Character/AbilityUser/BaseAbility, Spawner, GenericProjectile, WeaponShot, SpriteEffect, node2D.gd, efeitos (src/Effects), Song/Music.
Sem teste na Unity. Verificado só o balanço de chaves/parênteses.
