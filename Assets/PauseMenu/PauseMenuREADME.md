# Conversão do menu Pause — Godot para Unity UI (C#)

Esta pasta contém uma primeira conversão funcional dos scripts ligados à cena
`src/Options/Pause.tscn` do projeto Mega-Man-X8-16-bit.

## Scripts convertidos

| Script original Godot | Script Unity C# |
|---|---|
| `Pause.gd` | `PauseMenuController.cs` |
| `CoverScreen.gd` | `PauseCoverScreen.cs` |
| `Button.gd` | `PauseMenuButton.cs` |
| `CallbackButton.gd` | `PauseCallbackButton.cs` |
| `Highlighter.gd` / `OptionsGroup.gd` | `PauseOptionGroup.cs` |
| `PauseSubtank.gd` | `PauseSubtankSlot.cs` |
| `Weapons.gd` | `PauseWeaponsPanel.cs` |
| `Weapon.gd` | `PauseWeaponSlot.cs` |
| `ArmorDisplay.gd` | `PauseArmorDisplay.cs` |
| `lifebar.gd` | `PauseHealthBar.cs` |
| `lives_number.gd` | `PauseLivesDisplay.cs` |
| `ExitDisablerReceiver.gd` | `PauseExitDisabler.cs` |
| `Exit.gd` | `PauseExitButton.cs` |
| `X_icon.gd` | `PauseXIconDisplay.cs` (visual portion; shader needs Unity equivalent) |

A cena também referencia `Exit.gd` e `X_icon.gd`. A ação de saída deve ser
conectada por `PauseCallbackButton`/`PauseMenuController.LoadScene`; a parte
visual do ícone X depende dos sprites e do shader de armadura do jogo e deve
ser ligada ao material/sistema visual equivalente na Unity.

## Configuração básica na Unity

1. Crie um `Canvas` (Screen Space - Overlay).
2. Dentro dele crie `Background`, `PausePanel` e um objeto `Cover` com `CanvasGroup`.
3. Adicione `PauseMenuController` ao Canvas ou a um objeto controlador.
4. Arraste os objetos correspondentes aos campos do Inspector.
5. Configure os botões com `Button` e adicione `PauseMenuButton` para o realce visual.
6. No `Button > On Click()`, ligue `PauseCallbackButton.InvokeCallback` ou diretamente
   uma ação pública do controlador.
7. Para retomar, ligue o botão a `PauseMenuController.ResumeGame`.
8. Para abrir os submenus, ligue aos métodos `OpenKeyConfig`, `OpenOptions` e
   `OpenAchievements`. Para fechar, use `CloseSubmenu` com o painel correspondente.
9. Configure o `EventSystem` e os módulos de input da UI.

## Input

O controlador usa `Input.GetButtonDown("Cancel")`, compatível com o Input Manager
clássico. No projeto com Input System novo, adapte `Update()` para uma ação `Pause`
ou use um `InputActionReference`.

## Importante: integração com o jogo

O original depende de singletons e sinais próprios do Godot:
- `GameManager`: estado do jogador, controle, inventário, armas, troca de fase,
  música e pausa.
- `GlobalVariables`: vidas e saúde guardada nos subtanks.
- `Savefile`: salvar o jogo.
- `Event`: eventos de pausa, cura e troca de arma.
- Recursos `BossWeapon` e dados `.tres`: definição e munição das armas.

Esses sistemas não existem nesta conversão isolada. Os `UnityEvent` e métodos
públicos são pontos de integração: conecte-os aos seus scripts de jogador,
inventário, save, áudio e cenas. Não existe conversão automática segura desses
sistemas sem os scripts correspondentes.

## Diferenças importantes

- `Time.timeScale` é definido como zero ao terminar a animação de abertura e
  volta a 1 ao terminar o fechamento. As animações usam `Time.unscaledDeltaTime`.
- O controlador pressupõe que o jogo normalmente roda com `Time.timeScale = 1`.
  Se seu jogo usa outros valores de escala, guarde e restaure o valor anterior.
- O original verifica se o jogador tem controle, se há transição ativa e se a
  sequência final impede pausar. Ligue essa regra ao método `CanPause()`.
- Os quatro subtanks do original precisam ser instanciados/configurados com seus
  IDs e capacidade. A conclusão da cura deve chamar `CompleteUse`.
- As armas devem receber nomes, ícones, munição e IDs do sistema de armas da Unity.
- Para a fonte pixel art, importe o atlas/fonte correspondente e configure TMP
  separadamente; o código não substitui os assets visuais do projeto.

## Namespace / dependências

Os scripts foram escritos sem namespace para facilitar a ligação no Inspector.
`PauseWeaponSlot`, `PauseLivesDisplay` e o README usam TextMeshPro; importe
`TMPro` (TextMeshPro Essentials) no projeto.
