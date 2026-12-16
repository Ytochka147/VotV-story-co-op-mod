# TestCrates.exe · StoryCoop 1.4.2

**Русский**

После неудачи контрольного ящика у хоста тест ждёт результат гостя до 150 секунд в пределах общего тайм-аута. Первая ошибка остаётся в итогах. `controlAttempts` и `guestAttempts` показывают число вызовов игрового действия, включая промахи. `unknown` означает, что отчёта об этом этапе ещё нет. `crateDone=3` означает, что обе стороны завершили проверку. В Lab5 результат хоста записывается отдельно в `hostControl`. Если захват включён, в Lab5 также доступен `HostStrike.png`. Ищите `GuestStrike.png` во время действий гостя и `Views.png` в конце.

Поместите TestCrates.exe рядом с TestCoop.exe в отдельной тестовой папке StoryCoop 1.4.2. Сохраните оба файла под исходными именами. Запустите TestCrates.exe и выберите оригинальный VotV.exe версии 0.9.0n. По умолчанию выбран только большой деревянный ящик. На первом запуске нужны 18 ГБ для двух копий игры. Профили создаются заново в LabData. Личные сохранения не нужны. Не сворачивайте окна.

Хост проверяет свой ящик, затем гость бьёт монтировкой по второму ящику. Для PASS нужны правильный тип, успешный контроль, совпадение числа ударов гостя у обоих участников, исчезновение обеих копий и завершение обоих сценариев без ошибок. Проверьте результат выбранного сценария в LabData/Runs. Показатель worldMask относится к дополнительному ящику из тестового мира. 0 означает отсутствие подтверждений дополнительной проверки, 3 означает оба подтверждения. Сценарий не проверяет молоток и содержимое ящика.

**English**

After a failed host control, the runner waits up to 150 seconds for peer results within the existing overall time limit. The failure stays recorded. `controlAttempts` and `guestAttempts` count executed actions including misses. `unknown` means no report for this stage. `crateDone=3` means both peers finished. In Lab5, see `hostControl` for the separate host result and `HostStrike.png` for the host attempt. With capture enabled, look for `GuestStrike.png` during the guest action and `Views.png` at the end.

Place TestCrates.exe beside TestCoop.exe in a separate StoryCoop 1.4.2 test folder. Keep both names. Run TestCrates.exe and select the original VotV.exe for 0.9.0n. Only the large wooden crate is selected by default. First use needs 18 GB for two game copies. The runner creates fresh profiles under LabData. Personal saves are unnecessary. Keep the windows visible.

The host tries to break a control crate and the guest uses the in-game crowbar on a second one. A pass requires the requested class, a successful control, both copies disappearing, matching guest strike counts and clean completion on both ends. Find the selected test results in LabData/Runs. The optional worldMask refers to a third crate already in the test world. A value of 0 means no confirmation of that extra check, 3 means both sides confirmed it. The hammer and crate contents are outside this test.

**Українська**

Якщо хост не розбив контрольний ящик, програма чекає результат гостя до 150 секунд у межах загального ліміту часу. Помилка зберігається. `controlAttempts` і `guestAttempts` рахують виконані ігрові дії, включно з промахами. `unknown` означає відсутність звіту про цей етап. `crateDone=3` означає, що обидві сторони завершили перевірку. У Lab5 поле `hostControl` показує окремий результат хоста, а `HostStrike.png` фіксує його спробу. Якщо ввімкнено знімки, шукайте `GuestStrike.png` під час дії гостя й `Views.png` наприкінці.

Покладіть TestCrates.exe поруч із TestCoop.exe в окремій тестовій теці StoryCoop 1.4.2. Залиште обидві назви. Запустіть TestCrates.exe й оберіть оригінальний VotV.exe версії 0.9.0n. За замовчуванням вибрано лише великий дерев’яний ящик. Для першого запуску потрібно 18 ГБ на дві копії гри. Програма створює нові профілі в LabData. Особисті збереження не потрібні. Не згортайте вікна.

Хост пробує розбити контрольний ящик, а гість б’є ломом по другому. Для PASS потрібні правильний тип, успішний контроль, зникнення обох копій, збіг кількості ударів гостя в обох журналах і завершення обох перевірок без помилок. Результати є в LabData/Runs. Показник worldMask стосується додаткового ящика з тестового світу. 0 означає відсутність підтвердження додаткової перевірки, 3 означає підтвердження з обох боків. Молоток і вміст ящика цей сценарій не перевіряє.
