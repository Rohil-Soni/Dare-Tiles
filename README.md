<div align="center">

# 🎃 Dare Tiles

**A Halloween AR party game for Android.**
Point your phone at a poster and a random dare appears on it in augmented reality.

[![Download APK](https://img.shields.io/badge/Download-APK%20for%20Android-FF7A1A?style=for-the-badge&logo=android&logoColor=white)](https://github.com/Rohil-Soni/Dare-Tiles/releases/latest/download/DareTiles.apk)

![Unity](https://img.shields.io/badge/Unity-6000.3.23f1-black?logo=unity)
![Vuforia](https://img.shields.io/badge/Vuforia_Engine-11.4.4-1f6feb)
![Android](https://img.shields.io/badge/Android-13%2B-3DDC84?logo=android&logoColor=white)
![Levels](https://img.shields.io/badge/Dares-100-FF4040)

<img src="docs/screenshots/start.jpg" width="200"> <img src="docs/screenshots/how-to-play.jpg" width="200"> <img src="docs/screenshots/levels.jpg" width="200"> <img src="docs/screenshots/end.jpg" width="200">

</div>

---

## Contents

- [Download and install](#-download-and-install)
- [How to play](#-how-to-play)
- [The levels](#-the-levels)
- [Printing the posters](#-printing-the-posters)
- [Troubleshooting](#-troubleshooting)
- [Building from source](#-building-from-source)
- [Project structure](#-project-structure)
- [How the AR works](#-how-the-ar-works)
- [iPhone](#-iphone)
- [Credits](#-credits)

---

## 📲 Download and install

> **[⬇️ Download DareTiles.apk](https://github.com/Rohil-Soni/Dare-Tiles/releases/latest/download/DareTiles.apk)** (about 270 MB, Android 13 or newer)

1. Open the link above on your Android phone, or download it on a computer and copy it to the phone.
2. Tap the downloaded **DareTiles.apk**.
3. If Android asks, allow **Install unknown apps** for your browser or file manager.
4. Tap **Install**, then **Open**.
5. Allow **camera access** when asked. The camera is what scans the posters.

> If an older version of Dare Tiles is installed, uninstall it first.

All releases are listed on the [Releases page](https://github.com/Rohil-Soni/Dare-Tiles/releases).

---

## 🎮 How to play

| Step | What happens |
|---|---|
| **1. Pick a level** | Five levels with 20 dares each. They get harder as you go. |
| **2. Scan a poster** | Point the camera at one of the 18 Dare Tile posters. A random dare from that level appears on top of it. |
| **3. Start the timer** | The dare's text and a **START TIMER** button slide up. Perform the dare before the time runs out. The phone vibrates at zero. |
| **4. Next dare** | Tap **NEXT DARE** to reshuffle, or scan a different poster. Every poster shows a different dare. |

<div align="center">
<img src="docs/screenshots/level-ar.jpg" width="220">
<br><sub>The level screen: scan frame, level info and the dare panel.</sub>
</div>

**Tips for good scanning**
- Get the **whole poster** in view, about **20–50 cm** away.
- Use good, even light and avoid glare on glossy paper.
- Hold the phone steady for a second.

---

## 🏆 The levels

| Level | Name | Difficulty | Time per dare | Example dare |
|:---:|---|:---:|:---:|---|
| 1 | Icebreaker | ⭐ | 15–30 sec | *Introduce yourself like you're a Bollywood superstar.* |
| 2 | Funny & Entertaining | ⭐⭐ | 30–45 sec | *Propose marriage to a chair in the most dramatic way possible.* |
| 3 | Confidence & Social | ⭐⭐⭐ | 45–60 sec | *Give a TED Talk about why sleeping during lectures should be considered a talent.* |
| 4 | Performance & Creativity | ⭐⭐⭐⭐ | 60–90 sec | *Give a convincing sales pitch for a pen that doesn't write.* |
| 5 | Ultimate Challenge | ⭐⭐⭐⭐⭐ | 90–120 sec | *Create a movie trailer for an imaginary film titled "The Last Attendance."* |

All 100 dares are in [`Assets/Scripts/DareData.cs`](Assets/Scripts/DareData.cs). Each one also has its own Halloween dare card image in [`Assets/Resources/DARES/`](Assets/Resources/DARES).

Screen flow: **START → HOW TO PLAY → LEVELS → LEVEL 1–5 → END**

---

## 🖼️ Printing the posters

The game recognises these **18 posters** (numbered 1–20; there's no 5 or 19):

<div align="center">
<img src="docs/screenshots/posters.jpg" width="760">
</div>

The full-size images are in [`Assets/Editor/Vuforia/ImageTargetTextures/Dare_Tiles/`](Assets/Editor/Vuforia/ImageTargetTextures/Dare_Tiles).

- Print each one at **A5 or bigger** on **matte paper**.
- Don't crop or change them; the app recognises the exact images.
- For a quick test, show a poster on a laptop or second phone screen.

When a poster is scanned, the app lays one of that level's dare cards over it:

<div align="center">
<img src="docs/screenshots/dares-on-posters.jpg" width="620">
<br><sub>Level 1 dare cards placed on all 18 poster targets.</sub>
</div>

---

## 🛠️ Troubleshooting

| Problem | Fix |
|---|---|
| **App won't install** | The phone needs **Android 13 or newer**. Uninstall any older Dare Tiles first. |
| **Black screen or no camera** | Allow camera access: Settings → Apps → Dare Tiles → Permissions → Camera. |
| **Camera works but nothing appears on the poster** | Show the whole poster, flat, in good light, 20–50 cm away. Make sure it's one of the 18 posters above. |
| **Can't tap a level** | Update to the latest APK from the [Releases page](https://github.com/Rohil-Soni/Dare-Tiles/releases). |

The level screen has a small status line at the bottom that shows what the AR engine sees:

```
Init: NONE · Vuforia running · targets 18 · loaded 18 · tracking 1
Info: Tile_7: TRACKED/NORMAL · last seen: Tile_7 TRACKED
```

- **`Init` isn't `NONE`:** there's a license or camera problem.
- **`tracking 0` while pointing at a poster:** the poster isn't being recognised. Check the light, the distance and that it's the right image.

---

## 🧑‍💻 Building from source

### Requirements

- **Unity 6000.3.23f1** with **Android Build Support** (OpenJDK, Android SDK and NDK)
- **Vuforia Engine 11.4.4**
- A free **Vuforia license key** from the [Vuforia License Manager](https://developer.vuforia.com/license-manager)

### Setup

1. **Clone the repo**
   ```bash
   git clone https://github.com/Rohil-Soni/Dare-Tiles.git
   ```
2. **Open it in Unity Hub** with Unity 6000.3.23f1. Unity will complain that Vuforia is missing; that's expected.
3. **Add Vuforia.** The Vuforia package is 132 MB, over GitHub's file limit, so it isn't in the repo.
   - Download `add-vuforia-package-11-4-4.unitypackage` from [developer.vuforia.com/downloads/sdk](https://developer.vuforia.com/downloads/sdk).
   - In Unity: **Assets → Import Package → Custom Package**, pick it, and click **Import**. Click **Update** if asked.
4. **Add your license key.** Open any LEVEL scene, select **ARCamera**, click **Open Vuforia Engine configuration**, and paste your key into **App License Key**. The key isn't committed to this repo.
5. **Switch to Android:** **File → Build Profiles → Android → Switch Platform**.

### Build

| Menu | What it does |
|---|---|
| **DareTiles → 2. Build Android APK** | Builds `Builds/DareTiles.apk` |
| **DareTiles → 1. Build Scenes + Settings** | Regenerates every scene and the player settings. ⚠️ Overwrites manual scene edits. |
| **DareTiles → Add Dare Cards To Image Targets** | Puts a dare card on every poster target in LEVEL 1–5 |
| **DareTiles → 3. Export iOS Xcode Project** | Exports for iPhone (see [iPhone](#-iphone)) |

> Vuforia doesn't run in Play mode in the Linux editor, so test on a phone.

### Publishing a new release

1. Build the APK and rename it to **`DareTiles.apk`**. The download button above links to that exact file name.
2. On GitHub, go to **Releases → Draft a new release**, create a tag such as `v1.1`, and attach `DareTiles.apk`.
3. Publish. The **Download APK** button now points to the new version.

---

## 📁 Project structure

```
Assets/
├── Scenes/                 START, INST, LEVELS, LEVEL 1–5, END
├── Scripts/
│   ├── DareTileSpawner.cs  Puts the level's shuffled dares on the posters while they're tracked
│   ├── LevelHUD.cs         Dare panel, START TIMER and countdown
│   ├── DareData.cs         Level info and the text of all 100 dares
│   ├── SceneChanger.cs     Menu navigation
│   └── UIMotion.cs         Button and title animations
├── Editor/
│   ├── DareTilesBuilder.cs Builds the scenes, UI and player settings; Android and iOS builds
│   ├── DareTilesCards.cs   Adds dare cards to the poster targets
│   ├── DareTilesImport.cs  Texture import settings
│   └── Vuforia/            Poster images (the AR targets)
├── Resources/
│   ├── DARES/LEVEL 1–5/    20 dare images per level (001–100)
│   └── Fonts/              Fonts used on the AR card
├── StreamingAssets/Vuforia/ Dare_Tiles.xml + .dat: the AR target database
├── UI/                     Halloween UI art (background, buttons, icon)
└── Fonts/                  Noto Serif Display and Noto Sans
```

---

## 🔍 How the AR works

- **One Image Target per poster.** Each LEVEL scene has an **ARCamera** and 18 Vuforia Image Targets, `Tile_1` … `Tile_20`, all using the **Dare_Tiles** database.
- **Shuffled dares.** When a level starts, `DareTileSpawner` deals that level's 20 dares out to the 18 posters at random, so each poster gets a different one.
- **Shown only while tracked.** Each frame it checks every poster's tracking status and shows the dare card only while that poster is in view.
- **The bottom panel follows the camera.** When a poster comes into view, `LevelHUD` slides up the dare's text and the timer for that level.

Settings on the **DareTiles** object in each level:

| Setting | What it does |
|---|---|
| **Card Mode** | `Image` (the dare card), `Text` (a styled text card) or `Both` |
| **Image Scale** | How much of the poster the dare image covers |
| **Show When Extended Tracked** | Keeps the dare visible briefly after the poster leaves view |
| **Title Font / Body Font** | Fonts for the text card |
| **Show Status** | The diagnostic line at the bottom of the screen |

---

## 🍎 iPhone

An iPhone build needs **iOS Build Support** in Unity Hub and a **Mac with Xcode**. Apple only allows iPhone apps to be built and signed on macOS, and there is no `.apk`-style file for iPhones.

1. In Unity: **DareTiles → 3. Export iOS Xcode Project**. This creates `Builds/iOS/`.
2. On a Mac, open `Unity-iPhone.xcodeproj`, pick your Apple ID under **Signing & Capabilities**, plug in the iPhone and press **Run**.

A free Apple ID installs it on your own iPhones for 7 days at a time. To share it with others, use **TestFlight**, which needs the Apple Developer Program ($99/year).

---

## 🙏 Credits

- Built with [Unity](https://unity.com) and [Vuforia Engine](https://developer.vuforia.com)
- Fonts: [Noto Serif Display and Noto Sans](https://fonts.google.com/noto) (SIL Open Font License)
- Game design, dares and Halloween dare art by **Rohil Soni**
