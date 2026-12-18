# Etapa 3 - Parte 4: OpticShield + FireDash (NÃO testado no Unity)

Extrair na raiz do projeto. Substitui X8BossWeaponPrefabBuilder.cs (já inclui as partes 1-3).

## Novos scripts (Runtime/Weapons/Boss/)
- X8OpticShield.cs: `X8OpticLaser`, `X8OpticShieldCharged`, `X8OpticShieldBubble` (escudo), `X8OpticShieldWeapon`.
- X8FireDash.cs: `X8FireDashProjectile`, `X8FireDashCharged`, `X8FireDashWeapon`.

## Passos manuais
1. Rode Tools > X8 > Criar prefabs das armas dos chefes (esqueleto).
2. No Player adicione `X8OpticShieldWeapon` (weaponName OpticShield) e `X8FireDashWeapon` (weaponName FireDash).
3. FireDashWeapon: configure `groundMask` (camada do cenário). Ele usa Collider2D.Cast do jogador para colidir e ricochetear.
4. Escudo: ajuste `reactMask` (camada dos projéteis inimigos) e dê sprites (front/back; Animator do back com estado "expand").
5. Laser/Raio: Animators com estados start/loop/end onde indicado. hitMask (inimigos) em todos.
6. Opcional: no PlayerController2D, `public void StartDashFall() { dashFall = true; }` (o FireDash chama ao terminar, como start_dashfall).

## Diferenças
- Escudo reage a X8GenericProjectile do time Enemy (no Godot: grupo "Enemy Projectile"); o laser gira até o `creator` do projétil.
- OpticRadar.gd não é usado no jogo original: não portado.
- FireDash: DefaultDeflectable (RigidBody) não portado: o collider principal já trata deflect (IX8Deflectable). Animações do WeaponStasis e luz PitchBlack não portadas.
- Raio carregado do Optic: screenshake via X8GameEvents.EmitScreenshake.
