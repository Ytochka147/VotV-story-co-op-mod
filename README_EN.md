[Русский](README_RU.md) · [English](README_EN.md) · [Українська](README_UK.md)

# StoryCoop ATV 1.2.1 for Voices of the Void 0.9.0n

A two-player story update for Windows x64 with .NET Framework 4.8. Both players need an extracted StoryCoop 1.1 b359 or an existing ATV 1.2 installation. [Ghezra/Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/releases/tag/bg447-dev) is an unsigned community build. It handles networking, physics and the passenger seat. The tools have offline Windows checks. Test the game on a copy of your world first.

## Install on both PCs

1. Save, exit the game and close the launcher. Keep your original folder. Share only the update ZIP. Keep your installed copy, player key and Profile private.
2. Extract the complete ZIP to a short writable path. Run **Install.cmd**, choose your language and select your existing **StoryCoop.exe** if prompted. Check the destination.
3. **From ATV 1.2** select its launcher. The installer adds **StoryCoop_1.2.1.exe** alongside it and installs missing translations. Open that new file. Both ATV launchers use the same saves.
4. **From StoryCoop 1.1** allow about 9 GB plus space for saves. Select the original 0.9.0n **VotV.exe** if your game has not been copied yet. The installer downloads about 20 MB from GitHub after confirmation, checks the archive, builds and tests the launcher, and makes separate local copies of the game and saves. For offline installation put [Multivoid-0.9.0n-bg447-dev.zip](https://github.com/Ghezra/Multivoid/releases/download/bg447-dev/Multivoid-0.9.0n-bg447-dev.zip) next to Install.cmd. Installation stops on an SHA-256 mismatch.
5. For a first installation open **StoryCoop-ATV\StoryCoop.exe** inside the 1.1 folder. Check for ATV **1.2.1** and **bg447** in the title. The unofficial label is expected. Progress in 1.1 and ATV is separate after the copy. Open the original launcher to return to 1.1.

## Language

Choose **Русский**, **English** or **Українська** at the top right before starting the game. The launcher updates immediately and stores your preference in `language.txt`. The Multivoid interface uses it at the next game launch. Each player may use a different language. Base game text, story content and player-made assets stay as configured in VotV. Existing custom ru_RU.po and uk_UA.po files are preserved.

## Host and join

1. Use the same LAN or VPN, for example Radmin VPN. The host opens **Create or continue**, selects a story world and the host IPv4 on that network, then clicks **Continue story**. UDP 47621 needs to be reachable between PCs. A 127.x address works only on the same PC.
2. For a new campaign choose **New world → Create world in VotV**. Start a single-player story world with a name of 1–24 Latin letters, digits, hyphens or underscores. Press F5, exit and resume the world from this launcher.
3. Once loaded, the host clicks **Copy code** and sends it privately. It contains the password. The guest selects **Join by code**, pastes the entire invitation with Ctrl+V and clicks **Connect**. Use a fresh code for each session. b359 and bg447 cannot join each other.
4. **Use host item positions · test** is enabled by default. A VOTVBG447H invitation asks the guest to keep eligible resting items in the host position. To compare ordinary bg447 physics, uncheck it before hosting again and share the new VOTVBG447 code. This is an experiment. Drift can still occur.
5. Use the same local copy next time. Guest inventory and position depend on the host world and player identity. Press F5 before exiting. New backups appear under **Backups**. Use **Restore** to create a new slot.

## Two on one ATV

The first player mounts the ATV as driver and stops on level ground. The second player looks at the occupied ATV and presses their normal interaction key. Either player may drive. If boarding fails, clear the path to the seat. The passenger can look around with the mouse and use the stand-up key to dismount. Leave space on the right. The driver getting off does not automatically clear the passenger seat.

Before an important save, both players should get off, stand still and wait for the host to save with F5. When seating is detected, the launcher skips its extra guest position adjustment. Saving in motion still needs testing.

## Diagnostics

- **Items** creates a local summary in Reports. Exiting a network session also produces one. **CheckItems.cmd** can read older logs without installation. See [item checks](StoryCoop_ItemSync_EN.md).
- **TestCoop.cmd** uses two separate local game copies under LabData. Allow about 18 GB extra plus saves and use a short ASCII path. Close VotV and the launcher. Pick the installed ATV launcher, then a main story save in its Profile. Enter test numbers such as `1,2,4` for two rug tests and the ATV. Select the item mode and type `START`. Option `0` runs all 20 tests sequentially and can take hours. See `LabData\Runs\…\Results.txt`. PASS applies to one test only, FAIL indicates a failed check, INCOMPLETE means there was insufficient evidence.
- **Verify.cmd** compiles the tools and runs offline checks without starting VotV.

## Dependencies

The update includes launcher sources, Installer.cs, ItemCheck.cs and language files. Game files, profiles and third-party DLLs are excluded. The initial upgrade uses UE4SS and StoryIcons from the local 1.1 package and extracts the main Multivoid DLL. Optional model packs are omitted. [Passenger documentation](https://github.com/Ghezra/Multivoid/blob/bg447-dev/docs/vehicles.md#the-passenger).

Expected SHA-256 of the bg447-dev archive

`58e8ce7183891f4b85cd818d187bec3ec981332cd12f89df1aa3bea949a809ec`
