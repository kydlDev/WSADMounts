# WSADMounts

Ride tamed mounts with all movement keys: W/A/S/D (your own key bindings) and walking backwards, on keyboard and controller.

## Features
- **Steer with all movement keys**: W/A/S/D (your own key bindings) move your mount relative to the camera, like walking on foot - diagonals included. The mouse still aims.
- **Walk backwards**: S (or the stick pulled back) makes the mount step backwards at half its walk speed while it keeps facing ahead.
- **Stops on the spot**: let go of the keys and the mount stops at once and stays where it is - park it exactly where you want.
- **Auto-run**: the auto-run key keeps the mount walking with no key held; steer it with A / D, press S to stop.
- **Jump** (Space): the mount jumps with a hand-made jump for the Lox, Asksvin and Moose - front legs first, then the push from the hind legs, landing on the front feet. Jump onto rocks and climb ledges in a few jumps.
- **Attack** with your mount: attack = its light attack (Lox and Asksvin: Bite, Moose: Horns), secondary attack = its other attacks in turn (Lox: Stomp; Moose: Hooves, Horn sweep; Asksvin: Headbutt, Pounce). With `Mount Attack Keys = OwnKeys` every attack has its own key instead: attack = light, secondary attack = the second attack, `Tertiary Attack Key` = the third attack (Moose: Horn sweep; Asksvin: Pounce).
- **Faster sprint**: the sprint key runs faster than in the normal game and uses less saddle stamina.
- **Better handling**: the ridden mount speeds up, slows down and turns much faster than in the normal game.
- **Get off with Use (E)**: Space, attack and dodge no longer throw you off the mount.
- **Leave a mount alone**: type its prefab name in `[Mounts] AdjustedMounts` and it rides as in the normal game. Each name gets a `Mount - <prefab>` section where you can switch off all of the mod for that mount, or only the controls, jump, attack or sprint.
- **Three backward looks** (your choice, other players see it too):
  - **BackwardWalk** (default): a hand-made backward walk for the Lox, Asksvin and Moose (other mounts use ReversedWalk).
  - **ReversedWalk**: the mount's own walk played in reverse.
  - **Moonwalk**: the mount keeps its forward walk while it moves backwards.
- Works on every mount the game rides through its saddle (Lox, Asksvin, Moose) and on modded mounts that use the same saddle code.
- Keyboard and controller.

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).
- Ride a tamed, saddled mount as usual; with the custom controls on, steer it with your movement keys.

## Configuration
Press **F6** to open the KY hub (KydlCore) and pick WSADMounts, or edit `BepInEx/config/com.kydldev.WSADMounts.cfg` (or use the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod | true | Your own choice: switches the whole mod on / off for you |
| General | Enable Custom Controls | true | Your own choice: on = all movement keys and walking backwards; off = the normal game's riding |
| General | Enable Mount Jump | true | Your own choice: on = Space makes your mount jump; off = Space gets you off, as in the normal game |
| General | Enable Mount Attack | true | Your own choice: on = attack / secondary attack make your mount attack; off = attacking gets you off, as in the normal game |
| General | Mount Attack Keys | Cycle | Your own choice, for mounts with several attacks. Cycle: secondary attack does the other attacks in turn. OwnKeys: attack = light, secondary attack = second attack, Tertiary Attack Key = third attack |
| General | Tertiary Attack Key | (empty) | Your own choice: the key for the third attack while Mount Attack Keys is OwnKeys (empty = none; keyboard only, a controller uses the game's own attack buttons) |
| General | Enable Mount Sprint | true | Your own choice: on = faster sprint with less stamina; off = your mount does not run at all |
| Mounts | AdjustedMounts | (empty) | Your own choice: prefab names (comma separated) of mounts the mod leaves alone. Each name adds a `Mount - <prefab>` section with `Disable All` (on to start with) and one box each for `Disable Custom Controls`, `Disable Mount Jump`, `Disable Mount Attack`, `Disable Mount Sprint` |
| Animation | Backward Animation | BackwardWalk | How your mount looks while it walks backwards: BackwardWalk / ReversedWalk / Moonwalk |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |

Edits to the file are picked up while the game runs.

## Thanks
Two features came from player feedback on Discord: the settings for each mount prefab (`[Mounts] AdjustedMounts` and the `Mount - <prefab>` sections) and the attack keys for mounts with two or three attacks (`Mount Attack Keys` and `Tertiary Attack Key`) were both requested by `NomaT`. Thank you for the feedback!

## Translation

WSADMounts writes `config/WSADMounts/translation/English.json` the first time the game starts (KydlCore 1.3.0). It lists the in-game texts and the settings page texts (section names, setting names, descriptions and drop-down values; the `.cfg` file itself stays English). To play it in your language, copy that file to `German.json`, `French.json` or the name of your language, and translate the right-hand side of each line. A line you leave out stays English.

## Multiplayer
Only you need the mod: you can join any server with it, and the server does not need it. Other players who also have it see your mount walk backwards and jump with the mod's animations; players without it see the game's normal forward walk while your mount moves backwards (like the Moonwalk style). When the server has the mod too, the versions must match.

## Together with other mods
WSADMounts is tested in the game together with the performance mods FiresFixes, FiresEasyBakeMeshes and FiresGhettoNetworking. With FiresGhettoNetworking older versions than 1.0.6 did not show the legs of a mount that walks backwards correctly.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
