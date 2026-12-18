# Etapa 3 - Parte 3: DriftDiamond + CrystalBouncer (NÃO testado no Unity)

Extrair na raiz do projeto (mescla com Assets/X8). Substitui X8BossWeaponPrefabBuilder.cs.

## Novos scripts
- Runtime/Weapons/X8MultiShotWeapon.cs: `X8MultiShotProjectile` (base dos tiros em leque) e `X8MultiShotWeapon` (comportamento da arma).
- Runtime/Weapons/Boss/X8DriftDiamond.cs: `X8DriftDiamond`, `X8DriftDiamondCharged`, `X8DriftShoryuken`, `X8DriftDiamondWeapon`, `X8IcePlatform`.
- Runtime/Weapons/Boss/X8CrystalBouncer.cs: `X8CrystalBouncer`, `X8CrystalWallStarter`, `X8CrystalWall`.

## Passos manuais
1. Rode Tools > X8 > Criar prefabs das armas dos chefes (esqueleto) de novo (cria os prefabs novos e liga em Data/Weapons).
2. No Player, adicione (filhos ou no próprio objeto):
   - `X8DriftDiamondWeapon` com weaponName = **DriftDiamond** (5 tiros, 520, 140).
   - `X8MultiShotWeapon` com weaponName = **CrystalBouncer**, numberOfShots 3, speed 420, step 120.
   (weaponName deve ser igual ao X8WeaponData.weaponName.)
3. Sprites/animações dos prefabs: Animator da CrystalWall com estados start/loop/shatter; IcePlatform com start/idle/shatter.
4. Camadas: hitMask (inimigos) e groundMask (cenário) em cada prefab; o filho `platform` da CrystalWall deve estar numa camada que o jogador colide.
5. Opcional: chame `X8DriftDiamondWeapon.Interrupt()` quando uma habilidade "Forced" começar.

## Fidelidade / diferenças
- Shoryuken: horizontal 280 px/s ease-out cúbico, vertical 340 px/s ease-in cúbico, 0,4 s, invulnerável, jogador alpha 0.01. Animação "jump" do WeaponStasis não portada.
- DriftDiamondCharged não é usado no Player.tscn; o charged da arma é o Shoryuken. O original causa dano 2x (mantido em doubleDamage); adicionei quebra ao bater na parede.
- Shoryuken: dano uma vez por alvo (o Godot tem damage_frequency sem uso).
- CrystalWall: dano só de 0,042 a 0,126 s; detectores/raios com Physics2D. CrystalWall.gd e SolidPhaser.gd pertencem ao chefe Trilobyte -> Etapa 7.
- Rastros (rastro/line2D) do CrystalBouncer: use TrailRenderer opcional.
- Multiplicadores damage_to_bosses/weakness ainda não aplicados.
