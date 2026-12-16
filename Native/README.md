# StoryCoop 1.4.2 · Lab3

**RU** Тестовая сборка для двух окон. Распакуйте отдельно, откройте TestCoop.exe. Выберите ТВ, радио и смену PNG на плакате. Доступны ещё ковёр, флаг, картина, положение плаката, укладка и сворачивание ковра, падение диска. Обе стороны должны быть из одного архива. Результаты и снимки останутся в LabData. Не устанавливайте поверх своей партии.

Для совместного выбора PNG включите общий каталог у обоих игроков и разрешите показ картинок в Multivoid. Для отправки файлов гостя хост разрешает их приём, гость выбирает папку. Выберите изображение в игре после обновления списка. Если в исходной папке имя содержит кириллицу или длиннее 60 символов, новая копия в общем каталоге получает короткое имя SC_. Исходник сохраняется.

**EN** Test build for two game windows. Extract separately and open TestCoop.exe. Choose TV, radio and the PNG poster test. You can also check rugs, flags, frames, wall placement, rug deployment and removal, and a falling drive. Use the same build on both sides. Results and images stay in LabData. Keep your regular installation separate.

Enable the shared library on both sides and allow pictures in Multivoid. To send guest files the host permits contributions and the guest selects a folder. Pick an image in game after the list refreshes. New shared copies of long or non-ASCII names use an SC_ alias. The source stays intact.

**UK** Тестова збірка для двох вікон гри. Розпакуйте окремо, відкрийте TestCoop.exe. Виберіть телевізор, радіо та зміну PNG на плакаті. Також можна перевірити килим, прапор, картину, розташування плаката, розгортання та згортання килима, падіння диска. Обидві сторони мають бути з одного архіву. Результати й знімки залишаться в LabData. Зберігайте основну гру окремо.

Увімкніть спільну теку в обох гравців і дозвольте показ зображень у Multivoid. Щоб передати файли гостя, хост дозволяє їх приймати, гість вибирає теку. Виберіть зображення в грі після оновлення списку. Копії файлів із довгими назвами або кирилицею отримують коротке ім’я SC_. Оригінал залишається в джерелі.

## Changes

[Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/tree/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0) is built from source under its MIT license. The host checks a TV’s track, channel and playback state before confirming a selection. A new selection at zero with playback stopped waits up to 750 ms for the following Play. An explicit pause on the current video is immediate. The 24-poll bound remains. Radio keeps its original behavior. A missing video, disabled content or a decoder failure can still prevent playback.

The launcher maps verified PNG hashes and relative names to 64-bit IDs in a session-local index. A guest can ask for one by ID using a new picture operation. The host resolves only entries on the same list with a live local texture. It still judges the target, reach and rate, performs the paint and distributes the resulting state. Custom content policy still applies. Private folders, stickers, printer textures, radio and TV are outside the picker. Earlier builds reject the new operation. Restart both games after updating. Existing unshareable filenames in an old library may require importing the original folder again.

The four fresh PNG trials invoke the picker with an ordinary generated file name and require a host acceptance plus the original game verdict on the remote texture. Transfer across separate folders is checked separately. Neither test alone proves every real image renders. Saved-copy trials keep the upstream picker. A TV failure now prints the failed step and available playback state in Results.txt.

Build through Native media for this preview. It applies the changes, runs the native tests, checks imports, compiles the launcher, verifies manifests and packages the modified library. The regular release build uses the upstream DLL and cannot exercise the new picker request.
