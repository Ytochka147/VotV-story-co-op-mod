# StoryCoop ATV

[Русский](README_RU.md) · [English](README_EN.md) · [Українська](README_UK.md)

[![Windows checks](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/workflows/windows.yml/badge.svg)](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/workflows/windows.yml)

**1.2.1 · Windows x64 · Voices of the Void 0.9.0n · [Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/releases/tag/bg447-dev)**

| Guide | Installation | Item checks |
| --- | --- | --- |
| [Русский](README_RU.md) | Обновление для StoryCoop 1.1 или ATV 1.2. Распакуйте ZIP и откройте Install.cmd на обоих ПК. | [Синхронизация](StoryCoop_ItemSync_RU.md) |
| [English](README_EN.md) | Update for StoryCoop 1.1 or ATV 1.2. Extract the ZIP and open Install.cmd on both PCs. | [Synchronisation](StoryCoop_ItemSync_EN.md) |
| [Українська](README_UK.md) | Оновлення для StoryCoop 1.1 або ATV 1.2. Розпакуйте ZIP і відкрийте Install.cmd на обох ПК. | [Синхронізація](StoryCoop_ItemSync_UK.md) |

[Скачать ZIP · Download ZIP · Завантажити ZIP](https://github.com/Ytochka147/VotV-story-co-op-mod/archive/refs/heads/main.zip)

Two players share a story world over LAN or VPN. The launcher creates private invitations, tracks backups and guest positions, and lets each player choose a language. Multivoid handles networking, placed items and the passenger seat. This is a test build using an unsigned community dependency. Keep the original game and saves. No game assets, player data or third-party executables are distributed here.

## Development

- `Verify.cmd` builds the Windows tools with .NET Framework 4.8 and runs offline checks. The workflow never launches the game.
- `CheckItems.cmd` builds a local report from one or two logs. Share only redacted summaries. Never post invite codes, raw logs, keys or saves.
- `TestCoop.cmd` runs selected engine tests on two isolated copies of a saved world after local confirmation. It requires an installed ATV build.
- The [translation template](https://github.com/Ghezra/Multivoid/blob/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0/src/votv-coop/locale/multivoid.pot) is from Multivoid. See its [MIT notice](Locales/LICENSE-Multivoid.txt). English is built into the mod. Russian and Ukrainian use gettext catalogues.
