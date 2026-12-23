# Changelog

## 1.0.6

### Fixed
- Together with the mod FiresGhettoNetworking, a mount that steps back did not move its legs properly (its walk animation got the wrong direction). WSADMounts now sets the animation before the other mod reads it.

### Changed
- The code that starts the mod, adds its F6 page and reads the settings of older versions comes from KydlCore 1.3.0 instead of an own copy. Nothing changes while you play.
- Costs less while you play: log lines that are written every frame are no longer prepared while the debug log is off.
- Needs KydlCore 1.3.0 or newer (it was 1.2.3). With it the mod writes its texts to `config/WSADMounts/translation/English.json`; add `German.json`, `French.json` ... next to it (the file name is the game language) to translate the mod's menu. A key a language file lacks stays English.
- The settings page (F6) shows every section name, setting name, description and drop-down value in your language too: they are in `English.json` next to the other texts, and the `.cfg` file itself stays English. That includes the settings of each `Mount - <prefab>` section.
- Every caught error is written to the log with its exact error, and the code was cleaned and checked with the same rules as KydlCore.
- The Tertiary Attack Key is read through KydlCore's shared key helper: it only acts while you are riding and playing (not in chat, the console or a menu), a press is never lost between two frames, and the log warns when another KydlDev mod binds the same key. The key is keyboard-only; with a controller the game's own attack buttons work as before.

### Docs
- The README names the performance mods the mod is tested with and how to open the settings page. New FAQ entry about the legs of a mount that walks backwards.

### Testing
- Unit tests: 209 passed.
- Integration tests: 93 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 60 tests per run (new: thirty saddled lox stand together while one is ridden backwards and at a run), run 3 times in a row on the release build, all green, together with the performance mods FiresFixes, FiresEasyBakeMeshes and FiresGhettoNetworking.
- Visual tests: 4 (pictures of the 4 settings pages General, Animation, Mounts and DebugLog, looked at in the test run: texts, values and drop-down lists are right and nothing is cut off).
- Coverage of the testable code: 100%. Mutation testing (Stryker): 96% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.

## 1.0.5

### Fixed
- The Tertiary Attack Key (the third attack with Mount Attack Keys = OwnKeys) did nothing while the mount was moving: you had to stand still. The game reported the key as held but not as "just pressed" in that frame, so the press was missed. The mod now sees the key going from up to down the way the game does for its own attack buttons. Works with any key, including mouse buttons such as Mouse4, standing or with W held.

### Testing
- Unit tests: 198 passed.
- Integration tests: 76 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 55 tests per run (9 new: every attack while the mount walks on auto-run, with W held, and the real Tertiary key pressed with W held and standing), run 3 times in a row on the release build, all green.
- Visual tests: 0 (no icon or view changed).
- Coverage of the testable code: 100%. Mutation testing (Stryker): 96% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.
## 1.0.4

### Added
- `[Mounts] AdjustedMounts`: type the prefab name of any mount (for example `Lox`, `Asksvin`, `Moose` or a modded mount), several separated by commas, and the mod leaves that mount alone: it rides as in the normal game. Every name you type gets a section of its own, `Mount - <prefab>` (the same way ChestSnapping makes one for each chest).
- In each `Mount - <prefab>` section: `Disable All` (on to start with, so a mount you just typed is left alone) and one box for each part of the mod: `Disable Custom Controls`, `Disable Mount Jump`, `Disable Mount Attack`, `Disable Mount Sprint`. Turn `Disable All` off and tick only the parts you do not want on that mount. Take a name out of the list and its section goes away.
- Requested by `NomaT` on Discord, thank you for the feedback (the 1.0.3 attack keys came from them too).
- Your own choice, per player: it changes nothing for other players, and mounts that are not in the list keep working as before.

### Testing
- Unit tests: 198 passed.
- Integration tests: 76 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 46 tests per run (3 new: a listed mount is left alone, only one part switched off, a mount that is not listed is not affected), run 3 times in a row on the release build, all green.
- Visual tests: 0 (no icon or view changed).
- Coverage of the testable code: 100%. Mutation testing (Stryker): 96% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.

## 1.0.3

### Changed
- Needs KydlCore 1.2.3 or newer (it was 1.2.0).
- No change for players: the code behind the mod is tidier and logs more with the debug log on (throttled, so the game does not slow down).

### Added
- `[General] Mount Attack Keys` (your own choice, for mounts with more than one attack): `Cycle` is the behaviour so far (attack = light attack, secondary attack = the other attacks one after the other, one per press); `OwnKeys` gives every attack its own key: attack = light attack, secondary attack = the second attack, and the new `Tertiary Attack Key` = the third attack (Moose: Horn sweep; Asksvin: Pounce; the Lox has only two attacks). Default: `Cycle`.
- `[General] Tertiary Attack Key`: the key for the third attack in the `OwnKeys` style (empty by default, so nothing changes until you pick one).

### Testing
- Unit tests: 163 passed.
- Integration tests: 75 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 43 tests per run, run 3 times in a row on the release build, all green (the new one checks the `OwnKeys` attack style on the Moose).
- Visual tests: 0 (no icon or view changed).
- Coverage of the testable code: 100%. Mutation testing (Stryker): 96.8% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 6, no allocations.
- Static analysis (SonarQube): no Medium or High issues.

## 1.0.2

### Changed
- WSADMounts is now a player-side mod. The server does not need it: you can join any server with it, and `[General] Enable Mod` is your own switch (it was a server admin setting). Players without the mod just do not see other riders walk backwards or jump with the mod's animations. When the server has the mod too, the versions must match.
- Needs KydlCore 1.2.0 or newer.

### Testing
- Unit tests: 142 passed.
- Integration tests: 49 passed.
- Property-based tests (FsCheck, included in the unit tests above): 3 property checks with generated inputs.
- Coverage of the testable code: 94.8%. Mutation testing (Stryker): 97.9% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 6.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 42 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).

## 1.0.1
- Changed: the mod writes more detail to the log for every decision (same format as the other KydlDev mods); no change in how it plays.
- Testing: new rule tests (every method logs, at least 10 FAQ files); needs KydlCore 1.1.3 or newer.

## 1.0.0
- First version (project created 2026-11-25).
- Steer ridden mounts with W/A/S/D relative to the camera, walk them backwards (hand-made backward walk for the Lox, Asksvin and Moose; reversed walk or Moonwalk as options).
- Mount jump (Space) with hand-made jump animations for the Lox, Asksvin and Moose; the same height every jump.
- Mount attacks: light attack on attack, the other attacks in turn on secondary attack.
- Faster sprint with less stamina drain; faster acceleration and turning while ridden; instant stop when the keys are released.
- Auto-run keeps going while steering; S stops it.
- Get off with Use (E) only while the matching features are on.
