# StoryCoop 1.4.2 Lab9 · Assets

[Windows](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/runs/50189300821) · [Lab9](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/runs/50189300314) · [Lab8](https://github.com/Ytochka147/VotV-story-co-op-mod/actions/runs/50185412828) · [RU / EN / UK](../Build/Playtest.md)

## Русский

Обе проверки прошли в Lab9. При повторном входе передано 0 байт содержимого файлов. Проверка установки с Lab6, Lab7 и Lab8 и откат сохранили три тестовых профиля, общий каталог и кеш.

| Баг | Проверка | Граница проверки |
| --- | --- | --- |
| SC-033. Вход в мир работает, обмен Assets прерывается по тайм-ауту | Хост принимает TCP 47622. У гостя выбран другой локальный порт. Сверяем файлы, повторяем вход, добавляем новый файл | В тесте участвуют сетевые компоненты Porthole. Между ними используется локальное соединение в памяти |
| SC-034. Гость не может сменить картинку на плакате | Гость добавляет двухцветный PNG. Сравниваем предпросмотры. Хост меняет переносной плакат, гость меняет настенный. Проверяем второй плакат и другого гостя | Команды идут по TCP. Ответы UE4SS и игровые объекты имитируются. Отображение в VotV на двух ПК требует проверки |

В игре расположите рядом два пользовательских плаката. Закройте меню. Смените только левый через Ctrl+Y от имени гостя. Сравните оба экрана и попросите хоста вернуть исходный рисунок. Повторите с переносным плакатом. Отдельно проверьте снятие плаката, изменение во время открытого выбора, отсутствие разрешения и повторное подключение. Запишите результат для каждого экрана без кода приглашения.

## English

Both checks passed in Lab9. Rejoining transferred zero bytes of file content. Upgrade from Lab6, Lab7 and Lab8 and rollback preserved three test profiles, the shared library and the cache.

| Bug | Check | Test boundary |
| --- | --- | --- |
| SC-033. Joining the world works but Assets times out | Host on TCP 47622, different local guest port. Compare files, join again, then add a file | Porthole host and peer cores use an in-memory connection |
| SC-034. Guest cannot change the image on a poster | Guest contributes a two-color PNG. Compare previews. Host changes a portable poster, guest changes a wall poster. Check another poster and another guest | TCP carries the requests. UE4SS responses and game objects are simulated. Display in VotV on two PCs remains unverified |

In game, place two custom posters side by side. Close the menus. As guest, use Ctrl+Y on the left poster. Compare both screens and have the host restore the first image. Repeat with a portable poster. Test removal, a competing choice with the picker open, disabled permission and reconnection separately. Record the result on each screen without including an invitation.

## Українська

Обидві перевірки пройдено в Lab9. Під час повторного входу передано 0 байтів вмісту файлів. Оновлення з Lab6, Lab7 і Lab8 та відкат зберегли три тестові профілі, спільну теку й кеш.

| Помилка | Перевірка | Межа перевірки |
| --- | --- | --- |
| SC-033. Гість входить у світ, але час очікування Assets спливає | Хост приймає TCP 47622, а гість використовує інший локальний порт. Звіряємо файли, повторюємо вхід і додаємо файл | Компоненти хоста й гостя Porthole з’єднані локально через пам’ять |
| SC-034. Гість не може змінити зображення на плакаті | Гість додає двоколірний PNG. Порівнюємо попередній перегляд. Хост змінює переносний плакат, гість змінює настінний. Перевіряємо інший плакат та іншого гостя | Запити надсилаються через TCP. Відповіді UE4SS та ігрові об’єкти імітуються. Потрібна перевірка відображення у VotV на двох ПК |

У грі розмістіть поруч два користувацькі плакати. Закрийте меню. Від імені гостя змініть лише лівий через Ctrl+Y. Порівняйте обидва екрани й попросіть хоста повернути початковий малюнок. Повторіть із переносним плакатом. Окремо перевірте зняття плаката, одночасний вибір, відсутність дозволу й повторне підключення. Запишіть результат для кожного екрана без коду запрошення.
