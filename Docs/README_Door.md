# Portas do X8 -> Unity

Código: Door2D.cs, DoorEvents.cs (+ CameraDoorLink.cs da pasta MegaManX8Camera, + X8HudEvents.cs do HUD).
O PlayerController2D ganhou a API: CutsceneDeactivate / StartListeningToInputs, ForceMovement / StopForcedMovement,
MoveX/MoveY/SetX/SetY, DisableCollision/EnableCollision, SetVerticalSpeed, SetFacing, IsRiding. Use o PlayerController2D novo.

## Montar uma porta
1. Importe door.json (porta comum) ou boss_door.json (chefe) com o importador Aseprite -> gera o controller com
   estados closed / open / opening / closing. Coloque SpriteRenderer + Animator num objeto "Door".
2. Adicione Door2D. Marque kind = Normal / Boss / VerticalBoss. Arraste o PlayerController2D, os 3 sons e blue_explosion.png.
3. Os colliders (bloqueio, detector, punch, bike, ExplosionCloser) são criados sozinhos. Para espelhar a porta, use
   localScale.x = -1 (a direção da travessia vem do sinal do scale, como no Godot).
4. Ligue a câmera: CameraDoorLink no mesmo objeto (previousLimit / nextLimit / explosionLimit, bossDoor) e arraste em Door2D.cameraLink.
5. Porta trancada no começo: ableToOpen = false; destrave com Unlock() (UnityEvent ou código).
6. Porta de chefe: ao fechar dispara DoorEvents.BossDoorClosed e mostra WARNING (showWarningOnFinish).
   O X8IntroText.WarningDone é o gancho para iniciar o chefe.

## Tipos
- Normal (NewDoor): abre, arrasta o X 21 px a 20 px/s, fecha, devolve o controle. Explode com moto a >325 px/s (IDoorCrasher).
- Boss (NewBossDoor): igual, mais boss_door_open/closed, WARNING, e ExplosionCloser (área a 71 px que fecha a porta após explosão).
- VerticalBoss (VerticalBossDoor): X desce 42 px em 1.75 s sem colisão e sai com um pulinho de 50 px/s. Não explode.

## Fora do pacote
- GamePause é só um contador: inimigos/projéteis precisam checar GamePause.IsPaused (o Godot pausava a árvore).
- A animação de "congelar" o X no frame 0 de jump/slide durante a travessia não foi portada.
- Gateway tem GatewayBossDoor.tscn próprio (Freeway.gd / GatewayBossDoor.gd / DoorClose.gd) - não portado.
- Door.gd/Door.tscn/BasicDoor.tscn (sistema antigo) não são usados por nenhuma fase; não portei.
