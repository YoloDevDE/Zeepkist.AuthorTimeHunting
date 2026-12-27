# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.0.1

# Author Time Hunting 3.0.1

### New

- **Share your run** - a picture of your recap plus a Discord text, straight into the clipboard.
- **Share Collection** - share your whole trophy collection at once.
- **Quick Edit** - click any part of the HUD in the HUD Editor to set it up.
- **Drag the HUD** - press on any part of the HUD in the HUD Editor and move it anywhere.
- **HUD Editor Key** - Numpad + opens and closes the HUD Editor on a level.
- **New trophies** - NEW PB, NO HANDS IS CRAZY, ANY%, WORTH IT and the CHECKPOINT COUNTER tiers.
- **HOT STREAK tiers** - from 3 targets in a row up to 25.
- **Mythics** - a new one, one more trophy moved up to Mythic, and one renamed and buffed to make sure it really is Mythic.
- **New recap stats** - CHECKPOINTS, MOST and FEWEST CHECKPOINTS.
- **Target Skip sound** - plays when you move on from a level you took.
- **More HUD options** - Medals layout, labels, colors and times, Max Checkpoints Shown for the Splits, mirroring.
- **Devmode** - debug tools for the mod's author only.

### Changed

- **Adjust UI is now the HUD Editor** - its own row in the ATH Menu, and closing it lets your hunt go on.
- **Level Card, Medals and Splits** - three windows now, each with its own place, size and theme.
- **Live Ranking** - medals in the in-game leaderboard, animated, or turned off for the hunt.
- **HUD themes** - Orange by default, or any ZeepSDK theme per window.
- **Simulate window** - the simulate and preview buttons have their own window.
- **ZeepSDK menu bar** - holds the ATH Menu, the HUD Editor and the HUD now.
- **Recap** - comes at once, can no longer be closed by accident, and Legendary trophies get a fanfare.
- **THE JACKSON 5 is now KLEPTOMANCY** - your earned ones keep counting.
- **CRUSHED IT** - now needs 20% under the author time.
- **Level Summary** - smaller cards, and every level of the run.
- **Resume Run** - on top of the ATH Menu while a hunt runs.
- **Game Level Name** - the game's own level name can come back if you want it.

### Fixed

- The history no longer shakes on a single level.
- Level Card Scale now scales the picture too.
- Adventure levels show their thumbnails.
- Random hunts skip levels without a real author time.
- Tiny shares show as `<1%` instead of `0%`.
- The Level Card no longer stays pushed down after the menu bar closes.

## 3.0.0

# Author Time Hunting 3.0.0 - The Overhaul

Merry Christmas, everyone!
The long-awaited moment is finally here!
What better Christmas gift than a complete overhaul of ATH?
Perfectly timed after your Christmas dinner, you can chill and enjoy all the gems out there in the workshop :)

Greetings, Hi Im Yolo

-# remember to oiia!

### What is new

ATH is rebuilt from scratch. It is no longer a chat bot with a timer, it is a game of its own inside Zeepkist.

**UI is here!**

- Everything has a real UI now. No more chat commands... well, at least you don't **need** them anymore :) So your macros don't break, the old commands **work just like before**, and a few new ones were added.
- No more digging through config files either. Open the **ATH Menu** from the **main menu**, the **pause menu** or the **top bar**, and it opens over the game.
- Fully **controller compatible**: d-pad or stick to move, A to press, B to go back.
- Built right into the game: ATH sits on the **Play Game** screen, in the **pause menu** and in the **ZeepSDK's top bar**.
- Change everything **on the fly**, even in the middle of a run. **Adjust UI** shows the HUD live while you move it, resize it and switch parts of it on and off.
- A new HUD: the **Run Bar** on top, the **Level Card**, the **Stopwatch**, **splits** and **start lights**, a **Level Summary** between levels and a **recap** with trophies when the run is over.

**New Game Modes**

- Before, there was exactly **one** mode. You could change the length, the penalty time and the free skips, but only with console commands or in the settings.
- Now there are **13 presets**: Author Time Hunt, Classic, Survival, the medal hunts and more. Or **build your own** and save it for later.
- **Share game modes with codes.** Every setup has one: copy yours, paste a friend's, and you play the same rules.

**Trophies and Progression**

- ATH now keeps track of your progress: every run is saved in your **History**, and your **stats** add up over all of them.
- Hunts on random levels earn **trophies** for how you drove them, from Common up to Legendary.
- When the run is over, the recap hands them out one tier at a time, each tier with its own sound and show.
- The **trophy collection** in the menu shows every trophy there is, how often you earned it and the ones still waiting.
- Can you find all the **Mythics**? (Please don't cheat and look at the repo or decompile it. That ruins it for everyone!)
- Any ideas for more trophies? Suggest them in the Discord server! https://discord.com/channels/972933002516647986/1308453668273655880

**Multiplayer (Beta)**

- **Community Medal Hunt**: the whole lobby hunts as one team on the same clock. One medal takes the level for everyone.
- **Free4All**: the same lobby, the same levels and the same clock, but everyone hunts for themselves and every medal scores points.
- Heads up: multiplayer is **still in beta**. It works, but it is not finished and I am not fully happy with it yet. Multiplayer is complex. It gets its proper polish between the years and in January.
- Please test it a lot and tell me what breaks or feels off in the **feedback channel**: https://discord.com/channels/972933002516647986/1308453668273655880
