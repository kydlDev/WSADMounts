What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Animation**

| Setting | Default | What it does |
|---|---|---|
| Backward Animation | BackwardWalk | How your mount looks while it walks backwards, for you and for every other player. BackwardWalk: a real backward walk, made for the Lox, Asksvin and Moose (other mounts use ReversedWalk). ReversedWalk: the mount's own walk played in reverse. Moonwalk: the mount keeps its forward walk while it moves backwards. |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off while playing normally. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Your own choice: switches the whole mod on / off for you. Off: mounts ride as in the normal game. |
| Enable Custom Controls | true | Your own choice: on = steer your mount with all movement keys (W/A/S/D or the stick, relative to the camera) and walk it backwards; off = the normal game's riding (S stops, no walking backwards). |
| Enable Mount Jump | true | Your own choice: on = Space (controller: jump) makes your mount jump while you ride it; off = Space gets you off the mount, as in the normal game. You get off with Use (E) either way. |
| Enable Mount Attack | true | Your own choice: on = attack makes your mount do its light attack (Lox, Asksvin: Bite; Moose: Horns) and secondary attack does its other attacks (Mount Attack Keys sets how; Lox: Stomp; Moose: Hooves, Horn sweep; Asksvin: Headbutt, Pounce); off = attacking gets you off the mount, as in the normal game. |
| Mount Attack Keys | Cycle | Your own choice, for mounts with more than one attack. Cycle: the attack key is the light attack and the secondary attack key does the other attacks one after the other, one per press. OwnKeys: every attack has its own key: attack = light attack, secondary attack = the second attack, the Tertiary Attack Key = the third attack (Moose: Horn sweep; Asksvin: Pounce; the Lox has no third attack). Only used while Enable Mount Attack is on. |
| Tertiary Attack Key | empty | Your own choice: the key that makes your mount do its third attack while Mount Attack Keys is OwnKeys (empty = no key, the third attack is not available). Pick a key the game does not use while you ride. |
| Enable Mount Sprint | true | Your own choice: on = the sprint key makes your mount run faster than in the normal game and use less saddle stamina; off = your mount does not run at all, it only walks. |

**Mounts**

| Setting | Default | What it does |
|---|---|---|
| AdjustedMounts | empty | The mount prefabs WSADMounts must leave alone, separated by commas (for example: Lox, Asksvin). Every prefab in this list gets its own section 'Mount - <prefab>' in this file and its own tab in the F6 menu with Disable All (on from the start: that mount rides exactly as in the normal game) and one Disable box for each part of the mod (custom controls, mount jump, mount attack, mount sprint) that you can use instead after switching Disable All off. The prefab name is the game's name of the creature (Lox, Asksvin, a modded mount's own name); the letter case does not matter. Removing a name removes its section. |
