# TactFeedback

[English](README_EN.md)

Unity-система тактильной обратной связи для XR-перчатки с вибромоторами.

При касании виртуального объекта система определяет тип контакта (касание, скольжение, захват, щипок), считывает свойства материала объекта (жёсткость, текстура) и отправляет модулированную команду вибрации на перчатку по Bluetooth.

## Требования

- Unity 6 (6000.3.x)
- [XR Hands](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.7/manual/index.html) 1.7.3
- [XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html) 3.3.1
- [OpenXR Plugin](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/index.html) 1.16.1
- Android-устройство (Meta Quest или совместимое)

## Установка

### Через UPM (рекомендуется)

Window → Package Manager → + → Add package from git URL:

```
https://github.com/твой-ник/TactFeedback.git
```

### Вручную

Скопируй содержимое репозитория в `Assets/Runtime/TactFeedback/` своего проекта.

## Настройка сцены

**GameObject руки:**
- `HandPhysicsController` — укажи сторону (Left/Right), назначь `PhysicsMaterial` для капсул костей

**Анализатор (можно на том же объекте):**
- `ContactAnalyzer` — назначь `HandPhysicsController`

**Пайплайн:**
- `HapticPipelineConnector` — назначь оба `ContactAnalyzer` (левый/правый), `HapticPatternLibrary`, `BLECommandTransport`, опционально `GloveActuatorMap`
- `BLECommandTransport` — заполни `ServiceUUID` и `CharacteristicUUID` под прошивку перчатки
- `HapticPatternLibrary` — назначь ассеты `HapticPattern`

**На каждом интерактивном объекте:**
- `TactileObjectProperties` — настрой жёсткость, текстуру, вес, тип
- (опц.) `TactilePhysicsSync` — автоматически устанавливает `Rigidbody.mass` из веса
- (опц.) `ResetOnFall` — возвращает объект на место если упал из зоны игры

## Ассеты

Создай паттерны вибрации: **Assets → Create → TactFeedback → HapticPattern**  
Создай карту актуаторов: **Assets → Create → TactFeedback → GloveActuatorMap**

### Поля HapticPattern

| Поле | Описание |
|---|---|
| `triggerType` | Какой тип взаимодействия запускает паттерн |
| `duration` | Общая длительность воспроизведения в секундах |
| `loop` | Повторять до появления нового события |
| `frames` | Массив фреймов вибрации, воспроизводятся по порядку |

### Поля PatternFrame

| Поле | Описание |
|---|---|
| `actuatorMask` | Битовая маска активных актуаторов |
| `intensity` | Базовая интенсивность 0–255 (масштабируется по жёсткости объекта) |
| `frequency` | Базовая частота в Гц (масштабируется по текстуре объекта) |
| `frameDuration` | Длительность фрейма в миллисекундах |

## Типы взаимодействий

| Тип | Когда |
|---|---|
| `Touch` | Палец активно давит на поверхность |
| `Slide` | Палец движется вдоль поверхности |
| `Hold` | Рука покоится в контакте без движения |
| `Pinch` | Большой и указательный пальцы касаются одного объекта |
| `Grasp` | Полный захват (4+ контактных зоны) |
| `Release` | Контакт завершён |

## BLE

`BLECommandTransport` ожидает нативный Java-класс `com.tactfeedback.ble.BLEManager` на устройстве. Без него система полностью работает в редакторе — команды выводятся в Console вместо отправки по BLE. Плагин не включён в репозиторий, так как целевое железо находится в разработке.

Формат пакета: 7 байт `[CMD(1), ActuatorMask(1), Intensity(1), FreqLo(1), FreqHi(1), DurLo(1), DurHi(1)]`

## Отладка

Добавь `HandDebugUI` на Canvas и назначь `ContactAnalyzer`. Показывает активные зоны, тип взаимодействия, силу и свойства материала.

Включи `debugMode` на `HandPhysicsController` чтобы скрыть визуализатор руки и показать физические капсулы.

## Лицензия

MIT
