# HUD do X8 -> Unity (uGUI)

Arquivos (Runtime/HUD/): X8Hud.cs, X8IntroText.cs, X8HudEvents.cs, X8HudFlash.shader
Assets (X8_HUD_assets.zip): HUD/*.png, Textures/special_bar*.png, Audio/*.wav

## Montagem
1. Importe os PNGs: Texture Type = Sprite (2D and UI) ou Default, Filter Mode = Point, Compression = None.
   (O código cria os sprites e os 9-slices sozinho; funciona com Texture Type Default.)
2. GameObject vazio "HUD" com o componente X8Hud. Arraste:
   barX=X_bar, barBike=R_bar, barRideArmor=R2_bar, barWeapon=Weapon_bar, hpFill=hp_fill,
   barBoss=Boss_bar (e Lumine/Mystery/Secret/Secret2/Sigma se quiser),
   specialBar/specialFillHermes/specialFillIcarus/specialBlink (pasta Textures),
   introSheet=intro.png, bossFillClip=12_MMX_X_Life_Gain, alertClip=38_MMX_Alert_2,
   player=PlayerController2D, cam=câmera.
3. O shader X8HudFlash.shader precisa estar no projeto (faz o piscar branco da barra do X e do chefe).
4. O canvas tem resolução de referência 398x224 (a do jogo). Para pixel perfeito use Pixel Perfect/ratio inteiro.

## Como o resto do jogo fala com o HUD (substitui o singleton "Event" do Godot)
X8HudEvents.RaiseStageStart();                 // mostra READY (1.2 s) -> x8Hud.Intro.IntroFinished
X8HudEvents.RaiseShowWarning();                // mostra WARNING (1.75 s) + som -> x8Hud.Intro.WarningDone (inicie o boss aqui)
X8HudEvents.RaiseBossHealthAppear(boss);       // boss implementa IBossHealth; barra enche 1 por 0.033 s com som
X8HudEvents.RaiseBossHealthHide();
X8HudEvents.RaiseSetBossBar(X8Hud.BossBarStyle.Sigma);
X8HudEvents.RaiseHealableAmount(n);            // LifeSteal: barra vermelha atrás da vida
X8HudEvents.RaiseDisabledLifesteal();
X8HudEvents.RaiseFadeOut(); / RaiseFinalFadeOut();   // x8Hud.FadeOutFinished avisa quando escureceu
X8HudEvents.RaiseNewCameraFocus(true/false);   // foco na montaria / no X
X8HudEvents.RaiseRidearmorActivate/Deactivate();
X8HudEvents.RaiseChangedWeapon(new X8HudWeapon{ name="...", icon=X8Hud.CropWeaponIcon(tex16), ammoColor=..., currentAmmo, maxAmmo });
   (o X8HudWeapon é lido todo frame: mantenha currentAmmo atualizado no mesmo objeto; nome com "Buster" esconde a barra)
X8HudEvents.RaiseSpecialActivated/Deactivated(ISpecialWeapon);   // XDrive = hermes, outros = icarus
X8HudEvents.RaiseCollected();                  // reavalia a barra especial
Também: x8Hud.rideHealth = () => vidaDaMontaria;  x8Hud.currentArmorSet = () => "hermes"/"icarus"/"none";

## Não portado (só debug / outros sistemas)
Debugger.gd + DebugAndCheats.tscn (menu de cheats), BossOrder.gd (botões da ordem de bosses da Lumine),
Pause.gd/Options, DialogBox, dps_hud.gd (texto de DPS do Mantis), textos de debug (X Debug Info, Input Info).
