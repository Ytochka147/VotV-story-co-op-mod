# StoryCoop 1.4.2 Lab8 · VotV 0.9.0n

## Русский

**Мир загружается, а Assets выдают ошибку TCP**

Игра использует UDP 47621, а обмен файлами выполняет StoryCoop.exe по TCP 47622. Если в мир уже можно войти, сохраните рабочую настройку UDP. Установите Lab8 на обоих ПК. Хост выбирает адрес до входа в мир. После запуска адрес зафиксирован. Передайте новый код только своим игрокам.

- **Виртуальная LAN.** Хост выбирает в лаунчере свой IPv4 из лобби Porthole. Оба игрока подключаются к виртуальной LAN. Для прямого обмена не включайте галочку Porthole в окне Assets. Если хост ограничил входящие порты, проверьте разрешение на TCP 47622 для StoryCoop.exe в доверенной сети. Разрешение только для игрового процесса не распространяется на лаунчер.
- **Отдельный TCP-порт при рабочей игре.** Хост оставляет игровой адрес и в окне объединения отмечает Porthole. После запуска мира добавляет локальный TCP 47622 для StoryCoop.exe в Porthole и предлагает каждому гостю. Гость принимает порт, ставит галочку Porthole в окне Assets и указывает локальный TCP-порт со своего экрана. Если Porthole показывает `127.0.0.1:51022`, введите `51022`. Изменится только адрес для файлов.
- **Оба порта через Porthole.** До запуска хост выбирает в списке `127.0.0.1`. Запускает мир с общим каталогом и предлагает гостям UDP 47621 и TCP 47622. Каждый гость принимает оба порта, оставляет локальный UDP 47621 и использует код хоста. Проверьте локальный порт TCP в окне Assets. При автоматическом поиске портов игры Porthole может не показать отдельный процесс лаунчера. Добавьте TCP вручную.

При временном сбое выполняется вторая попытка. После исправления настроек нажмите **Повторить**. Если код устарел, нажмите **Назад** и получите новый. Кнопка **Войти без Assets** запускает игру без обмена. При совпадении кода каталога в **Ctrl+F9** на обоих ПК отдельно проверьте списки устройств. Настройки сети и брандмауэра автоматически не меняются.

[Два режима Porthole](https://porthole.sestudio.org/ru) · [Виртуальная LAN](https://github.com/SeStudio/porthole/blob/main/addons/bundled/virtual-lan/README.md)

**Одна папка Assets для всей группы**

1. Установите Lab8 на все ПК. У хоста включите **Custom Content** в правилах мира. Хост и гость проверяют выбранные папки и нажимают **Объединить Assets**. Хост оставляет включённым приём файлов гостей. Отправьте гостям свежий код с буквой C. Для обмена между ПК нужен TCP 47622.
2. Лаунчер ищет `Profile/Assets` и `%LOCALAPPDATA%/VotV/Assets`. Если в игре задан другой путь, укажите папку кнопкой **…**. Проверьте вложенные папки перед подтверждением. Участники с кодом получают мультимедиа и модели из выбранных папок. Хост сохраняет принятые материалы для других гостей и будущих партий. **Только получить** оставляет личные файлы гостя у него.
3. Хост объединяет файлы в `SharedAssets/Assets`, включая прежнюю общую коллекцию. У гостя отдельная папка `Assets` в `GuestCache` для этого хоста. При входе и по **Ctrl+F9 → Сверить** сравниваются имена и SHA-256. При первом входе после обновления гость также проверяет старый кэш Lab6 этого хоста. По сети передаются только недостающие данные. Если содержимое изменилось, сохраняются обе версии. Удаление файла из личной папки не удаляет общую копию.
4. После входа откройте **Ctrl+F9** на обоих ПК. Сравните короткий код после **#** и числа TV, радио и плакатов. Стрелки вверх и вниз показывают количество отправленных и полученных файлов. Если присоединился ещё один гость, дождитесь фоновой сверки. Одинаковый код подтверждает совпадение файлов. Загрузка списков самой игрой проверяется отдельно.
5. Если список пуст, закройте меню устройства, подтвердите запрос Multivoid для доверенного хоста и проверьте **Custom Content**. Нажмите **Ctrl+F9 → Сверить** и откройте меню снова. Для проверки используйте `tv/*.mp4` (H.264/AAC), `radio/*.mp3` и `posters/*.png`. Если счётчики нулевые, проверьте исходные папки и код приглашения.

Передаются проверенные изображения, аудио, видео и модели принтера OBJ/MTL/PNG. Для вложенных игровых файлов создаётся также копия в каталоге, который читает VotV. Совместимость декодера зависит от формата. Моды, исполняемые файлы, ссылки, конфигурации, сохранения и системные папки исключены. Ограничения составляют 8 192 файла, 16 ГиБ суммарно и до шести вложенных уровней.

**Как играть втроём или вчетвером**

1. Установите Lab8 отдельно на каждом ПК. Сохраните свой профиль. Не отправляйте друзьям уже использованную папку с ключом игрока. Подключитесь к одной LAN или VPN.
2. Хост открывает **StoryCoop.exe → Создать или продолжить → Мест с хостом → 4 игрока**. Это хост и до трёх гостей. Втроём оставьте четвёртое место свободным. Для закрытой пары выберите **2 игрока**.
3. Выберите адрес сети и сюжетный мир. При первом запуске создайте мир в VotV, сохраните его и вернитесь к кнопке **Продолжить сюжет**. Дождитесь готовности хоста, нажмите **Скопировать код** и отправьте один и тот же код всем гостям лично.
4. Каждый гость выбирает **Войти по коду → Подключиться**. Проверьте счётчик игроков у хоста. При переподключении используйте тот же профиль. Для игры нужен UDP 47621, для общего каталога также TCP 47622.
5. Перед выходом остановитесь на несколько секунд, хост сохраняет мир клавишей **F5**. В режиме на четверых позиции сохраняет Multivoid по идентификатору игрока. На квадроцикле по-прежнему два места.

Это предварительная версия. Полное прохождение вчетвером ещё не проверено. Перед обновлением сделайте копию мира.

**Проверка на одном ПК**

В **TestCoop.exe** нажмите **4 игрока**. Это отдельный тест для мощного ПК. Для четырёх копий нужно около 36 ГБ на диске и достаточно оперативной памяти для четырёх окон VotV. Закройте игру и укажите исходный VotV.exe. Тест создаёт новый мир и четыре отдельных профиля в LabData. Подключение идёт через 127.0.0.1. Личные сохранения не нужны. В `LabData/Runs/…/Results.txt` результат PASS требует трёх подключённых гостей, трёх разных профилей и пяти секунд одновременного присутствия в мире. При включённых снимках ищите пары кадров в `four/Guest*/Views.png`. Проверка входа не оценивает прохождение заданий.

**Медиа и диагностика в двух окнах**

Для обмена файлами включите **Custom Content** и проверьте, какие папки Assets будут доступны всем игрокам. Гость может выбрать **Только получить**. Хост подбирает свободный канал для включённого телевизора без канала. Выбранный вручную канал сохраняется. Радио ждёт запуска новой записи до 750 мс, если игра сначала сообщает паузу в начале дорожки. При проблемах проверьте локальный MP4 или MP3 в общем каталоге.

Для проверки на одном ПК нужны VotV 0.9.0n и 18 ГБ. Закройте игру, откройте **TestCoop.exe** и нажмите **Запустить**. Выберите оригинальный VotV.exe. Кнопка **ТВ, радио, ящик** возвращает три исходных проверки с новыми профилями. Не сворачивайте окна. Результаты ищите в `LabData/Runs`.

В `Results.txt` поля `hostStream` и `guestStream` показывают размер видео, число звуковых каналов и продвижение времени в миллисекундах. Для радио размер 0x0 ожидаем. У ТВ проверяется тестовый ролик 320×180. Сравните оба окна в `Views.png` и `TvLater.png` и проверьте звук. Через 1,25 с после первого снимка успешного теста ТВ программа делает второй. Для большого ящика смотрите `hostControl`. BROKEN означает, что после действия хоста ящик исчез в двух последовательных проверках. STILL_PRESENT означает, что ящик остался. UNKNOWN означает, что данных недостаточно. Поля `hpBefore` и `hpAfter` показывают прочность, `controlAttempts` считает замахи. Снимок `HostStrike.png` и проверка прицела помогают заметить помехи. Сами по себе они не доказывают попадание.

При подключении проверьте обе папки Assets. Отключите лишнюю перед отправкой. При выборе своей папки вторая отключается. Хост сохраняет принятый контент и может передать его следующим участникам. Модель принтера и облик игрока загружаются отдельно. Пакеты .pak в обмен не входят.

Чтобы сменить модель, гость открывает **F1 → Внешний вид → Облики**. Для начала подойдёт встроенный `kerfur_omega`. **Ctrl+F9** открывает общий каталог, **Ctrl+Y** в меню ТВ или радио открывает импорт. Сначала проверьте локальный MP4. Для ссылок нужны дополнительные инструменты. В TestCoop доступны 31 проверка в новом мире и ещё 31 на копиях сохранения.

Дополнительный StoryCoop-Update-1.4.2-Lab8.exe подходит для установок 1.1–1.4.2 с исходным b359 или bg447, а также для оригинальных Lab4, Lab5, Lab6 и Lab7. Закройте игру. Сначала проверьте обновление на копии. Новая резервная копия появляется в Backups. Для отката запустите тот же файл ещё раз. Не удаляйте SC-Updates и не совмещайте откаты разных версий. Сохраните отдельную копию мира до игры в экспериментальной версии.

## English

**When the world loads but Assets time out**

Gameplay uses UDP 47621. StoryCoop.exe transfers files over TCP 47622. Preserve working gameplay settings. Install Lab8 on each PC. The host chooses the interface before launching the world. The address stays fixed while running. Give the new code only to trusted players.

- **Virtual LAN.** Join the same Porthole Virtual LAN. Choose the host’s virtual IPv4 address in the launcher. Leave the Assets Porthole box unchecked for direct connections. If using inbound restrictions, check that StoryCoop.exe can accept TCP 47622 on this trusted network. A program rule for the game alone does not include the launcher.
- **Separate TCP port alongside working gameplay.** Keep the game address. The host checks Porthole in the Assets dialog. After the world starts, offer the StoryCoop.exe TCP 47622 port to each guest. Each guest accepts it, checks Porthole in Assets and enters the local TCP port shown by Porthole. For `127.0.0.1:51022`, enter `51022`. This setting only affects files.
- **Both ports shared.** Select `127.0.0.1` on the host before launching. Start with shared Assets and offer both UDP 47621 and TCP 47622. Guests accept both, keep local UDP 47621 and join via the host code. Check the local TCP port in Assets. If detecting game ports only, add TCP manually for the separate launcher process.

Temporary failures get a second attempt. Click **Retry** after correcting a mapping or **Back** for a fresh invitation. **Join without Assets** skips sharing. Compare the short catalog ID in **Ctrl+F9**, then check the in-game playlists. The launcher does not change firewall or Porthole settings.

[Porthole modes](https://porthole.sestudio.org/) · [Virtual LAN](https://github.com/SeStudio/porthole/blob/main/addons/bundled/virtual-lan/README.md)

**One shared Assets library**

1. Install Lab8 everywhere. Enable **Custom Content** in the host's world. Review the folders on each PC and choose **Merge Assets**. The host allows guest contributions and sends a fresh code with C. Sharing uses TCP 47622.
2. The launcher checks `Profile/Assets` and `%LOCALAPPDATA%/VotV/Assets`. Select a custom source using **…** if necessary. Check subfolders before confirming. Code holders receive the selected media and models. Contributions stay with the host for current and future guests. Choose **Receive only** to keep personal files private.
3. The host merges the old library and new media in `SharedAssets/Assets`. Each guest has a separate `Assets` directory under the host's `GuestCache` entry. Joining and **Ctrl+F9 → Sync** compare paths and SHA-256 digests. The first join also checks this host’s Lab6 cache. Only missing file data crosses the network. Different versions coexist. Removing a local file keeps the shared copy.
4. Press **Ctrl+F9** on each PC. Compare the short digest after **#**, TV, radio and poster counts. The arrows show the number of files uploaded and downloaded. Allow a background poll after another guest arrives. The digest verifies file parity. Game list import is a separate check.
5. For empty lists close the device menu, approve the Multivoid prompt for a trusted host, check **Custom Content**, run **Ctrl+F9 → Sync** and reopen the device. Try `tv/*.mp4` (H.264/AAC), `radio/*.mp3` and `posters/*.png`. If counts are zero, check the selected sources and invitation.

The library accepts validated images, audio, video and OBJ/MTL/PNG printer models. Nested game files also get a copy in the category read by VotV. Codec support varies. Mods, executables, links, settings, saves and system directories are excluded. Limits are 8,192 files, 16 GiB total, six subfolder levels.

**Playing with three or four people**

1. Install Lab8 separately on each PC. Keep your own profile. Never send anyone a used installation containing a player key. Join the same LAN or VPN.
2. The host opens **StoryCoop.exe → Create or continue → Seats incl. host → 4 players**. This includes the host and up to three guests. Use the same setting for three people. Choose **2 players** for a duo.
3. Select your LAN or VPN address and story world. For a new game create and save the world in VotV first, then continue it from the launcher. Once the host is ready, copy the same invitation code to all guests privately.
4. Each guest selects **Join by code → Connect**. Check the host's player counter. Reconnect with the same profile. Allow UDP 47621 for gameplay and TCP 47622 for the optional shared library.
5. Stand still for a few seconds before the host saves with **F5**. In four-player mode Multivoid stores positions per player ID. The ATV still seats two.

This is a preview. A live four-player story playthrough remains unverified. Back up the world before upgrading.

**Local four-player test**

In **TestCoop.exe** select **4 players**. This optional test needs about 36 GB of disk space for four game copies and enough memory to run four VotV windows. Close VotV and select the original VotV.exe. TestCoop creates a fresh world and four separate profiles under LabData. Clients connect via 127.0.0.1. No personal saves are needed. PASS in `LabData/Runs/…/Results.txt` requires three connected guests with three distinct profiles and five seconds together in the world. Optional paired screenshots appear in `four/Guest*/Views.png`. This checks joining only.

**Media and two-window diagnostics**

Enable **Custom Content** for media sharing. Review which Assets folders will be shared with everyone. Guests may choose **Receive only**. The host looks for a free channel on an unassigned, powered TV and preserves an existing choice. Radio allows up to 750 ms for a new selection to start when the first event is a pause at time zero. Try a local shared MP4 or MP3 first.

For a local test you need VotV 0.9.0n and 18 GB. Close the game, open **TestCoop.exe**, click **Run tests** and select the original VotV.exe. **TV, radio, crate** restores the three default checks using fresh profiles. Keep both windows open. Find results under `LabData/Runs`.

In `Results.txt`, `hostStream` and `guestStream` show video dimensions, audio channels and clock advance in milliseconds. Expect 0x0 for radio and 320×180 for the test video. Compare both windows in `Views.png` and `TvLater.png` and check sound. The second image is taken 1.25 seconds after the first in a successful TV test. For the large crate, `hostControl` shows BROKEN if it was absent on two consecutive checks after the host swung, STILL_PRESENT if it remained, or UNKNOWN for insufficient evidence. Read `hpBefore` and `hpAfter` for durability. The `controlAttempts` count refers to swings. `HostStrike.png` and sight checks can reveal obstructions. They cannot prove an impact.

Check both Assets folders on join. Untick any unwanted source. Choosing a custom folder disables the secondary one. The host retains contributions and may share them in later games. Player skins and printer models load separately. Mod packages are excluded.

On the guest PC open **F1 → Appearance → Skins** and try the built-in `kerfur_omega`. **Ctrl+F9** opens the shared library. Press **Ctrl+Y** in the TV or radio menu to import media. Try a local MP4 first. Links need additional tools. TestCoop offers 31 fresh-world trials and 31 on copies of a saved world.

The optional StoryCoop-Update-1.4.2-Lab8.exe supports 1.1–1.4.2 installations using original b359 or bg447, plus the original Lab4, Lab5, Lab6 and Lab7 builds. Close the game and test the update on a copy first. Find the new backup under Backups. Run the same updater again for rollback. Keep SC-Updates and undo only one version at a time. Keep a separate world copy before playing with an experimental build.

## Українська

**Світ завантажується, але Assets повідомляють про помилку TCP**

Гра використовує UDP 47621, а StoryCoop.exe передає файли через TCP 47622. Збережіть робочі налаштування гри. Установіть Lab8 на всі ПК. Хост обирає адресу перед запуском світу. Вона не змінюється до виходу з гри. Надішліть новий код лише своїм гравцям.

- **Віртуальна LAN.** Приєднайтеся до однієї віртуальної LAN у Porthole. Виберіть у лаунчері віртуальну адресу IPv4 хоста. Для прямого обміну залиште Porthole у вікні Assets вимкненим. Якщо є обмеження вхідних з’єднань, перевірте доступ для StoryCoop.exe через TCP 47622 у довіреній мережі. Правило лише для гри не охоплює лаунчер.
- **Окремий порт TCP при робочій грі.** Збережіть ігрову адресу хоста. У вікні Assets хост вмикає Porthole. Після запуску світу пропонує кожному гостю TCP 47622 для StoryCoop.exe. Гість приймає порт, у вікні Assets вмикає Porthole й указує локальний порт TCP зі свого екрана. Для `127.0.0.1:51022` уведіть `51022`. Це впливає лише на файли.
- **Обидва порти через Porthole.** До запуску хост вибирає `127.0.0.1`. Запускає світ зі спільною текою та пропонує гостям UDP 47621 і TCP 47622. Кожен гість приймає обидва порти, залишає локальний UDP 47621 і приєднується за кодом хоста. Перевірте локальний порт TCP у вікні Assets. Якщо автоматичний пошук портів гри не показав окремого процесу лаунчера, додайте TCP вручну.

Після тимчасової помилки буде друга спроба. Коли виправите налаштування, натисніть **Повторити** або **Назад** для нового коду. **Увійти без Assets** запускає гру без обміну. Порівняйте короткий код теки в **Ctrl+F9**, потім перевірте списки в грі. Лаунчер не змінює налаштувань брандмауера чи Porthole.

[Режими Porthole](https://porthole.sestudio.org/) · [Віртуальна LAN](https://github.com/SeStudio/porthole/blob/main/addons/bundled/virtual-lan/README.md)

**Спільна тека Assets для всієї групи**

1. Установіть Lab8 на кожному ПК. Хост вмикає **Custom Content** у правилах світу й дозволяє приймати файли гостей. Усі перевіряють вибрані теки та натискають **Об’єднати Assets**. Хост надсилає новий код із літерою C. Для обміну потрібен TCP 47622.
2. Лаунчер перевіряє `Profile/Assets` і `%LOCALAPPDATA%/VotV/Assets`. Інший шлях можна вибрати кнопкою **…**. Перевірте підтеки перед підтвердженням. Учасники з кодом отримають вибрані медіа й моделі. Хост зберігає отримані файли для інших гостей і майбутніх ігор. **Лише отримати** залишає особисті файли гостя приватними.
3. Хост об’єднує старі та нові файли у `SharedAssets/Assets`. У гостя є окрема тека `Assets` у `GuestCache` для цього хоста. Під час входу й за **Ctrl+F9 → Звірити** порівнюються шляхи та SHA-256. Під час першого входу гість також перевіряє кеш Lab6 цього хоста. Передаються тільки відсутні дані. Різні версії зберігаються окремо. Видалення локального файла зберігає спільну копію.
4. Натисніть **Ctrl+F9** на кожному ПК. Порівняйте код після **#** та кількість відео, записів радіо і плакатів. Стрілки показують кількість надісланих і отриманих файлів. Після входу іншого гостя дочекайтеся фонової звірки. Однаковий код підтверджує збіг файлів. Списки в грі перевіряються окремо.
5. Якщо списки порожні, закрийте меню пристрою, підтвердьте запит Multivoid для довіреного хоста, перевірте **Custom Content**, натисніть **Ctrl+F9 → Звірити** й відкрийте меню знову. Перевірте `tv/*.mp4` (H.264/AAC), `radio/*.mp3` і `posters/*.png`. Якщо лічильники нульові, перевірте джерела та код.

Передаються перевірені зображення, аудіо, відео та моделі принтера OBJ/MTL/PNG. Вкладені ігрові файли також копіюються до категорії, яку читає VotV. Сумісність залежить від формату. Моди, виконувані файли, посилання, налаштування, збереження та системні теки виключено. Обмеження становлять 8 192 файли, 16 ГіБ загалом і до шести рівнів підтек.

**Як грати втрьох або вчотирьох**

1. Установіть Lab8 окремо на кожному ПК. Збережіть власний профіль. Не надсилайте друзям використану теку з ключем гравця. Підключіться до однієї LAN або VPN.
2. Хост відкриває **StoryCoop.exe → Створити або продовжити → Місць із хостом → 4 гравці**. Це хост і до трьох гостей. Для трьох залиште четверте місце вільним. Для пари виберіть **2 гравці**.
3. Виберіть адресу мережі та сюжетний світ. Для нової гри створіть світ у VotV, збережіть його й продовжте через лаунчер. Щойно хост буде готовий, скопіюйте один код і надішліть його приватно всім гостям.
4. Кожен гість вибирає **Вхід за кодом → Приєднатися**. Перевірте лічильник гравців у хоста. Для повторного входу використовуйте той самий профіль. Для гри потрібен UDP 47621, для спільної теки також TCP 47622.
5. Перед виходом зупиніться на кілька секунд, хост зберігає світ клавішею **F5**. У режимі на чотирьох Multivoid зберігає позиції за ідентифікатором гравця. На квадроциклі й далі два місця.

Це попередня версія. Повне проходження вчотирьох ще не перевірено. Перед оновленням зробіть копію світу.

**Перевірка на одному ПК**

У **TestCoop.exe** натисніть **4 гравці**. Для цієї окремої перевірки потрібно близько 36 ГБ на диску для чотирьох копій та достатньо оперативної пам’яті для чотирьох вікон VotV. Закрийте гру та виберіть оригінальний VotV.exe. Перевірка створює новий світ і чотири окремі профілі в LabData. Гості з’єднуються через 127.0.0.1. Особисті збереження не потрібні. У `LabData/Runs/…/Results.txt` результат PASS вимагає трьох підключених гостей, трьох різних профілів і п’яти секунд разом у світі. Якщо ввімкнено знімки, порівняйте кадри в `four/Guest*/Views.png`. Перевірка входу не оцінює проходження завдань.

**Медіа й діагностика у двох вікнах**

Для обміну файлами увімкніть **Custom Content** і перевірте, які теки Assets будуть доступні всім. Гість може вибрати **Лише отримати**. Хост шукає вільний канал для ввімкненого телевізора без каналу. Вибраний вручну канал зберігається. Радіо чекає на запуск нового запису до 750 мс, якщо гра спершу повідомляє про паузу на початку доріжки. Спочатку перевірте локальний MP4 або MP3 у спільній теці.

Для перевірки на одному ПК потрібні VotV 0.9.0n та 18 ГБ. Закрийте гру, відкрийте **TestCoop.exe**, натисніть **Запустити** та виберіть оригінальний VotV.exe. Кнопка **ТБ, радіо, ящик** повертає три початкові перевірки з новими профілями. Не згортайте вікна. Результати шукайте в `LabData/Runs`.

У `Results.txt` поля `hostStream` та `guestStream` показують розміри відео, кількість звукових каналів і зміну часу в мілісекундах. Для радіо очікується 0x0, для тестового відео 320×180. Порівняйте обидва вікна у `Views.png` та `TvLater.png` і перевірте звук. Після успішної перевірки ТБ програма робить другий знімок через 1,25 с після першого. Для великого ящика дивіться `hostControl`. BROKEN означає, що після дії хоста ящик зник під час двох послідовних перевірок. STILL_PRESENT означає, що ящик лишився. UNKNOWN означає, що бракує даних. Поля `hpBefore` і `hpAfter` показують міцність, `controlAttempts` рахує замахи. Знімок `HostStrike.png` і перевірка прицілу допомагають помітити перешкоди. Самі по собі вони не підтверджують влучання.

Під час входу перевірте обидві теки Assets. Зніміть позначку з непотрібної. Вибір власної теки вимикає другу. Хост зберігає отримані файли й може передати їх наступним учасникам. Образ гравця та модель принтера завантажуються окремо. Пакети .pak не передаються.

Щоб змінити модель, гість відкриває **F1 → Вигляд → Образи**. Спробуйте вбудований `kerfur_omega`. **Ctrl+F9** відкриває спільну теку, а **Ctrl+Y** у меню телевізора або радіо відкриває імпорт. Спочатку перевірте локальний MP4. Для посилань потрібні додаткові інструменти. У TestCoop доступна 31 перевірка в новому світі й ще 31 на копіях збереження.

Додатковий StoryCoop-Update-1.4.2-Lab8.exe підтримує версії 1.1–1.4.2 з оригінальним b359 або bg447 та оригінальні Lab4, Lab5, Lab6 та Lab7. Закрийте гру та спочатку перевірте оновлення на копії. Резервна копія з’явиться в Backups. Для відкату ще раз запустіть той самий файл. Зберігайте SC-Updates і відкочуйте лише одну версію за раз. Перед грою з експериментальною збіркою збережіть окрему копію світу.
