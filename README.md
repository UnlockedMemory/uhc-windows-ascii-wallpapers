# UHC ASCII Wallpapers for Windows

Живые анимированные ASCII-обои прямо на рабочий стол **Windows 10 / 11** (встраиваются под иконки рабочего стола через `WorkerW`) с окном настроек, живыми превью всех **124 сцен**, автопаузой в играх и управлением из трея.

---

## Возможности

- **124 живых анимированных сцены**, включая:
  - **Эксклюзивные сцены:** *Neon Rain Megacity*, *Aurora Borealis Peaks*, *Hyperdrive Starfield*, *Quantum Rift*, *Bioluminescent Abyss*, *Solar Prominence*
  - **Космическая коллекция:** *Milky Way*, *Relativistic Quasar*, *Crab Pulsar*, *Pillars of Creation*, *Binary Black Holes*, *Supernova Shockwave*, *Dyson Sphere*, *Interstellar Wormhole*, *Colliding Galaxies*, *Great Comet*, *Ringed Exoplanet*, *Asteroid Belt 3D*, вся Солнечная система и др.
  - **Природа, море, киберпанк, минимализм и абстракция**
- **Настройки в реальном времени:**
  - Стиль символов: **ASCII**, **Braille**, **Blocks**, **Katakana**
  - Плотность сетки: **Fine**, **Normal**, **Chunky**
  - Скорость анимации (`0.25×` – `2.50×`), яркость (`20%` – `100%`), лимит FPS (`15 / 30 / 60`)
  - Избранное (`★`), поиск, категории и кнопка «Случайные»
- **Бережное отношение к ресурсам:**
  - Автоматическая пауза при запуске полноэкранных игр и видео
  - Сворачивается в системный трей, при выходе чисто восстанавливает стандартные обои Windows
  - Опциональный автозапуск с Windows

---

## Требования

- **Windows 10** или **Windows 11** (x64)
- **Microsoft Edge WebView2 Runtime** (обычно уже установлен в Windows)
- Для сборки из исходников: **[.NET 10 SDK](https://dotnet.microsoft.com/download)** (или .NET 8+)

---

## Сборка и запуск из исходников

```powershell
git clone https://github.com/UnlockedMemory/uhc-windows-ascii-wallpapers.git
cd uhc-windows-ascii-wallpapers
dotnet run -c Release
```

Собрать готовый `.exe` в папку `publish`:
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish
```
После сборки запустите `publish\UHC-ASCII-Wallpapers.exe`.

---

## Структура проекта

| Файл | Назначение |
|---|---|
| `Program.cs` | Точка входа, системный трей, единичный экземпляр, таймер автопаузы |
| `DesktopWorker.cs` | Win32 API (`WorkerW`), определение полноэкранных приложений, автозапуск в реестре |
| `WallpaperHostForm.cs` | Фоновое окно WebView2, встроенное за иконки рабочего стола |
| `SettingsForm.cs` | Окно настроек и галереи тем с тёмной рамкой Windows |
| `AppSettings.cs` | Сохранение настроек в `%APPDATA%\UHC-ASCII-Wallpapers\settings.json` |
| `wwwroot/wallpaper.html` | Полноэкранный GPU-рендерер Canvas2D |
| `wwwroot/settings.html` | Интерфейс настроек и живого предпросмотра тем |
| `wwwroot/wallpaper-scenes.js` | Процедурные рендереры всех 124 сцен |
| `wwwroot/themes.js` | Каталог тем, категорий и тегов поиска |

## Лицензия

MIT. См. [LICENSE](LICENSE).
