# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.1.0

# Author Time Hunting 3.1.0

### New

- **Sightreading** - a new gamemode: one attempt per level, no free skips and no pause. A miss costs a minute plus the author time.
- **Attempts per Level** - a new rule for your own gamemode: run out of attempts and the level is lost. ATH counts them as 2 of 3 and tells you when it is your final one, which cannot be paused.
- **Autobroken** - a level ATH writes off by itself no longer costs you the PURIST trophy.
- **Autoskip** - the next level comes with your respawn, by itself half a second after you take the target, or not at all.
- **Autorespawn on Medal Miss** - respawns you as soon as you are too slow for a medal, crashed or not. Off by default.
- **Rule code on the Run Bar** - it stands on a small tab, and a button to copy it comes out with the Run Controls. The HUD Editor can turn it off.
- **Your own numbers** - click the number next to a slider of your gamemode and type any value. The rule code carries it.
- **Extra Penalty** - a skip can also cost a medal's time on that level, a share of the time left, or a share of the time passed.
- **Unbeaten Medal** - hunt levels on which nobody has the author time, gold, silver or bronze yet.
- **Beaten Medal** - hunt levels on which somebody already has the medal you pick, from apex to bronze. It replaces the With medals pool.
- **Teams** - set up your multiplayer hunt freely: how many teams there are and how many players each takes, from solo to any size. The faster your medal, the more points for your team.
- **Team colors** - your team stands in front of your name on the leaderboard and in the chat, and in the Team Panel.
- **ATH Lobby Setup** - move players to another team or shuffle the teams before the hunt starts. It shows the lobby's name, whether it is public and how full it is, and asks before a public gamemode starts in a private lobby.
- **Waiting for the hunt** - while the host sets a hunt up, every player with ATH sees the lobby, the players and the rules that are coming.
- **If No WR, Apex or Expert** - choose what happens on a level without that medal: beat the author time instead, skip such levels altogether, or for WR let any finish take the level, as it sets the first record.
- **Undo and Redo** - take back any change to your gamemode, a preset or a pasted code too, with the buttons over the tabs or Ctrl+Z and Ctrl+Y.
- **Eligible Trophies** - under Start Hunt in Create Gamemode you see which trophies your rules can earn, and which of them you already have.
- **Reveal Mythics** - mythic trophies show as ??? everywhere, even the ones you have, so nobody watching your stream is spoiled. A checkbox shows you your own, and in the recap a press turns one over for as long as you look at it.
- **Undo and Redo in the HUD Editor** - take back any change to your HUD, with the buttons or Ctrl+Z and Ctrl+Y.
- **Medals in the lists** - every list of medals shows their pictures.
- **Broken Levels** - a hunt that ends after a number of levels can count the ones you report as broken.
- **Reset buttons** - every rule of your gamemode goes back to its preset with one click, or all of them at once.
- **Save your gamemode** - ATH asks before you leave rules you have not saved.
- **Show Recap in the History** - plays the recap of a past run again, trophies first, just like after the hunt.
- **Trophies in the History** - every hunt shows the trophies it earned, in the color of their tier.
- **Find a hunt** - search the History by gamemode, rule code, date, level or trophy. The button beside the search filters it by gamemode, target and trophy, and sorts it by date, medals, trophies, their rarity, levels or time driven.
- **Copy Code in the History** - in the list and in a run's details, to play its rules again or share them.
- **ATH Menu hotkey** - Numpad * opens and closes the ATH Menu.
- **Hotkeys tab** - every key of ATH in one place.
- **Hunt hotkeys** - pick keys for Pause, Skip, Broken Skip, Restart, Stop, Autoskip and Autorespawn. None is set by default, and Restart and Stop are held.
- **Multiplayer trophies** - six new ones, like FRIENDS 4EVER <333 for playing ATH with 3 others or more.
- **Multiplayer in your History** - a multiplayer hunt now counts for your history and your trophies, with the medals you took yourself.
- **Where to earn it** - tags on every trophy card: Everywhere, Multiplayer Only, Singleplayer Only or Random Only.
- **LOVE AT FIRST SIGHT** - a new trophy: take a level on the first attempt, then finish it 10 more times.
- **SIGHTREAD tiers** - finish a level you have no record on with your first attempt. The longer the level, the rarer the trophy.
- **Minimum Target** - trophies that would be too easy with a slower medal now need a hunt for author times or better. Their cards say so, and what you earned stays.
- **Find a trophy** - search the Trophies page, or open the filters beside the search: filter it by its tags and by what you have, and sort it within each tier or all together. A click on a tag shows only trophies with it, another only those without it.
- **Snipe Start** - in a multiplayer hunt an echoing, very deep ship horn, six ticks and a note tell you when someone takes the level and how long you have to snipe it. The horn also sounds when you open the snipe window yourself. Pick a ship horn or a war horn in the Sound settings.
- **New host, same hunt** - when the host of a multiplayer hunt leaves or hands the lobby over, the hunt goes on if the new host has ATH too.
- **Snipe time on the Run Bar** - it counts down in red digital letters under the hunt's time, where the messages show, and the Run Bar gets a red frame.
- **Messages on the Run Bar** - Half Time, Low Time, every medal that counts, your skips and more show right under the clock in digital letters. At half time the clock blinks yellow and green.
- **Half Time in multiplayer** - you see and hear it there too.
- **Rule code for everyone** - in a multiplayer hunt every player with ATH sees the host's rule code on the Run Bar.
- **Vote Skip** - in a multiplayer hunt the lobby can vote a level away, with a button or /voteskip. Everyone has to agree with up to 5 players, half the lobby from 6 on. The Settings change all three numbers.
- **Gamemode on the Level Summary** - the rule code stands under the two levels, with your own name for it if you saved it.
- **Rule code in the lobby name** - the room list shows which rules a multiplayer hunt plays.
- **Attempt & Lights** - the attempt counter and the start lights are an element of their own in the HUD Editor, each with its switch, and the start beep with its volume. The ZeepSDK menu bar switches the first two too.
- **Team Panel in the HUD Editor** - turn it off, move it, resize it, or let it show the running time of everyone driving, until they are in the finish.
- **ZeepSDK menu bar** - start or resume a hunt and open the Settings right from ATH's menu. Autoskip, Autorespawn on Medal Miss and the pause menu's buttons are in there too, and it stays open while you switch things on and off.
- **Pause Menu settings** - choose when the ATH Menu button shows, and whether the hunt's buttons are in there at all.

### Changed

- **Trophy cards** - the symbol's box is the same size on every card, and NO HANDS IS CRAZY has a symbol of its own.
- **Credits** - now name every library, medal and icon set ATH uses.
- **Create Gamemode** - tidied up: small tabs for Presets, Players, Levels, Target, Clock, Skips and Save & Play that stay in view while you scroll, a card that says what the tab is for and another for the setting you point at, more room between the rows, a colorful card with a tile for each of your rules, which hops when you change it, and a Copy Code button, and only the rows you can set. Show Disabled Settings adds the others in gray. Presets is where you start: point at a preset to read how it plays, or use a pasted rule code or a gamemode you saved.
- **Hold to start** - everything that starts something is held now, like Quickstart: gamemodes, Start Hunt, Resume, Play Level and the HUD Editor.
- **Run Bar** - the clock now stands exactly in the middle, with as much room on both sides.
- **Back in the ATH Menu** - always at the bottom of the menu on the left, and there is only one: each press goes one step back.
- **Settings** - sorted into groups with clear names, and the same in the ATH Menu and the ZeepSDK settings.
- **ATH Menu button** - only in the pause menu during a hunt, unless you choose otherwise.
- **Theme Override** - now for all of ATH, the menu and the recap too, Orange by default. Single HUD elements no longer have a theme of their own.
- **Sounds** - a switch and a volume for each one, side by side in one row. With a controller you reach each on its own, A takes hold of a volume, and Y plays the sound, over and over while you hold it.
- **Medal sounds** - are now called Target Medal and Consolation Medal, as they play for whatever medals you hunt.
- **Sort the sounds** - by when they play in a hunt, by category or by name, A-Z and Z-A. Inside a category they run from A to Z.
- **Log Level** - replaces Debug Logs in the Developer settings. Info by default, Debug adds the small details.
- **HUD settings** - only in the HUD Editor now.
- **Autostart is now ATH Intro Screen** - Auto Start or Manual Start.
- **Consolation Skip** - the new name of the free skip a lower medal gives you, the Gold Skip.
- **Your gamemode's rules** - everything about skips stands together now, and so does the clock. Time Cap is now Max Time on Clock, Gained By is Time Gain Medal, and Rerolls is one slider.
- **Playlist menu** - locked during a hunt on random levels, so nobody adds a level or skips for free.
- **Recap buttons** - bigger, clearer and in two rows: your run on top, the ways out below. Their names say what they do: Open ATH Menu, Close and Stop ATH, Exit Lobby.
- **Invalid runs** - when another mod adds a level to a hunt on random levels, the run is invalid and earns no trophies.
- **Public or Private Lobby** - public shows on the room list, and players come and go. Private is joined by room ID, and once the hunt starts nobody new counts. Multi Lobby is coming soon.
- **Custom Gamemodes** - all your saved gamemodes in one list on the Play page, with Create Gamemode on top and no submenus.
- **Level pools** - now called Any, No records, Unbeaten Medal and Beaten Medal.
- **Hunt Ends After** - now called Time reached, X Medals and X Levels, as checkboxes, because you can pick more than one. No Limit stands apart and clears them all.
- **Pause at Finish** - the options are now called Finish (Any%) and Finish + All CPs.
- **Switches** - a setting that is on or off is one switch now: blue is on, gray is off. Three choices or more are a list, for your gamemode too.
- **Three trophy names fixed** - JACK OF ALL TRADES, HATE AT FIRST SIGHT and I WAS THERE WHEN IT WAS WRITTEN. If you earned them, you keep them.
- **Autoskip replaces Quick Reset** - what you had turned off stays off.
- **Shorter server messages** - a multiplayer hunt only sends the hidden data for ATH when something happens, not every second.
- **ATH versions in multiplayer** - the host and the players need 3.1.0 or newer for the HUD in a multiplayer hunt. From now on ATH tells you when yours or the host's is too old. You can always drive along, and your medals count.
- **Next map in the chat** - a multiplayer hunt names the next map between two levels.
- **Team Panel** - a clearer look: the lobby's medals big on top, how many players have the level, and up to 8 players.
- **Digital clocks** - brighter digits on a darker back, so a small Run Bar stays readable.
- **Quieter chat** - with ATH, a multiplayer hunt's lines about each level stay out of your chat: the HUD shows them.

### Fixed

- The frame around the vertical Run Bar no longer runs through the clock and the text under it.
- Going back to the editor from a test drive no longer lands on the ATH Menu button.
- The start lights and their beep stay when you turn the Stopwatch off.
- The start lights and the attempt counter are gone once you have the medal. In multiplayer they stay while you can still snipe it.
- Your own medals in a multiplayer hunt no longer start over in the middle of it.
- The leaderboard is back to normal once a multiplayer hunt is over, instead of standing still in the hunt's look.
- The shared picture of a run is easier to read: bigger text on the trophies, and no tier count is cut off.
- The mouse wheel now scrolls the levels on the Level Summary.
- A multiplayer hunt with the target Any Time shows in the Run Bar.
- A quota of players larger than the lobby no longer keeps a level going forever: everyone having the medal is enough.
- Going from a quota without a time cap to a fixed timer no longer sets every level to 1 minute.
- A look at Free Skips with the target Any Time no longer turns the Consolation Skip off for good.
- The pause menu is no longer hidden behind the Level Summary.
- Adventure levels are no longer broken: ATH now hunts the real ones instead of their workshop copies. They also work in your playlists.
- Repeats: Allowed now really lets a random level come up again, but never twice in a row.
- A hunt for the World Record, Apex or Expert now knows those times on every level pool and on your playlists.
- Texts no longer say "1 levels".
- The Rule Code field now shows its check for every valid code.
- Without a Consolation Skip, the HUD, the recap and the history no longer show a second medal.
- Typing in the chat or a text field no longer opens the HUD Editor.
- Multiplayer: stopping the hunt early now shows the recap and saves your run, for everyone with ATH.
- Stopping a hunt no longer tells you to hold the button you just held.
- Multiplayer: the Level Summary comes up after every level, also when you respawn right before it ends.
- Multiplayer: the Level Summary, the recap and the history count the skips, and you hear them like in singleplayer.
- Multiplayer: your first attempt on a level counts as one, not as two.
- Multiplayer: a new level no longer starts with the last level's medal times.
- Multiplayer: the host's HUD no longer waits for the server message, so it is always up to date.
- Multiplayer: overtime no longer goes on for too long. It lasts as long as the target time, enough to finish the run you are on.
- Multiplayer: Up Next shows the next map and its picture for everyone with ATH, not only the host.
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
