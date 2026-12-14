# Troca de poder (armas dos chefes) + shader de paleta

Port de `PrimaryShot.gd`, `WeaponChanger.gd`, `BossWeapon.gd`, `WeaponResource.gd` e `charge_shader.tres`. **Não testado no Unity.**

## Arquivos
| Arquivo | Equivale a |
|---|---|
| `X8PaletteSwap.shader` | `charge_shader.tres` (troca de 6 cores + 3 de cristal, flash, carga, alerta, piscar) |
| `X8PaletteRecolor.cs` | `Player.change_palette` + materiais do corpo/armadura |
| `X8WeaponData.cs` | `WeaponResource.gd` (ScriptableObject) |
| `BossWeapon.cs` | `BossWeapon.gd` (munição 28, cooldown, disparo) |
| `WeaponSwitcher.cs` | `PrimaryShot.gd` + `WeaponChanger.gd` |
| `IShotOverride.cs` | gancho no `PlayerController2D` |
| `Editor/X8WeaponAssetBuilder.cs` | menu que cria as 10 armas com os valores dos `.tres` |

## Montagem
1. Importe `Icons/` e `Sounds/` do pacote de assets.
2. Menu **Tools > X8 > Criar armas dos chefes** -> cria `Assets/X8Weapons/*.asset` (cores, custos, cooldown, sons e ícones já preenchidos se achar pelo nome).
3. No player: troque o `PlayerController2D.cs` pelo novo e adicione `X8PaletteRecolor` (arraste o SpriteRenderer do corpo em `body`) e `WeaponSwitcher`.
4. No `WeaponSwitcher.bossWeapons` adicione as armas NA ORDEM: OpticShield, SqueezeBomb, DarkArrow, ThunderDancer, BlastLauncher, CrystalBouncer, DriftDiamond, FireDash, GigaCrash, XDrive. Marque `active` nas que quiser testar (ou chame `Unlock("panda_weapon")`).
5. Em cada `X8WeaponData` arraste os prefabs `Projectile` em `regularShot` / `chargedShot` (sem eles a arma não atira).
6. Teclas padrão: **Q** esquerda, **E** direita, **R** (ou Q+E juntos) volta ao Buster. Há campos para nomes de botões do Input Manager.

## Chefe -> collectible
panda=`panda_weapon` (BlastLauncher), trilobyte=`trilobyte_weapon` (CrystalBouncer), mantis=`mantis_weapon` (DarkArrow), yeti=`yeti_weapon` (DriftDiamond), rooster=`rooster_weapon` (FireDash), sunflower=`sunflower_weapon` (OpticShield), antonion=`antonion_weapon` (SqueezeBomb), manowar=`manowar_weapon` (ThunderDancer), `full_icarus` (GigaCrash), `full_hermes` (XDrive).

## API
- `Unlock(collectible)`, `Select(nome)`, `ChangeLeft/Right()`, `SetBuster()`
- `AddAmmoReserve(float)`: dá munição à arma com menos munição (como `add_to_ammo_reserve`)
- `X8PaletteRecolor`: `SetPalette`, `ResetPalette`, `Flash`, `SetCharge`, `SetAlert`, `SetBlink`
- HUD: o switcher já chama `X8HudEvents.RaiseChangedWeapon` (Buster = `null`, o HUD esconde a barra).

## Shader
- Usa `Shader.Find("X8/PaletteSwap")`: arraste o shader no campo `shader` do Recolor ou ponha em *Always Included Shaders* para build.
- Compara no espaço gamma (mesmos valores do Godot) com tolerância 0.01. **Os sprites precisam estar sem filtro/compressão** (Point, Compression None), senão as cores deixam de bater.
- Ordem de substituição como no Godot: cristal 1-3, depois cor principal 1-6.
- Shader CG sem SRP Batcher: funciona no Built-in e no URP 2D (como unlit).

## Diferenças / limitações
- O Buster continua sendo disparado pelo `PlayerController2D`; boss weapons usam o gancho `shotOverride`.
- Tiro carregado = `chargedLevel` (padrão 2 no seu controller, equivalente ao nível 3 do Godot). Ajuste se quiser.
- **Comportamentos específicos** de cada projétil (BlastLauncher, CrystalBouncer, ThunderDancer, OpticShield, FireDash, DriftDiamond, GigaCrash, XDrive...) NÃO foram portados: o switcher só instancia o `Projectile` genérico que você configurar.
- Cores da armadura quando o Buster está equipado (`busterArmorColors`) são opcionais e inferidas.
- Não portados: menu de pausa das armas (HotSwap), telas WeaponGet, carga do Hermes/Icarus.
