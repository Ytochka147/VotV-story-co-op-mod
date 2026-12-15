namespace StoryCoop.Update {
    internal static class Words {
        internal static int Language;
        static string T(string ru,string en,string uk){return Language==0?ru:Language==1?en:uk;}
        internal static string PackageError {get{return T("Повреждён пакет обновления. Скачай файл заново.","The update package is damaged. Download it again.","Пакет оновлення пошкоджено. Завантаж файл знову.");}}
        internal static string BadGame {get{return T("Нужна полная копия VotV 0.9.0n в папке Game.","Game must contain a complete VotV 0.9.0n installation.","У папці Game має бути повна копія VotV 0.9.0n.");}}
        internal static string BadFolder {get{return T("Выбери папку уже установленной StoryCoop с Game и Payload.","Select an installed StoryCoop folder containing Game and Payload.","Вибери папку встановленої StoryCoop з Game і Payload.");}}
        internal static string Link {get{return T("В пути есть ссылка или перенаправление.","A link or redirection was found in the path.","Шлях містить посилання або переспрямування.");}}
        internal static string LongName {get{return T("Путь слишком длинный. Нужна папка с более коротким путём.","Path too long. Use a shorter installation path.","Шлях задовгий. Потрібен коротший шлях.");}}
        internal static string Busy {get{return T("Файлы изменились или папка занята. Проверь выбранную установку.","Files changed or the folder is in use. Check your installation.","Файли змінилися або папку зайнято. Перевір вибрану версію.");}}
        internal static string Disk {get{return T("Мало места для резервной копии и обновления.","Insufficient space for the backup and update.","Недостатньо місця для резервної копії та оновлення.");}}
        internal static string CopyError {get{return T("Копия не прошла проверку SHA-256.","SHA-256 verification of the copy failed.","Копія не пройшла перевірку SHA-256.");}}
        internal static string SaveChanged {get{return T("Во время проверки изменились данные игры. Закрой игру и проверь сохранения.","Game data changed during verification. Close VotV and check your saves.","Під час перевірки змінилися дані гри. Закрий VotV та перевір збереження.");}}
        internal static string PlanError {get{return T("Не удалось проверить файлы отката. Сохрани папки SC-Updates и Backups.","Cannot verify rollback files. Keep SC-Updates and Backups.","Не вдалося перевірити файли відновлення. Збережи SC-Updates і Backups.");}}
        internal static string Interrupted {get{return T("Незавершённое обновление","Interrupted update","Незавершене оновлення");}}
        internal static string Newer {get{return T("Эта версия уже обновлена или новее 1.4.0.","This installation is up to date or newer than 1.4.0.","Ця версія вже оновлена або новіша за 1.4.0.");}}
        internal static string WrongMod {get{return T("Нужна StoryCoop 1.1.x b359 или ATV 1.2.x bg447 с исходными компонентами Multivoid.","Select StoryCoop 1.1.x b359 or ATV 1.2.x bg447 with the original Multivoid components.","Потрібна StoryCoop 1.1.x b359 або ATV 1.2.x bg447 з оригінальними компонентами Multivoid.");}}
        internal static string Close {get{return T("Закрой игру, лаунчер и TestCoop, затем повтори.","Close the game, launcher and TestCoop, then try again.","Закрий гру, лаунчер і TestCoop та повтори.");}}
        internal static string Current {get{return T("Здесь уже установлена версия 1.4.0. Для сохранения старого прогресса выбери прежнюю установку.","1.4.0 is already installed here. Select the previous installation to keep its progress.","Тут уже встановлено 1.4.0. Щоб зберегти давніший прогрес, вибери попередню версію.");}}
        internal static string Checking {get{return T("Проверяю установку…","Checking installation…","Перевіряю встановлення…");}}
        internal static string BackingUp {get{return T("Копирую миры и профили игроков…","Backing up worlds and player profiles…","Копіюю світи й профілі гравців…");}}
        internal static string Preparing {get{return T("Проверяю новые файлы…","Verifying new files…","Перевіряю нові файли…");}}
        internal static string Applying {get{return T("Обновляю файлы мода…","Updating mod files…","Оновлюю файли мода…");}}
        internal static string Verifying {get{return T("Сверяю сохранения и копии…","Comparing saves and backups…","Звіряю збереження й копії…");}}
        internal static string Again {get{return T("Изменения не завершены. Закрой игру и повторно выбери папку для восстановления.","Update incomplete. Close the game and reselect the folder to recover.","Зміни не завершено. Закрий гру та знову вибери папку для відновлення.");}}
        internal static string Reverted {get{return T("Обновление прервано. Возвращены исходные файлы.","Update stopped. Original files restored.","Оновлення перервано. Початкові файли відновлено.");}}
        internal static string Restoring {get{return T("Возвращаю прежний мод…","Restoring the previous mod…","Відновлюю попередній мод…");}}
        internal static string Edited {get{return T("Файл изменён после обновления. Откат остановлен, чтобы сохранить изменения.","A file changed after the update. Rollback stopped to protect the changes.","Файл змінено після оновлення. Відновлення зупинено, щоб зберегти зміни.");}}
        internal static string Header {get{return T("Обновление с сохранением прогресса","Update and keep your progress","Оновлення зі збереженням прогресу");}}
        internal static string Intro {get{return T("Закрой игру и выбери лаунчер, через который вы играли. Каждый игрок обновляет свою папку на своём ПК.","Close the game. Select the launcher you used to play. Each player updates their own folder on their own PC.","Закрий гру й вибери лаунчер, через який ви грали. Кожен гравець оновлює свою папку на своєму ПК.");}}
        internal static string Pick {get{return T("Выбрать StoryCoop.exe","Select StoryCoop.exe","Вибрати StoryCoop.exe");}}
        internal static string Folder {get{return T("Выбрать папку","Select folder","Вибрати папку");}}
        internal static string Select {get{return T("Выбери установленный мод","Choose the installed mod","Вибери встановлений мод");}}
        internal static string Preview {get{return T("Миров — {0}    •    Профилей гостей — {1}    •    Копия — {2:N1} МБ","Worlds  {0}    •    Guest profiles  {1}    •    Backup  {2:N1} MB","Світів — {0}    •    Профілів гостей — {1}    •    Копія — {2:N1} МБ");}}
        internal static string Last {get{return T("Последний мир  ","Last world  ","Останній світ  ");}}
        internal static string Guest {get{return T("Здесь нет сюжетных миров. Для гостя это нормально.","No story worlds here. This is normal for guests.","Тут немає сюжетних світів. Для гостя це нормально.");}}
        internal static string Child {get{return T("Внутри также есть StoryCoop-ATV. Если вы играли в ATV, выбери её лаунчер. У этих папок разные сохранения.","This folder also contains StoryCoop-ATV. Choose its launcher if you played ATV. These folders have separate saves.","Усередині також є StoryCoop-ATV. Якщо ви грали в ATV, вибери її лаунчер. У цих папках різні збереження.");}}
        internal static string Safety {get{return T("Перед обновлением создам копию в Backups. Миры, позиции, инвентарь и личный ключ останутся на месте.","A verified backup goes into Backups. Worlds, positions, inventory and player identity stay in place.","Перед оновленням створю копію в Backups. Світи, позиції, інвентар і особистий ключ залишаться на місці.");}}
        internal static string UndoInfo {get{return T("Можно вернуть прежний мод. Текущие сохранения останутся на месте. Перед откатом будет создана ещё одна копия.","You can restore the previous mod. Current saves stay in place. A fresh backup will be made first.","Можна повернути попередній мод. Поточні збереження залишаться на місці. Спочатку буде створено ще одну копію.");}}
        internal static string RepairInfo {get{return T("Сначала нужно вернуть прежние файлы мода. После восстановления можно снова запустить обновление.","Restore the previous mod files first. Then run the update again.","Спочатку потрібно повернути попередні файли мода. Після відновлення можна повторити оновлення.");}}
        internal static string Install {get{return T("Обновить до 1.4.0","Update to 1.4.0","Оновити до 1.4.0");}}
        internal static string Undo {get{return T("Вернуть прежний мод","Restore previous mod","Повернути попередній мод");}}
        internal static string Repair {get{return T("Завершить восстановление","Finish recovery","Завершити відновлення");}}
        internal static string Confirm {get{return T("Обновить эту папку до 1.4.0? Лаунчер и компоненты мода будут заменены. Старая версия сохранится в SC-Updates.","Update this folder to 1.4.0? The launcher and mod components will be replaced. SC-Updates will keep the previous version.","Оновити цю папку до 1.4.0? Лаунчер і компоненти мода буде замінено. Попередня версія залишиться в SC-Updates.");}}
        internal static string ConfirmUndo {get{return T("Вернуть прежние файлы мода? Миры останутся в текущем состоянии. Совместимость новых сохранений со старой версией не гарантируется.","Restore the previous mod files? Worlds stay at their current progress. Older versions may not support newer saves.","Повернути попередні файли мода? Світи залишаться в поточному стані. Старі версії можуть не підтримувати нові збереження.");}}
        internal static string Success {get{return T("Установлена StoryCoop 1.4.0","StoryCoop 1.4.0 installed","StoryCoop 1.4.0 встановлено");}}
        internal static string Restored {get{return T("Прежняя версия восстановлена","Previous version restored","Попередню версію відновлено");}}
        internal static string Finish {get{return T("Запускай StoryCoop.exe в этой папке. Открой свой мир через «Продолжить сюжет». Повторный импорт не нужен.","Open StoryCoop.exe in this folder and select Continue story. You do not need to import the world again.","Запусти StoryCoop.exe в цій папці й натисни «Продовжити сюжет». Повторний імпорт не потрібен.");}}
        internal static string Open {get{return T("Открыть папку","Open folder","Відкрити папку");}}
        internal static string Backup {get{return T("Проверенная копия  ","Verified backup  ","Перевірена копія  ");}}
        internal static string Hint {get{return T("Версия 0.9.0n   /   b359 → bg447   /   Без загрузок из сети","VotV 0.9.0n   /   b359 → bg447   /   Offline installer","Версія 0.9.0n   /   b359 → bg447   /   Без завантажень із мережі");}}
        internal static string Retry {get{return T("Выбери папку повторно, чтобы проверить её состояние.","Select the folder again to check its state.","Повторно вибери папку, щоб перевірити її стан.");}}
    }
}
