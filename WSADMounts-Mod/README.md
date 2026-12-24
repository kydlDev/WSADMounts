# WSADMounts

Ride tamed mounts with all movement keys, walk backwards, jump and attack, on keyboard and controller. For the Lox, the Asksvin, the Moose and modded mounts that use the game's saddle.

## Features
- **Steer with W/A/S/D** (your own key bindings), relative to the camera, diagonals included. Let go and the mount stops on the spot.
- **Walk backwards** with S, in one of three looks: a hand-made backward walk, the normal walk in reverse, or a moonwalk.
- **Auto-run:** keep walking, steer with A / D, stop with S.
- **Jump** with Space, with an own animation, up rocks and ledges.
- **Attack:** light attack and secondary attack, or one key for each of its attacks.
- **Faster sprint** that costs less stamina, and quicker turning and stopping.
- **Get off with Use (E)** only: Space, attack and dodge no longer throw you off.
- **Leave a mount alone:** add its prefab name to `AdjustedMounts` and switch off everything or single parts for it.

## Settings
Press **F6** and pick WSADMounts, or edit `BepInEx/config/com.kydldev.WSADMounts.cfg`. Everything is your own choice; the server does not decide it.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | The whole mod |
| Enable Custom Controls | true | Off: ride as in the normal game |
| Enable Mount Jump, Enable Mount Attack | true | Off: these keys get you off, as in the normal game |
| Enable Mount Sprint | true | Off: your mount does not run at all |
| Mount Attack Keys | Cycle | Cycle: secondary attack does the other attacks in turn. OwnKeys: every attack has its own key |
| Tertiary Attack Key | empty | Key for the third attack with OwnKeys (keyboard only) |
| Backward Animation | BackwardWalk | BackwardWalk, ReversedWalk or Moonwalk |
| AdjustedMounts | empty | Mounts the mod leaves alone, each with its own section |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Only you need it, together with KydlCore, on any server. Players who have it see your mount's backward walk and jump; others see the normal walk. If the server has it too, both need the same version.

## Thanks
To `NomaT` for asking for the settings per mount and the keys for the second and third attack.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
