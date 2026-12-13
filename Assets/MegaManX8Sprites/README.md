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
