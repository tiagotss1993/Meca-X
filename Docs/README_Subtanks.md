# Sub Tanks

Port de `SubTank.gd/.tscn` (pickup), `Subtank.gd` + `SubtankManager.gd` (player), `Subtank.gd` (Resource), `PauseSubtank.gd` (menu), `subtank_enabler.gd`, `PitchBlackEnergizerTurnOff` e a "last chance" do `Damage.gd`. **Não testado no Unity.**

## Arquivos
| Arquivo | Godot |
|---|---|
| `X8SubtankData.cs` | `Subtank.gd` (Resource: id, capacity 24) |
| `X8Subtanks.cs` | estado global: save, `EquipSubtanks`, `Count`, `FillUnlocked`, eventos |
| `X8SubtankManager.cs` | `SubtankManager.gd` + `Subtank.gd` (carregar, usar, curar, sons) |
| `SubtankPickup.cs` | `SubTank.tscn/.gd` (item na fase) |
| `X8SubtankMenu.cs` | grade 2x2 do menu de pausa (`PauseSubtank.gd`) |
| `Editor/X8SubtankAssetBuilder.cs` | menu **Tools > X8 > Criar Sub Tanks** |
| `PlayerController2D.cs` (atualizado) | `deathProtection` / last chance + `SetDeathProtection` |

## Montagem
1. Importe `Images/` (Point, Compression None) e `Sounds/` do pacote de assets.
2. **Tools > X8 > Criar Sub Tanks** -> 4 assets (`subtank_sunflower`, `_rooster`, `_trilobyte`, `_yeti`, capacidade 24).
3. No player: `X8SubtankManager`; arraste os 4 assets em `tanks` e os sons (heal = Life Gain, charge, full).
4. Na fase: objeto com `SubtankPickup`, `sheet` = `subtank.png`, `collectClip` = Heart Powerup, e `collectibleName` conforme a fase:
   - Inferno `subtank_rooster` (6208, 4116) | MetalValley `subtank_trilobyte` (853, 877) | CentralWhite `subtank_yeti` (934, -921) | TroiaBase `subtank_sunflower` (7712, -887)
   - posições em px do Godot (y para baixo): em Unity divida por 16 e inverta y.
5. Menu: ponha `X8SubtankMenu` num painel (RectTransform) do seu pause; arraste `selectable_subtank.png` e `selectable_subtank_fill.png` como Sprite.

## Como funciona
- **Carregar:** pickup de vida com a vida cheia -> `X8Subtanks.AddToSubtank(amount, jaTocouSom)`. Distribui pelos tanques ativos; o que sobra passa ao próximo. Cheio toca "Full", senão "Charge".
- **Usar:** `manager.Use(id)` (menu) ou `manager.UseAny()` (em jogo, pausa o jogo via `GamePause`). Cura 1 a cada 0,06 s até encher a vida ou esvaziar o tanque (o tanque zera).
- **Tanque cheio usado** -> `SetDeathProtection(1)` (volta a proteção de última chance).
- **Last chance:** com vida > 3, um golpe que mataria deixa 1 de vida (uma vez). A proteção volta quando a vida enche ou ao usar um tanque cheio.
- `X8Subtanks.EquipSubtanks` = `GameManager.equip_subtanks` (liga/desliga; mostra o "xN" com `X8Subtanks.Count()`).
- `X8Subtanks.HealthRestored` = `subtank_health_restore` (o LifeSteal usa para baixar a vida "curável").
- `X8Subtanks.AllCollected` = conquista COLLECTALLSUBTANKS.
- Pitch Black: `X8Subtanks.FillUnlocked()`. Debug: `manager.DebugEquipNext()`, `DebugFillAll()`, `X8Subtanks.DebugAddAll()`.

## Observações
- A animação do pickup é `subtank.png` (40x20 = 2 quadros de 20x20, 24 fps): não há JSON; o `SubtankPickup` fatia em código.
- `selectable_subtank2.png` (20x19) só é usado na tela de seleção de armadura (ArmorSetup); não foi portada.
- Não portados: pause menu completo, ArmorSetup, tela de conquistas.
- Nenhum pickup de vida em C# existe ainda: quando você portar, chame `X8Subtanks.AddToSubtank` se o jogador estiver com vida cheia (como `PickUp.add_health_to_subtank`).
