# StoryCoop 1.4.2 · Lab7

**RU** Для четырёх мест используется тот же модуль Multivoid, что и в Lab5. В TestCoop отдельная кнопка «4 игрока» проверяет вход трёх гостей.

**EN** The four-seat mode uses the exact Lab5 Multivoid module. The separate 4 players button in TestCoop checks admission for three guests.

**UK** Для чотирьох місць використовується той самий модуль Multivoid, що й у Lab5. Окрема кнопка «4 гравці» в TestCoop перевіряє вхід трьох гостей.

**RU** В Lab7 проверка ТВ и радио указывает обеим играм на объединённые Assets. Сверка файлов и проверка воспроизведения в самой игре имеют отдельные результаты.

**EN** Lab7 points the TV and radio tests at each player's merged Assets directory. File parity and in-game playback are checked separately.

**UK** У Lab7 перевірки ТБ і радіо використовують об’єднану теку Assets для кожної гри. Збіг файлів і відтворення в самій грі перевіряються окремо.

## Парные проверки · Two-window checks · Парні перевірки

**RU** Тестовая сборка для двух окон. Распакуйте отдельно, откройте TestCoop.exe. По умолчанию выбраны ТВ, радио и большой деревянный ящик. Доступны ещё ковёр, флаг, картина, положение плаката, укладка и сворачивание ковра, падение диска. Обе стороны должны быть из одного архива. Результаты и снимки останутся в LabData. Не устанавливайте поверх своей партии.

Для совместного выбора PNG включите общий каталог у всех игроков и разрешите показ картинок в Multivoid. Для отправки файлов гостя хост разрешает их приём, гость выбирает папку. Выберите изображение в игре после обновления списка. Если в исходной папке имя содержит кириллицу или длиннее 60 символов, новая копия в общем каталоге получает короткое имя SC_. Исходник сохраняется.

**EN** Test build for two game windows. Extract separately and open TestCoop.exe. TV, radio and the large wooden crate are selected by default. You can also check rugs, flags, frames, wall placement, rug deployment and removal, and a falling drive. Use the same build on both sides. Results and images stay in LabData. Keep your regular installation separate.

Enable the shared library on every PC and allow pictures in Multivoid. To send guest files the host permits contributions and the guest selects a folder. Pick an image in game after the list refreshes. New shared copies of long or non-ASCII names use an SC_ alias. The source stays intact.

**UK** Тестова збірка для двох вікон гри. Розпакуйте окремо, відкрийте TestCoop.exe. Стандартний набір охоплює ТБ, радіо та великий дерев’яний ящик. Також можна перевірити килим, прапор, картину, розташування плаката, розгортання та згортання килима, падіння диска. Обидві сторони мають бути з одного архіву. Результати й знімки залишаться в LabData. Зберігайте основну гру окремо.

Увімкніть спільну теку в усіх гравців і дозвольте показ зображень у Multivoid. Щоб передати файли гостя, хост дозволяє їх приймати, гість вибирає теку. Виберіть зображення в грі після оновлення списку. Копії файлів із довгими назвами або кирилицею отримують коротке ім’я SC_. Оригінал залишається в джерелі.

## Lab5 · TV, radio and large crate

**RU** Эта ветка содержит изменения после двух локальных прогонов. Новая логика радио ждёт команду воспроизведения новой записи до 750 мс. В тесте ящиков хост и гость получают отдельные цели сбоку от шлагбаума. При включённой записи кадров тест поворачивает камеры к телевизору, радио, изображению или предмету декора. Снимок может показать обратную сторону или препятствие. Сверяйте его с результатом в журнале.

**EN** This branch follows two local batches. A radio may wait up to 750 ms for Play on a new selection. The crate drill uses separate lateral targets beside the gate. With capture enabled, the laboratory aims at the device, picture or placed piece. Check the image alongside the verdict. The camera may see an obstruction or the back of a piece.

**UK** Ця гілка містить зміни після двох локальних серій. Радіо чекає до 750 мс на команду відтворення нової доріжки. У тесті ящиків хост і гість отримують окремі цілі обабіч шлагбаума. Під час знімання тест повертає камери до пристрою, зображення або предмета декору. Перевіряйте кадри разом із результатом тесту. Камера може бачити перешкоду або зворотний бік предмета.

## Кадры посадки · Seat views · Кадри посадки

**RU** В режиме снимков на новых профилях TestCoop сохраняет GuestRides.png и HostRides.png, когда оба окна подтверждают посадку. Имя указывает пассажира. После высадки водителя и при проверке мебели наблюдатель ищет свободную точку с обзором. Если её нет, он остаётся на месте. После вставания допускается одна повторная попытка сохранить Views.png. Результат игровой проверки от снимков не зависит.

**EN** With screenshots on in a fresh test, TestCoop saves GuestRides.png and HostRides.png when both windows confirm boarding. The filename names the passenger. The dismounted driver and the furniture observer search for a clear view and stay put if none is found. TestCoop retries Views.png once after standing. Photos never award a pass.

**UK** На нових профілях з увімкненими знімками TestCoop зберігає GuestRides.png і HostRides.png, коли обидва вікна підтверджують посадку. Назва вказує на пасажира. Після виходу водія та під час перевірки меблів спостерігач шукає вільне місце з оглядом. Якщо такого місця немає, він залишається на місці. Після вставання TestCoop може один раз повторити знімок Views.png. Знімки не впливають на результат перевірки.

## Changes

[Multivoid bg447-dev](https://github.com/Ghezra/Multivoid/tree/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0) is built from source under its MIT license. The host checks a TV’s track, channel and playback state before confirming a selection. A new selection at zero with playback stopped waits up to 750 ms for the following Play. An explicit pause on the current video is immediate. The 24-poll bound remains. For a radio, the same wait applies when the new track is stopped at zero with channel -1. A direct pause of the current track still takes effect immediately. Repeated copies of an edit retain their poll count. A missing video, disabled content or a decoder failure can still prevent playback.

The launcher maps verified PNG hashes and relative names to 64-bit IDs in a session-local index. A guest can ask for one by ID using a new picture operation. The host resolves only entries on the same list with a live local texture. It still judges the target, reach and rate, performs the paint and distributes the resulting state. Custom content policy still applies. Private folders, stickers, printer textures, radio and TV are outside the picker. Earlier builds reject the new operation. Restart both games after updating. Existing unshareable filenames in an old library may require importing the original folder again.

The four fresh PNG trials invoke the picker with an ordinary generated file name and require a host acceptance plus the original game verdict on the remote texture. Transfer across separate folders is checked separately. Neither test alone proves every real image renders. Saved-copy trials keep the upstream picker. A TV failure now prints the failed step and available playback state in Results.txt.

Build through Native media for this preview. It applies the changes, runs the native tests, checks imports, compiles the launcher, verifies manifests and packages the modified library. The regular release build uses the upstream DLL and cannot exercise the new picker request.

On the follow-up branch, push checks run the C++ tests and compile patched Windows translation units. Full packaging requires running the native preview workflow separately. Use the resulting DLL with the matching runner. The released Lab4 files remain unchanged.
