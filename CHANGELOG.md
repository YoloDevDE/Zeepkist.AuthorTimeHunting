# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.0.2

# Author Time Hunting 3.0.2

### New

- **Sightreading** - a new gamemode: one attempt per level, no free skips and no pause. A miss costs a minute plus the author time.
- **Attempts per Level** - a new rule for your own gamemode: run out of attempts and the level is lost. The last attempt cannot be paused.
- **Autobroken** - a level ATH writes off by itself no longer costs you the PURIST trophy.
- **Autoskip** - the next level comes with your respawn, by itself half a second after you take the target, or not at all.
- **Autorespawn** - respawns you as soon as you are too slow for a medal, crashed or not. Off by default.
- **Rule code on the Run Bar** - it stands on a small tab, and a button to copy it comes out with the Run Controls. The HUD Editor can turn it off.
- **Your own numbers** - click the number next to a slider of your gamemode and type any value. The rule code carries it.
- **Extra Penalty** - a skip can also cost a medal's time on that level, or a share of the time left or of the whole hunt.
- **Unbeaten Medal** - hunt levels on which nobody has the author time, gold, silver or bronze yet.
- **Beaten Medal** - hunt levels on which somebody already has the medal you pick, from the world record to bronze. It replaces the With medals pool.
- **Medals in the lists** - every list of medals shows their pictures.
- **Broken Levels** - a hunt that ends after a number of levels can count the ones you report as broken.
- **Reset buttons** - every rule of your gamemode goes back to its preset with one click, or all of them at once.
- **Save your gamemode** - ATH asks before you leave rules you have not saved.
- **Copy Code in the History** - in the list and in a run's details, to play its rules again or share them.
- **ATH Menu hotkey** - Numpad * opens and closes the ATH Menu.
- **Hotkeys tab** - every key of ATH in one place.
- **Multiplayer trophies** - six new ones, like FRIENDS 4EVER <333 for playing ATH with 3 others or more.
- **Multiplayer in your History** - a multiplayer hunt now counts for your history and your trophies, with the medals you took yourself.
- **Where to earn it** - tags on every trophy card: Everywhere, Multiplayer Only, Singleplayer Only or Random Only.
- **LOVE AT FIRST SIGHT** - a new trophy: take a level on the first attempt, then finish it 10 more times.
- **SIGHTREAD tiers** - finish a level you have no record on with your first attempt. The longer the level, the rarer the trophy.
- **Minimum Target** - trophies that would be too easy with a slower medal now need a hunt for author times or better. Their cards say so, and what you earned stays.
- **Find a trophy** - search the Trophies page, filter it by its tags and by what you have, and sort it. A click on a tag shows only trophies with it, another only those without it.
- **Snipe Start** - in a multiplayer hunt a horn and a note tell you when someone takes the level and how long you have to snipe it.
- **Snipe time on the Run Bar** - it counts down in red under the hunt's time, and the Run Bar gets a red frame.
- **Messages on the Run Bar** - Half Time, Low Time, your skips and more show right under the clock, which moves up for them.
- **Half Time in multiplayer** - you see and hear it there too.
- **Rule code for everyone** - in a multiplayer hunt every player with ATH sees the host's rule code on the Run Bar.
- **Vote Skip** - in a multiplayer hunt half the lobby can vote a level away, with a button or /voteskip.
- **Rule code in the lobby name** - the room list shows which rules a multiplayer hunt plays.
- **Pause Menu settings** - choose when the ATH Menu button shows, and whether the hunt's buttons are in there at all.

### Changed

- **Settings** - sorted into groups with clear names, and the same in the ATH Menu and the ZeepSDK settings.
- **ATH Menu button** - only in the pause menu during a hunt, unless you choose otherwise.
- **Theme Override** - now for all of ATH, the menu and the recap too, Orange by default. Single HUD elements no longer have a theme of their own.
- **Sounds** - a switch and a volume for each one, side by side in one row.
- **Log Level** - replaces Debug Logs in the Developer settings. Info by default, Debug adds the small details.
- **HUD settings** - only in the HUD Editor now.
- **Autostart is now ATH Intro Screen** - Auto Start or Manual Start.
- **Consolation Skip** - the new name of the free skip a lower medal gives you, the Gold Skip.
- **Your gamemode's rules** - everything about skips stands together now, and so does the clock. Time Cap is now Max Time on Clock, Gained By is Time Gain Medal, and Rerolls is one slider.
- **Playlist menu** - locked during a hunt on random levels, so nobody adds a level or skips for free.
- **Recap buttons** - bigger, clearer and in two rows: your run on top, the ways out below.
- **Invalid runs** - when another mod adds a level to a hunt on random levels, the run is invalid and earns no trophies.
- **Open, Closed or Separate Lobby** - pick on the Play page who can join your multiplayer hunt. Separate Lobby is still to come.
- **Custom Gamemodes** - all your saved gamemodes in one list on the Play page, with Create Gamemode on top and no submenus.
- **Level pools** - now called Any, No records, Unbeaten Medal and Beaten Medal.
- **Hunt Ends After** - now called Time reached, X Medals, X Levels and No Limit.
- **Pause at Finish** - the options are now called Finish (Any%) and Finish + All CPs.
- **Switches** - a setting that is on or off is one switch now: blue is on, gray is off. Three choices or more are a list, for your gamemode too.
- **Three trophy names fixed** - JACK OF ALL TRADES, HATE AT FIRST SIGHT and I WAS THERE WHEN IT WAS WRITTEN. If you earned them, you keep them.
- **Autoskip replaces Quick Reset** - what you had turned off stays off.
- **Next map in the chat** - a multiplayer hunt names the next map between two levels.
- **Team Panel** - a clearer look: the lobby's medals big on top, how many players have the level, and up to 8 players.
- **Digital clocks** - brighter digits on a darker back, so a small Run Bar stays readable.
- **Quieter chat** - with ATH, a multiplayer hunt's lines about each level stay out of your chat: the HUD shows them.

### Fixed

- Going back to the editor from a test drive no longer lands on the ATH Menu button.
- The start lights and the attempt counter are gone once you have the medal. In multiplayer they stay while you can still snipe it.
- Your own medals in a multiplayer hunt no longer start over in the middle of it.
- The leaderboard is back to normal once a multiplayer hunt is over, instead of standing still in the hunt's look.
- The shared picture of a run is easier to read: bigger text on the trophies, and no tier count is cut off.
- Texts no longer say "1 levels".
- The Rule Code field now shows its check for every valid code.
- Without a Consolation Skip, the HUD, the recap and the history no longer show a second medal.
- Typing in the chat or a text field no longer opens the HUD Editor.
- Multiplayer: overtime ends once nobody still driving can beat the target. A new attempt no longer counts.
- Multiplayer: Up Next shows the next map for everyone with ATH, not only the host.
- Multiplayer: the Level Summary no longer covers the recap.
- Multiplayer: attempts after you took the medal no longer count, so GG EZ stays yours when you keep driving.
- Multiplayer: another server message no longer restarts your run.
- Multiplayer: the recap no longer throws you out of a lobby someone else hosts.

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
