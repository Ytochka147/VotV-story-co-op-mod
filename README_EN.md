[Русский](README_RU.md) · [English](README_EN.md) · [Українська](README_UK.md)

# [StoryCoop Lab7](Build/Playtest.md) for Voices of the Void 0.9.0n

Install [Lab7](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/tag/v1.4.2-Lab7) on each PC for groups of three or four. The downloads below are for the previous stable release 1.4.2.

## Update an existing game

[**Download StoryCoop-Update-1.4.2.exe**](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-Update-1.4.2.exe) · [SHA-256](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-Update-1.4.2.exe.sha256)

This single offline file contains the 1.4.2 release for installed StoryCoop 1.1.x b359 and ATV 1.2.x–1.4.1 bg447.

1. The host saves with F5. All players close VotV, StoryCoop and TestCoop.
2. Each player opens the updater on their own PC and selects the **StoryCoop.exe** used for the previous session. If you played ATV, select the launcher inside **StoryCoop-ATV**. **StoryCoop_1.2.1.exe** also works.
3. The host checks the most recent world and the world count. Zero worlds is normal for a guest. Click **Update to 1.4.2** and wait for confirmation.
4. Open **StoryCoop.exe** in that same folder. The host selects the saved world, clicks **Continue story** and sends a fresh invite. No import is needed.

Saves, inventories, positions and player identity stay in place. The updater verifies a snapshot in `Backups/…-SC142-…` before replacing files. Use **Restore** to recover a world in the launcher. Previous mod components go to `SC-Updates`. To restore them, run the same updater and select the installation again. Mod rollback keeps current saves. Older versions may be unable to load newer saves. After an interruption use **Select folder** to choose the installation for recovery.

If you also have a clean 1.4.2 installation, select the old folder with the desired session. The updater keeps separate installations independent and never merges progress or transfers identity keys. For a first installation use the ZIP below.

## Clean installation

[**Download the Windows x64 build**](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-1.4.2-Win64.zip) · [SHA-256](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.2/StoryCoop-1.4.2-Win64.zip.sha256)

Lab7 supports two to four players. Each player needs their own copy of **VotV 0.9.0n**, Windows x64 with .NET Framework 4.8 and about **9 GB** for an isolated game copy. The ZIP includes all mod dependencies. No previous StoryCoop installation is required.

## First launch on each PC

1. Extract the entire archive into a new writable folder with a short path such as `D:\StoryCoop130`. Keep your old installation and saves.
2. Run **StoryCoop.exe** and select a language. Click **VotV.exe…** and choose the original **VotV.exe**. On the first game launch StoryCoop checks and copies files into Game. Your original installation stays intact.
3. The host can select **Import world** and choose the main story file `s_name.sav` to copy the world and its sublevels. A new installation creates a separate profile. Importing an old world leaves the personal identity and earlier guest inventory in the old installation. Keep it until you have checked your progress.
4. Send each friend the ZIP download link. Keep your installed folder, keys and saves private.

## Language

Choose **Русский**, **English** or **Українська** at the top right before starting the game. The launcher updates immediately and stores your preference in `language.txt`. The Multivoid interface uses it at the next game launch. Each player may use a different language. Base game text, story content and player-made assets stay as configured in VotV.

## Host and join

1. Use the same LAN or VPN, for example Radmin VPN. The host opens **Create or continue**, sets **Seats incl. host** to 4 for three or four people or 2 for a duo, selects a story world and the host IPv4 on that network, then clicks **Continue story**. UDP 47621 needs to be reachable between PCs. A 127.x address works only on the same PC.
2. For a new campaign choose **New world → Create world in VotV**. Start a single-player story world with a name of 1–24 Latin letters, digits, hyphens or underscores. Press F5, exit and resume the world from this launcher.
3. Once loaded, the host clicks **Copy code** and privately sends the same code to each guest. It contains the password. The guest selects **Join by code**, pastes the entire invitation with Ctrl+V and clicks **Connect**. Use a fresh code for each session. b359 and bg447 cannot join each other.
4. **Use host item positions · test** is enabled by default. A VOTVBG447H invitation asks the guest to keep eligible resting items in the host position. To compare ordinary bg447 physics, uncheck it before hosting again and share the new VOTVBG447 code. This is an experiment. Drift can still occur.
5. Use the same local copy next time. Guest inventory and position depend on the host world and player identity. Press F5 before exiting. New backups appear under **Backups**. Use **Restore** to create a new slot.

## Two on one ATV

The first player mounts the ATV as driver and stops on level ground. The second player looks at the occupied ATV and presses their normal interaction key. Either player may drive. If boarding fails, clear the path to the seat. The passenger can look around with the mouse and use the stand-up key to dismount. Leave space on the right. The driver getting off does not automatically clear the passenger seat.

Before an important save, both players should get off, stand still and wait for the host to save with F5. When seating is detected, the launcher skips its extra guest position adjustment. Saving in motion still needs testing.

## Furniture and decor

When a guest sits, the host attaches the remote model to its seat. StoryFurniture checks the pose and disables collision on that model while attached. Sit near a wall, try another cushion, then stand. Check that the host sees the guest sitting and the couch stays in place. This still needs in-game verification.

To check poster placement and other decor, the host and each guest press **Ctrl+F8** after placing the objects. Compare one guest at a time in **CheckItems.exe**. Select both `Reports\Decor-…-host.txt` and `Decor-…-guest.txt` from the same session. See [item and furniture checks](StoryCoop_ItemSync_EN.md).

## Testing on one PC

Close the game and launcher. Run **TestCoop.exe**, choose **Other tests** and select **StoryCoop.exe** and a story world from Profile. Enter test numbers separated by commas, choose the item mode and type `START`. The two copies under LabData require about 18 GB extra and a short ASCII path. See `LabData\Runs\…\Results.txt`. Test 30 needs a couch and 31 a chair in the selected world. Option 0 runs all 31 scenarios and may take several hours.

Wait for the guest item check to finish on join. **Items** writes a summary to Reports. `HIT_LOST` indicates a hit before object binding. `PILE_ABSENT` means the host could not resolve the pile. `BIND_ABORT` and `BIND_GAP` signal an incomplete check. If extra items persist, save reports on both PCs and rejoin with a fresh code. The launcher does not delete suspected duplicates.

The script temporarily enables continuous collision detection for eligible locally grabbed objects through release. This experimental measure cannot free objects that are already stuck. Closing a network session also generates a summary. Keep raw logs and LabData private.

## Contents

The ZIP includes the unsigned third-party [Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/releases/tag/bg447-dev), UE4SS, StoryIcons, StoryPosition and StoryFurniture. It excludes VotV and optional Multivoid models. Automated tests cover Windows installation fixtures, the interface, log interpretation and simulated game objects. A complete story playthrough still needs verification in game. See Licenses for third-party notices.

## Shared assets, television and radio

1. Enable Custom Content in the world. All players need the same version. When hosting, review the Assets folder and permissions, then click **Merge Assets**. Supported files go into SharedAssets/Assets beside the launcher. Guest contributions are optional. Files remain available to future sessions. Share the fresh VOTVBG447HC or VOTVBG447C code only with guests you trust.
2. The guest reviews their personal **Assets** folder and selects **Merge Assets**. Use **…** to change folders. Clear the send checkbox for **Receive only**. A host who disables uploads also gets a receive-only connection. The guest downloads the merged library to **GuestCache** before joining. Files use TCP 47622 and the game uses UDP 47621. The launcher leaves firewall settings unchanged.
3. Press **Ctrl+F9** in game to select a category and file. During play you can add a single file to the host library here. Each guest checks the host library every five seconds for new files from other players. Close the device menu and reopen it once the download finishes. If necessary use **Ctrl+F9 → Sync** and refresh the device list manually. Accept the trusted host’s picture prompt. Use windowed mode if needed.
4. Open the powered TV or radio menu. Press **Ctrl+Y**, paste a single YouTube link with Ctrl+V, select YouTube and confirm. When SC_… appears, close the dialog, refresh and select that entry. VotV plays the MP4 on the TV surface or the MP3 on the radio. Use native playback controls. Only download and share authorized recordings. First use downloads SHA-256 verified yt-dlp, Deno and FFmpeg from GitHub (about 180 MiB). Public recordings up to 30 minutes only. Live, private, login and protected streams are unsupported. Service changes may prevent import. You can also select your own H.264/AAC MP4 or MP3.

PNG covers posters, rugs, flags, stickers and four frame types. Select meshes/printer/Name/Name.obj for a printer model. It includes a same-name MTL and the folder’s PNGs. The launcher skips models with missing material or texture files referenced by OBJ or MTL. Changing printer settings in `properties.cfg` no longer duplicates the model. External references, arbitrary files and online.txt are excluded. Clashing names receive distinct names. Limit 8192 files and 16 GiB total. Per file limits are 4 GiB MP4, 512 MiB MP3, 32 MiB PNG or OBJ, 1 MiB MTL.

When rejoining with a damaged guest cache, the launcher downloads a fresh copy into a new folder. During a live repair it keeps the earlier bytes as `recovered-….bin` in GuestCache. Hosts who copy files directly into SharedAssets/Assets can select **Sync** to announce them.

### Missing files and playback

- Enable **Custom Content** on every PC. Accept the Multivoid picture request from a trusted host. The extra trust checkbox applies until the game process exits. Leave it clear to answer prompts manually.
- The host keeps contributions in **SharedAssets/Assets** for future games. The launcher suggests a populated **Profile/Assets** or **%LOCALAPPDATA%/VotV/Assets**. Check the source before sharing. Previous guest caches are never proposed automatically.
- If an MP4 appears in the list but will not play, check TV power. Open **Ctrl+F9 → TV → Choose file**, select your MP4 and choose **Yes** to make a copy with H.264 video up to 720p and AAC audio. First use downloads FFmpeg from GitHub (about 114 MiB). The original is preserved. Choose the **SC_TV_…** entry on the TV.
- Close the device menu. The mod retries failed imports up to four total attempts and asks the game to repaint changed decor. Different files of the same name get separate entries. Pick the new entry on the intended poster, leave a neighbouring poster unchanged and compare both screens.

### Changing the guest model

On the guest PC open **F1 → Appearance → Skins** and select a model. Try the built-in **kerfur_omega**. For an external skin, install the same trusted pack on each PC under `Game/VotV/Content/Paks/LogicMods/multivoid/` inside the StoryCoop folder before starting the game. Restart and click **Refresh list**. A host missing the pack sees the default model. Sharing excludes .pak files. Printer OBJ files cannot serve as player skins.

### Compare two game windows

Open **TestCoop.exe**, select the tests, click **Run tests** and pick the original **VotV.exe**. Allow 18 GB and use a short ASCII path. Each test uses fresh profiles under LabData. The 31 tests on this screen use fresh worlds. Scroll down for the item scenarios.

- Eight new checks cover a guest striking a can, breaking a held prop, a stack of three cans, a replacement at the same spot, a late spawn, extra trash on join, clearing a pile and releasing a crate. Breaking a wooden crate with a hammer or crowbar still needs a separate live test.

- The printer tests run a host or guest print job with a guest model. They compare model hashes reported by both copies of Multivoid with the original files.
- For decorations, Multivoid generates test pictures in a shared folder. For TV and radio, the launcher transfers two distinct recordings per device between player folders. No YouTube connection is needed.
- Keep both windows open. Optional capture saves both game views to `LabData/Runs/…/test/Views.png`. Only the test windows are captured. Files stay on this PC.

**PASS** in `Results.txt` covers the game scenario. Inspect `Views.png` separately, allowing for different viewing angles. The entry `frames=unavailable` means no visual comparison was possible. **Ctrl+F8** checks texture bindings. Choose **Other tests** for the classic scenarios.
