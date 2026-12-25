<h1 align="center">Crosshair +</h1>
<p align="center">A crosshair, screen colours, zoom and FPS tools for Windows games, in one app.<br>In English and Arabic.</p>
<p align="center"><a href="https://github.com/BAVLYOSAM/crosshair-plus/releases/latest/download/Crosshair-Plus.exe"><b>⬇ Download Crosshair-Plus.exe</b></a> (Windows, 67 MB) · <a href="#بالعربي">بالعربي</a></p>

![Home](docs/home.png)

## Start

1. [Download Crosshair-Plus.exe](https://github.com/BAVLYOSAM/crosshair-plus/releases/latest/download/Crosshair-Plus.exe) and open it. There is nothing to install.
2. Windows may say "Windows protected your PC", because the app is not signed. Press **More info**, then **Run anyway**.
3. Set your game to **Borderless** or **Windowed Fullscreen**. The crosshair and zoom do not show in Exclusive Fullscreen.

`F2` opens the app over the game, and `Ctrl+Alt+C` shows or hides the crosshair. You can change both in Settings.

## What it does

- **Crosshair:** a ready library, an editor, your own picture, and a different one for each weapon or game.
- **Colours:** ready looks, sliders and curves, with before and after on a picture. They turn on with your game and go away when you leave it.
- **Zoom and Dark Boost:** a lens with its own keys, and a key that brightens dark places.
- **FPS:** one-click Windows and driver settings, Potato graphics, a counter, an FPS limit, a before/after test, resolution, cleaning and startup apps.
- **Ping:** shows if the delay comes from your home or from outside.

| Colours | FPS | Potato |
|---|---|---|
| ![Colours](docs/colours.png) | ![FPS](docs/fps.png) | ![Potato](docs/potato.png) |

## Good to know

- **Check your game's rules first.** The app does not read or change the game while it runs, but zoom, Dark Boost and Potato may be banned in some competitive games. You use it at your own risk.
- Potato, the FPS limit and lower latency need an NVIDIA card. The counter and the FPS test need RivaTuner, which comes with MSI Afterburner.
- Before you delete the app, press **Undo everything** on the FPS page, or the settings you changed will stay. Cleaned files do not come back.
- It needs 64-bit Windows 10 or 11. It has been tested on Windows 11 only.

## Build it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run --project src
```

To release a new version, push a tag such as `v1.0.1`. GitHub builds the app and adds it to [Releases](https://github.com/BAVLYOSAM/crosshair-plus/releases).

The example pictures inside the app are game screenshots and belong to their owners.

---

<div dir="rtl">

## بالعربي

**[⬇ نزّل البرنامج من هنا](https://github.com/BAVLYOSAM/crosshair-plus/releases/latest/download/Crosshair-Plus.exe)**

1. نزّل الملف وافتحه على طول، من غير تسطيب.
2. لو ويندوز قالك "Windows protected your PC" دوس **More info** وبعدها **Run anyway**. ده لأن البرنامج مش متوقّع بشهادة مدفوعة.
3. خلّي اللعبة **Borderless** أو **Windowed Fullscreen**، لأن الكروس هير مش بيبان في Exclusive Fullscreen.

عشان تخلّيه عربي دوس **العربية** تحت على الشمال. زرار `F2` بيفتح البرنامج فوق اللعبة، و`Ctrl+Alt+C` بيظهر الكروس هير ويخفيه.

**اقرا قوانين لعبتك الأول:** الزووم وDark Boost وPotato ممكن يكونوا ممنوعين في بعض الألعاب التنافسية، والاستخدام على مسؤوليتك.

قبل ما تمسح البرنامج دوس **رجّع كل حاجة** في صفحة الفريمات.

</div>
