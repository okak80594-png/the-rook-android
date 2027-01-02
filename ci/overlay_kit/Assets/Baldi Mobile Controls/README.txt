BALDI MOBILE CONTROLS (normal size, original layout)
===================================================

Prefab: Assets/Baldi Mobile Controls/Prefabs/Baldi Mobile Controls.prefab
Drop it into a scene. It contains two overlay canvases:
  SimpleTouchDPI     - joystick + Interact / Item / Run / Look buttons
  SimpleTouchScaled  - Item1 / Item2 / Item3 slots + Pause button
Layout, sizes and sprites are taken from baldi.apk (level2 MobileControls),
normal size only (no size variants).

Script: BaldiTouchControls (namespace BaldiMobileControls) on the prefab root.
No Control Freak 2 and no Rewired dependency; uses UnityEngine.Input polling.

Public API:
  Move            Vector2 (-1..1) joystick value
  RunHeld / LookHeld / InteractHeld / ItemHeld / PauseHeld
  Item1Held / Item2Held / Item3Held, IsItemSlotHeld(int slot)
Events:
  MoveChanged(Vector2)
  InteractPressed / InteractReleased
  ItemPressed / ItemReleased
  RunPressed / RunReleased
  LookPressed / LookReleased
  PausePressed / PauseReleased
  ItemSlotPressed(int) / ItemSlotReleased(int)  // 1..3

Sprites included:
  CircleSolid01, OutlineCircleSolid01_Pixely, OutlineCircleSolid01_Pixely_Smaller,
  Stick, CursorSprite, ItemButton, RunSprite, Mirror, Pause
