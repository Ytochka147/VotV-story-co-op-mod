[Русский](README_RU.md) · [English](README_EN.md) · [Українська](README_UK.md)

# Item synchronisation

StoryCoop 1.4.0 · VotV 0.9.0n · b359 compared with bg447-dev · 15 December 2026

bg447 handles guest placement requests and reports the final positions of resting items. These paths are missing in b359. Confirm the outcome on two screens. Windows build checks cover the tools and synthetic messages. They cannot establish that both players saw a rug.

## Remote sitting · SC-010

In b359 the guest could see themselves sitting while the host saw a standing character on the couch. In bg447 the host assigns a cushion and attaches the remote model with collision disabled. StoryFurniture rechecks both animation layers and collision on the attached model. It never moves the furniture or player. Multivoid handles release and standing.

Run **TestCoop.exe** with 30 for a couch or 31 for a chair. The selected world must contain the furniture. PASS requires a guest sit confirmation, matching host attachment, repeated host seat-pose samples, collision disabled, at most 5 cm of furniture movement during observation, and a return to standing. FAIL indicates an observed fault. Missing evidence gives INCOMPLETE. Also check near a wall, try different cushions and rejoin. Look for CHAIR_HOST, CHAIR_ATTACH, CHAIR_STAND, CHAIR_MISSING and SEAT_POSE.

## Poster and decor placement · SC-011

1. Place a stock poster, then another beside it at a different angle. Repeat with rugs, stickers, frames or flags. Wait until everything settles. With the launcher still open, both players press **Ctrl+F8** in the game. Keep objects still between snapshots.
2. Share only the two **Reports/Decor-…txt** files. They include a session fingerprint, role and in-game object coordinates. Names, addresses, invites and images are excluded. Ctrl-select the pair in **CheckItems.exe**. Repeat after removal and rejoining, with a new pair each time.
3. The report counts host objects, guest objects and unique matches. It checks type, position within 3 cm, rotation within 3°, scale within 0.02 per axis and the hidden flag. Each item matches at most once. Nearest unmatched candidates show estimated differences. The limit is 400 loaded objects. Different map areas in memory may affect the counts.
4. POSTER_PUT and POSTER_TAKE indicate requests, POSTER_UP and POSTER_DOWN host actions, POSTER_REJECT and POSTER_KEEP refusals. Check appearance separately. For blank art, check custom content settings and matching files on both PCs under Assets/paintings, posters, rugs and stickers.

| Test | Two-window check |
| --- | --- |
| 21 | Host wall poster and its placement on the guest |
| 22–25 | Guest changes the image on a poster, rug, frame and flag |
| 26 | Images across objects, including placed posters and rugs |
| 27–29 | Lights, a faucet and picking up a candle |
| 30–31 | Guest and host observations of the couch and chair |

Tests 22–26 need a world with custom content enabled. They generate their own test images in an isolated folder and accept them only in these local test processes. Transform matching cannot show whether a texture loaded or a wall occluded an item.

## SC-006 · Picking up an invisible item

Compare **Use host item positions** on and off with equivalent world copies. Start a fresh session and share the new invitation every time. Move a distinctive item from a table to the ground. Before the guest grabs it, compare the visible object, interaction prompt and physical contact. Repeat after throwing, a collision, a suitcase transfer and rejoining. Repeat with dozens of items dropped together. Record who last moved the item and the time.

| Markers | What to check |
| --- | --- |
| GRAB_BIG, GRAB_SHIFT | The first hold update moved the copy over 1 m or by a smaller logged amount. This measures a correction, not the player's reach. |
| COAST_CAP | Motion tracking was at capacity. An item can generate multiple refusals. Check again once it settles. |
| MISS, FOUND | A moving item could not be matched. FOUND means it was matched later. Check its visibility separately. |
| REST_ASK, REST, DRIFT | Position requested, corrected or left drifting after repeated corrections. Compare centimetres. |
| BUSY, CONFLICT, NO_ENTRY | One grab can be refused normally. Verify who holds the item. |
| SNAPSHOT, GHOST, REKEY, NO_BIRTH | Missing or duplicate object after joining. Check creation and object binding. |
| LOST, OWED, COUNT, UNREAD, CAP, LATE | Count the contents, both inventories and nearby drops. Preserve summaries before another attempt. |
| HAND_BIG, NO_CLASS | A held record exceeded the size limit or an item record lacked a class. Test a recorded drive and a hook after reloading. |

bg447 compares eligible resting props at differences above 2 cm or 3°. It waits for rest in one-second intervals, delays the initial sweep by 30 seconds, and limits corrections of one item to three per minute. Held items use a separate path. These thresholds do not apply to b359.

For container actions match grant, confirmation and result by session, slot, id and eid. A completed host operation cannot establish whether the guest saw an icon.

## SC-007 · Only one player sees a laid rug

Use an ordinary rug first. For guest placement follow a single **seq** within one session.

| Side | Evidence |
| --- | --- |
| Guest | ASK requests the operation. |
| Host | GRANT or DENY. Distance or stale data may cause a refusal. |
| Guest | CLIENT_DONE or CLIENT_FAIL for the local action and reply. |
| Host | LAID, REMOVED or LIGHTS for placement, removal or string lights. |

A grant alone is insufficient. Compare position and rotation, have the other player pick up the rug, then rejoin. A host placement may skip the guest request. Check matching custom files under Assets/rugs or Assets/stickers if only the image is missing. White suitcase icons are a separate issue. Sleeping bags use BAG, BAG_NO and BAG_OK for missing transmission, refusal and processing.

## Two-player checklist

Swap actor and observer on each row. Count items on the floor, in hands, in storage and in both inventories.

| Test | Expected outcome |
| --- | --- |
| Order, drop, dismantle and remove an item | One copy. Nothing invisible to grab after removal. |
| Carry, release, throw down a slope and collide | Final positions and pickup points agree. |
| Both grab one battery | One owner. Another grab works after release. |
| Suitcase, cabinet and crate, including last entry and full storage | One transfer, correct count, properties and icons. |
| Nested containers | If supported, contents survive a reload once. An explicit refusal must leave contents intact. |
| Full basket and fish crate | Move and reopen without duplication or loss. |
| Different hands and quick slots, F5, reconnect | Separate inventory and position for each player. |
| Food and battery charge | Both see the same remaining amount. Consume once. |
| Drives, signals, racks | Record and swap simultaneously. One drive, correct data and slot. |
| Orders, printing and photos | One payment and delivery, same image and properties. |
| Workbench | Guest crafts, host takes one result. Ingredients consumed once. |
| Liquid, cables and switches | Levels, connections and flags agree. |
| Fasteners and supports | Fixed props resist grabbing. No suspended duplicate after detaching. |
| Rug, sticker, candle, lights, faucet and sleeping bag | Placement and removal visible and persistent. |
| Cleanup | Rake, bag and move trash. Same piles and fill levels. |
| Lift and ATV cargo | Cargo follows the platform and remains reachable. |
| ATV | Swap driver, board, exit and reconnect. Passenger seat becomes free. |
| Disconnect with an item, F5 and restart both games | No ghost grabs or duplicates. Check position and inventory. |

**TestCoop.exe** uses isolated local copies. Tests 1–2 cover rugs, 3 and 5 crates, 4 ATV, 6–7 falling and pushing, 8 item actions, 9–13 containers and throws, 14–20 placement. Keep LabData private. Missing or timed-out verdicts are inconclusive.

## Reports and limits

**Items** writes Reports while playing. Exiting a network session also saves a summary with up to 500 recent events. **CheckItems.exe** reads one or two files from Game\VotV\Binaries\Win64, including multivoid.log.previous. Each player should generate their summary before starting again. Compare within the same session and account for clock differences. Identifiers can be reused. ! indicates risk, ? needs review, + marks a result, · an observation. No warning does not prove a match. The reader works locally and leaves saves intact. Never post raw logs, keys, invitation codes or Profile.

Check the upstream reports for [basket #86](https://github.com/Ghezra/Multivoid/issues/86), [drive #53](https://github.com/Ghezra/Multivoid/issues/53) and [workbench #87](https://github.com/Ghezra/Multivoid/issues/87). The [release notes](https://github.com/Ghezra/Multivoid/releases/tag/bg447-dev) mention fish crates, lift cargo and nailed objects. Recheck all three. Large profiles, containers and images have size limits.

## Source review

| Area | C++ files | Unchanged | Changed | New |
| --- | ---: | ---: | ---: | ---: |
| props | 210 | 139 | 41 | 30 |
| items | 23 | 21 | 0 | 2 |
| building | 15 | 4 | 7 | 4 |
| **Σ** | **248** | **164** | **48** | **36** |

[ItemSources.tsv](ItemSources.tsv) lists 248 verified source blobs. The review matched 3,912 local includes and 122 ReliableKind names. The checker uses 115 rules with positive examples and chat lookalikes, plus checks of displacement, container actions and zero refusals. Source inspection cannot confirm delivery in a live session.

[b359](https://github.com/VOTV-MP/Multivoid/tree/a759234c339f3b5cb815f11da4e7e6a13f93e912) · [bg447](https://github.com/Ghezra/Multivoid/tree/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0) · [prop_rest_sync.cpp](https://github.com/Ghezra/Multivoid/blob/bg447-dev/src/votv-coop/src/coop/props/prop_rest_sync.cpp) · [building_laid_ask.cpp](https://github.com/Ghezra/Multivoid/blob/bg447-dev/src/votv-coop/src/coop/building/building_laid_ask.cpp) · [building_laid_judge.cpp](https://github.com/Ghezra/Multivoid/blob/bg447-dev/src/votv-coop/src/coop/building/building_laid_judge.cpp) · [ATV](https://github.com/Ghezra/Multivoid/blob/bg447-dev/docs/vehicles.md#the-passenger)
