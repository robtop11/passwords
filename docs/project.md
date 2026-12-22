# Проектная документация

**Локальный менеджер паролей с шифрованием данных**

Батанов Тимофей Валерьевич, группа 2407г2

Дисциплина «Разработка программных модулей», 5-й семестр

Руководитель Владислав Сергеевич Банников

[ТЗ](ТЗ.md) · [PDF со схемами и снимками экранов](project.pdf) · [Проверка](demo.md) · [Сборка](../README.md#сборка-и-запуск)

## 1. Задача и границы

После ввода одного мастер-пароля пользователь получает доступ к учётным данным
разных сервисов. Приложение работает локально. В пределах профиля Windows все
экземпляры используют один файл SQLite. Сетевой обмен, облачная синхронизация,
восстановление мастер-пароля и разделение прав между пользователями в проект не входят.

## 2. Схема архитектуры MVVM

```mermaid
flowchart TB
    A["App.OnStartup • создание зависимостей"] --> M["MainViewModel"]
    M <--> N["NavigationService • история экранов"]
    M -->|CurrentViewModel| V["MainWindow • ContentControl и DataTemplate"]
    V --> W["LoginView • VaultView • EntryEditorView<br/>PasswordGeneratorView • SettingsView"]
    W -->|Ввод и команды| VM["Модели представления экранов"]
    VM -->|Уведомления об изменениях| W
    VM --> S["VaultSession"]
    VM --> G["PasswordGenerator"]
    VM --> C["ClipboardService"]
    S --> K["VaultCipher"]
    S --> D["VaultRepository → VaultDbContext"]
    S --> B["VaultBackup"]
    D --> DB[("SQLite • vault.db")]
    B --> F["Зашифрованный файл JSON"]
```

[App.xaml.cs](../src/PasswordManager/App.xaml.cs) создаёт зависимости при запуске.
[App.xaml](../src/PasswordManager/App.xaml) сопоставляет типам моделей представления
элементы WPF. Модель `MainViewModel` управляет сеансом и переходами.
`NavigationService` хранит историю. `CommunityToolkit.Mvvm` генерирует свойства
и команды по атрибутам `ObservableProperty` и `RelayCommand`.

Поля ввода и кнопки используют привязки данных. Обработчики представлений работают
с элементами WPF, в том числе с `PasswordBox` и системными диалогами.
В приложении пять экранов.

| Экран | Модель представления | Назначение |
|---|---|---|
| Вход | `LoginViewModel` | Создание хранилища и проверка мастер-пароля |
| Список | `VaultViewModel` | Поиск, выбор, копирование и удаление |
| Карточка | `EntryEditorViewModel` | Просмотр, добавление и редактирование |
| Генератор | `PasswordGeneratorViewModel` | Настройка набора символов, получение результата |
| Настройки | `SettingsViewModel` | Интервал очистки, параметры по умолчанию, смена пароля, резервные копии |

Список, настройки и генератор повторно используют свои модели до блокировки или
восстановления копии. При изменении сохранённых параметров генератора следующий
переход к нему применяет новые значения. Из карточки выходят сохранением или
отменой. Введённые мастер-пароли очищаются после отправки формы или выхода из неё.

## 3. Диаграмма основных классов

```mermaid
classDiagram
    class INavigationService {
        <<interface>>
        CurrentViewModel
        Show()
        GoBack()
    }
    class MainViewModel {
        CurrentViewModel
        NavigateCommand
        LockCommand
    }
    class VaultSession {
        IsOpen
        Entries
        Preferences
        Create()
        Unlock()
        Add()
        Update()
        Delete()
        ChangePassword()
        ImportBackup()
        ExportBackup()
        Lock()
    }
    class VaultCipher {
        Create()
        Unlock()
        Encrypt()
        Dispose()
    }
    class VaultRepository {
        Exists()
        Read()
        Create()
        Update()
    }
    class VaultBackup {
        Read()
        Write()
    }
    class VaultEntry {
        Guid Id
        string Service
        string Login
        string Password
        string Url
        string Notes
    }
    INavigationService <|.. NavigationService
    MainViewModel --> INavigationService
    MainViewModel --> VaultSession
    VaultViewModel --> VaultSession
    EntryEditorViewModel --> VaultSession
    SettingsViewModel --> VaultSession
    LoginViewModel --> VaultSession
    VaultSession --> VaultRepository
    VaultRepository ..> VaultDbContext
    VaultSession ..> VaultBackup
    VaultSession --> VaultCipher
    VaultSession --> VaultContent
    VaultContent "1" *-- "0..*" VaultEntry
    VaultContent "1" *-- "1" VaultPreferences
    VaultPreferences "1" *-- "1" PasswordOptions
```

Стрелки показывают зависимости, ромбы обозначают состав объекта. В частности,
`VaultContent` содержит массив записей и один объект настроек. Сервис
[VaultSession](../src/PasswordManager/Services/VaultSession.cs) проверяет входные
данные, готовит новое содержимое и сохраняет его через репозиторий. При неудаче
в памяти остаётся предыдущее состояние.

## 4. ER-диаграмма базы данных

```mermaid
erDiagram
    Vault {
        INTEGER Id PK "CHECK Id = 1"
        INTEGER Revision "Номер сохранения"
        INTEGER FormatVersion "Версия формата"
        BLOB Salt "16 байт"
        BLOB Nonce "12 байт"
        BLOB Tag "16 байт"
        BLOB Ciphertext "Зашифрованное содержимое"
    }
```

[VaultDbContext](../src/PasswordManager/Storage/VaultDbContext.cs) задаёт одну
прикладную таблицу `Vault`. Все столбцы обязательны. Ограничение `Id = 1`
и первичный ключ допускают максимум одну строку. При создании базы приложение
записывает начальное состояние с `Revision = 0`. Внешних ключей нет.

В `Ciphertext` находится зашифрованный JSON объекта `VaultContent`. Поэтому
названия сервисов и логины защищены вместе с паролями. Поиск выполняется
в памяти после входа. Для изменения одной записи приходится перешифровывать
весь набор. Такая схема рассчитана на небольшое личное хранилище.

## 5. Вход и сохранение

1. При создании [VaultCipher](../src/PasswordManager/Services/VaultCipher.cs)
   генерирует случайную соль. PBKDF2-HMAC-SHA256 выполняет 600 000 итераций
   и выводит из мастер-пароля ключ длиной 32 байта. В базе ключа и мастер-пароля нет.
2. При входе приложение повторяет вывод ключа с сохранённой солью. AES-256-GCM
   проверяет тег при расшифровке. В формате 1 дополнительные аутентифицируемые
   данные заданы строкой `PasswordManager.Vault.v1`. При ошибке проверки
   приложение оставляет экран входа.
3. Для каждой операции сохранения генерируется новый nonce. Репозиторий
   сравнивает значения полей исходной строки, включая ревизию, при обновлении.
   Если строка уже изменилась, EF Core сообщает о конфликте. Повторный вход
   загружает актуальные данные.
4. Первая запись производится во временную базу с последующим переименованием.
   Для последующих изменений используется один вызов `SaveChanges`. При смене
   мастер-пароля новая соль и шифртекст сохраняются вместе, затем сеанс меняет шифр.
5. Блокировка освобождает шифр и сбрасывает содержимое сеанса, ссылки на экраны
   и историю переходов. Временные буферы ключа и расшифрованного JSON обнуляются.
   Строки открытых записей в управляемой памяти могут оставаться до сборки мусора.

## 6. Генератор, буфер обмена и копии

[PasswordGenerator](../src/PasswordManager/Services/PasswordGenerator.cs) выбирает
символы через `RandomNumberGenerator.GetInt32`. Генерация повторяется до появления
символов из всех выбранных групп. Оценка в битах равна округлённому двоичному
логарифму количества допустимых строк. Она относится к результату генератора.

[ClipboardService](../src/PasswordManager/Services/ClipboardService.cs) запоминает
переданный объект и запускает таймер. Перед очисткой проверяются владелец и номер
изменения буфера. Если пользователь успел скопировать другой текст, он сохраняется.
Пока данные находятся в буфере, их могут прочитать другие программы.

[VaultBackup](../src/PasswordManager/Storage/VaultBackup.cs) записывает в JSON
`FormatVersion`, `Salt`, `Nonce`, `Tag` и `Ciphertext`. Двоичные поля представлены
в Base64. При импорте приложение проверяет размер до 64 МиБ, структуру, пароль
копии, уникальность идентификаторов и параметры. После подтверждения заменяет
все записи и настройки и шифрует их текущим ключом. На другом компьютере сначала
создайте хранилище с выбранным мастер-паролем, затем импортируйте копию.

## 7. Итог

Приложение реализует пять экранов и восемь функциональных требований раздела 4.1 ТЗ.
Для проверки доступны [сценарии приёмки](demo.md). В комплект для демонстрации
входят исходники, техническое задание, документация и автономная сборка Windows x64.
