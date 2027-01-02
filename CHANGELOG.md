# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.1.1

# Author Time Hunting 3.1.1

### Changed

- **Hunt, not run** - everything says Hunt and Attempts now instead of Run and Tries, so the Run Bar is the Hunt Bar. Your settings, History and trophies stay as they are.
- **Sightreading** - any finish now earns a free Consolation Skip, but only the author time gives you the medal.
- **How the hunt ended** - the last level of a hunt says Timeout or Ended Early in orange instead of Unknown.
- **Leaving a hunt** - Quit now asks what to do with your hunt: keep playing, resume it later, or end it and see its recap in the ATH Menu.
- **Multiplayer straight from the host** - if you and the host both have this version, score, clock and next level come over a direct Steam connection, also between two levels. Everyone else keeps the server message.
- **Overtime is the last chance** - leaving the game or losing the connection in overtime ends the hunt now, instead of giving you another attempt on resume.
- **Restart Hunt** - restarting in the middle of a hunt goes straight on without a recap, and a notification says that your last hunt is in the History and how many new trophies it earned. Without a single finish it is not saved.
- **Unfinished Hunt** - the question comes when you open the ATH Menu now, no longer in lobbies or the main menu, which only shows a small notification. Its buttons say End Hunt, Delete Hunt, Decide Later and Resume Hunt, from left to right.
- **One hunt at a time** - while a hunt is unfinished, Quickstart becomes Resume Hunt and no new hunt starts, multiplayer included. Joining someone else's hunt still works.
- **Skip button** - it has a new look and shows the time you gain by moving on, like +03:00 in Survival.
- **Menu background** - the hex pattern behind the ATH Menu is drawn anew, with bolder lines.
- **Unfinished Hunt window** - a new look: ATH's picture, your hunt so far, the level you left and the rules as tiles with colorful icons.
- **Start window and tutorial** - the rules of the hunt stand on tiles with colorful icons, and every tutorial page has its own color.
- **Clearer tutorial** - it starts with your goal in one sentence, with the target, the time and the levels of your hunt, and then explains them page by page. Every page has the same size, so Next stays where it is.
- **Tutorial points at the HUD** - the part of the HUD a page is about lights up softly, and the page about the timer counts a few seconds down.
- **Missing Apex and Expert medals** - levels uploaded to the Workshop twice show both medals now, and they come up in random hunts too.
- **Resume Hunt on a World Record** - it no longer says that the level has no World Record when it has one.
- **Final Skip** - its skull is bright red now.
- **Skip Tutorial next time** - the box is on every page now, and if you click right through the tutorial, ATH turns it off by itself and tells you.
- **Level Summary** - tiles beside the clock show how much time you lost to penalties and gained back, if your rules have them.
- **Skip button between levels** - after a skip it keeps showing the skip you used until the next level starts, instead of jumping to Penalty Skip.
- **Resume Hunt** - it goes straight to your level now, without the second window in between.
- **ATH Pause** - it always opens the pause menu now, over the picture of your level, and Continue takes you straight back to the race.
- **Pause menu** - the game's buttons stay where they always are, and ATH has two panels beside it: the ATH Menu and Autoskip on the left, your hunt on the right. With the controller, right always lands on Skip. The game's hint about random blocks moves under the left panel.
- **Rules in the pause menu** - under the hunt's buttons stand the gamemode, its code and every rule as a tile, so your viewers can see what you play.
- **Recap with the controller** - the overview is one big pick beside the buttons: A opens its details, B goes back out, and every button is one press away. B asks before it closes the recap.
- **Controller selection** - four white corners glide to what you select and close in when you press it, instead of the old white frame.
- **Question sound** - three soft notes play when ATH asks what to do with your hunt or whether to close the recap. Its volume is in the sound settings.
- **Attempts per Level** - the rule has its full name everywhere now, so it is not taken for the attempts of the whole hunt.
- **Smoother hunts** - saving your hunt no longer costs a small stutter every few seconds.
- **Muted game** - ATH's sounds stay silent while another mod mutes the game, and starting a hunt no longer unmutes it.
- **Menu cards** - the cards that describe a gamemode or a menu page have the look of the trophy cards: rules in groups for time, levels and skips, with times and medals in color.
- **Trophy cards** - finer text with headings and small print, times, speeds and medals each in their own color, and bigger art on the big card.
- **Mythics** - there is a new one to find.
- **Your time after a finish** - a finish slower than your best now shows the time you just drove, no longer your best one again.
- **Log** - small details are written as real debug entries now, no longer as info.
- **How a multiplayer hunt ended** - the History no longer says that the clock ran out when the hunt ended another way.
- **Easier to read** - all of ATH, the HUD included, has a bolder and narrower font now, and more room around everything.
- **Light themes** - windows are almost solid now, and text, player names and buttons are dark enough to read.
- **General Settings** - the HUD Editor starts with the theme of all of ATH, and under a line you pick the HUD element to set up.
- **Easier HUD Editor** - drag a HUD element near a corner or the middle of an edge and it snaps there. A small toolbar at the element makes it bigger or smaller, hides it or puts it back, and the rarely needed settings are behind More.
- **Move HUD** - a new button in the pause menu lets you drag your HUD around at once. It replaces Quick Edit in the menu bar.
- **Medals window** - all medals have the same size now. The ones your hunt does not need are still gray.
- **Medal hunts** - change the target on the Author Time Hunt's card to hunt any other medal. The old medal hunts are under Legacy, and their codes still work.
- **Rules of a gamemode** - on the Play page they stand beside the trophies now, so the card has room for Quick Edit.
- **Width and Height** - the Level Card, Medals, Splits and Team Panel can be made only wider or only taller.
- **Simulate** - two new buttons show the whole HUD compact, or with everything out that can slide out of the Hunt Bar.
- **A medal a level does not have** - a hunt for Apex or Expert only gets levels that have it. Where one still lacks your target, the next slower medal counts, and the HUD names it. Your own gamemodes choose under If No WR. A level you put on the playlist yourself gets its medals from GTR while it loads.
- **HUD stays behind** - it lies under every ATH window and goes away while the pause menu is open.
- **Shared pictures stay clean** - sharing twice in a row no longer has the frog message on the second picture.
- **Clicks stay in front** - holding the mouse on a window no longer presses Restart or Stop on the Hunt Bar behind it.
- **Same rules, same names** - Quick Edit and Create Gamemode call every rule the same and explain it the same way: Level Pool, and Access for a public or private lobby.
- **Flip the Hunt Bar** - the HUD Editor swaps its sides, like the other windows: the medals with Skip and Broken, or in the vertical one what is over and under the clock.
- **Hunt Bar in a corner** - it has the look and the small buttons of the other two layouts now, and Restart and Stop are no longer cut off.
- **Finish Panel in the HUD Editor** - move it, make it bigger, give it a background, or turn it off and keep the game's own time. What it shows is set there too, no longer at the Stopwatch.
- **While Driving** - every ATH window on the HUD can do nothing, get compact or hide while you drive. Compact leaves only what you need. Everything comes back when you respawn or reach the finish. Pick it in the HUD Editor and the HUD shows you for a moment what it looks like.
- **Messages on the Hunt Bar** - they slide out of a drawer between the clock and the Hunt Controls, and the clock keeps its size.
- **Closing the game** - ATH no longer writes an error into the log when it shuts down.
- **Several playlists** - a Playlist Hunt takes as many of your playlists as you like, one after the other.
- **Single levels** - search any level by its name, or add the one you are on, and hunt it without making a playlist first.
- **Playlist End** - after the last level the hunt can also go on with random levels or with the game's adventure levels. Repeating the playlist is gray while Repeats is on Never.
- **Adventure levels** - random hunts can mix in the game's own adventure levels.
- **Roguelike** - a new gamemode: 3 lives and 5 minutes per level, and every 5 levels the target gets one medal harder. A lost level costs a life. After every 3 levels you pick a card: 1 of 3 good ones if you took most of them, else 1 of 3 bad ones. The cards change your next levels, Double Down makes your next 3 cards last twice as long, good or bad, and you can turn them on in your own gamemodes too.
- **Lives** - give your own gamemodes a number of lives. Without any left, the hunt is over.
- **Time per Level** - set how long you can drive a level before it is lost. An attempt under way may still be finished.
- **Random Targets** - every level gets another medal as its target, from bronze up to the world record.
- **Least and Most Records** - hunt only popular levels, or only ones hardly anybody drove.
- **Levels You Know** - leave out every random level you already have a record on.
- **Test Duel** - challenge someone to be the first to 5 author medals in 15 minutes: ATH gives each of you a lobby of your own with the same levels. You have 3 lives, and a skip never costs time. Take the medal and the next level comes by itself, and the clock runs on at the finish. It is under Multiplayer, Multi Lobby. Both of you need this version.
- **Roguelike Duel** - 3 lives, 5 minutes per level, the same levels for both. Take a level and throw 1 of 3 bad cards at your opponent. Who is behind may throw the worst ones, and gets a good card for a lost level.
- **Duel Progress** - you and your opponent side by side. Both have the Hunt Bar's timeline, a medal for every one you need with a checkmark on those you have, and the lives. A gold #1 and a silver #2 stand over the names, and a star marks the host. When someone loses a life, the window flashes red and the heart blinks. You also see your opponent's clock, skips, cards, level, attempt and best time, and their name has their chat color. Choose vertical or horizontal in the HUD Editor.
- **Ask in a duel** - Pause, Restart, End Duel and Broken ask your opponent first, and only happen when they agree. All pauses of a duel are 2 minutes together. Giving up needs no yes.
- **Duel lobby** - start a duel and everyone with ATH in your lobby sees what it is, the rules and the rule code, and can join it. You see who is ready, pick your opponent and start with one button. From the main menu ATH opens a private lobby for it, and in a lobby someone else hosts it asks before it opens your own. In the chat, /ath duel and /ath duel accept do the same.
- **Starting together** - once you both have the first level, a countdown of 3 seconds starts both hunts, after 2 minutes at the latest.
- **Waiting for your opponent** - whoever is done first sees how far the other one is. While it is still open who wins, you can go and watch them, invisible and in photo mode. If you came to someone's duel lobby, you go back there by yourself after 3 seconds and watch, unless you say no.
- **Duel recap** - when both hunts are over, you both get the same recap: your medals and trophies side by side, then every level with its picture, medal, time and attempts of both and the gap between you in the middle, and both timelines under each other. Your last finish stays on the screen for a moment first, and on a tie it says who was sooner. Each of you has your chat color.
- **Duel sounds** - you hear when your opponent takes a medal, when they need only one more, and when they have no lives left. Each has its own setting.
- **Overtime after a duel** - when you lose, you keep the level you are on. A window lets you continue it or go back to the lobby, and after 30 seconds your attempt becomes the last one. The medal still counts for your own hunt.
- **Broken in a duel** - a level you both agree is broken counts as broken for both of you, also when one of you only gets there later.
- **End of a duel** - when one of you gives up, the other has 30 seconds to say that they keep hunting, then you both come back together in the duel lobby: the button under the recap takes you there, ready for a rematch on new levels. If someone walks out of a running duel, nobody is moved anywhere.
- **Chat in a duel** - what you type in the chat reaches your opponent in their lobby too, marked with [Duel]. Commands stay with you.
- **Reconnect** - your part in a multiplayer hunt is saved while you play. After a lost connection or a crash, a window takes you straight back to the lobby, with your medals, attempts and trophies. You can also end the hunt there and keep it in your History.
- **Broken in multiplayer** - a level the host skips as broken gets the Broken stamp for everyone now, no longer Penalty Skip or no stamp at all.
- **Broken with a reason** - over the stamp it says why the level was written off: what ATH found, or that you or the host did it.
- **Mouse pointer** - it always shows while the ATH Menu is open.
- **Up Next** - when a skip ends your hunt, the Level Summary says Recap instead of a level that never comes.
- **Trophies in the recap** - the light behind the cards fills the whole screen now, without an edge.
- **Hide ATH UI Key** - a new hotkey takes everything ATH shows off the screen and brings it back, while the hunt goes on. You pick the key in the settings under Hotkeys.
- **Round timer in multiplayer** - the game's own round timer is away during a multiplayer hunt too, and Show Game Level Name works there.
- **Live Ranking in multiplayer** - the medal stands before the name in place of the position, once per player, and sparkles when it is new. The arrows and NEW! are gone.
- **Vote Skip on the Hunt Bar** - a small drawer under the Skip button counts the votes, like VOTE SKIP 1/3, and lights up when the vote goes through. Each vote and a passed vote have a sound of their own in the sound settings.
- **Host skip** - the host can always skip a level alone, but not during a snipe. Your own multiplayer gamemodes can change that to always, or to one vote like everyone else.
- **Free Skips left** - the Hunt Bar and the Level Summary show how many Free Skips you have left, like 1/3, behind a line of their own. The coin turns gray when they are used up.
- **Shared pictures** - Share no longer fills your Pictures folder: the picture only goes into the clipboard. Turn on Save Shared Pictures in the settings to keep a copy of each.
- **New trophies** - the number in the ATH Menu only counts trophies you never had before. It no longer comes back at every start for ones you earned again.
- **Level Summary in multiplayer** - the whole lobby is in front now: everyone's medal, best time, finishes and points, the fastest last and biggest, with titles like First Medal, Sniper, So Close and Most Finishes. Your own time and the next level are below.
- **Snipers blink red** - whoever takes the medal during the snipe time has their name in red for a moment, in the Team Panel and in the Live Ranking.
- **Font** - ATH's own font no longer goes missing on some PCs when the game starts.
- **Community Quota Hunt** - a new multiplayer gamemode: the next level comes when the snipe time is over, or sooner once 25% of the lobby, but at least 3 players, have the medal.
- **Vote Skip rules** - your own multiplayer gamemodes choose whether the lobby may vote, whether a vote costs the penalty and how long a level is safe from votes. During a snipe votes are off, unless you allow them.
- **Public or Private** - every multiplayer gamemode has the choice right under its card, instead of a group of its own.
- **Start window** - it stays until the first level is there, also when you waited a while before you pressed Start.
- **Dropdowns with the controller** - A opens the list now, up and down go through it, A takes an option and B closes it.
- **Quick Edit and Play** - click a gamemode and change its target, time limit, overtime, skip penalty, free skips, consolation skip and level pool right under its card, then press Play. Nothing is saved, it only counts for your next hunts.
- **Rule code on the Play page** - every gamemode shows its code over its rules, and it changes with your Quick Edit.
- **Advanced Edits** - opens a gamemode in Create Gamemode with all of its rules. A right click or Y on the controller does the same.
- **Lobby recap** - after a multiplayer hunt you first see the whole lobby: everyone in order with their medals, firsts, snipes and finishes, who stood out, and who took each level first. It comes up by itself when the hunt ends, after your trophies, and your own recap is the next page: turn it with LB and RB, Q and E or a click.
- **Overtime in multiplayer** - it lasts until the player who started last has had the target's time, not the whole target time again. The Hunt Bar counts it down, with Overtime under the clock. The last minute of a multiplayer hunt ticks now too.
- **Overtime on your own** - the Hunt Bar counts down how long your attempt can still beat the target, like in multiplayer.
- **Trophy Animation** - a new setting for the recap: show all trophies one by one, only when one is new, only the new ones, new or Epic+, only Epic+, or none.
- **ATH button on Play Game** - the purple button can be turned off in the settings.
- **Main Menu from the recap** - when you leave the recap with the controller, Main Menu takes you straight to the game's main menu.
- **Button hints** - they say what to hold, like Hold Start Hunt, and more windows have them.
- **Escape in the ATH Menu** - it goes back one step now, like B, and only closes the menu from its first page. The game's own menu behind it stays where it is, and an open list or a text field closes first. The page before slides in from the left.
- **No more fading back in** - the Hunt Bar, the Level Card and the menus fade in once when they open. When they were only hidden for a moment, they are back at once.
- **Escape closes everything** - every ATH window closes with Escape now, and what still waits for you, like the start window or a card pick, folds into a small button.
- **Backups** - ATH backs up your hunts, trophies, gamemodes and settings once a day when you start the game and keeps the last 20. What you delete moves to a folder of its own instead of being gone. Open Backup Folder in the settings leads there.
- **Hold to start, hold to end** - everything that starts or ends a hunt has to be held now, also Play, Start Hunt after picking a playlist, and End Hunt when you leave.
- **Reset All Progress** - it has to be held, makes a backup first and clears your trophies too, as it always said. You stay on the settings.
- **Find your way in the ATH Menu** - over the page stands where you are, like Play / Create Gamemode. An X at the top right closes the menu, and Exit Menu is called Close ATH Menu.
- **Start Hunt in Create Gamemode** - it stands under your rules on every tab, not only on the last one. With the controller it stays on Save & Play, one LB from the first tab.
- **Current Hunt while paused** - there is one Resume instead of three.
- **Recap on the Hunt Bar** - it brings back the same recap you saw after the hunt. End Hunt for an unfinished hunt shows it too.
- **Skip in the pause menu** - its price is readable on bright colors.
- **Roomier Quick Edit** - it has the width of the whole list now, so the sliders are easy to hit, and the card beside it says what the row under your pointer does.
- **Clearer medal settings** - the settings of Medals and Live Ranking in the HUD Editor have plain names, like Consolation to Target or Yours and Next One.
- **Hold to start a duel** - Start Duel in the duel lobby is held now, like every other start.
- **Continue ends the pause** - as the host of a multiplayer hunt, Continue in the pause menu lets the clock run again.
- **Mouse pointer** - it stays while any screen of ATH is open, also with Where Is My Cursor.
- **Finish screen** - right over the race instead of the game's big time and checkpoints: what this attempt brought, like NO MEDAL, GOLD UNLOCKED or UNCHANGED with the medal you have, your time, and how far you are off the target. A new medal says what it gets you, like skipping for free. Choose in the HUD Editor under Stopwatch whether you see the medals' times with the gap in brackets or only the gap, and add a row with your PB. The consolation medal is only there until you have it. A level's last attempt without a medal says Level failed, or Target missed if you have the consolation medal. With checkpoints missed it says how many. When the hunt is over it counts down to your recap.
- **Attempt counter** - only the digits that change roll, and the number is orange instead of green and bigger. A level's last attempt rolls in like any other, as Attempt 3 of 3, and turns red. It is there before the first light and stays with the lights for a moment after the start.
- **Final Attempt** - when the number turns red for a level's last attempt, the Hunt Bar says so, with a small warning sound.
- **The recap waits for you** - when the hunt ends while you are still driving, or your driver is still sliding down a hill after a crash, you can finish that attempt for a PB. Once you are through the finish or lying still, the recap counts down five seconds and comes by itself, also after a medal in overtime. Respawn to see it right away.
- **Clock clicks** - the hunt's clock clicks like a stopwatch when it starts, pauses or stops, each in its own way. Volume and switch are in the sound settings.
- **One color, one meaning** - attempts, free skips, broken levels, overtime and medals have the same color everywhere now, also when you hunt another medal than author and gold. How far ahead or behind you are is in your split colors from Zeepkist.
- **Live ranking off** - the dark boxes behind it go too.
- **Level Card** - a bar on top shows every attempt on the level, like the Hunt Bar shows every level: in its medal's color, or gray without a finish. Under it stands your attempt and the time on the level, and your last 4 attempts slide out with their times while you are not driving. The day a level went up is small and gray.
- **Level Card under the Hunt Bar** - drag it onto the Hunt Bar in the HUD Editor and it becomes one line right under it.
- **Level and time at the start** - under the attempt stands which level of the hunt it is and how long you have been on it. You can turn it off in the HUD Editor.
- **Your time** - it has the same soft beige everywhere: Medals, finish, Level Summary and Team Panel.
- **Team Panel** - it looks like ATH's other windows now, and shows who is on an attempt or in the finish, with the time of their attempt beside their best one.
- **Team Panel and Duel Progress in the HUD Editor** - they work like the Level Card now: drop them on a place at the edge, set how solid their background is, and they make room for the other windows there. Your size and offsets stay as they are.
- **HUD stays on the screen** - a window you drag past the edge stops there.
- **Vertical Hunt Bar** - messages slide out right under the clock and push the buttons down, and the rule code stands there too. The code and what a skip costs only show while you move the mouse.
- **Stopwatch size** - it no longer comes up too small on some levels, like after Resume Hunt.
- **No camera jerk** - at the finish and after a crash the camera looks at your driver right away, instead of past them for a moment. The game does that on its own, so this works without a hunt too.
- **Stopwatch with Any Time** - where any finish earns the Consolation Skip, like in Sightreading, the row under the Stopwatch says Any Time instead of a huge number.
- **Selected button** - in the race results and the pause menu a soft ring shows which button the controller is on, and its words no longer blink away.
- **Name of the first medal** - the message under the clock shows who took it in bold and in their chat color.
- **Fold the lobby window** - the window before a multiplayer hunt has a dash now: it becomes a small button that counts the players. Drag it anywhere, and click it to get the window back.
- **Chat and server message in multiplayer** - headings, lines and columns instead of long sentences: the points per place, who has the level, the standings and the result are small tables now, for players without ATH too.
- **Medals window** - medals your hunt does not need no longer have a dark square behind them, and without a time of your own the dashes stand right under the digits.
- **Level Summary of a lobby** - it shows the hunt's clock now, with the time lost to skips and the time gained beside it, like in singleplayer.
- **A hunt closes by itself** - once it is over, the Hunt Bar counts down a minute after your recap and then the hunt ends on its own. Your recap stays open. Duels are not affected.
- **Why overtime comes or not** - overtime only starts while your attempt can still take the target, and the Hunt Bar says so now: Last Chance for the Target, or Too Late for the Target when the hunt is over at once.
- **Softer overtime** - a low gong and two slow, dark war horns start overtime instead of the air horn.
- **Heartbeat in overtime** - a heart beats while overtime runs, faster and louder the less is left. It has its own volume in the sound settings.
- **Silent start lights** - while the last ten seconds beep, the start lights make no sound, so you always know which one you hear.
- **Stretch the Stopwatch** - in the HUD Editor, pull the Stopwatch by an edge or a corner to make it wider or taller.
- **Fewer settings** - Count Manual Levels and Hide Server Message are gone: both are always on now.
- **Digital clocks** - they have a dot before the milliseconds.
- **Cards in the recap** - after a Roguelike hunt the recap shows every card you picked and after which level, in the History too.
- **Compact Hunt Bar** - set While Driving to Compact in the HUD Editor and the Hunt Bar is only the clock, the progress bar and the gamemode's code while you drive. The rest comes back when you respawn, reach the finish or move the mouse.
- **Lobby tab** - the Players tab in Create Gamemode is called Lobby now.
- **Trophies on playlists** - 17 more trophies count in a Playlist Hunt now, like NEVER GIVE UP and DAREDEVIL.
- **Eligible Trophies** - the cards of all gamemodes and the Start window show which trophies the hunt can earn, and which you already have.

## 3.1.0

# Author Time Hunting 3.1.0

### New gamemode rules

- **Sightreading** - a new gamemode: one attempt per level, no free skips and no pause.
- **Attempts per Level** - run out of attempts and the level is lost.
- **Unbeaten and Beaten Medal** - hunt levels on which nobody has the medal you pick yet, or somebody already does.
- **If No WR, Apex or Expert** - choose what happens on a level without that medal: author time instead, skip it, or let any finish set the first WR.
- **Extra Penalty** - a skip can also cost a medal's time on that level, or a share of the time left or passed.
- **Broken Levels** - a hunt that ends after a number of levels can count the ones you report as broken.
- **Your own numbers** - click the number next to a slider and type any value.

### New in Create Gamemode

- **Tidied up** - small tabs, more room, and a colorful card that sums up your rules.
- **What you changed** - rules that differ from the preset are marked, on their tab too, and Save & Play lists them all.
- **Undo, Redo and Reset** - take back any change, with buttons or Ctrl+Z and Ctrl+Y, or set a rule back to its preset.
- **Eligible Trophies** - see which trophies your rules can earn, and which of them you already have.
- **Save your gamemode** - ATH asks before you leave rules you have not saved.

### New in multiplayer

- **Teams** - choose how many teams there are and how many players each takes, from solo to any size.
- **ATH Lobby Setup** - move players to another team or shuffle the teams before the hunt starts.
- **Waiting for the hunt** - while the host sets a hunt up, every player with ATH sees the lobby and the rules that are coming.
- **Snipe Start** - an echoing war horn tells you when someone takes the level, and the Run Bar counts down how long you have to snipe it.
- **Vote Skip** - the lobby can vote a level away, with a button or /voteskip.
- **New host, same hunt** - when the host leaves, the hunt goes on if the new host has ATH too.
- **History and trophies** - a multiplayer hunt now counts for both, with the medals you took yourself.
- **Rule code for everyone** - it stands on every player's Run Bar and in the lobby's name.

### New on the HUD

- **Messages on the Run Bar** - Half Time, Low Time, medals and skips show right under the clock in digital letters.
- **Rule code on the Run Bar** - it stands on a small tab, with a button to copy it.
- **Attempt & Lights and Team Panel** - both are in the HUD Editor now, to turn off or to change.
- **Undo and Redo in the HUD Editor** - take back any change to your HUD.
- **Gamemode on the Level Summary** - the rule code stands under the two levels, with your own name for it if you saved it.

### New in the ATH Menu

- **Find a hunt** - search, filter and sort your History, and see the trophies of every hunt.
- **Show Recap** - plays the recap of a past run again, just like after the hunt.
- **Copy Code** - take the rules of a past hunt to play them again or share them.
- **Hotkeys tab** - every key of ATH in one place, with new ones for the ATH Menu, Pause, Skip, Broken Skip, Restart, Stop, Autoskip and Autorespawn.
- **ZeepSDK menu bar** - start or resume a hunt, open the Settings and switch the most important ones right from the top of the screen.
- **Pause Menu settings** - choose when the ATH Menu button shows, and whether the hunt's buttons are in there at all.
- **Autoskip** - the next level comes with your respawn, by itself after you take the target, or not at all.
- **Autorespawn on Medal Miss** - respawns you as soon as you are too slow for a medal, off by default.

### New trophies

- **SIGHTREAD** - finish a level you have no record on with your first attempt: the longer the level, the rarer the trophy.
- **LOVE AT FIRST SIGHT** - take a level on the first attempt, then finish it 10 more times.
- **CAT PERSON and CAT-ASTROPHE** - meet one of the cats some levels have, or drive into one.
- **CONSOLATION PRIZE** - get the medal after the other duelist won. Duel only.
- **Multiplayer trophies** - six new ones, like FRIENDS 4EVER <333 for playing ATH with 3 others or more.
- **Find a trophy** - search, filter and sort the Trophies page.
- **Where to earn it** - tags on every card, like Multiplayer Only or Random Only.
- **Reveal Mythics** - mythic trophies show as ??? so nobody watching your stream is spoiled, and a checkbox shows you your own.

### Changed

- **Minimum Target** - trophies that would be too easy with a slower medal now need a hunt for author times or better, and what you earned stays.
- **Hold to start** - everything that starts something is held now, like Quickstart.
- **Sounds** - a switch and a volume for each one, a button to hear it, and sorting by moment, category or name.
- **Settings** - sorted into groups with clear names, and one switch for everything that is on or off.
- **Theme Override** - now for all of ATH, the menu and the recap too, Orange by default.
- **Playlist menu** - locked during a hunt on random levels, so nobody adds a level or skips for free.
- **Invalid runs** - when another mod adds a level to a hunt on random levels, the run earns no trophies.
- **Autobroken** - a level ATH writes off by itself no longer costs you the PURIST trophy.
- **Recap buttons** - bigger, in two rows, and their names say what they do.
- **Run Bar** - the clock stands exactly in the middle, with brighter digits on a darker back.
- **Back in the ATH Menu** - always at the bottom on the left, and orange.
- **New names** - Consolation Skip was the Gold Skip, Autoskip was Quick Reset, Max Time on Clock was Time Cap, and ATH Intro Screen was Autostart.
- **Credits** - now name every library, medal, sound and icon set ATH uses.
- **ATH versions in multiplayer** - the host and the players need 3.1.0 or newer for the HUD in a multiplayer hunt, and ATH tells you when one is too old.
- **Shorter server messages** - a multiplayer hunt only sends the hidden data for ATH when something happens.

### Fixed

- The frame around the vertical Run Bar no longer runs through the clock and the text under it.
- Going back to the editor from a test drive no longer lands on the ATH Menu button.
- The start lights and their beep stay when you turn the Stopwatch off.
- The start lights and the attempt counter are gone once you have the medal.
- Your own medals in a multiplayer hunt no longer start over in the middle of it.
- The leaderboard is back to normal once a multiplayer hunt is over, instead of standing still in the hunt's look.
- The shared picture of a run is easier to read: bigger text on the trophies, and no tier count is cut off.
- The mouse wheel now scrolls the levels on the Level Summary.
- A multiplayer hunt with the target Any Time shows in the Run Bar.
- A quota of players larger than the lobby no longer keeps a level going forever: everyone having the medal is enough.
- Going from a quota without a time cap to a fixed timer no longer sets every level to 1 minute.
- A look at Free Skips with the target Any Time no longer turns the Consolation Skip off for good.
- The pause menu is no longer hidden behind the Level Summary.
- The Break Screen no longer covers the game's settings or the ones of your mods.
- Adventure levels are no longer broken: ATH now hunts the real ones instead of their workshop copies, in your playlists too.
- Repeats: Allowed now really lets a random level come up again, but never twice in a row.
- A hunt for the World Record, Apex or Expert now knows those times on every level pool and on your playlists.
- Texts no longer say "1 levels".
- The Rule Code field now shows its check for every valid code.
- Without a Consolation Skip, the HUD, the recap and the history no longer show a second medal.
- Typing in the chat or a text field no longer opens the HUD Editor.
- Multiplayer: stopping the hunt early now shows the recap and saves your run, for everyone with ATH.
- Stopping a hunt no longer tells you to hold the button you just held.
- Canceling a hunt while it starts no longer sends you to its first level anyway.
- Starting a hunt from another lobby no longer fails with "Could not reach the lobby server".
- Multiplayer: the Level Summary comes up after every level, also when you respawn right before it ends.
- Multiplayer: the Level Summary, the recap and the history count the skips, and you hear them like in singleplayer.
- Multiplayer: your first attempt on a level counts as one, not as two.
- Multiplayer: a new level no longer starts with the last level's medal times.
- Multiplayer: the host's HUD no longer waits for the server message, so it is always up to date.
- Multiplayer: overtime no longer goes on for too long.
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
