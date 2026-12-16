# StoryCoop 1.4.2 · TV2

**RU** Тестовая сборка. Распакуйте отдельно, откройте TestCoop.exe и отметьте только «Телевизор» и «Радио». Сборка использует изменённый Multivoid bg447. Обе стороны должны быть из одного архива. Результат и парные кадры останутся в LabData. Не устанавливайте поверх своей партии.

**EN** Test build. Extract to a new folder, open TestCoop.exe and select only TV and radio. This build uses modified Multivoid bg447. Use the same archive for both peers. Results and paired views stay in LabData. Keep your regular installation separate.

**UK** Тестова збірка. Розпакуйте в нову теку, відкрийте TestCoop.exe та виберіть лише телевізор і радіо. Збірка використовує змінений Multivoid bg447. Для обох гравців потрібен однаковий архів. Результат і пари кадрів залишаться в LabData. Не встановлюйте поверх своєї гри.

## Changes

[Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/tree/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0) is built from source under its MIT license. The TV host now waits for the selected track, channel and playback state before publishing the response to a guest edit. A new stopped selection at 0 s is held for 750 ms so the following Play can supersede it. A deliberate pause on the current video is immediate. Radio retains its upstream behavior. A newer edit replaces the old one. The existing limit of 24 polls still applies. The test verdicts, device permissions and network protocol are unchanged. A missing video, disabled custom content or a decoder failure can still prevent playback.

The Native media workflow runs the state test, applies the change to two host calls, builds the module, checks its imports and assembles a separate archive with the new hash embedded in the launcher. Ordinary builds continue to use the published module.
