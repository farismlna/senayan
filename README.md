# Senayan (Setoran Nelayan)

**A cozy 2D fishing game where losing a fish is how you land a bigger one.**

Made in 48 hours for **Gamitech Game Jam 2026** (theme: **"Lose to Win"**).

[![Play on itch.io](https://img.shields.io/badge/Play%20in%20browser-itch.io-FA5C5C?logo=itchdotio&logoColor=white)](https://naikmear.itch.io/senayan)
![Unity](https://img.shields.io/badge/Unity-6.3%20(URP%202D)-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/Platform-WebGL-blue)
![Jam](https://img.shields.io/badge/Game%20Jam-48%20hours-orange)

![Title screen](Docs/images/title.png)

---

## About

Pak Asep, a small-time fisherman, owes money to the *Juragan* (boss). He has three days to pay it back from what he catches.
Every day lasts four minutes, from dawn until *magrib* (sunset). He casts, reels, fills his ice box, sells at the dock, buys better gear and decides how much to pay.

The game has two levels:

| Level | Zone | Debt to clear in 3 days |
|---|---|---|
| 1 | Pantai (shore) | Rp300.000 |
| 2 | Laut (open sea): bigger, pricier fish and a harder rhythm phase | Rp750.000 |

Money resets between levels. Upgrades and bait carry over.

### How it fits the theme: "Lose to Win"

The core mechanic is **Umpan Hidup** (live bait).
If a small fish escapes while you reel it in, you have not failed. The wounded fish stays on the hook as live bait, and on the next cast a fish **one tier bigger** comes to take it, faster than usual.
Losing on purpose becomes a strategy for catching more.

## Screenshots

| | |
|---|---|
| ![Casting with the depth gauge](Docs/images/casting.png) | ![The "Ikuti Ikan" reel minigame](Docs/images/reel-minigame.png) |
| Hold Space to set the cast depth. Deeper water means bigger fish. | **Ikuti Ikan** (follow the fish): keep the catch box on the fish while line tension builds. |
| ![Escaped fish turns into live bait](Docs/images/live-bait.png) | ![Dock shop](Docs/images/shop.png) |
| An escaped fish becomes **Umpan Hidup**, and the bobber turns yellow. | Sell your catch and upgrade your rod, hook, line and ice box at the dock. |
| ![Story cutscene](Docs/images/cutscene.png) | ![Sailing back to the dock](Docs/images/travel.png) |
| Story cutscenes written by the team. | Travelling between the sea and the dock costs time on the day clock. |

## Gameplay loop

1. **Pick bait** (none or red) and **hold Space** to cast. Release to drop the hook at the chosen depth; your rod limits how deep you can go.
2. **Watch the bobber.** When it dips, press Space in time to hook the fish.
3. **Reel it in** with the *Ikuti Ikan* minigame. Hold Space to raise the catch box and release to let it fall. If the fish stays outside the box too long, tension builds and the line snaps.
4. **Finish with a rhythm phase.** When the bar fills ("AMBIL!"), hit Space as notes reach the ring to land the fish.
5. **Pack the ice box.** Each fish takes up a shape on a grid. Rotate, rearrange or discard fish to make room.
6. **Sell and upgrade** at the dock. At *magrib*, pay the Juragan, and the next day begins.

## Controls

| Action | Input |
|---|---|
| Cast, hook, reel, rhythm | **Space** (hold or tap, depending on the phase) |
| Choose bait | **1** none, **2** red, or click the bait buttons |
| Ice box | **I** or the **Box Es** button. **Left-click** picks up or places a fish, **right-click** or **Q** rotates it, **Esc** closes the box |
| Pause | **Esc** |
| Menus, shop, deposit | Mouse |

## Features

- **Fishing pipeline built as a state machine:** cast, wait, bite, the *Ikuti Ikan* reel minigame, then the rhythm finish. Each step is its own component that talks to the others through C# events.
- **Live bait system.** An escaped fish adds a stacking buff that calls a higher-tier fish and speeds up the next bite.
- **Lempar Pas (perfect cast).** A hidden "busy spot" sits at some depth. Hitting it gives a guaranteed, faster bite, and the spot moves after every catch.
- **Grid ice box** in the style of an RPG inventory. Fish of different sizes can be rotated, auto-arranged or discarded, and there is a waiting slot for new catches.
- **Two-level economy:** day clock, sunset deposit screen with a debt ledger, shop upgrades, consumables, and win/lose conditions with a "retry today" option.
- **8 fish species across 2 zones, plus 3 kinds of junk.** Fish data lives in ScriptableObjects; weight sets the price and tier sets the difficulty.
- **Game feel with code-only animation.** DOTween drives the fisherman's poses and expressions, bobber bounce, splashes, catch pop-ups and a day/night sky tint, with no frame-by-frame sprites.
- **Full game flow:** title screen, story cutscenes, a guided tutorial on day 1, pause and settings, ending screens and credits.
- **WebGL-ready:** new Input System only, a small `.jslib` helper for canvas focus on itch.io, and Gzip with decompression fallback.

## Tech stack

- **Engine:** Unity 6.3 (6000.3.28f1), Universal Render Pipeline 2D
- **Language:** C#: about 60 runtime scripts (≈8,300 lines) plus editor tooling
- **Input:** Unity Input System package (no legacy `Input` API)
- **Tweening:** DOTween (free)
- **Target:** WebGL on itch.io (desktop browsers)

### Code architecture

The scripts follow a simple one-way dependency rule, kept in check by code review rather than assembly definitions:

```
Utils  ←  Core  ←  Gameplay  ←  UI
```

- **Utils:** helpers with no game logic (`MoneyFormat`, `WebFocus`).
- **Core:** global systems (`AudioManager`, `Wallet`).
- **Gameplay:** the mechanics, grouped by feature (`Fishing/`, `Economy/`, `Day/`).
- **UI:** reads gameplay state and listens to `System.Action` events. It never runs game logic itself.
- **Editor:** setup scripts that build and wire parts of the main scene from code, so a two-person team could rebuild UI quickly during the jam.

## Project structure

```
Assets/_Project/
├─ Art/         Characters, Environment, UI, VFX (hand-drawn PNGs by the team artist)
├─ Audio/       Music and SFX (third-party, credited)
├─ Data/        ScriptableObject assets (fish data)
├─ Fonts/
├─ Prefabs/
├─ Scenes/      Main.unity
└─ Scripts/
   ├─ Core/
   ├─ Gameplay/ Day/, Economy/, Fishing/
   ├─ UI/
   ├─ Utils/
   └─ Editor/
Docs/           Game design document, credits, UI notes, jam rules
```

## Running the project

1. Install **Unity 6000.3.28f1** (Unity 6.3) through Unity Hub.
2. Clone the repository and open the folder in Unity Hub.
3. Open `Assets/_Project/Scenes/Main.unity` and press **Play**.

To make a WebGL build, use the build profile **"Web - itch.io - Desktop - Release"** in *File → Build Profiles*.

## Team

| Role | Member |
|---|---|
| Programmer, Game Designer & UI/UX | Faris Maulana Al Ba I |
| Game Designer & UI/UX, Audio & Production | Naufal Aqil Nasrullah |
| 2D Artist | Bekhyun Aditya |

## Credits

All art, story and in-game text were made by the team.
Following the jam rules, **no generative AI was used for art, audio, story or dialogue.**

Third-party assets (non-AI, CC0 / CC BY / royalty-free):

- **Fonts:** Silkscreen and Pixelify Sans (SIL OFL 1.1)
- **Library:** DOTween by Demigiant
- **Music and SFX:** Cynicmusic, Alexandr Zhelanov, MusicLFiles, jedimeisterx, lolurio, Snabisch, qubodup, Fupi, Oiboo and others from OpenGameArt, itch.io and Wikimedia Commons

The full list with links and licences is in [`Docs/CREDITS.md`](Docs/CREDITS.md).

## License

No license has been chosen for the team's code and art yet, so all rights are reserved by the authors. Third-party assets remain under their own licences, listed in [`Docs/CREDITS.md`](Docs/CREDITS.md).
