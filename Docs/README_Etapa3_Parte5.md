# Etapa 3 - Parte 5: GigaCrash + XDrive (NÃO testado no Unity)

Extrair na raiz do projeto. Substitui X8BossWeaponPrefabBuilder.cs (inclui as partes 1-5).

## Novos scripts
- Runtime/Weapons/X8SpecialWeapon.cs: base das armas especiais (ativa só com armadura completa; recarrega por hit/kill; tecla Z).
- Runtime/Weapons/Boss/X8GigaCrash.cs: `X8GigaCrashExplosion`, `X8GigaCrashStart`, `X8GigaCrashWeapon`.
- Runtime/Weapons/Boss/X8XDrive.cs: `X8XDriveWeapon`.

## Passos manuais
1. Rode Tools > X8 > Criar prefabs das armas dos chefes (esqueleto).
2. No Player adicione `X8GigaCrashWeapon` (weaponName GigaCrash, requiredArmor icarus) e `X8XDriveWeapon` (weaponName XDrive, requiredArmor hermes). Arraste o `X8PlayerArmor` no campo `armor` (ou deixe vazio: ele procura).
3. As duas armas precisam estar na lista `bossWeapons` do WeaponSwitcher (como já estavam, GigaCrash e XDrive por último).
4. Tecla especial: `specialKey` = Z por padrão (select_special do Godot); `specialButton` aceita um botão do Input Manager.
5. GigaCrashStart: Animator com estados intro, fire_loop, fire_idle, fire_end; ajuste `fireEndDuration` ao clip. A explosão precisa de hitMask (inimigos).
6. XDrive: arraste (opcional) sons/partículas/flash/trail. Chame `X8XDriveWeapon.RemoveBuff()` ao entrar numa cápsula (evento capsule_entered).

## Diferenças
- Ciclo de cores da paleta quando carregada: não portado.
- Jogador parado durante o GigaCrash = ForceMovement(); animação "fall" do WeaponStasis não portada.
- XDrive: invulnerabilidade rolante (0,1 s a cada passo), cura via PlayerEvents.RaiseXDrive (X8LifeSteal) e X8GameEvents.XDrive.
- GigaCrashExplosion destrói-se sozinha (o Godot dependia do pai).
- O desbloqueio da conquista XDRIVEDODGE fica com o sistema de conquistas (escuta X8GameEvents.XDrive).
