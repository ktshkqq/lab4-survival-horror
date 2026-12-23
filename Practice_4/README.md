# Лабораторная работа 4. Прототип 3D Survival Horror

## О проекте

Это хоррор игра от первого лица. Сделана в Godot 4 на C#.
Игрок ходит по квартире, ищет записки, читает книги, ломает мебель
и прячется от Призрака. Чтобы выиграть, нужно собрать все 8 записок.
Если Призрак коснётся игрока, игра проиграна.

## Как запустить

1. Нужен Godot 4 с поддержкой C# (версия .NET).
2. Открыть проект: в Godot нажать «Импорт» и выбрать файл `project.godot`.
3. Нажать на молоток (Build) справа вверху, чтобы собрать C# код.
4. Нажать F5. Главная сцена: `scenes/scene.tscn`.

## Управление

| Что делать | Клавиша |
|---|---|
| Ходить | `W` `A` `S` `D` |
| Смотреть | мышь |
| Взаимодействие (читать, подобрать, открыть) | `E` |
| Ударить предмет или Призрака (ближний бой) | ЛКМ |
| Выстрелить из пистолета | ПКМ (действие `shoot`) |
| Выйти из игры | `Esc` (действие `quit`) |

Кнопки можно поменять в Project Settings → Input Map.

## Что есть в игре

1. **Записки.** На уровне 8 записок, у каждой свой текст. Нажимаешь `E`, читаешь,
   нажимаешь `E` ещё раз, записка исчезает и считается собранной. Счётчик
   (например, `3/8`) виден слева вверху. Когда собраны все 8, показывается экран «ПОБЕДА!».
2. **Книги.** 3 книги с разными текстами. Их можно только читать, подобрать нельзя.
3. **Мебель.** 5 предметов мебели. Их можно ломать ударами (ЛКМ). Когда здоровье
   заканчивается, предмет разрушается.
4. **Ключи и запертые объекты** (новый интерфейс `ILockable`). Есть запертая дверь
   и запертый дневник. Без ключа они не открываются. У каждого свой ключ.
5. **Призрак.** Враг, который ходит сквозь стены и виден даже через стены.
   Убить его нельзя, удар только замедляет его на 3 секунды.
6. **Пистолет** (дополнительное задание). Стреляет по ПКМ, у него есть патроны,
   их количество написано на экране. Патроны можно подбирать на уровне.

## Структура проекта

```
res://
├── components/        скрипты-компоненты (каждый делает одно дело)
│   ├── MoveComponent.cs
│   ├── VisibilityComponent.cs
│   ├── InventoryComponent.cs
│   └── PistolComponent.cs
├── interfaces/        интерфейсы
│   ├── IInteractable.cs
│   ├── IReadable.cs
│   ├── ICollectible.cs
│   ├── IDamageable.cs
│   └── ILockable.cs        (новый)
├── objects/           скрипты предметов, игрока и врага
│   ├── Player.cs
│   ├── GameManager.cs
│   ├── GhostEnemy.cs
│   ├── Note.cs
│   ├── Book.cs
│   ├── Chair.cs            (мебель)
│   ├── Door.cs             (обычная дверь)
│   ├── LockedDoor.cs       (запертая дверь)
│   ├── LockedDiary.cs      (запертый дневник)
│   ├── KeyItem.cs          (ключ)
│   ├── AmmoPickup.cs       (патроны)
│   └── GetParentOfType.cs  (вспомогательные методы для узлов)
├── resources/         модели, звуки и текстуры
│   ├── apartment_baked, audio, book, door_with_frame, note, old_shelves
├── scenes/            сцены (.tscn)
├── icon.svg
└── README.md
```

## Структура сцен

### scene.tscn (главная сцена)

На корневом узле висит скрипт `GameManager`.

```
Node3D (GameManager)
├── CharacterBody3D          игрок (player.tscn)
├── Apartment
│   ├── Sketchfab_Scene      модель квартиры
│   ├── Sketchfab_Scene2     вторая часть квартиры
│   └── Doors                LockedDoor и две обычные двери
├── Objects
│   ├── Furnitures           5 предметов мебели
│   ├── Notes                8 записок
│   ├── Books                3 книги и запертый дневник
│   ├── Key                  2 ключа (от двери и от дневника)
│   └── Ammo                 3 коробки с патронами
├── PatrolPoints             5 маркеров Marker3D для Призрака
└── GhostEnemy               Призрак (GhostEnemy.tscn)
```

### player.tscn (игрок)

```
CharacterBody3D (Player.cs, группа Player)
├── MeshInstance3D
├── CollisionShape3D
├── Camera3D
│   ├── RayCast3D            луч для взаимодействия (длина 3)
│   ├── ShootRay             луч выстрела (длина 50)
│   └── PistolMesh           модель пистолета
├── CanvasLayer              надписи на экране
│   ├── LabelNotes           слово «Notes:»
│   ├── LabelItemsNumber     счётчик записок
│   ├── CameraLabel          подсказка по центру экрана
│   └── LabelAmmo            количество патронов
├── InventoryComponent       хранит ключи
└── PistolComponent          пистолет
```

### GhostEnemy.tscn (Призрак)

```
CharacterBody3D (GhostEnemy.cs)     слой 3, маска 0 (проходит сквозь стены)
├── CollisionShape3D
├── Mesh                            материал без depth test (виден сквозь стены)
├── MoveComponent                   ходит к цели
├── VisibilityComponent (Area3D)    зона зрения, радиус 10
│   └── CollisionShape3D
└── ContactArea (Area3D)            касание игрока = поражение
	└── CollisionShape3D
```

### Сцены предметов

| Сцена | Корневой узел | Скрипт | Что умеет |
|---|---|---|---|
| Note.tscn | Area3D | Note | читается и подбирается |
| Book.tscn | Area3D | Book | только читается |
| Furniture.tscn | StaticBody3D | Chair | ломается от ударов |
| Door.tscn | Node3D | Door | открывается, ломается |
| LockedDoor.tscn | Node3D | LockedDoor | заперта, открывается ключом |
| LockedDiary.tscn | Area3D | LockedDiary | заперт, читается после ключа |
| KeyItem.tscn | Area3D | KeyItem | только подбирается |
| AmmoPickup.tscn | Area3D | AmmoPickup | только подбирается |

Сцены `Ghost.tscn` и `pistol.tscn` это просто 3D модели, в игре они напрямую не используются.

## UML диаграммы

### 1. Интерфейсы и кто их реализует

Все интерфейсы наследуются от `IInteractable`. Пунктирная стрелка значит «реализует».

```mermaid
classDiagram
	class IInteractable {
		<<interface>>
		+string ItemName
		+Interact()
	}
	class IReadable {
		<<interface>>
		+Open()
		+Close()
	}
	class ICollectible {
		<<interface>>
		+OnCollect(Node collector)
	}
	class IDamageable {
		<<interface>>
		+ReceiveDamage(float damage)
		+Die()
	}
	class ILockable {
		<<interface>>
		+bool IsLocked
		+string RequiredKeyId
		+TryUnlock(string keyId) bool
	}

	IInteractable <|-- IReadable
	IInteractable <|-- ICollectible
	IInteractable <|-- IDamageable
	IInteractable <|-- ILockable

	IReadable <|.. Note
	ICollectible <|.. Note
	IReadable <|.. Book
	IReadable <|.. LockedDiary
	ILockable <|.. LockedDiary
	ILockable <|.. LockedDoor
	ICollectible <|.. KeyItem
	ICollectible <|.. AmmoPickup
	IDamageable <|.. Chair
	IDamageable <|.. Door
	IDamageable <|.. GhostEnemy
```

Новый интерфейс `ILockable` реализуют два класса: `LockedDoor` (дверь) и
`LockedDiary` (дневник). Они ведут себя по-разному: дверь открывается и закрывается,
а дневник показывает текст. Дневник реализует ещё и `IReadable`.

### 2. От каких классов Godot наследуются мои классы

```mermaid
classDiagram
	Area3D <|-- Note
	Area3D <|-- Book
	Area3D <|-- LockedDiary
	Area3D <|-- KeyItem
	Area3D <|-- AmmoPickup
	Area3D <|-- VisibilityComponent
	StaticBody3D <|-- Chair
	Node3D <|-- Door
	Node3D <|-- LockedDoor
	CharacterBody3D <|-- Player
	CharacterBody3D <|-- GhostEnemy
	Node <|-- MoveComponent
	Node <|-- InventoryComponent
	Node <|-- PistolComponent
	Node <|-- GameManager
```

### 3. Игрок, Призрак и компоненты

```mermaid
classDiagram
	class Player {
		+bool IsControlBlocked
		-Interact через луч
		-Attack по ЛКМ
	}
	class InventoryComponent {
		+AddItem(string id)
		+HasItem(string id) bool
	}
	class PistolComponent {
		+int Ammo
		+AddAmmo(int amount)
		-TryShoot()
	}
	class GhostEnemy {
		+GhostState State
		+SetAlwaysVisible()
		+SetHidden()
		+ReceiveDamage(float damage)
	}
	class MoveComponent {
		+SetTarget(Node3D target)
		+float SpeedMultiplier
	}
	class VisibilityComponent {
		+List VisibleTargets
		+string[] TargetGroups
	}
	class GameManager {
		+int NotesCollected
		+AddNote()
		+Win()
		+Lose()
		+ShowMessage(string text)
	}

	Player *-- InventoryComponent
	Player *-- PistolComponent
	GhostEnemy *-- MoveComponent
	GhostEnemy *-- VisibilityComponent
	Player ..> GameManager : счётчик записок
	GhostEnemy ..> GameManager : Lose()
```

### 4. Состояния Призрака

```mermaid
stateDiagram-v2
	[*] --> Wander
	Wander --> ChasePlayer: видит игрока
	Wander --> AttackObject: видит предмет
	ChasePlayer --> Wander: потерял игрока
	ChasePlayer --> AttackObject: потерял игрока, но видит предмет
	AttackObject --> ChasePlayer: увидел игрока
	AttackObject --> Wander: предмет разрушен или не виден
```

## Как работают главные части

### Интерфейсы и игрок

Игрок смотрит лучом из камеры. Если луч попал в предмет, игрок получает его
как `IInteractable` и показывает название по центру экрана. По `E` вызывается
`Interact()`. Игрок не знает, какой именно это предмет. Он только проверяет, какие
интерфейсы у предмета есть:

- есть `ILockable` и предмет заперт: пробуем отпереть ключом из инвентаря;
- есть `IReadable`: блокируем игрока на время чтения;
- есть `ICollectible`: вызываем `OnCollect`, предмет сам решает, что делать
  (записка идёт в счётчик, ключ в инвентарь, патроны в пистолет);
- есть `IDamageable`: по ЛКМ вызываем `ReceiveDamage`.

### Запертые объекты

У каждого запертого объекта есть `RequiredKeyId`, а у ключа `KeyId`. Они должны
совпадать. Ключ от двери `door_key`, ключ от дневника `diary_key`. Если ключа нет,
появляется сообщение «Заперто. Нужен ключ.». Если ключ есть, объект отпирается
(«Отперто!»), и потом его можно открывать без повторной проверки ключа.

### Призрак

Призрак сам ничего не ищет и не ходит. Он использует два компонента:

- **VisibilityComponent**: зона вокруг Призрака (радиус 10). Для каждого игрока или предмета
  в зоне создаётся свой `RayCast3D`. Каждый кадр луч направляется на цель. Если по пути
  стена, цель считается невидимой. Так Призрак не видит игрока через стену, хотя сам
  проходит сквозь стены.
- **MoveComponent**: ведёт Призрака к цели.

Что делает Призрак:

1. Видит игрока: бежит за ним. Если коснулся, игрок проиграл.
2. Игрока не видит, но видит предмет, который можно разрушить: идёт к нему и бьёт
   его через `ReceiveDamage` (так же, как бьёт игрок).
3. Никого не видит: стоит секунду-другую и идёт к случайному маркеру из `PatrolPoints`.

Удар по Призраку (ЛКМ или пистолет) не убивает его, а замедляет на 3 секунды до 30%
скорости. Пока он замедлен, он становится голубым.

У Призрака пустая маска коллизий (`collision_mask = 0`), поэтому стены его не
останавливают. У материала включён `no_depth_test`, поэтому его видно сквозь стены.
Для управления видимостью есть методы `SetAlwaysVisible()` и `SetHidden()`.

### Пистолет (доп. задание)

Выстрел идёт по отдельной кнопке и отдельным лучом, он длиннее луча взаимодействия.
Первый предмет на пути луча получает урон через `IDamageable`. Патроны на экране
пишутся как `Патроны 6/12`. На 0 патронов появляется сообщение «Нет патронов!».
Патроны можно подбирать (`AmmoPickup`). При выстреле рисуется жёлтая линия от пистолета
до места попадания, чтобы было видно, куда летит пуля.

## Что я взяла из Лабораторной 3 и что поменяла

- **MoveComponent**: добавила множитель скорости `SpeedMultiplier` (для замедления)
  и настройку «стоять на месте, если нет цели». Расстояние до цели теперь считается
  по полу (без высоты).
- **VisibilityComponent**: раньше искал врагов по группам. Теперь для каждой цели делает
  луч и проверяет, нет ли стены. Ещё он умеет находить предметы с `IDamageable`.

## Как проверить каждую механику

| Что проверить | Как |
|---|---|
| Записки и победа | Собрать все 8 записок. Счётчик дойдёт до `8/8`, появится «ПОБЕДА!» |
| Книги | Подойти к книге и нажать `E`. Текст читается, подобрать нельзя |
| Мебель | Ударить мебель несколько раз (ЛКМ). Она разрушится |
| Ключ и дверь | Подойти к запертой двери без ключа: «Заперто». Взять ключ от двери, снова `E`: «Отперто!». Дальше дверь открывается и закрывается |
| Ключ и дневник | То же самое с дневником и ключом от дневника. После отпирания дневник читается |
| Призрак идёт сквозь стены | Смотреть, как он ходит между маркерами через стены |
| Призрак виден сквозь стены | Встать так, чтобы между вами была стена: Призрак всё равно виден |
| Преследование | Выйти в открытую комнату, чтобы Призрак вас увидел. Он побежит к вам |
| Потеря цели | Спрятаться за стену. Призрак остановится и потом пойдёт к маркеру |
| Атака предмета | Встать за стеной так, чтобы Призрак не видел вас, но видел мебель. Он будет её бить |
| Замедление | Ударить Призрака (ЛКМ) или выстрелить. Он станет голубым и замедлится |
| Поражение | Дать Призраку коснуться себя: «ПОРАЖЕНИЕ» |
| Пистолет | Нажать ПКМ. Патроны уменьшаются. На нуле выстрела нет. Подобрать патроны, и счётчик вырастет |

## Что важно знать

- Вместо `Marker2D` из задания я использовала `Marker3D`. `Marker2D` это узел для 2D, в 3D
  сцене он не работает как точка в пространстве.
- Из двух новых интерфейсов на выбор я взяла `ILockable`.
- Игровые тексты на экране на русском.

## Автор

Осокина Екатерина Алексеевна 562035
