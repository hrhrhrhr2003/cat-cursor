# Cat Cursor

Your mouse pointer, replaced by a little cat that runs after your mouse. Or a fox. Or a bunny.

![Characters running and talking](docs/demo.gif)

**[Download for Mac](https://github.com/brocketdesign/cat-cursor/releases/latest/download/Cat-Cursor.zip)** · macOS 13 or later, Apple Silicon and Intel

**[Download for Windows](https://github.com/brocketdesign/cat-cursor/releases/latest/download/Cat-Cursor-Windows.zip)** · Windows 10 or 11, new and a little less tested

[Watch the video](https://github.com/brocketdesign/cat-cursor/releases/latest/download/cat-cursor-square.mp4)

## Install on a Mac

1. Download and open the zip, then drag **Cat Cursor** to your Applications folder.
2. Open it. macOS blocks it the first time, because the app isn't registered with Apple (that needs a paid developer account).
3. Go to **System Settings > Privacy & Security**, scroll down and click **Open Anyway**. You only do this once.

## Install on Windows

1. Download the zip, right-click it and choose **Extract All**.
2. Open **Cat Cursor.exe**. Windows shows a blue warning, because the app isn't signed (that needs a paid certificate). Click **More info > Run anyway**.

There is nothing else to install. The cat's icon sits next to the clock, and Control-Alt-Shift-C turns it on or off. To remove the app, quit it from that icon and delete the file.

## Turning it off

The app asks for no permissions and never goes online. On a Mac, to turn the cat off, press Control-Option-Command-C or use its menu bar icon. Quitting brings your normal arrow back.

## What it does

![Every reaction](docs/reactions.png)

Clicks, scrolling, purring and dizzy falls have soft sound effects, and each animal has its own voice. Turn them all on or off in the app's icon menu, or open the **Sounds** tab to set the volume and mute clicks, the scroll wheel, purring, falls or the voice on their own.

It also has a ball of yarn you can throw around the screen (in the same menu).

## 12 characters

![The built-in characters](docs/characters.png)

## 6 superheroes (Mac only for now)

![Voltpaw, Emberfox, Frostbun, Bouldor, Duskclaw and Novahound](docs/heroes.png)

Move fast or click to see their powers: lightning, fire, ice, earthquakes, shadow smoke and stars. They're at the end of the **Styles** row. You can also give a cape, a hero suit or a power to your own characters.

[Watch them in action](https://www.youtube.com/shorts/15-0VEQwVsY)

## Make your own

Change the colours, pattern, eyes, ears, tail and accessories, use any emoji or your own picture, or press **Surprise me**. The app's icons change to match.

![The customize window](docs/make-your-own.png)

## Build it yourself

`./build.sh` builds the app, zips it and installs it in `~/Applications`. It needs Xcode's command line tools and nothing else. The Mac app runs on macOS 13 (Ventura) and later.

| File | What's in it |
|---|---|
| `Pose.swift` | The moves |
| `Rig.swift` | The bones |
| `Renderer.swift` | The GPU drawing |
| `Follower.swift` | Reactions to the mouse |
| `Style.swift` | The built-in characters |
| `Powers.swift` | The superheroes' powers |

The Windows version is in `windows/` (C#, no extra packages). `dotnet build windows` makes it on a Windows PC, and GitHub builds and tests every change on Mac and Windows.

On a Mac, your own styles are saved in `~/Library/Application Support/Cat Cursor/styles.json`. `CATCURSOR_DIR=$(mktemp -d) "build/Cat Cursor.app/Contents/MacOS/CatCursor" --logictest` runs the checks without moving your pointer. `promo/` draws the video and pictures, and `promo/sound.py` makes every sound and the music.

Inspired by the "Cat cursor" concept by [bitan paul (@bitan_builds)](https://x.com/bitan_builds/status/2136065279038029899). All code and drawings here were made from scratch.
