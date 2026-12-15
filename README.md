# StoryCoop 1.4.0 · Voices of the Void 0.9.0n

[Русский](README_RU.md) · [English](README_EN.md) · [Українська](README_UK.md)

[**Обновить с сохранениями · Update and keep saves · Оновити зі збереженнями**](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/StoryCoop-Update-1.4.0.exe) · [SHA-256](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/StoryCoop-Update-1.4.0.exe.sha256)

[**StoryCoop-1.4.0-Win64.zip**](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/StoryCoop-1.4.0-Win64.zip) · [SHA-256](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/StoryCoop-1.4.0-Win64.zip.sha256) · [Windows checks](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/workflows/windows.yml)

| Guide | Windows x64 · .NET Framework 4.8 | Diagnostics |
| --- | --- | --- |
| [Русский](README_RU.md) | Распакуйте ZIP в новую папку. Запустите StoryCoop.exe и укажите VotV.exe из оригинальной игры. Прошлые версии мода не нужны. | [Предметы и мебель](StoryCoop_ItemSync_RU.md) |
| [English](README_EN.md) | Extract the ZIP into a new folder. Open StoryCoop.exe and select the original VotV.exe. No earlier mod is required. | [Items and furniture](StoryCoop_ItemSync_EN.md) |
| [Українська](README_UK.md) | Розпакуйте ZIP у нову папку. Запустіть StoryCoop.exe та вкажіть оригінальний VotV.exe. Попередні версії мода не потрібні. | [Предмети та меблі](StoryCoop_ItemSync_UK.md) |

## Shared library

Ctrl+F9 • двусторонний обмен / shared library / спільна тека. Ctrl+Y • TV / Radio. TCP 47622 for files, UDP 47621 for game traffic. Both players need the same version. The linked guides cover consent, file limits and a fresh two-window printer test. [Reference comparison](https://github.com/Ytochka147/VotV-story-co-op-mod/releases/download/v1.4.0/ModelCheck.png) renders transferred test models outside the game.

## For developers

The compiled download includes [Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/releases/tag/bg447-dev), UE4SS, the StoryIcons, StoryPosition and StoryFurniture scripts, and three launcher languages. Each player supplies their own game. Multiplayer and the additional seat checks are experimental. Offline tests cover fixtures and simulated actors. Real sessions require VotV.

- After Build.cmd, run Build/Make-Update.ps1 to verify the new ZIP checksum, pin the exact bytes in the offline updater and simulate upgrades.
- `Verify.cmd` compiles the tools, checks the manifests and runs offline tests. `lua5.4 Tests/Furniture.lua` exercises the Lua script.
- `Build.cmd` builds the portable folder, ZIP and SHA-256 file in Dist from a fresh source checkout. `Install.cmd` builds when needed and opens the launcher. Download dependencies are checked before use. To build offline, place `Multivoid-0.9.0n-bg447-dev.zip` and `Thunderstore-unreal_shimloader-1.1.7.zip` at the source root.
- [Builder](Installer.cs) · [Dependency sources and hashes](Build/Dependencies.cs) · [Component checksums](Runtime/components.txt) · [UE4SS license](Runtime/LICENSE) · [Multivoid license](Locales/LICENSE-Multivoid.txt)
- Keep local player data, keys, saves, game binaries and logs private. Publish only a ZIP made from a clean staging folder.
