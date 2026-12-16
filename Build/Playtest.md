# StoryCoop 1.4.2 Lab6 · VotV 0.9.0n

## Русский

**Как играть втроём или вчетвером**

1. Установите Lab6 отдельно на каждом ПК. Сохраните свой профиль. Не отправляйте друзьям уже использованную папку с ключом игрока. Подключитесь к одной LAN или VPN.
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

Дополнительный StoryCoop-Update-1.4.2-Lab6.exe подходит для установок 1.1–1.4.2 с исходным b359 или bg447, а также для оригинальных Lab4 и Lab5. Закройте игру. Сначала проверьте обновление на копии. Новая резервная копия появляется в Backups. Для отката запустите тот же файл ещё раз. Не удаляйте SC-Updates и не совмещайте откаты разных версий. Сохраните отдельную копию мира до игры в экспериментальной версии.

## English

**Playing with three or four people**

1. Install Lab6 separately on each PC. Keep your own profile. Never send anyone a used installation containing a player key. Join the same LAN or VPN.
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

The optional StoryCoop-Update-1.4.2-Lab6.exe supports 1.1–1.4.2 installations using original b359 or bg447, plus the original Lab4 and Lab5 builds. Close the game and test the update on a copy first. Find the new backup under Backups. Run the same updater again for rollback. Keep SC-Updates and undo only one version at a time. Keep a separate world copy before playing with an experimental build.

## Українська

**Як грати втрьох або вчотирьох**

1. Установіть Lab6 окремо на кожному ПК. Збережіть власний профіль. Не надсилайте друзям використану теку з ключем гравця. Підключіться до однієї LAN або VPN.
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

Додатковий StoryCoop-Update-1.4.2-Lab6.exe підтримує версії 1.1–1.4.2 з оригінальним b359 або bg447 та оригінальні Lab4 та Lab5. Закрийте гру та спочатку перевірте оновлення на копії. Резервна копія з’явиться в Backups. Для відкату ще раз запустіть той самий файл. Зберігайте SC-Updates і відкочуйте лише одну версію за раз. Перед грою з експериментальною збіркою збережіть окрему копію світу.
