/* ARC Power localization layer.
 * Language files translate only UI text. They never execute code and are stored locally.
 */
(() => {
  'use strict';

  const EN = {
    // Navigation and general UI
    'Главная': 'Home', 'Профили': 'Profiles', 'Игры и программы': 'Games & Apps',
    'Производительность': 'Performance', 'Калибровка': 'Calibration', 'Система': 'System',
    'Отчёты': 'Reports', 'Настройки': 'Settings', 'Внешний вид': 'Appearance',
    'Запуск': 'Startup', 'Резервные копии': 'Backups', 'О программе': 'About',
    'Показатели': 'Metrics', 'Оверлей': 'Overlay', 'Вкл.': 'On', 'Выкл.': 'Off',
    'Добавить': 'Add', 'Убрать': 'Remove', 'пусто': 'Empty', 'Отмена': 'Cancel', 'Да': 'Yes',
    'Создать': 'Create', 'Готово': 'Done', 'Закрыть': 'Close', 'Удалить': 'Delete',
    'Установить': 'Install', 'Перезапустить': 'Restart', 'Остановить': 'Stop',
    'Сбросить': 'Reset', 'Пересчитать': 'Recalculate', 'Открыть папку': 'Open folder',
    'Применить': 'Apply', 'Применить заново': 'Apply again', 'Включить профиль': 'Enable profile',
    'Удалить профиль': 'Delete profile', 'Сейчас': 'Current', 'Активен': 'Active',
    'Программа': 'Application', 'Версия': 'Version', 'Автор': 'Author', 'Лицензия': 'License',
    'Свой цвет': 'Custom colour', 'Светлая': 'Light', 'Графит': 'Graphite', 'Океан': 'Ocean',
    'Изумруд': 'Emerald', 'Лес': 'Forest', 'Янтарь': 'Amber', 'Рубин': 'Ruby', 'Роза': 'Rose', 'Полночь': 'Midnight',
    'Русский': 'Russian', 'Английский': 'English', 'Язык': 'Language', 'Язык интерфейса': 'Interface language',
    'Открыть ARC Power': 'Open ARC Power', 'Сеть': 'AC power', 'Батарея': 'Battery', 'игра': 'game',
    'Целевой язык': 'Target language', 'Укажите язык, на который ИИ должен перевести интерфейс.': 'Specify the language into which AI should translate the interface.',
    'Код языка': 'Language code', 'Название на английском': 'English name', 'Название на своём языке': 'Native name',
    'Сначала укажите код и названия целевого языка, затем экспортируйте JSON. Отправьте файл и скопированную инструкцию в ИИ, получите готовый JSON и импортируйте его сюда.': 'First enter the target language code and names, then export the JSON. Send the file and copied instructions to AI, get the completed JSON and import it here.',
    'Примеры: de — German / Deutsch, fr — French / Français, es — Spanish / Español, pl — Polish / Polski. Все ключи и структура JSON должны остаться без изменений.': 'Examples: de — German / Deutsch, fr — French / Français, es — Spanish / Español, pl — Polish / Polski. All keys and the JSON structure must remain unchanged.',
    'Автопрофили для игр и программ': 'Automatic profiles for games and apps', 'Выход': 'Exit',

    // Status / units / hardware
    'Видеокарта: ': 'GPU: ', 'датчики подключены': 'sensors connected', 'нет данных': 'no data',
    'FPS: ': 'FPS: ', 'считается': 'measuring', 'нет игры': 'no game detected', 'Идёт запись': 'Recording',
    'Сбросить значения': 'Reset values', 'Сбросить показатели': 'Reset metrics',
    'Процессор': 'CPU', 'Видеокарта': 'GPU', 'Загрузка': 'Usage', 'Частота': 'Clock', 'Мощность': 'Power',
    'Базовая частота': 'Base clock', 'Ядра и потоки': 'Cores and threads', 'Оперативная память': 'RAM',
    'Драйвер видеокарты': 'GPU driver', 'Экран': 'Display', 'есть': 'Available', 'нет (настольный режим)': 'No (desktop mode)',
    'МГц': 'MHz', 'Вт': 'W', 'ГБ': 'GB', 'ГГц': 'GHz', 'мс': 'ms', 'МБ': 'MB',
    'Использование ГП': 'GPU usage', 'Частота ГП': 'GPU clock', 'Мощность ГП': 'GPU power',
    'Использование ЦП': 'CPU usage', 'Частота ЦП': 'CPU clock', 'Мощность ЦП': 'CPU power',
    'Время кадра': 'Frame time', 'ЦП загрузка': 'CPU usage', 'ЦП частота': 'CPU clock',
    'ЦП темп.': 'CPU temp.', 'ЦП мощность': 'CPU power', 'ГП загрузка': 'GPU usage',
    'ГП частота': 'GPU clock', 'ГП мощность': 'GPU power', 'ГП лимит': 'GPU limit',
    'Батарея': 'Battery', 'Профиль': 'Profile', 'нет': 'none', 'Только': 'Only',
    'Активный процесс:': 'Active process:', 'Ограничение ГП:': 'GPU limit:',
    'ток': 'current', 'мощность': 'power', 'температура': 'temperature', 'средняя мощность': 'average power', 'пиковая мощность': 'peak power', 'блок питания': 'power supply', 'драйвер ': 'driver ', 'база ': 'base ', 'общей памяти': 'shared memory',
    'Мой профиль ': 'My profile ', 'Параметры профиля ': 'Profile settings ',
    'ГП · запрошенная частота': 'GPU · requested clock', 'ГП · температура': 'GPU · temperature',
    'ЦП · температура (ACPI)': 'CPU · temperature (ACPI)', 'Питание': 'Power source',

    // Themes and profile descriptions
    'Офис и браузер: глубокие режимы сна процессора, частота около базовой. Максимум часов от батареи.': 'Office and browsing: deeper CPU sleep states and near-base clock. Maximum battery life.',
    'Лёгкие игры без питания: процессор ограничен, чтобы видеокарта не падала до 100 МГц.': 'Light gaming on battery: CPU is limited to prevent the GPU clock from dropping to 100 MHz.',
    'Игры от сети: процессор приглушён, максимум токового окна отдаётся видеоядру.': 'Gaming on AC power: CPU is restrained so more current headroom is available to the GPU.',
    'Код, локальные ИИ, рендер: полный процессор и вся пропускная способность памяти.': 'Development, local AI and rendering: full CPU performance and memory bandwidth.',
    'Автономность / Офис': 'Battery life / Office', 'Мобильная производительность': 'Mobile performance',
    'Игры (Arc iGPU)': 'Gaming (Arc iGPU)', 'Работа / Код / ИИ / Рендер': 'Work / Code / AI / Rendering',
    'Игры от сети': 'Gaming on AC', 'Работа, ИИ, рендер': 'Work, AI, rendering',
    'Автономность': 'Battery life', 'Мобильные игры': 'Mobile gaming',
    'Свой профиль: включается вручную или при запуске привязанной программы.': 'Custom profile: enabled manually or when a linked app starts.',
    'Параметры профиля ': 'Profile settings ', ' · применяются на лету': ' · applied immediately',
    'EPP · слабые ядра (E/LP-E)': 'EPP · efficiency cores (E/LP-E)', 'EPP · P-ядра': 'EPP · P-cores',
    'Потолок частоты · слабые ядра': 'Clock limit · efficiency cores', 'Потолок частоты · P-ядра': 'Clock limit · P-cores',
    'Потолок частоты': 'Clock limit', 'Мин. активных слабых ядер': 'Minimum active efficiency cores',
    '0 — быстрее, 100 — экономнее': '0 — faster, 100 — more efficient',
    'Energy Performance Preference: 0 — быстрее, 100 — экономнее': 'Energy Performance Preference: 0 — faster, 100 — more efficient',
    '0 — без лимита': '0 — unlimited',
    '0 — без лимита. Чем ниже потолок, тем больше тока остаётся видеокарте. Шаг 200 МГц, смотрите на FPS': '0 — unlimited. A lower CPU clock ceiling leaves more current headroom for the GPU. Adjust in 200 MHz steps and monitor FPS.',
    'Парковка ядер: 0 — можно паркать все': 'Core parking: 0 — all cores may be parked',
    'Выключен': 'Disabled', 'Выключено': 'Disabled', 'Умеренно': 'Moderate', 'Максимальная экономия': 'Maximum power saving',

    // Home page
    'Управление питанием и производительностью': 'Power and performance management',
    'Профиль ': 'Profile ', ' активен': ' is active', 'Профиль не применён': 'No profile applied',
    'питание от сети': 'AC power', 'работа от батареи': 'Battery power',
    'Автоматизация': 'Automation', 'Автопереключение профилей': 'Automatic profile switching',
    'От сети включается «Работа / ИИ», от батареи «Автономность».': 'The Work / AI profile is enabled on AC power; Battery life is enabled on battery.',
    'Профили для игр и программ': 'Profiles for games and apps',
    'При запуске игры или программы из вашего списка включается привязанный к ней профиль.': 'The linked profile is enabled when a game or app from your list starts.',
    '60 Гц на батарее': '60 Hz on battery',
    'Максимальная частота возвращается при подключении питания.': 'The maximum refresh rate is restored when AC power is connected.',

    // Profiles page
    'Создать профиль': 'Create profile', 'Профиль сейчас не активен: изменения сохраняются и применятся после включения.': 'This profile is not active. Changes are saved and will take effect when the profile is enabled.',
    'Свой профиль': 'Custom profile',
    'включается вручную: кнопкой выше или из меню в трее.': 'is enabled manually using the button above or the tray menu.',
    'включается вручную: кнопкой «Включить профиль» или из меню в трее.': 'is enabled manually using the Enable profile button or the tray menu.',
    'Чтобы он включался сам, привяжите его к игре или программе на вкладке «Игры и программы».': 'To enable it automatically, link it to a game or app on the Games & Apps page.',
    'Чтобы он включался сам, привяжите его к игре или программе на вкладке ': 'To enable it automatically, link it to a game or app on the ',
    'Свой профиль включается вручную: кнопкой выше или из меню в трее. Чтобы он включался сам, привяжите его к игре или программе на вкладке «Игры и программы».': 'A custom profile is enabled manually using the button above or the tray menu. To enable it automatically, link it to a game or app on the Games & Apps page.',
    'Сейчас привязан к: ': 'Currently linked to: ', 'Пока ни к чему не привязан.': 'Not linked to anything yet.',
    'Привязан к: ': 'Linked to: ', 'Подбор для игры: ': 'For gaming: ',
    'включите профиль AC-1, запустите игру с оверлеем и опускайте потолок частоты шагами по 200 МГц.': 'enable profile AC-1, start the game with the overlay, and lower the clock limit in 200 MHz steps.',
    'Следите за FPS и за строкой «ГП лимит»: пока там «ток», снижение потолка процессора помогает.': 'Monitor FPS and the GPU limit indicator: while it reports a current limit, lowering the CPU clock ceiling can help.',
    'Лучшая точка там, где FPS перестаёт расти. Это же автоматически делает вкладка «Калибровка».': 'The best point is where FPS stops increasing. The Calibration page performs this automatically.',
    'Название': 'Name', 'Например: Рендер в Blender': 'e.g. Blender rendering', 'Взять за основу': 'Use as a base', 'Значок': 'Icon',
    'Новый профиль': 'New profile', 'Применить заново': 'Apply again', 'Включить профиль': 'Enable profile',
    'Сбросить значения профиля?': 'Reset profile values?', 'Пересчитать профили?': 'Recalculate profiles?',
    ' вернётся к значениям по умолчанию для этого ноутбука.': ' will be reset to the defaults for this laptop.',
    'Стандартные профили будут заменены значениями по умолчанию для этого процессора. Ваши собственные профили сохранятся.': 'Standard profiles will be replaced with defaults for this CPU. Your custom profiles will be kept.',
    'Удалить профиль?': 'Delete profile?', 'Профиль будет удалён. Игры и программы, привязанные к нему, перейдут на стандартные профили.': 'The profile will be deleted. Games and apps linked to it will switch to the default profiles.',

    // Games and apps
    'Добавить игру': 'Add game', 'Добавить программу': 'Add app', 'Найти установленные игры': 'Find installed games',
    'Здесь появятся ваши игры и программы. Для каждой можно выбрать свой профиль питания: он включится сам при запуске.': 'Your games and apps will appear here. You can assign a power profile to each one; it will be enabled automatically when the app starts.',
    'Во время игры': 'While gaming', 'Приоритет игре': 'Prioritize the game',
    'Windows отдаёт игре больше процессорного времени и не переводит её в режим энергосбережения.': 'Windows gives the game more CPU time and does not put it into power-saving mode.',
    'Приглушать фоновые программы': 'Throttle background apps',
    'Браузеры, лаунчеры и подобные программы переводятся в экономный режим Windows. Освобождается ток, тепло и память для видеокарты. После игры всё возвращается.': 'Browsers, launchers and similar apps are switched to Windows efficiency mode, freeing power, thermal and memory headroom for the GPU. Everything is restored after the game.',
    'Список приглушаемых программ': 'Background apps to throttle', 'Сейчас приглушены: ': 'Currently throttled: ',
    'например chrome': 'e.g. chrome', 'Discord и музыкальные плееры по умолчанию не в списке: экономный режим может добавлять задержку голосу и звуку.': 'Discord and music players are not included by default: efficiency mode may add latency to voice and audio.',
    'Профиль при работе от сети': 'Profile on AC power', 'Профиль при работе от батареи': 'Profile on battery',
    'Это игра': 'This is a game', 'Игре даётся приоритет, фон приглушается, работает оверлей. Для обычной программы включается только профиль.': 'The game is prioritized, background apps are throttled, and the overlay is enabled. For a regular app, only the profile is applied.',
    'Убрать из списка': 'Remove from list', 'Игры не найдены': 'No games found',
    'В Steam, Epic Games и Rockstar не найдено новых установленных игр. Добавьте игру вручную кнопкой «Добавить игру».': 'No new installed games were found in Steam, Epic Games or Rockstar. Add a game manually using the Add game button.',
    'Найдено игр: ': 'Games found: ', 'Отметьте игры, для которых нужно включать игровой профиль при запуске.': 'Select the games that should enable a gaming profile when launched.',
    'Добавить выбранные': 'Add selected', 'Запущено': 'Running', 'программа': 'app',

    // Performance / overlay
    'Показатели обновляются раз в секунду, пока открыто это окно. «Ограничение ГП» показывает, почему видеокарта не работает на запрошенной частоте: упирается в ток, мощность или температуру.': 'Metrics update once per second while this window is open. GPU limit shows why the GPU cannot reach its requested clock: current, power or temperature limits.',
    'Только во время игры': 'Only while gaming',
    'Появляется при запуске игры из вашего списка и скрывается после неё.': 'Appears when a game from your list starts and hides when it closes.',
    'Показывать оверлей': 'Show overlay', 'Горячая клавиша Ctrl + Shift + O. Окно полупрозрачное, пропускает клики и не отбирает фокус у игры.': 'Hotkey: Ctrl + Shift + O. The window is semi-transparent, click-through and does not take focus away from the game.',
    'Внешний вид': 'Appearance', 'Выберите угол': 'Choose a corner', 'Размер': 'Size', 'Прозрачность': 'Opacity',
    'Подложка': 'Background', 'Чёрная': 'Black', 'Серая': 'Gray', 'Превью (данные живые):': 'Preview (live data):',
    'Что показывать': 'Displayed metrics', 'Дополнительные датчики (если запущен HWiNFO)': 'Additional sensors (when HWiNFO is running)',
    'Обновить список': 'Refresh list', 'Загрузить датчики': 'Load sensors', 'поиск: Power, Limit…': 'search: Power, Limit…',
    'Оверлей виден поверх игр в оконном и безрамочном режимах. В «настоящем» полноэкранном режиме он может не отображаться: выберите в игре «Окно без рамки». Игра не изменяется, поэтому античит не затрагивается.': 'The overlay appears over games in windowed and borderless modes. It may not appear in exclusive fullscreen; select Borderless Window in the game. The game files are not modified, so anti-cheat is not affected.',

    // System page
    'Информация о системе': 'System information', 'Датчики видеокарты': 'GPU sensors',
    'Читать данные видеокарты напрямую': 'Read GPU data directly',
    'Частота, мощность, температура и причина ограничения берутся из драйвера Intel (Level Zero и IGCL). Сейчас: ': 'Clock, power, temperature and limit reasons are read from the Intel driver (Level Zero and IGCL). Status: ',
    'работает (': 'working (', ').': ').', 'Перезапустить опрос видеокарты': 'Restart GPU polling',
    'Нужно, если опрос отключился после сбоя или вы обновили драйвер.': 'Use this if polling stopped after a crash or after you updated the driver.',
    'Настройки Windows для игр (можно откатить)': 'Windows gaming settings (reversible)', 'Диагностика': 'Diagnostics',
    'Локальные нейросети на этом ноутбуке': 'Local AI models on this laptop',
    'Скорость генерации упирается в пропускную способность памяти. Берите квантизацию Q4 и модели 3–8B.': 'Generation speed is limited by memory bandwidth. Use Q4 quantization and 3–8B models.',
    'Используйте GPU/NPU-бэкенд: llama.cpp с Vulkan или SYCL, OpenVINO, IPEX-LLM. Чисто процессорный режим заметно медленнее.': 'Use a GPU/NPU backend: llama.cpp with Vulkan or SYCL, OpenVINO, or IPEX-LLM. CPU-only mode is noticeably slower.',
    'На время генерации держите профиль AC-2 и питание от сети.': 'Use profile AC-2 and keep the laptop plugged in while generating.',
    'Не найдено на этом компьютере': 'Not found on this computer',

    // Reports
    'Запись игровой сессии': 'Game session recording', 'Записать производительность': 'Record performance',
    'Пока запись идёт, программа раз в секунду сохраняет FPS, частоты, мощность и ограничения видеокарты. Нажмите «Остановить», когда закончите играть, и увидите итог.': 'While recording, the app saves FPS, clocks, power and GPU limits every second. Press Stop when you finish playing to view the summary.',
    'Начать запись': 'Start recording', 'Скопировать результаты': 'Copy results',
    'Отчёт для поддержки': 'Support report', 'Создать отчёт о ноутбуке': 'Create a laptop report',
    'ZIP-файл с данными о системе, версии драйвера, настройках профилей и последними записями. Его можно приложить к сообщению об ошибке на GitHub. Личные данные в отчёт не попадают.': 'A ZIP file containing system information, driver version, profile settings and recent recordings. Attach it to a GitHub bug report. Personal data is not included.',
    'Создать отчёт': 'Create report', 'Папка с данными программы': 'Application data folder',
    'Здесь лежат журналы, записи и резервные копии.': 'Logs, recordings and backups are stored here.',
    'История записей': 'Recording history', 'Записей пока нет.': 'No recordings yet.',
    'Запись ': 'Recording ', 'КБ': 'KB', 'бета': 'beta',

    // Settings
    'Цветовая схема применяется сразу. Цвета заголовка окна, меню в трее и оверлея тоже меняются.': 'The colour scheme is applied immediately. The window title bar, tray menu and overlay colours change as well.',
    'Анимации': 'Animations', 'Плавные эффекты на главной странице и в калибровке. Во время игры отключаются сами.': 'Smooth effects on the Home and Calibration pages. They are disabled automatically while gaming.',
    'Запускать вместе с Windows': 'Start with Windows',
    'ARC Power стартует свёрнутым в трей при входе в систему, без окна подтверждения и в том числе при работе от батареи. Профили включаются сразу.': 'ARC Power starts minimized to the system tray when you sign in, without a confirmation window, including on battery power. Profiles are applied immediately.',
    'Программа работает с правами администратора: они нужны, чтобы менять схемы питания. Для автозапуска создаётся задание в планировщике Windows, его можно отключить здесь же.': 'The app runs with administrator privileges to change power plans. Startup uses a Windows Task Scheduler task, which can be disabled here.',
    'Резервные копии схем питания': 'Power plan backups',
    'Исходные схемы Windows сохранены при первом запуске в .pow-файлы.': 'The original Windows power plans were saved as .pow files on first launch.',
    'Пересчитать профили под этот ноутбук': 'Recalculate profiles for this laptop',
    'Значения частот берутся от базовой частоты вашего процессора. Стандартные профили будут заменены, свои сохранятся.': 'Clock values are calculated from your CPU base frequency. Standard profiles will be replaced; custom profiles will be kept.',
    'Сбросить к заводским': 'Restore factory defaults',
    'Вернёт исходную схему питания, удалит схемы ARC Power и выключит автопереключение.': 'Restores the original power plan, removes ARC Power plans and disables automatic switching.',
    'Откатить изменения Windows': 'Revert Windows changes', 'Откатить': 'Revert',
    'Вернёт исходные значения Game DVR, Игрового режима и службы Intel Energy Server.': 'Restores the original Game DVR, Game Mode and Intel Energy Server settings.',
    'Жёсткий сброс': 'Hard reset',
    'powercfg -restoredefaultschemes: удалит и пользовательские схемы Windows (копии лежат в папке резервных копий).': 'powercfg -restoredefaultschemes also removes custom Windows power plans (backups are stored in the backup folder).',
    'Открытый исходный код. Репозиторий будет опубликован на GitHub': 'Open source. The repository will be published on GitHub',
    'Горячая клавиша оверлея': 'Overlay hotkey', 'Данные и журналы': 'Data and logs', 'Источники данных': 'Data sources',
    'ARC Power — неофициальное приложение с открытым исходным кодом. Оно не связано с корпорацией Intel и не одобрено ею. Intel, Intel Arc и Intel Core — товарные знаки Intel Corporation. Программа не изменяет драйверы и не вмешивается в работу служб Intel DTT/IPF. Оверлей не внедряется в игры, все изменения обратимы.': 'ARC Power is an unofficial open-source application. It is not affiliated with or endorsed by Intel Corporation. Intel, Intel Arc and Intel Core are trademarks of Intel Corporation. The app does not modify drivers or interfere with Intel DTT/IPF services. The overlay does not inject into games; all changes are reversible.',
    'Level Zero / Intel IGCL, счётчики Windows, события DirectX': 'Level Zero / Intel IGCL, Windows counters, DirectX events',

    // Language settings and import/export workflow
    'Выберите язык интерфейса.': 'Choose the interface language.',
    'Укажите корректный код пользовательского языка (например: de, fr, es, pt-BR, zh-Hans).': 'Enter a valid custom language code (for example: de, fr, es, pt-BR, zh-Hans).',
    'Укажите корректный код нового языка (например: de, fr, es, pt-BR, zh-Hans).': 'Enter a valid new language code (for example: de, fr, es, pt-BR, zh-Hans).',
    'Укажите название языка на английском и на самом языке.': 'Enter the language name in English and in its native language.',
    'Заполните названия нового языка.': 'Enter the new language names.',
    'Не удалось экспортировать шаблон': 'Could not export the template',
    'Файл перевода не соответствует формату ARC Power. Сначала экспортируйте новый шаблон.': 'The translation file is not an ARC Power language file. Export a fresh template first.',
    'Файл перевода больше 2 МБ.': 'The translation file is larger than 2 MB.',
    'Выбранный файл не является корректным JSON.': 'The selected file is not valid JSON.',
    'Файл содержит недопустимое количество фраз.': 'The file contains an invalid number of phrases.',
    'В файле слишком мало переведённых фраз.': 'The file contains too few translated phrases.',
    'Выберите язык, на котором будут отображаться страницы, настройки и сообщения.': 'Choose the language used for pages, settings and messages.',
    'Можно импортировать собственный перевод в формате JSON.': 'You can import your own translation in JSON format.',
    'Шаблон языка сохранён': 'Language template saved', 'Перевод экспортирован': 'Translation exported',
    'Удалить пользовательский язык?': 'Remove custom language?', 'Текущий пользовательский перевод будет удалён с этого компьютера.': 'The current custom translation will be removed from this computer.',
    'Пользовательский язык удалён': 'Custom language removed', 'Инструкция скопирована': 'Instructions copied',
    'Не удалось скопировать инструкцию': 'Could not copy instructions', 'Язык интерфейса изменён': 'Interface language changed',
    'Добавлен язык: ': 'Language added: ', 'Не удалось импортировать перевод': 'Could not import translation',
    'Английский встроен в приложение. Пользовательские языки можно добавить из файла перевода JSON.': 'English is built into the app. You can add custom languages using a JSON translation file.',
    'Пользовательские языки': 'Custom languages', 'Добавить перевод из файла': 'Import translation file',
    'Экспортировать шаблон для ИИ': 'Export template for AI translation', 'Скопировать инструкцию для ИИ': 'Copy AI translation prompt',
    'Удалить пользовательский язык': 'Remove custom language', 'Файл перевода': 'Translation file',
    'Шаблон содержит все фразы интерфейса. Отправьте JSON в выбранную ИИ-модель, попросите перевести значения, не меняя ключи и структуру, затем импортируйте полученный JSON.': 'The template contains the interface phrases. Send the JSON file to your preferred AI model, ask it to translate the values without changing keys or structure, then import the returned JSON.',
    'Для нового языка: экспортируйте шаблон, укажите в JSON код и название языка, переведите значения в объекте translations, сохраните JSON и импортируйте его сюда. Например, код de — Deutsch, fr — Français, es — Español.': 'To add a language: export the template, set the language code and name in the JSON file, translate the values in the translations object, save the JSON and import it here. For example, de — Deutsch, fr — Français, es — Español.',
    'Переводы хранятся только на этом компьютере. Приложение не отправляет ваши настройки или системные данные в ИИ.': 'Translations are stored on this computer only. The app does not send your settings or system information to AI.',
    'Встроенный': 'Built in', 'Пользовательский': 'Custom', 'Нет пользовательских языков.': 'No custom languages yet.',

    // Vulkan / DXVK
    'DirectX не определён': 'DirectX could not be detected', 'Установить Vulkan-слой?': 'Install Vulkan layer?',
    'Проверяю последнюю версию DXVK на GitHub…': 'Checking the latest DXVK release on GitHub…',
    'Скачиваю DXVK ': 'Downloading DXVK ', 'Распаковываю…': 'Extracting…', 'Проверяю игру…': 'Checking the game…',
    'Копирую файлы в папку игры…': 'Copying files to the game folder…',
    'В последнем релизе DXVK не найден архив для Windows': 'No Windows archive was found in the latest DXVK release.',
    'Архив DXVK имеет неожиданную структуру': 'The DXVK archive has an unexpected structure.',
    'Не найден exe-файл игры': 'The game executable was not found.',
    'Замена DLL может привести к блокировке аккаунта, поэтому установка отменена.': 'Replacing DLLs may result in an account ban, so installation was cancelled.',
    'Игра использует DirectX 12. DXVK работает только с DirectX 9, 10 и 11.': 'The game uses DirectX 12. DXVK only works with DirectX 9, 10 and 11.',
    'Не удалось определить версию DirectX. DXVK поддерживает DirectX 9, 10 и 11.': 'Could not detect the DirectX version. DXVK supports DirectX 9, 10 and 11.',
    'Драйвер видеокарты не сообщает поддержку Vulkan 1.3. Обновите драйвер.': 'The GPU driver does not report Vulkan 1.3 support. Update the driver.',
    'Для этой игры Vulkan-слой уже установлен.': 'The Vulkan layer is already installed for this game.',
    'В архиве DXVK не найдены нужные файлы': 'Required files were not found in the DXVK archive.',
    'Будет скачан DXVK с GitHub и скопирован в папку игры ': 'DXVK will be downloaded from GitHub and copied into the game folder ',
    '. Оригинальные файлы сохранятся, удалить слой можно в один клик.': '. Original files will be backed up; you can remove the layer with one click.',
    'Слой работает, если:': 'The layer works when:', 'игра на DirectX 9, 10 или 11 (DirectX 12 не поддерживается);': 'the game uses DirectX 9, 10 or 11 (DirectX 12 is not supported);',
    'драйвер видеокарты поддерживает Vulkan 1.3;': 'the GPU driver supports Vulkan 1.3;',
    'игра одиночная и без античита (BattlEye, Easy Anti-Cheat и подобные).': 'the game is single-player and has no anti-cheat (BattlEye, Easy Anti-Cheat and similar).',
    'Ускорение не гарантируется: в одних играх растут FPS и плавность, в других результата нет. Проверьте игру, при необходимости удалите слой.': 'Performance gains are not guaranteed: some games may gain FPS and smoother frame pacing, while others may not improve. Test the game and remove the layer if needed.',
    'Античит: ': 'Anti-cheat: ', '64-бит': '64-bit', '32-бит': '32-bit', 'Проверка…': 'Checking…',
    'Установлен DXVK ': 'DXVK installed ', 'Запуск игр через Vulkan (DXVK)': 'Run games through Vulkan (DXVK)',
    'DXVK переводит вызовы DirectX 9, 10 и 11 в Vulkan. Для некоторых игр на видеокартах Intel Arc это даёт больше FPS и ровные кадры, особенно в старых играх. Слой копируется в папку игры, сама Windows не меняется.': 'DXVK translates DirectX 9, 10 and 11 calls to Vulkan. Some games on Intel Arc GPUs may gain FPS and more consistent frame times, especially older titles. The layer is copied into the game folder; Windows itself is not changed.',
    'Когда это работает': 'Requirements', 'Драйвер видеокарты с Vulkan 1.3': 'GPU driver with Vulkan 1.3',
    'Найден Vulkan ': 'Vulkan found: ', '. Нужна версия 1.3 или новее: обновите драйвер.': '. Version 1.3 or later is required; update your driver.',
    'Vulkan в системе не найден. Обновите драйвер видеокарты.': 'Vulkan was not found. Update your GPU driver.',
    'Игра на DirectX 9, 10 или 11': 'Game uses DirectX 9, 10 or 11',
    'DirectX 12 (например, GTA V Enhanced) не поддерживается: для него нужен другой слой, на встроенной графике он работает нестабильно.': 'DirectX 12 (for example, GTA V Enhanced) is not supported. It requires a different layer and is unstable on integrated graphics.',
    'Одиночная игра без античита': 'Single-player game without anti-cheat',
    'Если в папке игры есть BattlEye, Easy Anti-Cheat и подобные, установка блокируется: замена DLL может привести к блокировке аккаунта.': 'Installation is blocked if the game folder contains BattlEye, Easy Anti-Cheat or similar software. Replacing DLLs may result in an account ban.',
    'Интернет при первой установке': 'Internet connection required for the first installation',
    'Удалить Vulkan-слой?': 'Remove Vulkan layer?', 'Файлы DXVK будут удалены из папки игры, оригинальные файлы возвращены.': 'DXVK files will be removed from the game folder and the original files restored.',
    'Будет возвращена исходная схема питания, схемы ARC Power удалены, автопереключение выключено.': 'The original power plan will be restored, ARC Power plans removed and automatic switching disabled.',
    'Жёсткий сброс схем?': 'Hard reset power plans?', 'Выполнится powercfg -restoredefaultschemes. Пользовательские схемы Windows будут удалены (копии лежат в папке резервных копий).': 'powercfg -restoredefaultschemes will run. Custom Windows power plans will be removed (backups are stored in the backup folder).',
    'Исходные значения Game DVR, Игрового режима и службы Intel Energy Server будут возвращены.': 'The original Game DVR, Game Mode and Intel Energy Server service settings will be restored.',
    'Архив DXVK скачивается с github.com/doitsujin/dxvk (лицензия zlib) и сохраняется на компьютере.': 'The DXVK archive is downloaded from github.com/doitsujin/dxvk (zlib license) and saved on your computer.',
    'Ваши игры': 'Your games',
    'Список игр пуст. Добавьте игры на вкладке «Игры и программы», и здесь появится проверка совместимости.': 'The game list is empty. Add games on the Games & Apps page to check compatibility here.',
    'Перейти к играм': 'Go to Games & Apps',
    'Если игра стала работать хуже или не запускается, нажмите «Удалить»: файлы игры вернутся в исходное состояние. Проверка файлов игры в Steam или Epic тоже восстанавливает оригиналы.': 'If a game performs worse or fails to launch, click Remove to restore the original files. Verifying game files in Steam or Epic also restores them.',

    // Calibration
    'webgl2 недоступен': 'WebGL2 is not available', 'не удалось собрать шейдер': 'Could not compile the shader',
    'Эффективность процессора': 'CPU efficiency', 'Сколько работы на ватт при разных частотах': 'Work per watt at different clock speeds',
    'Игровая нагрузка': 'Gaming workload', 'Видеокарта и процессор вместе': 'GPU and CPU combined',
    'Режим Turbo': 'Turbo mode', 'Какой режим даёт больше': 'Which mode performs better',
    'Калибровка остановлена.': 'Calibration stopped.', 'Калибровка под ваш ноутбук': 'Calibration for your laptop',
    'Программа прогонит серию коротких тестов с разными настройками и сама выберет значения профилей: для игр, для работы и для батареи. Ноутбуки отличаются прошивкой и охлаждением, поэтому подбирать лучше по измерениям, а не вслепую.': 'The app runs a series of short tests with different settings and selects profile values for gaming, work and battery life. Laptops differ in firmware and cooling, so measured results are better than guesswork.',
    'Займёт около 3 минут. Вентиляторы будут шуметь, ноутбук нагреется. Не пользуйтесь компьютером во время теста.': 'Takes about 3 minutes. Fans may get loud and the laptop will heat up. Do not use the computer during the test.',
    'Начать калибровку': 'Start calibration', 'Закройте игру, чтобы начать.': 'Close the game to begin.',
    'Подключите ноутбук к питанию: без него калибровка не запускается.': 'Connect the laptop to AC power; calibration cannot run on battery.',
    'Перед началом': 'Before you begin', 'Ноутбук подключён к питанию': 'Laptop is connected to AC power',
    'Тест нагружает процессор и видеокарту на полную, от батареи он не запускается.': 'The test fully loads the CPU and GPU and will not run on battery power.',
    'Игры закрыты': 'Games are closed', 'Игры и тяжёлые программы искажают результат.': 'Games and demanding apps can distort the results.',
    'Датчики видеокарты': 'GPU sensors',
    'Подключены: игровые настройки подбираются по частоте и ограничениям видеокарты.': 'Connected: gaming settings are selected based on GPU clock and limits.',
    'Не подключены: игровой этап может быть пропущен.': 'Not connected: the gaming stage may be skipped.',
    'Мощность процессора': 'CPU power',
    'Windows отдаёт мощность: профили для батареи подберутся по эффективности.': 'Windows reports CPU power: battery profiles will be tuned for efficiency.',
    'Windows не отдаёт мощность на этом ноутбуке: профили для батареи не изменятся.': 'Windows does not report CPU power on this laptop: battery profiles will not be changed.',
    'Результаты не применяются автоматически: сначала вы увидите, что изменится, и сможете подтвердить или вернуть прежние значения.': 'Results are not applied automatically. Review the proposed changes first, then confirm or restore the previous values.',
    'Подготовка': 'Preparing', 'Тестовая 3D-сцена': 'Test 3D scene',
    'ГП · частота': 'GPU · clock', 'ГП · мощность': 'GPU · power', 'ЦП · мощность': 'CPU · power',
    'Ограничение ГП': 'GPU limit', 'Не закрывайте окно и не запускайте другие программы. Если отключить питание, калибровка остановится сама.': 'Do not close this window or start other apps. If AC power is disconnected, calibration will stop automatically.',
    '3D-сцена недоступна: игровой этап будет пропущен': '3D scene unavailable: the gaming stage will be skipped',
    'потолок частоты P-ядер': 'P-core clock limit', 'потолок слабых ядер': 'E-core clock limit', 'режим Turbo': 'Turbo mode',
    'выключен': 'disabled', 'без лимита': 'unlimited',
    'Для этого ноутбука изменений не потребовалось.': 'No changes were needed for this laptop.',
    'Игровая нагрузка: результат при разных потолках процессора': 'Gaming workload: results at different CPU clock limits',
    'Выше столбик — лучше общий результат видеокарты и процессора вместе. Выбранный потолок подсвечен.': 'A taller bar means a better combined GPU and CPU result. The selected clock limit is highlighted.',
    'Частота ГП без лимита': 'GPU clock without a limit', 'Частота ГП с выбранным потолком': 'GPU clock with the selected limit',
    'ГП упирался в ток (без лимита)': 'GPU current limit hit (unlimited)', 'ГП упирался в ток (с потолком)': 'GPU current limit hit (with limit)',
    'Калибровка завершена': 'Calibration completed', 'значения применены': 'values applied', 'значения ещё не применены': 'values not applied yet',
    'Рекомендуемые значения': 'Recommended values', 'Вернуть прежние значения': 'Restore previous values',
    'Применить к профилям': 'Apply to profiles', 'Калибровать заново': 'Calibrate again',

    // Built-in system tweak names and status messages
    'Игровой режим Windows': 'Windows Game Mode', 'Отключить фоновую запись игры': 'Disable background game recording',
    'Остановить фоновую службу Intel Energy Server': 'Stop the Intel Energy Server background service',
    'Windows отдаёт запущенной игре больше ресурсов и ограничивает фоновые задачи. Обычно включён по умолчанию.': 'Windows gives the running game more resources and limits background tasks. Usually enabled by default.',
    'Xbox Game Bar постоянно записывает последние секунды игры, чтобы сохранить клип. Если вы не снимаете клипы этой функцией, отключение освобождает видеокарту и память.': 'Xbox Game Bar continuously records the last moments of gameplay to save clips. If you do not use this feature, disabling it frees GPU and memory resources.',
    'Служба ESRV_SVC собирает данные об энергопотреблении для утилит Intel (Driver & Support Assistant, отчёты об использовании) и периодически нагружает процессор. Если эти утилиты вам не нужны, её можно отключить, а включить обратно можно в любой момент.': 'The ESRV_SVC service collects power-usage data for Intel utilities (Driver & Support Assistant and usage reports) and periodically loads the CPU. Disable it if you do not need those utilities; you can re-enable it at any time.',
    'Драйвер видеокарты и службы управления температурой Intel (DTT) не затрагиваются.': 'The GPU driver and Intel Dynamic Tuning Technology (DTT) services are not affected.',
    'Целостность памяти (VBS / HVCI)': 'Memory integrity (VBS / HVCI)', 'включена': 'enabled', 'выключена': 'disabled',
    'Аппаратное планирование GPU (HAGS)': 'Hardware-accelerated GPU scheduling (HAGS)', 'включено': 'enabled', 'выключено': 'disabled', 'по умолчанию': 'default',
    'Меняется в Параметры → Дисплей → Графика. Эффект зависит от игры, универсального совета нет.': 'Change this in Settings → Display → Graphics. The effect depends on the game; there is no universal recommendation.',
    'Intel DTT / IPF': 'Intel DTT / IPF', 'работает': 'working', 'не найден': 'not found',
    'Не отключай: без него прошивка может уйти в аварийный лимит мощности.': 'Do not disable this: without it, firmware may fall back to an emergency power limit.',
    'Tecno PC Manager': 'Tecno PC Manager', 'запущен': 'running', 'не запущен': 'not running',
    'Может перебивать схему питания. Закрой его на время тестов.': 'It may override the power plan. Close it while testing.',
    'Этот режим сбрасывает EPP в 0 и ломает профили.': 'This mode resets EPP to 0 and interferes with profiles.',
    'н/д': 'n/a',

    // Dynamic labels emitted by the native recorder and calibration engine
    'Средний FPS': 'Average FPS', 'FPS · 1% low': 'FPS · 1% low',
    'Частота ГП': 'GPU clock', 'Мощность ГП': 'GPU power', 'Загрузка ГП': 'GPU usage',
    'Мощность ЦП': 'CPU power', 'ГП упирался в ток': 'GPU was current-limited',
    '% времени': '% of the time',
    'Процессор без ограничения частоты': 'CPU without a clock limit',
    'Процессор с потолком ': 'CPU with a clock limit of ',
    'Игровая нагрузка без ограничения CPU': 'Gaming workload without a CPU limit',
    'Игровая нагрузка, потолок CPU ': 'Gaming workload, CPU limit ',
    'Турбо': 'Turbo', 'Питание отключено, калибровка остановлена.': 'AC power was disconnected; calibration stopped.',
    'Ошибка: ': 'Error: ',
    'Не удалось сделать бэкап схем: ': 'Could not back up power plans: ',

    // C# toasts / system messages
    'Значения профиля сброшены': 'Profile values reset', 'Профили пересчитаны под этот ноутбук': 'Profiles recalculated for this laptop',
    'Профиль создан. Включайте его вручную или привяжите к игре на вкладке «Игры и программы».': 'Profile created. Enable it manually or link it to a game on the Games & Apps page.',
    'Калибровка уже идёт.': 'Calibration is already running.',
    'Закройте игру перед калибровкой.': 'Close the game before calibration.',
    'Питание отключено, калибровка остановлена.': 'AC power was disconnected; calibration stopped.',
    'Готово': 'Done', 'Калибровка отменена.': 'Calibration cancelled.',
    'Игровая нагрузка не измерена: тестовая 3D-сцена недоступна. Профиль для игр оставлен без изменений.': 'Gaming workload was not measured because the test 3D scene is unavailable. The gaming profile was left unchanged.',
    'Windows не отдаёт мощность процессора на этом ноутбуке: профили для работы от батареи оставлены без изменений.': 'Windows does not report CPU power on this laptop. Battery profiles were left unchanged.',
    'Профиль удалён': 'Profile deleted', 'ARC Power будет запускаться вместе с Windows': 'ARC Power will start with Windows',
    'Автозапуск выключен': 'Startup is disabled', 'Применено': 'Applied', 'Изменения Windows откачены': 'Windows changes reverted',
    'Tecno PC Manager закрыт': 'Tecno PC Manager closed', 'Опрос видеокарты перезапущен': 'GPU polling restarted',
    'Сброшено. Автопереключение выключено.': 'Reset complete. Automatic switching is disabled.',
    'Ищу игры в Steam, Epic Games и Rockstar…': 'Searching for games in Steam, Epic Games and Rockstar…',
    'Готово. Запустите игру.': 'Done. Launch the game.', 'Vulkan-слой удалён, оригинальные файлы игры восстановлены': 'Vulkan layer removed; original game files restored',
    'Результаты применены к профилям': 'Results applied to profiles', 'Прежние значения профилей возвращены': 'Previous profile values restored',
    'Запись началась': 'Recording started', 'Запись остановлена': 'Recording stopped', 'Отчёт готов: ': 'Report ready: ',
    'Результаты скопированы': 'Results copied', 'Сначала запишите сессию': 'Record a session first',
    'Сессия ': 'Session ', 'Выберите игру или программу': 'Select a game or app',
    'Не удалось запустить интерфейс (нужен Microsoft Edge WebView2 Runtime):': 'Could not start the interface (Microsoft Edge WebView2 Runtime is required):'
  };

  const SOURCE = Object.keys(EN);
  const SOURCE_SET = new Set(SOURCE);
  const STORE_LANG = 'arc-power-ui-language-v1';
  const STORE_CUSTOM = 'arc-power-custom-locales-v1';
  const AI_PROMPT = `Translate the values in this ARC Power localization JSON into the language specified in the language object.\n\nRules:\n1. Keep every key in the translations object exactly unchanged; keys are Russian source phrases.\n2. Translate only the corresponding values. Do not modify format, formatVersion, sourceLanguage, app, language metadata, or JSON structure.\n3. Some keys are short labels or text fragments and may contain leading or trailing spaces. Preserve required spaces and punctuation in the translated values so fragments still join naturally; do not turn fragments into full sentences.\n4. Preserve product names, technical acronyms, identifiers, units, HTML-like punctuation, and hotkeys where appropriate (ARC Power, Intel, Intel Arc, DXVK, Vulkan, DirectX, HWiNFO, FPS, CPU, GPU, EPP, ACPI, HAGS, VBS, HVCI, DTT, IPF, Ctrl + Shift + O).\n5. Return valid JSON only, with no Markdown fences or commentary.\n6. Keep the language.code, language.name and language.nativeName values from the provided template. They identify the target language.\n7. Do not omit keys. If a phrase is already in the target language, keep it as it is.\n\nTranslate the attached arc-power-language-template.json file.`;

  function readCustom() {
    try { return JSON.parse(localStorage.getItem(STORE_CUSTOM) || '{}'); } catch { return {}; }
  }
  function writeCustom(obj) {
    localStorage.setItem(STORE_CUSTOM, JSON.stringify(obj));
  }
  function getCurrent() {
    try { return localStorage.getItem(STORE_LANG) || 'en'; } catch { return 'en'; }
  }
  function setCurrent(code) {
    try { localStorage.setItem(STORE_LANG, code); } catch {}
    document.documentElement.lang = code === 'ru' ? 'ru' : code.split('-')[0];
    if (typeof window.arcSyncNativeLanguage === 'function') window.arcSyncNativeLanguage();
  }
  function languageList() {
    const custom = readCustom();
    return [
      {code:'ru', name:'Русский', nativeName:'Русский', builtIn:true},
      {code:'en', name:'English', nativeName:'English', builtIn:true},
      ...Object.values(custom).map(x => ({code:x.language.code, name:x.language.name || x.language.code, nativeName:x.language.nativeName || x.language.name || x.language.code, builtIn:false}))
    ];
  }
  function translations() {
    const code = getCurrent();
    if (code === 'en') return EN;
    if (code === 'ru') return {};
    const custom = readCustom();
    const pack = custom[code]?.translations || {};
    // If a custom file leaves a phrase blank, show its built-in English value instead of Russian.
    const merged = {...EN};
    for (const [key, value] of Object.entries(pack)) if (typeof value === 'string' && value.trim()) merged[key] = value;
    return merged;
  }
  function translateText(value) {
    if (typeof value !== 'string' || getCurrent() === 'ru') return value;
    const dict = translations();
    let out = value;
    const keys = Object.keys(dict).filter(k => k && typeof dict[k] === 'string' && dict[k].trim()).sort((a,b) => b.length - a.length);
    for (const key of keys) {
      if (/^[\p{L}\p{N}_]+$/u.test(key)) {
        const escaped = key.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
        const pattern = new RegExp(`(^|[^\\p{L}\\p{N}_])${escaped}(?=$|[^\\p{L}\\p{N}_])`, 'gu');
        out = out.replace(pattern, (_, prefix) => prefix + dict[key]);
      } else {
        out = out.split(key).join(dict[key]);
      }
    }
    return out;
  }
  function apply(root = document) {
    if (!root || getCurrent() === 'ru') return;
    const doc = root.ownerDocument || document;
    if (root.nodeType === Node.TEXT_NODE) {
      root.nodeValue = translateText(root.nodeValue);
      return;
    }
    const walker = doc.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let node;
    while ((node = walker.nextNode())) {
      if (node.parentElement && /^(SCRIPT|STYLE|TEXTAREA|INPUT)$/i.test(node.parentElement.tagName)) continue;
      node.nodeValue = translateText(node.nodeValue);
    }
    const elements = [];
    if (root.nodeType === Node.ELEMENT_NODE) elements.push(root);
    if (root.querySelectorAll) elements.push(...root.querySelectorAll('*'));
    for (const el of elements) {
      for (const attr of ['placeholder','title','aria-label']) {
        if (el.hasAttribute && el.hasAttribute(attr)) el.setAttribute(attr, translateText(el.getAttribute(attr)));
      }
    }
  }
  function validLanguageCode(code) {
    return /^[a-z]{2,3}(?:-[A-Z][a-z]{3})?(?:-(?:[A-Z]{2}|[0-9]{3}))?$/.test(code);
  }
  function template(language = {}) {
    const translations = {};
    for (const source of SOURCE) translations[source] = '';
    return {
      format: 'arc-power-language',
      formatVersion: 1,
      app: 'ARC Power',
      sourceLanguage: 'ru',
      language: {
        code: String(language.code || 'xx').trim(),
        name: String(language.name ?? 'New language').trim(),
        nativeName: String(language.nativeName ?? language.name ?? 'New language').trim()
      },
      translations
    };
  }
  function importObject(obj) {
    if (!obj || obj.format !== 'arc-power-language' || obj.formatVersion !== 1 || !obj.language || !obj.translations || typeof obj.translations !== 'object' || Array.isArray(obj.translations)) {
      throw new Error('Файл перевода не соответствует формату ARC Power. Сначала экспортируйте новый шаблон.');
    }
    const code = String(obj.language.code || '').trim();
    if (!validLanguageCode(code) || code === 'ru' || code === 'en' || code === 'xx') throw new Error('Укажите корректный код пользовательского языка (например: de, fr, es, pt-BR, zh-Hans).');
    const name = String(obj.language.name || '').trim().slice(0, 60);
    const nativeName = String(obj.language.nativeName || name).trim().slice(0, 60);
    if (!name || !nativeName || name === 'New language' || nativeName === 'New language') throw new Error('Укажите название языка на английском и на самом языке.');
    const entries = Object.entries(obj.translations);
    if (!entries.length || entries.length > 2000) throw new Error('Файл содержит недопустимое количество фраз.');
    const safe = {};
    for (const [key, value] of entries) {
      if (typeof key !== 'string' || typeof value !== 'string' || value.length > 3000) continue;
      if (!SOURCE_SET.has(key)) continue;
      safe[key] = value;
    }
    const filled = Object.values(safe).filter(v => v.trim()).length;
    if (filled < Math.min(5, SOURCE.length)) throw new Error('В файле слишком мало переведённых фраз.');
    const custom = readCustom();
    custom[code] = {
      language: {code, name: name || code, nativeName: nativeName || name || code},
      translations: safe
    };
    writeCustom(custom);
    setCurrent(code);
    return {code, name: custom[code].language.nativeName, translated: filled, total: SOURCE.length};
  }
  function removeCurrent() {
    const code = getCurrent();
    const custom = readCustom();
    if (!custom[code]) return false;
    delete custom[code];
    writeCustom(custom);
    setCurrent('en');
    return true;
  }
  function downloadJson(obj, filename) {
    const blob = new Blob([JSON.stringify(obj, null, 2)], {type:'application/json;charset=utf-8'});
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = filename; document.body.appendChild(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  async function importFile(file) {
    if (!file) return null;
    if (file.size > 2 * 1024 * 1024) throw new Error('Файл перевода больше 2 МБ.');
    const text = await file.text();
    let obj;
    try { obj = JSON.parse(text); } catch { throw new Error('Выбранный файл не является корректным JSON.'); }
    return importObject(obj);
  }

  window.ArcI18n = {
    source: SOURCE,
    getCurrent,
    currentData: () => ({code: getCurrent(), translations: getCurrent() === 'ru' ? {} : translations()}),
    setCurrent,
    languageList,
    isCustom: () => { const c = getCurrent(); return !!readCustom()[c]; },
    translateText,
    apply,
    template,
    importFile,
    removeCurrent,
    exportTemplate: language => {
      const meta = template(language).language;
      if (!validLanguageCode(meta.code) || meta.code === 'ru' || meta.code === 'en' || meta.code === 'xx') throw new Error('Укажите корректный код нового языка (например: de, fr, es, pt-BR, zh-Hans).');
      if (!meta.name || !meta.nativeName || meta.name === 'New language' || meta.nativeName === 'New language') throw new Error('Заполните названия нового языка.');
      downloadJson(template(meta), 'arc-power-language-template.json');
    },
    exportCurrent: () => {
      const code = getCurrent(), item = readCustom()[code];
      if (item) downloadJson({format:'arc-power-language', formatVersion:1, app:'ARC Power', sourceLanguage:'ru', ...item}, `arc-power-${code}.json`);
    },
    aiPrompt: AI_PROMPT
  };
  document.documentElement.lang = getCurrent() === 'ru' ? 'ru' : getCurrent().split('-')[0];
})();
