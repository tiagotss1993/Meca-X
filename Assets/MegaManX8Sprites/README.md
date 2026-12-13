# Sprites e animações do X8 -> Unity

1. Converter (qualquer SO, Python 3):
   pip install pillow zstandard
   python Tools/convert_sprites.py --repo <pasta do Mega-Man-X8-16-bit> --out <SeuProjetoUnity>/Assets/X8Sprites
   (use --only src/Actors/Player para converter só o jogador)
2. Copie Editor/AsepriteJsonImporter.cs para Assets/Editor/ e Runtime/PlayerAnimationBridge.cs para Assets/Scripts/.
3. No Unity: selecione os .json (ou a pasta) em Assets/X8Sprites e use
   Assets > X8 > Import Aseprite JSON   (ou Tools > X8 > Aseprite JSON Importer).
4. Resultado, ao lado de cada sheet:  <nome>_Unity/<tag>.anim  e  <nome>_Unity/<nome>.controller.
5. Jogador: Animator + SpriteRenderer no mesmo objeto; arraste o controller de x_sprites/x em "normalController"
   e o de x_leftarm em "shootingController" do PlayerAnimationBridge.

## Beam de entrada / saída e vitória (Runtime/Player)
PlayerEvents.cs, PlayerIntro.cs, PlayerFinish.cs + PlayerAnimationBridge atualizada (SetOverride / PlayOverride).
- O sprite (SpriteRenderer + Animator + PlayerAnimationBridge) deve ficar num objeto FILHO do corpo físico.
- PlayerIntro: arraste player, bridge, sprite, groundMask e os sons 17_MMX_X_Fade_In / MM_Equip. Começa quando o
  READY termina (X8Hud.Intro.IntroFinished) ou por Begin(). skipIntro = true para testar sem beam.
- PlayerFinish: sons 16_MMX_X_Upgrade_Complete / 18_MMX_X_Fade_Out. Dispare PlayerEvents.RaiseStageClear() (ou Begin()).
  PlayerEvents.LevelEnded avisa quando carregar a próxima fase. BeamOut() serve para cutscenes.
- Tags usadas: beam, beam_in, beam_armor (beam_equip no Godot), victory.
