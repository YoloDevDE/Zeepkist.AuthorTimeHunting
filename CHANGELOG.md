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
  result gets a rubber stamp, pressed on once the counts are up with a sound of its own - a thud, a timpani, a bell and
  a sparkle - on the recap and on the shared picture.
- **NO HANDS IS CRAZY**, a new Epic trophy: finish a level without touching anything - no brake, no arms up, and the
  wheels never turned more than half a degree.
- **A new Mythic trophy.** How to earn it stays a secret - like every Mythic, it shows itself once you have it.
- **One trophy moved up to Mythic.** Which one stays a secret too.
- **One Mythic has a new name and asks for more.** Which one? You know the drill.
- **HOT STREAK** has tiers now, like killstreaks: 3 targets in a row for Common, 5 for Uncommon, 7 for Rare, 15 for Epic
  and 25 for Legendary. A long streak earns every tier up to it, so none is missing from the collection.
- **CHECKPOINT COUNTER**, five new trophies for finishing a level with many checkpoints: 5 for Common, 10 for Uncommon,
  15 for Rare, 20 for Epic and 50 or more for Legendary. Each tier reached is earned, the ones under it too.
- Three new stats on the recap: **CHECKPOINTS** on all levels of the hunt, and the levels with the **MOST** and the
  **FEWEST CHECKPOINTS**.
- **ANY%**, a new Uncommon trophy: cross the finish with a checkpoint missed, on a level that has checkpoints.
- **WORTH IT**, a new Rare trophy with the free-skip coin on it: spend a free skip on a long level, one with an author
  time of 1:30 or more.
- **Target Skip**, a new sound: moving on from a level whose target you took, by Skip or by Quick Reset, plays a quick
  bright run up to the octave. It has its own switch and volume in the sound settings, like every sound.
- **Quick Edit** sets up the HUD one window at a time - inside the HUD Editor, and during a hunt also in the ATH
  dropdown's UI menu: Choose UI Element, then click the Run Bar, the Level Card, the Medals, the Splits, the Stopwatch
  or the game's level name on the screen. In the HUD Editor there is no button to press first: a click on any part of
  the HUD picks it, also while another one is being set up. A **carousel** on top turns through All HUD and every part
  of the HUD, the ones switched off too, which cannot be clicked; a click on its middle drops all of them down to pick
  one. A small window in the middle shows its settings - place, offsets, scale, font, opacity and what it shows - with a
  white frame around the window being changed, so every change shows on it right away. The settings come in groups -
  Place, Size, Content, Mirror - a choice of many options opens as a dropdown, and what the setting under the pointer
  does is written under them. Back, which stays at the bottom of the window while the settings scroll, goes back to
  choosing. **All HUD** holds the HUD's theme and **Reset All HUD**, which, held, puts the whole HUD back.
- **HUD Editor Key**, Numpad + by default: opens the HUD Editor on a level and closes it again. The ATH dropdown in the
  menu bar has it on a level too. Set the key in the General settings - click it, then press the new one; Backspace
  takes it away.
- **Drag the HUD**: in the HUD Editor, press on any part of the HUD and drag it anywhere on the screen right away - the
  press picks it too. The offsets now go up to 6000 pixels either way, so a window can really go anywhere.
- **New Medals options**: their own Layout (Full, Compact - the Level Card's only moves its picture now), Labels (the
  medal's picture, its name, its short name, or the picture with one of them), Colors (each medal in its own color, or
  white for the medals the hunt needs and gray for the rest), Times (the time and the difference, only one of them, or
  none). Your row shows your name where it fits, else "PB".
- **Max Checkpoints Shown** for the Splits: how many checkpoints they list at the same time, 5 by default, the ones
  around the car on a level with more.
- **Mirror Horizontal and Mirror Vertical** for the Level Card, the Medals and the Splits: On, Off, or Auto, which
  mirrors a window on the left side of the screen left to right and one at the bottom top to bottom.
- **Offsets are dragged now**: hold the mouse button on the field and slide left or right, in steps of 5, or of 1 while
  Ctrl is held - the value moves as many pixels as the mouse. A double-click types the value. Every HUD setting has a
  reset button beside it while it differs from its default, and Quick Edit can reset a whole window at once.
- **Devmode** for the mod's author, under Developer in the settings, only on the author's own Steam account: debug
  numbers, every trophy for a moment to look at or share, run cheats that keep the run out of the history, and a fresh
  profile that starts ATH as for a new user while the real progress stays untouched.

### Changed

- **ZeepSDK's menu bar** holds the ATH Menu, the HUD Editor and the HUD now; Quickstart and Challenge History are gone
  from it, since the ATH Menu opens from anywhere. While the menu bar has no key, the ATH Menu says under its version
  that F3 is recommended, like in Trackmania, with a button that sets it.
- **The recap comes at once** when the run is over, also when the clock runs out mid-attempt - no more respawning for
  it.
- **The recap can no longer be missed by accident.** While the trophies come and for its first 5 seconds, B and Escape
  do not close it; a note says how to turn on skipping in the settings. With **Enable Button to Skip to Recap** on, it
  can be skipped and closed at any time.
- **Legendary trophies** are revealed to a fanfare now: two trumpets over timpani, a drum roll and a cymbal crash, with
  the game's own kazoos quietly behind them - in place of the held chord and the train horn.
- **THE JACKSON 5 is now KLEPTOMANCY**, with a star: steal 5 world records or more in one hunt, each from a different
  player. The ones you earned keep counting.
- **CRUSHED IT** is harder: a target now has to be at least 20% under the author time, up from 10%.
- The next trophy tier comes 1.5 seconds sooner.
- While the trophies come, their cards only show: a mouse resting on one no longer holds the reveal up or zooms it in.
  Read them on the overview after.
- The level cards on the Level Summary are smaller, so they no longer crowd the screen, with their text a bit bigger.
- The Level Summary now lists every level of the run, not just the last eight. Scroll through them with the mouse wheel
  or the right stick - a button hint at the bottom shows how, once there are more than fit.
- The medals in the in-game leaderboard are always there now: they show up as soon as a level loads and follow every
  change, also while the Level Card is up. Each row reads like a player's: the medal where the place goes, its name in
  its own color and its time. Medals faster than the hunt needs are grayed out. Click the leaderboard in the HUD Editor
  to set it up: **Live Ranking** picks its medals like the Medals card's List, leaves the leaderboard as the game has it
  (Do Nothing), or hides it for the hunt (Turn Off). **Short Medal Names** writes them as AT, EX, AP, WR, G.
- **The in-game leaderboard moves now.** When a row changes place, it slides from its old one into its new one, so you
  can watch yourself climb past a medal.
- You are in the in-game leaderboard during a hunt from the start, in your chat color, with `--:--.---` until you have a
  time. Where your place would be, it shows the best medal you have, and every medal you have beaten gets a green check
  instead of its picture - so each medal shows once, and it is clear what you just got.
- **The Level Card, the Medals and the Splits are three windows now**, each in a frame of its own with its own place,
  offsets, scale, font and opacity. They are placed like the Run Bar, on the same little screen, instead of being
  dragged around: in a corner, as a bar along the edge or as a column down the side. Windows in a corner stand one under
  the other, a bar goes on beside them and a column below them - so the Medals can sit next to the Level Card or under
  it. A right click on a place steps the window's priority from 1 to 5: 1 stands nearest the edge. The little screen of
  places says so under it. The Run Bar counts too - windows in its place go after it instead of under it. All three
  start top right, as before. The ATH dropdown in the menu bar switches each on and off.
- **A vertical Level Card**: the picture above the words. Orientation picks it, or on Auto the card turns vertical by
  itself while it stands in a column down the side.
- **HUD themes.** Override ZeepSDK Theme, on by default, draws the Run Bar, the Level Card, the Medals and the Splits in
  a theme of their own - Orange, a darker Dark with orange highlights, unless you pick another of ZeepSDK's themes. Each
  of them can override that again with its own theme in Quick Edit. A theme other than a dark one shows a note: ATH is
  mostly tested on dark themes, and the others will be tuned later.
- **The Level Card's name, author, age and thumbnail** can each be switched off; the card shrinks to what is left.
- **Adjust UI is now the HUD Editor**, a row of its own in the ATH Menu, right above Settings, instead of a card on the
  Play page. During a hunt, the green Close HUD Editor at its bottom closes it and the hunt goes on; otherwise Go Back
  to Main Menu takes you to the ATH Menu and keeps the lobby. The X closes it and opens nothing else, so a hunt set up
  in between goes on right where it was, and a note says the HUD is saved. The dash beside the X folds the window down,
  so the HUD behind it can be seen. It holds the Quick Edit; the simulate and preview buttons have a **Simulate** window
  of their own beside it, which its X or the ATH dropdown's UI menu puts away and brings back. The HUD tab of the
  settings only opens it now, since the HUD is best set up while it is seen. The HUD tab in the game's mod settings says
  so too, with a button that opens it, over the same settings.
- **Share Collection** stays at the top of the Trophies page while the trophies scroll.
- **Resume Run** on top of the ATH Menu while a hunt runs, set apart from the rest: one press and you are back in the
  hunt, a paused one going on. Play, Quickstart and Exit Menu are gone from the menu until the hunt is over.
- A level opened in a recap or the history is a small recap of its own now: its card as the Level Summary shows it,
  stamp and all, with the stats and trophies of the run earned on it beside it. Only they scroll; the card stays. Play
  Level is only on the recap after a run, not in the history. In the history, Back stays in the left column while the
  page scrolls, and a list of levels keeps its header at the top.
- With a controller, a card in the recap or the trophies opens big only on A - moving the focus over the cards no longer
  covers their neighbors. A second A leads on to its levels.
- The ATH Menu's background picture is credited now, in a corner of every screen it shows on: background art by Yannic
  Geurts of Steelpan Interactive.
- A recap previewed from the Simulate window has **Share** beside Close Recap, to try the shared picture and text.
- In the Simulate window, **Preview Recap** and **Preview Level Summary** are tiles right under the simulate buttons, in
  a color of their own, instead of at the bottom of the settings.
- **Game Level Name**, clicked in the HUD Editor or turned to in its carousel, brings back the game's own line with the
  level's name over its leaderboard, for a Level Card moved elsewhere. Off by default, so the name is not there twice.
- **Show Level Card Medals** in the HUD settings hides just the medals on the Level Card, keeping the level and your
  splits.

### Fixed

- A level opened from a run in the history no longer shakes: its page kept switching its scroll bars on and off.
- The Level Card's Scale makes the whole card smaller or bigger now, its picture and its width too, not only its text.
- The game's adventure levels show their thumbnails now, everywhere ATH shows a level's picture.
- Random hunts no longer draw levels without an author time or with a gold faster than it. A playlist level like that -
  old adventure levels saved before the game kept their medal times - is skipped as broken on arrival, with its time
  refunded, instead of being impossible to finish.
- The SURFACES and ON WHEELS stats show a share that rounds to nothing as `<1%`, not `0%` - so a surface driven for a
  meter still shows it was driven.
- The Level Card no longer stays pushed down after the ZeepSDK menu bar (F3) slides away again.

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
