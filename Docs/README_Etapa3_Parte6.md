# Etapa 3 - Parte 6: tiros do Buster + AltFire (NÃO testado no Unity)

Extrair na raiz do projeto.

## Novos scripts (Runtime/Weapons/Buster/)
- X8BusterShot.cs: `X8BusterShot` (Lemon/Icarus Lemon/Medium/Charged), `X8AuxHeavyBuster`, `X8TripleBuster`, `X8LaserBuster`.
- X8AltFire.cs: segundo botão de tiro (F / botão 3), Lemon ou Icarus Lemon.
- Editor/Builders/X8BusterPrefabBuilder.cs: menu Tools > X8 > Criar prefabs do Buster (esqueleto).

## Passos manuais
1. Rode o menu acima. Prefabs em Assets/X8/Prefabs/Weapons/Buster.
2. Dê sprites/Animators e configure hitMask (inimigos) e groundMask (cenário) em cada prefab. Laser: Animator com estado "end".
3. PlayerController2D.shotPrefabs = [Lemon, Medium, Charged]. X8PlayerArmor.hermesShots = [Lemon, Medium, Charged, Triad]; icarusShots = [IcarusLemon, Medium, Charged, Laser].
4. Adicione X8AltFire no Player (arraste lemon e icarusLemon).
5. Efeitos opcionais: `hitEffect` (já existia no Projectile) e `deflectEffect`.

## Equivalências (não precisam de porte)
Shot.gd, PrimaryShot.gd, Weapon.gd, WeaponChanger.gd, Buster.gd e WeaponStasis já são cobertos por WeaponSwitcher, PlayerController2D (carga/tiro), X8WeaponBehavior e ForceMovement. Deflectable.gd/BikeShot.gd: ver abaixo.

## Diferenças
- Lemon/Charged somem ao bater no cenário (groundMask). Medium/Charged continuam ao MATAR o alvo (como o Godot).
- X8BusterShot emite PlayerEvents.HitEnemy/ChargeHitEnemy ao acertar um X8Actor (liga a recarga do GigaCrash/XDrive e o LifeSteal). Quando portarmos os inimigos (Etapa 4) o evento deve sair só de um lugar; desmarque `raiseHitEvents` se duplicar.
- damageToBosses/damageToWeakness só guardados (aplicar na Etapa 4).
- SecondaryShot.gd não é usado no jogo (AltFire Icarus usa o Icarus Lemon).
- BikeShot (moto/ride armor) e "Deflectable" RigidBody: Etapa 5 (ride armor); o deflect já é feito por IX8Deflectable.
- Laser Buster 2.gd (stub vazio): ignorado.
