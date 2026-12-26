# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.0.1

# Author Time Hunting 3.0.1

### New

- **Share your run.** Share on the recap makes a picture of it - your player bar from the menu, your medals and trophies
  by tier, the time, the rules, your levels, and every trophy and stat as a small card, all on one page over the ATH
  Menu's background - and puts it into the clipboard with a Discord-ready text, ready to paste. It is also saved in your
  Pictures, under Author Time Hunting. Past runs in the history have the same Share button. **Share Collection** on the
  Trophies page shares your whole collection at once: how far it is, tier by tier, and every trophy you earned as a
  small card. A Mythic is shared as "???", so its name stays a secret.
- **NEW PB**, a new Legendary trophy for a run that takes more targets than any before it under the same rules. Its
  result gets a rubber stamp, pressed on once the counts are up with a sound of its own - a thud, a timpani, a bell
  and a sparkle - on the recap and on the shared picture.
- **NO HANDS IS CRAZY**, a new Epic trophy: finish a level without touching anything - no brake, no arms up, and
  the wheels never turned more than half a degree.
- **A new Mythic trophy.** How to earn it stays a secret - like every Mythic, it shows itself once you have it.
- **HOT STREAK** has tiers now, like killstreaks: 3 targets in a row for Common, 5 for Uncommon, 7 for Rare, 15 for
  Epic and 25 for Legendary. A long streak earns every tier up to it, so none is missing from the collection.
- **CHECKPOINT COUNTER**, five new trophies for finishing a level with many checkpoints: 5 for Common, 10 for
  Uncommon, 15 for Rare, 20 for Epic and 50 or more for Legendary. Each tier reached is earned, the ones under it
  too.
- Three new stats on the recap: **CHECKPOINTS** on all levels of the hunt, and the levels with the **MOST** and the **FEWEST CHECKPOINTS**.
- **ANY%**, a new Uncommon trophy: cross the finish with a checkpoint missed, on a level that has checkpoints.
- **WORTH IT**, a new Rare trophy with the free-skip coin on it: spend a free skip on a long level, one with an
  author time of 1:30 or more.
- **Target Skip**, a new sound: moving on from a level whose target you took, by Skip or by Quick Reset, plays a
  quick bright run up to the octave. It has its own switch and volume in the sound settings, like every sound.
- **Devmode** for the mod's author, under Developer in the settings, only on his own Steam account: debug numbers,
  every trophy for a moment to look at or share, run cheats that keep the run out of the history, and a fresh
  profile that starts ATH as for a new user while the real progress stays untouched.

### Changed

- **The recap comes at once** when the run is over, also when the clock runs out mid-attempt - no more respawning
  for it.
- **The recap can no longer be missed by accident.** While the trophies come and for its first 5 seconds, B and
  Escape do not close it; a note says how to turn on skipping in the settings. With **Enable Button to Skip to
  Recap** on, it can be skipped and closed at any time.
- **Legendary trophies** are revealed to a fanfare now: two trumpets over timpani, a drum roll and a cymbal
  crash, with the game's own kazoos quietly behind them - in place of the held chord and the train horn.
- **CRUSHED IT** is harder: a target now has to be at least 20% under the author time, up from 10%.
- The next trophy tier comes 1.5 seconds sooner.
- While the trophies come, their cards only show: a mouse resting on one no longer holds the reveal up or zooms it
  in. Read them on the overview after.
- The level cards on the Level Summary are smaller, so they no longer crowd the screen, with their text a bit bigger.
- The Level Summary now lists every level of the run, not just the last eight. Scroll through them with the mouse
  wheel or the right stick - a button hint at the bottom shows how, once there are more than fit.
- The medals in the in-game leaderboard are always there now: they show up as soon as a level loads and follow every
  change, also while the Level Card is up. Each row reads like a player's: the medal where the place goes, its name
  in its own color and its time. Medals faster than the hunt needs are grayed out. **Short Medal Names in Ranking**
  in the HUD settings writes them as AT, EX, AP, WR, G.
- **The in-game leaderboard moves now.** When a row changes place, it slides from its old one into its new one, so
  you can watch yourself climb past a medal.
- You are in the in-game leaderboard during a hunt from the start, in your chat color, with `--:--.---` until you
  have a time. Where your place would be, it shows the best medal you have, and every medal you have beaten gets a
  green check instead of its picture - so each medal shows once, and it is clear what you just got.
- **The Level Card is made of islands now**, like the Run Bar: the level, the medals and the splits each stand in a
  frame of their own, with a gap between them. A hidden part leaves no gap.
- **One Options button** on the Level Card replaces its row of mode buttons. It opens the options as an island of
  their own: the layout, Mirror, and the medals and splits as checkboxes, each with its choices under it while
  ticked - which medals to list, which checkpoints and which numbers the splits show. Mirror is new here: it puts
  the card on the left side of the screen.
- **Resume Run** on top of the ATH Menu while a hunt runs, set apart from the rest: one press and you are back in
  the hunt, a paused one going on. Play, Quickstart and Exit Menu are gone from the menu until the hunt is over.
- A level opened in a recap or the history is a small recap of its own now: its card as the Level Summary shows it,
  stamp and all, with the stats and trophies of the run earned on it beside it. Only they scroll; the card stays. Play Level is only on the recap after a run,
  not in the history. In the history, Back stays in the left column while the page scrolls, and a list of levels
  keeps its header at the top.
- With a controller, a card in the recap or the trophies opens big only on A - moving the focus over the cards no
  longer covers their neighbors. A second A leads on to its levels.
- The ATH Menu's background picture is credited now, in a corner of every screen it shows on: background art by
  Yannic Geurts of Steelpan Interactive.
- In Adjust UI, **Preview Recap** and **Preview Level Summary** are tiles right under the simulate buttons now, in a
  color of their own, instead of at the bottom of the settings.
- **Show Game Level Name** in the HUD settings brings back the game's own line with the level's name over its
  leaderboard, for a Level Card moved elsewhere. Off by default, so the name is not there twice.
- **Show Level Card Medals** in the HUD settings hides just the medals on the Level Card, keeping the level and your
  splits.

### Fixed

- The game's adventure levels show their thumbnails now, everywhere ATH shows a level's picture.
- Random hunts no longer draw levels without an author time or with a gold faster than it. A playlist level like
  that - old adventure levels saved before the game kept their medal times - is skipped as broken on arrival, with
  its time refunded, instead of being impossible to finish.
- On the Play page, pointing at Adjust UI now moves the selection there: Singleplayer and its hunts no longer stay
  lit beside it.
- The SURFACES and ON WHEELS stats show a share that rounds to nothing as `<1%`, not `0%` - so a surface driven
  for a meter still shows it was driven.
- The Level Card no longer stays pushed down after the ZeepSDK top bar (F3) slides away again.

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
