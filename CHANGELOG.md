# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 3.0.0

**The Overhaul**

Author Time Hunting started as a chat bot. You typed a command, the mod typed back, and you read your hunt in the same
little box the lobby was arguing in. Every version since has been an attempt to say more in a place that was never built
to say anything.

This one stops trying. ATH now draws its own game.

### A game, not a command

- **A fresh start for everyone.** The first start of 3.0 opens a welcome window in the main menu, once the game has
  loaded, with Epic's shimmer and sound behind it for a moment: the mod's picture, ATH OVERHAUL, what is new, a thank
  you and greetings from Hi Im Yolo. Everyone starts from zero: your History, your trophies, a run left behind, your
  saved
  gamemodes and every ATH setting from before move once into a folder called pre-3.0 next to ATH's files in
  Zeepkist's Mods folder. ATH never reads it again, and every setting starts at its default.
- **No more debug panel.** The ATH Debug window and its entry in the top bar are gone, along with the made-up players
  it could add to a Community Medal Hunt.
- **A hunt on the main menu.** Author Time Hunting sits on the game's own Play Game screen, directly under Zeepkist
  Online, which gives up half its row for it - in the mod's own purple, with the mod's own picture on it, so the one
  button on that screen that is not the game's own says so. One click opens the mod's menu, with every mode, setting and
  past run behind it.
- **A real menu.** Press the ATH key anywhere and the game steps back for a fullscreen menu: Quickstart, Play, History,
  Settings, Exit Menu. No commands to remember, nothing to type, and nothing to scroll back through to find
  out what the mod just told you. Escape closes it again, the buttons are solid rather than a wash over the picture
  behind them, and they light up and sink under the pointer like buttons in a game should - and sound like the
  game's own buttons when you point at one or click it, with the pointer or the controller. Cards keep the same gap
  side by side as row to row, and a card under the pointer grows inside its own place instead of over its neighbors.
  The menu fades in as it opens, and every page and card slides in from the right as it comes on screen.
- **A menu in columns, like a console game.** The menu spreads over most of the screen instead of a narrow column in
  the middle. The pages stand in a rail on the left - Quickstart, Play, History, Settings, Exit Menu - and the one
  under the pointer or the controller shows a card beside it that says what it is. When the menu opens, no row is picked
  yet
  and no card shows, until you point at one. Click it or press A to go in; the
  controller then starts at the top of the page. On Play, Singleplayer, Multiplayer and Customize Gamemode come
  first, then the categories of the one you point at, each with a card of its own, then the modes of the category, then
  a card with a picture, what the mode is about and all its rules. Click a mode
  or press A and it starts; a mode that drives a playlist asks for the playlist first and starts once you pick one. B
  steps back one column at a time, and so does left: from a mode back to its category, from a category back to
  Singleplayer, Multiplayer or Customize, and from there out to the rail. Right goes in the way A does, from the rail
  into a page and from a category to its modes, but never starts a
  hunt: that stays with A. The hint bar shows the d-pad for moving. The title and where you are sit at the top left.
  Normal, Classic and
  the Author Time Hunting category show the mod's own picture on their card.
- **History in columns.** The runs stand in a list with a card beside it that shows the one you point at: what it
  came to and the rules it ran by. Press a run for its recap, all on one page like the recap after a run: its
  numbers, a bar of its levels, its stats and its trophies. Press the bar for every level with the highest medal it
  earned, a trophy for the levels it was earned on, a level for its detail. The trophies and the stats stand rarest
  first, then the ones earned on the most levels, then by name - the old records card of earlier runs is gone. The
  controller reaches all of it without falling off the page, and only B steps back, one step at a time. Opening a recap
  no longer throws you back to the start of the menu. Each run shows
  the medal it hunted - a bronze run counts bronzes, not author times - and a button on top sorts the list by date or
  by the most medals.
- **Turning ATH off asks first.** Untick ATH enabled in the settings and a prompt asks whether you are sure, since the
  menu closes and only the game's General Mod Settings bring ATH back.
- **A softer look.** The menu has a font of its own, Barlow Semi Condensed, in place of the flat typewriter letters -
  only in ATH's menus, every other mod keeps its own. Behind it the picture shows faintly through a dark layer with a
  fine hex grid over it, instead of a black box. The title names its maker: by Hi Im Yolo.
- **You at the bottom.** A bar at the bottom of the menu shows your Steam profile picture, your name and your best
  Author Time Hunt, how many runs you played and every medal you took in them, from the world record down to bronze,
  and whether GTR and Steam are up. A level counts for its best medal and every one below it. Runs played before
  this version count their author and gold medals and the medal they hunted; silver and bronze count from now on.
  Next to your best hunt it counts your trophies, 12 of 40, the way a console does.
- **No hunt into a dead end.** When Steam is offline - every Tuesday evening, for its maintenance - Zeepkist Online
  cannot let you in, so Start Hunt says so instead of trying. The same when Zeepkist's own server does not answer.
  A server only counts as down after three tries a second apart, so one lost answer does not lock you out. When GTR is
  down, the hunts that pick their levels by
  their records - World Record, Apex, Expert, Unbeaten ATs and Uncharted Territory - wait for it; the others draw from
  your local playlists as before. The bar at the bottom of the menu shows GTR, Steam and Zeepkist - with the real
  ping of the connection while the game is connected to it, otherwise whether its machine answers a ping. The old
  Status, Welcome, Help and Lobby Monitor windows are gone: the menu says all of it now.
- **Menu tiles that feel like a game.** Every tile has its own symbol, a colored stripe down its edge and its name in
  capitals. Under the pointer or the controller it grows a little, its edge lights up and an arrow points the way.
  Quickstart is filled in green, so the button to just start is the first thing you see - and it starts only once
  held for a second, filling up meanwhile, so a stray click cannot start a hunt. At the bottom, key caps show
  what A, B and Escape do. The gamemodes on the Play page look the same way. Start Hunt under your own setup is a big
  green tile that names the mode it starts, and when it is gray it says why. Uncharted shows the game's coin, Survival
  its super coin.
- **A footer for the hints.** The bar that says what the buttons do sits in a footer of its own, under the player bar.
- **Back only where it helps.** Back is a plain button now, and only there while you use the keyboard and mouse. On a
  controller B goes back, so the button goes away.
- **The menu takes a controller.** The d-pad or stick moves a white frame from button to button, A presses, B goes
  back a page or closes the menu. Quickstart, Restart and End Run go once A is held on them, like with the mouse.
  Left and right change a number or the gamemode. While the menu is open the stick
  no longer steers your soapbox, and the game's own menu behind it stays still. A long page like Settings scrolls
  along with the frame, so the button you picked is always on screen. The stick reads the way the game's own menus
  read it. While you type in a text field, Backspace and the arrow keys stay with the text. A bar at the bottom
  says what the buttons do right now, like a console game, with the buttons and keys drawn as they look: A and B
  on the controller, the mouse, Backspace and Esc on the keyboard, and left and right whenever they change the value
  the frame is on. The pictures are Kenney's Input Prompts.
- **Hints on every screen.** That bar now sits under every ATH screen the controller drives: the unfinished-run
  question, the Break Screen and the start window as well. It lists only what works right there - the stick and the
  d-pad to navigate once there is somewhere to go, the right stick or the mouse wheel to scroll while the page holds
  more than it shows, Back only where there is a way back.
- **Scroll with the right stick.** On a long page, in the recap and on the Break Screen the right stick scrolls,
  faster the further you lean it. The frame no longer pulls the page back until you move it.
- **The main menu stays still.** A, B and the d-pad no longer turn or zoom the game's main menu behind an ATH screen.
- **The menu knows a hunt is on.** Open it mid-run and Quickstart becomes Current Hunt, with the five things you can
  do right beside it: Skip, Broken, Pause, Restart and End Run, without going through the drawer on the run bar. Quit
  and Escape only close the menu itself - the run bar and splits stay where
  they were; End Run is the one that ends the hour.
- **The menu in the middle of a level.** ATH > ATH Menu in the top bar, or ATH Menu in the pause menu, opens the
  full menu right where you are. In a lobby it lays only a veil over the race instead of the picture, so you still see
  what is going on, and the soapbox stays put while the controller drives the menu. When a hunt ends, the next one is
  a few clicks away without leaving the lobby. The Run Recap opens there too, and its Back leads to History.
- **Singleplayer or Multiplayer.** The first step of the setup asks who plays. Every hunt runs online - a
  singleplayer one in a lobby of your own.
- **Community Medal Hunt.** Pick it under Multiplayer on the Play page - or switch any setup to Multiplayer - and
  the whole lobby hunts as one team, on the same rules
  as a hunt of your own: the medal, the clock, time gains, skips and their price, overtime, how the hunt ends. One
  medal takes the level for everyone. Nobody wins alone: the hunt ends on what the team took, with titles for the most
  medals, the most firsts on a level and the most snipes. Once the team has a level, the clock stands still until
  the next one - a snipe window still runs. Under the switch you pick when the next
  level comes: a snipe window after the first medal (0 seconds: the first medal ends the level), a fixed timer per
  level, once enough of the lobby has it - a number of players or a share of the lobby, with or without a time
  limit - or only when someone skips. Start
  it in a lobby you host, or it opens a public one for up to 64 players, under a name you set yourself - in a lobby
  someone else hosts, it asks first.
  Before the start
  a small window you can move anywhere shows the players as they join, to kick or ban, and Start hunt; the lobby's
  rounds are a day long from then on, so nothing runs out while everyone gathers - without restarting the level
  anyone is on. Only the host needs the mod:
  everyone else follows the hunt on a short server message in color: the medal with its own icon, the clock and the
  snipe window or next-level countdown big, then the team's medals, the level's number, the levels left with the free
  skip medal, the free skips left and the penalty skips where the rules have them, and what a skip would cost right
  now - on a quota also how many have the medal out of how many it needs - then who took the level, the first one up
  front. Then the game's own leaderboard with every
  player's medals - names in their chat colors,
  every time with the medal it earns, and for a few seconds after a run arrows for the places it won or lost, the time
  it gained and the medal it climbed to - and the moments in the chat. Everyone with the mod, the host included, gets
  the hunt as a singleplayer hunt feels: the Stopwatch counting
  down to the medal with the start lights, the finish verdict and the medal sounds, beeps through the last ten seconds
  of the clock and of a snipe window, the Level Summary after every level - with the team's medals and the hunt's clock,
  and a level the team took counts as yours - and
  the Recap at the end. The Run Bar shows the team's clock, score and what a skip costs, the Level Card the level
  with its Splits - and the host gets the singleplayer controls on both and in the pause menu: Skip, Broken, Pause,
  Restart and End Hunt, working on the whole lobby's hunt. Beside it sits the Team Panel: the team's medals and what
  the next level waits for on top, then a table of every player - names in their chat colors - with their best time on
  the level, the medal once they took
  it and their medals in the hunt, your own row lit.
- **Free4All.** A second multiplayer mode, on its own card under Multiplayer or as Mode under the Multiplayer switch:
  the same lobby, the same levels and one clock for everyone, but every player hunts for themselves. When a level
  ends, every medal on it scores by its time - 10, 8, 6, 5, 4, 3, 2, then 1 each, or pick By Count, where the fastest
  scores as many points as the level has medals and each place after one less. The most points win; on a tie, whoever
  got there first. The server message shows who has the level with the points their place would score right now, and
  the top five; the game's Tab leaderboard shows everyone's points; the chat names each place and the points at the
  end of a level, and the winner and podium at the end. With the mod, the Team Panel counts points instead of medals.
  A Free4All's rule code has a seventh word for its point table.
- **The Community Hunt follows the lobby.** The next level is always lined up in the playlist, and the server
  message names it once the team has the level being raced. Skip with the game's own host menu or a vote skip, and the
  lobby lands on it - counted as a skip
  like any other. Add a level in the playlist menu and skip to it, and the hunt takes it as its next level.
- **Public or private hunt lobbies.** Under Multiplayer the setup asks for the lobby: public on the room list, or
  private - share its room id with the players you want. The Community Hunt's own switches sit in Settings.
- **The code carries multiplayer.** A Community Hunt's code has a sixth word: the lobby and when the next level
  comes. Shared or saved, it brings the whole setup back. Snipe windows, timers and quotas step through fixed values
  to fit it.
- **A quiet chat for the host.** The hunt skips levels the way the game's own playlist menu does, and the server's
  answers to the commands ATH sends for you - the round time, a restart - no longer land in your chat.
- **Welcome and rules in private.** A player who joins a running Community Hunt gets a short private message: what
  runs, where the team stands, and that `!ath` or `!info` in the chat brings the rules - to them alone, so the lobby
  is not spammed. Hosts can switch on a `[Debug]` copy of every private message, with who it went to.
- **Medals, not points.** The Team Panel lists every player's medals - the game's championship points drifted from
  them at every round's end - and the game's own leaderboard is set back to the medals with each level, without a
  points notification popping up for every medal. With the mod,
  the panel replaces the server message instead of doubling it; a setting brings the server message back.
- **Three commands, for when your hands are on the wheel.** `/ath start` opens an Author Time Hunt without opening a
  menu
  first, `/ath stop` ends it, and `/ath broken` writes off a level that cannot be finished and moves on. The last two
  only exist while a hunt is on, and `/ath broken` only while you are actually on a level - so there is no command in
  the list that would do nothing if you typed it.
- **Thirteen presets, or a hunt of your own.** A hunt is now a mode you pick rather than the only thing the mod does.
  Play lists the presets as cards under four headings, each with its symbol and a line saying what it is. Click one,
  read its rules, start. Every preset but the medal hunts is after the author time.
    - **Author Time Hunting** - the main hunt, in the author purple.
        - **Author Time Hunt** - an hour, random levels, beat the author time. When the clock runs out mid-run you are
          in overtime: finish under the author time to still take it. Quickstart and `/ath start` start this one.
        - **Classic** - the hunt as it always was. When the clock hits zero, it is over, even in the middle of a run.
        - **Survival** - 15 minutes, and every author time puts 3 minutes back on the clock - never more than 15.
          Every skip without gold costs 2 minutes. When the clock hits zero, it is over. How long can you keep it
          alive?
    - **Other Medal Hunts** - the same hour, after another medal: **World Record**, **Apex** or **Expert** on levels
      GTR has them for, or **Author Time**, **Gold**, **Silver** or **Bronze** on any level.
    - **Special**
        - **Unbeaten ATs** - levels whose author time nobody has beaten yet. Be the first.
        - **Uncharted Territory** - levels with no records at all. No ghosts, no replays, just you and the author.
          Some are challenge levels, some are simply impossible.
    - **Other**
        - **Playlist Run** - for grinding the author times of a playlist you picked yourself. Pick one of your saved
          playlists under the cards - the hunt cannot start without one, and remembers it for next time - and drive
          it in its own order, or in a new random one every run. No clock and every skip is free - the Run Bar counts
          the time you have played instead, and the
          hunt ends with the playlist's last level.
    - **Create Your Own** - the last card opens the Pre-Game Setup.
- **The Pre-Game Setup, step by step.** The steps sit in a folder with three tabs, and under it, whatever tab is open,
  Start Hunt and the Gamemode block: the preset it starts from, from a list that opens under it, sorted under the same
  headings as the cards, the one in use checked - with the mouse or the controller - its code, and your saved
  gamemodes. Every choice is a row of buttons - no checkboxes - and the medals wear their medal:
    - **Players** - singleplayer or multiplayer, with the lobby's rules under it.
    - **Levels** - random from a pool (any, unbeaten, uncharted, with medals), with repeats allowed or never, or a
      playlist. Once a playlist is through, the hunt ends, starts over, or starts over with only the levels you missed.
    - **Gameplay** - first the medal: any medal from bronze to the world record, or **Any Time**: just finish, for
      levels nobody has driven yet. Whether a tie with it counts or you have to beat it. The medal under it that skips
      for free (or none), and up to 67 free skips you start with. Then the end: **Never**, or any mix of **Medals**,
      **Levels** and **Time**: pick one, two or all three, and the first one reached ends the hunt. Medals and Levels
      each bring their count. Time brings the time limit of up to 24 hours, overtime, the penalty per skip and a **time
      gain** of up to 24 hours: the time a medal puts back, the medal that earns it - the target, or any other,
      like Expert in an author hunt - and a **time cap** of up to 24 hours it cannot grow past, or none. A medal above
      the
      target pays only on the run that takes the target. Survival is this: 15 minutes, 3 back per author time, max 15.

  The setup looks like the Settings page: the steps in a column on the left, and on the right a card that says what
  the row under the pointer or the controller does - before you point at one, what the mode is about.

  Change any of them and the mode becomes **Custom (from Author Time Hunt)**, or from whichever preset you started on,
  and its rules on the Start Window say what you changed. Land on the rules of another preset and that one is named
  instead. Every number is a slider that moves in fixed steps and says its value in words after it - "5 min",
  "1 h 30 min", "Free", "No cap" - and the time limit's settings sit indented under Time. A setting that only counts
  with another one never disappears: it stays where it is, grayed out, and its card says what it needs. Every
  setting is named in the same Title Case as the settings page.
- **Your own gamemodes, saved.** Under the last step of the Pre-Game Setup, name your setup and press **Save**. It
  shows up on Play under **Your Gamemodes** as a card of its own: one click and its rules are back. The setup lists
  them too, each with its code, to load or delete. Saving under a name you already used replaces that one.
- **Rule codes.** Every setup has a code in a field above the steps, with a check after it. A preset's code is its
  name - `AuthorTimeHuntClassic`, `MedalHuntApex`, `Unbeaten` - and once you change a rule it becomes five random
  words, like `ChunkyBalmyShinyCactusClanks`. Type or paste a friend's code - the codes and words you could mean come up
  as
  buttons while you type - and press **Use Code**: their rules are your setup, and a note says which preset they
  are. No server, the words are the rules. The playlist is not part of it. **Copy Code** copies yours. A
  preset's own rules show its name checked in its color; anything else shows gray as Custom. The recap and the run
  history show the code too. The numbers in the setup move in fixed steps, so every setup has a code. **Paste Code**
  uses the code on your clipboard in one click. It turns green only while the clipboard holds a real
  rule code and stays gray otherwise, and pointing at it shows the code it would use, so nothing is pasted by
  mistake. Press it anyway and you get the game's "Blargh" and a red note that the code is invalid. Codes from
  earlier betas no longer read, since a hunt can now end on medals and levels at once.
- **The medal you hunt is the medal you see.** In an Apex hunt the Stopwatch, the finish, the Level Card, the Run Bar's
  medal counts, the loading screen, the next level's preview, the leaderboard and the results show the apex medal where
  the author medal used to be, and the medal one below it takes gold's place: beat the expert medal and you skip on for
  free. Expert hunts skip free on the author time, world record hunts on the apex medal. The world record has no medal
  of its own, so it wears the game's secret medal, given to ATH by the game's developer.
- **A run has a shape.** Briefing, hunt, level summary, results. You are told what the run is worth before it starts,
  you are shown where you stand between levels, and you get a full report at the end instead of a line in the chat.
- **The mod runs the lobby.** ATH hosts the hunt itself now, so nothing outside the run can move the playlist out from
  under you, and the next level is already downloading while you are still driving this one.
- **Every hunt gets a fresh one.** Start from anywhere - someone else's lobby, your own, the main menu - and ATH leaves
  what you were in and opens its own. No run ever inherits a playlist or half a round timer from whatever was there
  before.
- **A restart keeps the lobby.** Restarting a hunt stays in the lobby ATH already opened and starts the new run there,
  instead of leaving it and building another one.
- **You see your lobby open.** Starting a hunt shows ATH's picture and what the mod is doing only until the lobby
  loads - the loading screen has the picture too, darkened under the spinner. Then you are in the lobby, and the Run
  Bar, the Level Card and the splits fade in one after the other, already showing the hour you are about to get.
- **A Start Window that teaches the game.** Then a window opens in the middle of the screen - first the window, with
  the Run Bar and the Level Card around it, then its parts one after the other - with the gamemode big at the top and
  the time it gives you. Below it, a tutorial a
  page at a time, like a board game's rulebook: the Object Of The Hunt, When The Clock Runs - it stops only at the
  finish, however you got there, during loading and in ATH Pause, but runs in photo mode - How A Level Works, When A
  Level Is Too Hard,
  How To Skip and the Special Rules. The rules stand on cards; the order a skip is picked in is a chain of skip badges,
  Broken in brackets ahead for levels that cannot be finished, have a cheated author time, or are Kacky or ZDL levels,
  and last the Final Skip: a Penalty Skip the clock cannot pay for ends the hunt.
  Keywords stand in bold in the color the HUD shows them in, the target with its medal in front, and times as the
  clock shows them. Next and Back turn the pages - A and B on the controller - and a page slides in from the right.
  The tutorial ends on Are You Ready?, with the box that shows the tutorial next time; Ready opens the start page.
  That page sums the mode up and shows the first level as a card in the middle: its picture, the name under it, "by"
  and the author in the game's orange, and the two times to beat. Under the card stand Start, Reroll and Cancel Run
  side by side - Cancel Run is held, so it is not pressed by mistake, and takes you back to the ATH Menu. A mode of
  your own goes by its rule code at the top, with the preset it came from under it; a preset by its name, with its
  code under it. There is no way back into the tutorial from there, and the window is only as tall as it needs.
  There is no countdown unless you want one: the hunt goes when you press Start. Untick Show the tutorial next time,
  there or in the settings, and the window opens on the start page. It closes when the game's loading screen takes over.
  Between two levels it says
  "Good luck, have fun - starting the next level": the server decides how long the round end and the podium take.
- **The game's hotkeys wait while an ATH screen is open.** Moving through the ATH Menu no longer flips anything behind
  it: no chat, no Tab leaderboard, no spectate invisible, no drawing others on or off, no spectator camera.
- **Tab shows the whole leaderboard.** While the game's Tab leaderboard is open - GTR's tabs included - ATH steps
  out of the way, so nothing of it covers your record.
- **The first level is ready before you are.** As soon as the game is up, ATH picks the first level of your next hunt
  and downloads it, so its picture is in the Start Window from the first second. The next one is prepared as soon as a
  hunt takes it.

### The hunt, while you are driving it

- **Resume a run.** Quitting to the menu, losing the connection or even a crash no longer throws an hour away. ATH
  keeps the run as you drive it, and every time you come to the main menu or into a lobby - your own or someone
  else's - a popup asks: **Unfinished run - Resume, Stop, Trash or Later?** The same question waits on the Play page
  until
  you answer it. Resume opens a fresh lobby with a start window of its own: the level you left, big, with your
  attempts, crashes, best time and time spent on it, then the run so far - levels, medals, skips, free skips left - and
  the time you have left. Then it puts you back on that level, with your medals, skips, attempts
  and the clock exactly where they were - the time you were away does not count. The lobby's playlist holds the levels
  you had already driven too, so a saved playlist still has the whole run. From someone else's lobby it leaves
  first and gives the game a moment before opening the new one. Should the level you left not come back, it stays in
  the run as broken, its time still on the clock, and the hunt goes on. Stop puts the run in your history, marked as
  aborted, and shows its recap. Trash, held, throws it away: it never reaches the history, and its trophies and stats
  count for nothing. A new hunt only starts once the old one is resumed, stopped or trashed.
- **A clear question.** Resume, Stop, Trash and Later stand side by side, and the line under them says in full what the
  one
  you point at does. The line about the run reads in gray instead of bright white, and one level is "1 level".
- **Overtime.** This one is new, and it changes how a hunt ends: when the clock hits zero in the middle of a run,
  the hunt is no longer over on the spot. You are in **overtime**, like a tied game in Rocket League - the clock says
  OVERTIME, the Run Bar and the Level Card glow orange, and the run you are on still counts. Finish it under the author
  time and the medal is yours. The moment the author time is out of reach, or you respawn, the hunt is over - the race
  timer stops and says RUN OVER, and your next respawn brings up the recap - or going into photo mode instead.
  Photo mode in overtime ends the run like a respawn. The last minute ticks like an analog
  clock - every quarter second, a firmer tick on each whole second, barely there at first and louder the closer it
  gets to zero - and the last ten seconds beep once a second on top, so you hear it coming without looking. When
  overtime starts, the beep is held long like a button kept pressed, with an air horn over it. Broken and
  Pause are off in overtime - they would hand back time the run does not have any more.
- **No more report in your face.** The run report used to jump into the middle of the screen the moment the clock
  ran out, finish line in sight or not. Now the hunt ends when you are done driving: the game's own gift jingle plays,
  the Stopwatch says RUN OVER, a finish flag sits in the Run Bar, and the report waits for your respawn. The Run Bar
  stays where it is with the clock on zero. Under it, three buttons stay out for
  good: **Recap** opens the full report, **Restart** starts the next hunt, **End** ends this one. Nothing closes on
  its own.
- **The recap comes up over the race - trophies first.** When the run is over, the recap ends it the way a party game
  does: your trophies are handed out a tier at a time, from Common up to Mythic - the tier's name big in its color,
  then its cards one after another, each with a cling a step higher than the last, held a few seconds before the next
  tier. A bar under the cards fills up until the next tier and says which one it is; while you point at a card it
  waits, so you can read it. Legendary and Mythic come in a spotlight: the screen goes dark and the tier's color turns
  behind the cards in rays. Every tier comes in with a sound of its own, grander the rarer it is: soft bells for
  Common, a run of bells for Rare, three big climbing chords and a purple shimmer behind the cards for Epic, a kazoo
  choir holding one big chord with the game's own train horn for Legendary, and Mythic plays the opening of
  "Also sprach Zarathustra" for half a minute - an organ swelling in the dark, the trumpet climbing three times,
  chords turning between major and minor sung by brass and kazoos, timpani left and right - while its color rises
  like a sun over a screen gone fully dark, until the climax bursts in an octave higher with a white flash, the page
  shaking and rainbow rays turning - and the finale plays on under the cards, timpani left and right, to a last crash.
  A Mythic tier is never announced: until it comes, the bar says the recap is next. A click on a
  card moves on. Skip or B jumps straight to the overview once Enable Button to Skip to Recap is on in the
  settings - off by default, so every trophy gets its moment. Enable Next Tier Button, also off by default, puts
  a button there that brings the next tier on at once. Point at a trophy, here or on the overview, and its card
  grows over the others
  with all of its text - what your run did and how to earn it, never cut off - and the line under the cards says the
  same. Then comes the
  overview, everything on one page that fits a 1080p screen: **Result** (the medals counting up), **Time & Effort**,
  and **Rules** side by side, a card with all your **Levels** under them, a block in each one's color, then your
  stats, and every trophy as a card below them. No scrollbars anywhere; on a small screen the page still scrolls with
  the wheel or the
  controller. Every card can be pressed, with the mouse or the controller: a trophy opens the levels it was earned
  on, the levels card all of them, and a level its page. B steps back one page at a time. It stays until you press
  **Close**, a respawn too; respawn after closing and it comes back. Beside Close: **Back to Menu** closes it and opens
  the ATH Menu, **Replay Recap** hands out the trophies once more, **Restart Run** starts the next hunt, and **Exit
  ATH** ends the hunt and leaves the online lobby for the main menu. The report, from the run or from the
  History, shows the mode and its code under the headline and the rules as a card of its own - a past run's rules
  come back from its code.
- **Trophies have tiers.** Every trophy is Common, Uncommon, Rare, Epic, Legendary or Mythic, and its card says
  which in the tier's color, from gray to red - the rarer, the fewer. Only hunts on random levels earn them, a
  playlist could be picked for them; only 1st Time ATH comes with any hunt. They look GTR up as you arrive on a level,
  and watch how you drive:
    - Mythic: **Yahtzee** (5 levels in a row with a world record, an Apex, an Expert, an Author and a Gold, in any
      order), **WR Hitman** (3 world records from the same player), **Jack of All Traits II** (every surface, each kind
      of ice on its own), **Riolu** (a world record without ever going faster than 20 km/h) and the fun prize **Absolute
      Oiia** (a whole minute spinning in the air - SPIN SPIN SPIN).
    - Legendary: **Jack of All Traits** (tarmac, grass, sand, soap, wood, mud and ice in one hunt), **The Jackson 5**
      (world records from 5 different players), **The Big 3** (faster than Kernkob, justMaki and ZOMAN on a level all
      three have a time on), **Photo Finish** (a target by a thousandth of a second), **Purist** (15 targets without a
      single skip) and **Comeback** (a target in the clock's last 10 seconds).
    - Epic: **Sky High** (a medal three steps above the goal), **Unbeaten**, **Crushed It** (10% under the author time),
      **Top Gun** (faster than sound), **1st Time ATH** (your very first hunt, with the mod's own picture), **Toboggan**
      (a finish without a wheel) and **Sightseer** (5 minutes in photo mode).
    - Rare: **Overtime Hero**, **Archaeologist** (a level made more than 5 years ago), **Under Arrest** (three minutes
      with your arms up), **Marathon** (50 levels), **Daredevil** (a target after 10 crashes on the level), **Wheelie
      King** (10 seconds on two wheels), **Frequent
      Flyer** (5 minutes in the air), and the fun prizes **Hate on First Sight** (a skip within 10 seconds) and
      **Sleeptime** (a break of 5 minutes).
    - Uncommon: **Above and Beyond**, **Pioneer**, **Never Give Up** (30 attempts), **Spotless** (10 clean targets),
      **Fan Club** (3 targets by one author), **Night Owl** (a hunt finished between midnight and 5), **GG EZ** (a
      target on the first attempt), and the fun prizes **I Was Here When It Was Written** (one of your own levels in a
      fully random hunt), **Stubborn** and **Haunted**.
    - Common: **Hot Streak** (3 in a row), **Globetrotter** (levels by 10 authors), and the fun prizes Runner-Up, Time
      Sink, Skip Happy, Written Off, Crash Test Dummy, Wheel Collector, **Flatliner** (3 misses in a row) and **Stay
      Hydrated!** (a break of 30 seconds).
- **Stats.** What nearly every run has is no longer a trophy but a stat, in a row of its own under the trophies:
  closest and biggest win, quickest target, top speed, nearest miss, tries and time per target, the target with the
  fewest tries, the time wasted on levels you skipped for a penalty, the author whose levels came up the most, most
  crashes on one level, longest airtime, distance driven, the surfaces you drove on and how much of your time each
  took, and how long you spent on 4, 3, 2 or 1 wheels. The old records card is gone: the stats row says all of it,
  with room for long level names.
- **Duel Mode is coming.** The Multiplayer list shows it already, grayed out - sorry Sandals, I know you are waiting.
- **A trophy collection.** Trophies has its own row in the menu, laid out like a card game's collection: every
  trophy there is as a card of its own size, rarest first - a frame in its tier's color, its name, its symbol big in the
  middle, the tier with a gem the way a trading card shows its rarity, how to earn it and how often you did. Cards you
  have not earned yet are pale, and a Mythic one shows its back until you earn it. A red badge on the row counts the
  trophies earned since you last looked, and the new ones say NEW on their card. During a hunt the badge waits until
  its recap has handed the trophies out, so the menu spoils nothing. Under the trophies stand your stats over every
  hunt: what they add up to - hunts, levels, targets, attempts, time driven, crashes, distance - and the best any of
  them did - the best hunt, the closest and biggest win, top speed and longest airtime. The trophies of the runs already
  in
  your History are counted from the start. Every trophy has its own symbol, on its recap card too, so you know it at a
  glance. Point at a card and it stands big on the right, its text in full. The recap hands out its trophies on the
  same cards, with what your run did in place of how to earn it, and the pictures of the levels it was earned on
  beside the symbol.
- **Credits.** A Credits row in the menu names Zeepkist's developer, its musician and its audio engine, justMaki for the
  ATH thumbnail and Thundernerd and Akane for GTR, and says where
  the icons, the font and the code ATH stands on come from. It also
  says how the mod is made - with the help of Claude, an AI - and that not one picture, icon or graphic in it is
  AI-generated.

- **Share your run - coming soon.** The recap's Share button is greyed out for now. Once it is ready, it copies a few
  lines for Discord - your name, the mode and its rule code,
  the medal counts, the time driven and the top trophies - and saves the overview as a picture in
  `Pictures/Author Time Hunting`, then opens that folder. Paste the text, drop the picture next to it.

- **Your skips are an inventory.** The right of the bar holds a slot for every free skip the run started with - lit
  while it is still yours, dark once it is spent - and a pill under them that says what the next skip does: free, free
  because gold or the author time is taken, what it costs, or that it ends the run.
- **The level has its own card.** Top right, where the game writes the level name: the level in blue, its author in
  gold, the author and gold times to beat, how many attempts it has taken and how long you have spent on it. It can be
  switched off on its own in the top bar.
- **Author purple you can read.** Author times and counts are written in a lighter purple, so they stand out on the
  dark panels instead of sinking into them.
- **The clock counts down, not up.** The number on screen is the time you have left to beat the medal you are still
  chasing - no more doing subtraction at 90 km/h. It runs green, goes yellow when it gets tight, and **flashes red**
  over the last stretch before the medal is gone.
- **Lose the last medal and the clock says so.** It turns full red and stays there to the line, and the medal rows go
  away - the run is over, and one red number says that better than two gaps counting how far past you are.
- **The clock sits in the middle.** The clock and the medal still in reach are centered on screen, and the times line
  up under each other.
- **Attempt and start lights up top.** Every respawn puts "Attempt 3" and the start lights where the game writes "Round
  ending :)", in the same big type, and fades them out as you are released. The clock is just the clock again.
- **The attempt counter rolls.** On a respawn the banner still shows the last attempt. When the light turns amber, the
  number rolls over like a slot machine: the old one slides up and greys out, the new one rises in from below in green.
- **The lights fill up.** One lamp lit red, then two amber, then all three green on the release.
- **Gold you already have is not chased twice.** Once a level has given you gold, the gold row is gone for the rest of
  it: the author time is the only thing left to win there, so it is the only thing on screen.
- **Start lights you can actually time.** Three lamps above the clock: red, amber, green on release - three lamps, three
  colours, three beeps, so you can take the start without looking at them at all. They are spaced evenly, which the
  light on the start block is not: that one sits on red for a second and a quarter and then flashes amber for half of
  one, so there is nothing to count along with. These are the same distance apart every time.
- **Three warnings, not one.** Two short pips the moment the countdown turns yellow. Four quicker ones when it starts
  flashing red. And when the author time slips past, two longer pips stepping down that tell you the run just changed,
  while you are still looking at the track. Lose the author medal and start chasing gold, and gold gets its own warnings
  from the
  top.
- **The level name steps aside.** The game's own "level by author" line is hidden while a hunt runs and comes back
  when it ends.
- **Start lights that sound like Trackmania.** Red and amber play the countdown beep on its own, on the same note, and
  the release plays it alone one step higher. The beep's harsh top end is filtered off, so it no longer rasps in the
  ear. Two settings move the beep up or down and set how far above it the green beep is.
- **A clean start.** A new hunt empties the chat and closes the last run's report.
- **Turn ATH off.** A new setting switches the whole mod off in game: the purple button leaves the play menu, the
  menu, the toolbar and every hook go with it, and turning it back on brings it all back without a restart.
- **Settings that are yours.** Duration, penalty time and RTM are gone from the settings - the gamemode decides them
  now, and its rules on the Play page let you change them per hunt. In their place: sounds on or off, their volume,
  and a button that deletes every recorded run for a fresh start.
- **Level Summary with Up Next.** Between levels, the level you just played and the one up next stand side by side
  as two cards with an arrow between them, not too big, in the middle of the screen - the next one with its author and
  gold times and a "Prepare yourself!".
  Under them the medal counts, then the run so far. Everything fades in together, then one thing after another with a
  short pause between: the stamp, landing with a short thud like a drum, the medal counted in, and the clock. It has
  a sound setting of its own, Summary Stamp. The medals sit in the
  middle, the time left under them. Both cards are rounded on every corner and show the level's whole picture across
  their top, the text on a solid panel under it. The stamp on the picture says how the level ended, so the text does
  not say it again; values stand big and in color beside small gray labels, and the attempts, crashes and time spent
  share one line. Every level in the run so far shows the medal you took on it, in a column of its own, under headings
  for Level,
  Status, Highest Medal, Attempts and Time spent.
- **A sound for every medal.** Taking the author time plays a soft chord rolled up an octave, a new gold a shorter
  one - once per finish, however often you respawn after it. Quiet and dry, so the hundredth one does not grate.
- **The Run Bar cheers along.** A new author medal turns its count green for a moment and lets it settle back - once
  the level summary has counted it in, so the bar never gives the summary away.
- **Skip where you look.** The bar's right column is the Skip button itself, with what the next skip costs on it,
  and Broken under it. The controls that slide out are only the run's now - Pause, Restart, Stop - and every button
  is a plain one with only its symbol in color.
- **Splits you can read.** Every time in the splits now has the time it is measured against right under it in the
  same cell, small and grey, and the same for the speed - so a red number says what it lost to. A checkpoint you have
  not reached yet
  shows only the grey time to beat: your fastest finish, or your best at each checkpoint until there is one. The
  columns stand further apart, and the difference column is "+/-" now. Two buttons beside Splits pick what they
  show, and so do Split Rows and Split Columns under HUD in the settings: which checkpoints - All, Adjacent (the one
  driven last, the one you drive at and the next), Driven, Last (big) or None - and which numbers - Full, Time,
  Delta, Speed (with how many km/h you are off) or Compact (each number over its difference). In All, a level with
  lots of checkpoints shows seven at a time, the part around your car, moving along as you drive - no scrollbar, and the
  finish always under them.
- **The Warning Frame.** The Run Bar and the Level Card glow at the edge when the end of the run comes close: yellow
  when time gets short, red once a penalty skip would end the run, blinking red through the last ten seconds, and
  orange in overtime. No glow while there is time to spare.
- **ATH in the pause menu.** Press Escape or Start during a run and the game's own pause menu has ATH's buttons
  right above Continue, each in its own color: ATH Menu, Quick Reset, then Pause, Restart and End Hunt as icons
  side by side, then Skip and Broken side by side. Skip says what it costs right now - "Skip: Free" in the color of
  the medal that made it free, "Skip: -5:00" with a skull, or "Skip: Ends run". Each one is greyed out when it makes no
  sense right now, like Skip in overtime. The purple ATH Menu button is there in every level, hunt or not, photo
  mode included. Quick Reset says On or Off and flips right there. The clock runs on while the menu is open, but Skip
  and Pause
  hand that time back - looking for the button costs you nothing.
- **Quick Reset.** On by default: after the author time, respawn and the next level comes. Switch it in the pause
  menu or in the ATH Menu. Turned off, a respawn only respawns and ATH Skip in the pause menu
  moves on.
- **Keep driving after the author time.** The race results after an author time read **Grind This Level**, **Next
  Level** and Quit, side by side - Grind in a calm blue, Next Level in the author color. Pick Grind and the level stays
  yours to drive, with the clock stopped and nothing counted - no attempts, no crashes. Next Level has the focus, so
  respawning twice or respawn then A both move on. The finish panel goes once you respawn, the running time comes back,
  and the start lights count you in without an attempt number.
  ATH Skip in the pause menu when you are done with it.
- **A break you can end with a controller.** A on the Break Screen presses Resume.
- **When the level came out.** The Level Card shows the day a level went up on the workshop and how long ago that
  is - "2024-03-12 (2 years ago)" - under the author. Levels from your own playlists have no date to show.
- **One card for the level.** The splits now fold out under the Level Card instead of sitting in a window of their
  own, and a small Show/Hide button next to their heading folds them out or away. The card is one shape of three
  blocks against the right edge, each as wide as it needs: the level - its name, author, date, attempts and time
  spent, with its whole picture beside them - then the medals, then the splits. It grows and shrinks with them, no
  scrollbar, and can be dragged anywhere and stays where you put it. A button beside the attempts switches the
  layout: Full, Compact - the picture tucks away and the medals drop their differences - or Auto, which is Full
  while you stand and after every respawn, and Compact once you have been driving for a moment and a half. The card
  shrinks toward its edge, and Mirror Level Card in the settings turns it around for the left side of the screen. Its
  buttons only show while the mouse is in use, and when time runs short the whole shape glows, not just its top.
  Under the level stand the medals, fastest time
  first, each time in its medal's color, and "You" with your best run. "You" starts
  at the bottom and climbs above every medal it beats, and each beaten medal gets a check. Once you have a time,
  every medal shows how far your best run is from it: green by how much you beat it, orange by how much you still
  need. A button beside Medals switches what the card lists: From Minimum - every medal from the one a free skip
  needs up, the ones the hunt does not need smaller and gray - Relevant, Next, Adjacent, All or None. HUD in the
  settings has the same choice. The whole card is a little smaller than before. Hide the Level Card and the same
  medals move into the game's live ranking instead, each with its picture and time, sorted in among the players.
  Only your screen shows them - nothing of it goes to the server.
- **The Skip button shows why.** Instead of "Free (AT)" it shows the medal that made the skip free, a blue Supercoin
  for a free skip, a red skull for a penalty skip and a white one when the skip would end the run. It looks like a
  button now, rises under the pointer and takes the controller, and a penalty reads in the clock's digital digits.
- **A cleaner finish.** "Level Completed" sits a little lower, with a green tick, and more room before the medal line.
  The medal is centered on its words, the rows are labelled just AT, You and Gold, and the times are in the game's
  own monospaced font.
- **Your own lobby is kept.** Starting ATH in a lobby you host with nobody else in it runs the hunt right there
  instead of leaving it for a new one.
- **Medal warnings that nag, not play.** The medal getting tight, about to be gone and gone sound like a radar
  detector rather than an instrument: plain electronic pips, more urgent each time, and quieter than the medal sounds,
  so they warn without taking over.
- **The clock speaks up.** Two soft notes when the run clock turns yellow, three urgent ones when the next penalty
  skip would end the run, and a countdown beep for each of the last ten seconds.
- **A penalty hurts.** A penalty skip plays the game's own "Blargh" from a crash.
- **A sad trombone for a lost run.** The skip that ends the run plays four notes sliding down, the last one held and
  wobbling.
- **Half time.** Two calm notes play once the run clock drops to half its start time, once per run.
- **The finish times line up.** Your time, the medal time and the difference stand in one table, label and value
  each in their own column.
- **A smaller Start Banner.** The attempt and the lamps are half the size, and closer together. The start lights
  sit an octave lower by default, with the green one a fifth above.
- **The finish says what to press.** An author medal completes the level, so it gets "Level Completed" in green on
  top; a gold medal is just "Gold Medal acquired!". Your time, in its own blue, and the gap to the author time take
  the place of the checkpoint count, which told you nothing at the finish. A new gold shows the author time on top,
  your time in the middle and the gold time under it, each medal with how far you were from it. The blinking prompt says
  what respawning does now, "play the next level"
  or "try again", with your own respawn key in orange.
- **The Start Banner holds still.** While the attempt number rolls over, the word "Attempt" and the lamps under it
  stay exactly where they are.
- **Fuller sounds.** Every tone is built from a stack of harmonics instead of the bare sine it used to be - it sits in
  the game rather than on top of it.
- **Medals instead of initials.** The rows are labelled with the game's own author and gold medal art.
- **The finish tells you what happened.** Where the game printed your time again, it now shows the medal you took and
  the one thing it changes: *gold acquired - you can now skip without a penalty*, *author acquired - respawn to
  continue*, or the face this mode makes when you miss, with how far off the author time you were. Each medal is the
  game's own art with its name beside it, and nothing is announced twice: the toasts that used to say the same
  thing in the opposite corner, while the finish panel was coming up, are gone.
- **A broadcast bar, not a panel.** The Run Bar is one slim band pinned to the top center, in three columns: the score
  on the left, the hour big in the middle, what a skip costs on the right, and the timeline under all three.
- **The hour comes first.** It used to be the mod's crest - a picture that never changed, in the one place your eye
  keeps going back to. The clock is there now, big, as a digital display with the live dot beside it.
- **Skips have a skull.** Penalty skips are counted next to the game's own skull emote - on the bar, the level summary
  and the results -
  instead of a star that read like a reward.
- **A gold you own stops being a target.** Once the gold medal is in the bag, its time comes off the bar and "taken"
  takes its place. The number cannot change any more; the author time is the only thing left to drive at.
- **Your best splits, before you finish.** A checkpoint you have not reached yet shows the time to beat there, and a
  respawn no longer throws away what the attempt before it drove.
- **Your splits, and they stay put.** Every checkpoint of the level is listed down the left of the screen: when you got
  there, how far ahead or behind your best run on it you were, and how fast you went through. The game already tells you
  this - for one second, in a popup that is gone before the next corner. One checkpoint lost is a mistake; three in a
  row is the wrong line, and that is only visible if the list stays on screen. Every checkpoint has its row from the
  start, so nothing shifts under your eyes while you are reading it. It is built like the bar - same panel, same cut
  corners - and slides in from off the edge of the screen rather than appearing there. Off in the settings if you would
  rather not have it.
- **The checkpoint you are driving at counts up.** The row you are heading for runs live against your best, and freezes
  on the time you actually went through with - so the answer arrives at the checkpoint rather than a row later.
- **Splits that survive a respawn.** Until you finish a level, you are measured against the best each checkpoint has
  ever been driven - so a level you have never finished still has a reference, and resetting out of a bad run no longer
  takes the whole column with it. Once you finish, your fastest finished run is the reference. If you have driven the
  level before on this machine, your
  saved replay is the starting reference, so the first attempt of a hunt already has one.
- **Gaps without the zeros.** A gap reads `+0.042` or `-1:02.345`, the way Trackmania writes it - minutes and hours
  only show up when there are any. The same goes for every gap in the mod: splits, finish, leaderboard and summaries.
- **A dot that says it is live.** Beside the clock, blinking once a second the way a recording light does, so a running
  hour looks different from a stopped one at a glance. Pause, and it becomes a pause sign and the whole clock blinks
  yellow.
- **Minutes you can count.** The timeline under the Run Bar has a notch for every minute of the run.
- **The bar shows where the hour went.** Not a fill any more but a run of blocks along the bottom edge, one per level,
  as wide as the level took and coloured by what you got out of it - author, gold, free skip, penalty. Skips you paid
  for sit on the end in red. What is left over is what you have left. In Survival the bar grows with every time bonus.
- **Splits you can read.** Every column has a header, the list says what it compares against, the checkpoint you are
  driving at is highlighted, and the window is always wide enough that nothing overlaps.
- **The buttons are in a drawer.** Move the mouse and the Run Controls slide out under the Run Bar; leave it alone and
  they slide back in. They come in two groups: SKIP with a big Skip and a smaller Broken, and RUN with a big Pause,
  then Restart and Stop. Each button is its symbol and its word, sized by how often you need it.
- **Buttons you can tell apart.** Each one is its symbol with its word underneath. Symbols alone turned the row into
  five identical boxes, which is fine for a transport bar you use every day and no help at all for five presses an hour.
- **Proper icons.** The symbols are a real icon set now rather than shapes drawn by hand, so the five buttons carry the
  same weight of ink and sit at the same size instead of each being whatever its shape happened to fill. Restart looks
  like restart, too, and not like a second skip button pointing the other way.
- **Chunkier icons.** The symbols are bolder and a little bigger, all drawn in one weight, and still take the color
  of their button. Close and Exit Menu are a plain X.
- **Half the drawer.** The buttons are half the size they were. They are pressed a handful of times an hour and they
  were covering a third of the screen to be available for it.
- **Adjust UI.** First on the Play page, above Singleplayer, as a button under HUD in the settings, and on the Start
  Window. It starts no hunt: a window holds every HUD setting, and a made-up hunt on the level you drive shows each
  change on the Run Bar and the Level Card. Its Simulate buttons, side by side like a stream deck, respawn you so
  the start lights count down like on any attempt, and switch on Low Time, Skip Ends Run, Last Minute, Last 10 Seconds,
  Overtime, a Break, Gold Taken
  and Author Taken, so you see and hear how the HUD does when it counts. The made-up clock really counts down from
  where the button puts it, warns and sounds the way a hunt's does - the warning tones, the last minute's clockwork,
  the last ten seconds' beeps - and starts over from there when it reaches zero. Preview Recap shows a recap to look at,
  Mythic left out so it
  stays a surprise, and there it only has Close Recap. Preview Level Summary shows the summary between two
  levels for the level you are on, with a made-up run so far under it; a click or Escape closes it. From the main menu
  Adjust UI opens a private lobby with
  day-long rounds, and Done takes you back to the main menu. In a lobby or a hunt it opens right there, and Done
  closes it. On the Start Window it stops the Autostart countdown, and Done brings the window back with the countdown
  starting over.
- **The HUD settings in four parts.** Under HUD in the settings and in Adjust UI, the Stopwatch - the race timer
  ATH draws in the middle - the Checkpoint Splits, the Run Bar and the Level Card each have a heading of their own. Each
  starts with a
  switch that turns it off completely, the same as the ATH dropdown in the top bar, which now has the Stopwatch too
  and remembers what you switched off. Each has a Scale, which makes the whole thing bigger or smaller, and a Font,
  which only changes its text; the Stopwatch now has an Offset X and Y as well. Each part ends in a Reset button that
  puts only its own settings back to their defaults.
- **Put the Run Bar where you want it.** Under HUD in the settings - ATH's own and the game's mod settings alike - a
  little screen shows every place the bar can take, each in the shape it takes there - click one. Point at it outside
  a hunt and a made-up Run Bar shows on screen where it would be, so you see your pick at once. A lying bar hugs the
  top or bottom edge, a standing one the left or right edge: one band with the timeline along the edge, and on it the
  medals with their counts beside them, the clock, Skip with its cost and Broken. The Run Controls come out of it under
  the clock as a tab of the same band, with bigger buttons. The standing band is slim - only as wide as a medal count
  and the skip - and bulges out around the clock; its Run Controls slide out under the bulge, one under the other. A
  corner square wraps the bar around that corner
  as an L, score and clock along the edge and the skips down
  the side. Offset X and Y move it from there, pixel by pixel. The Run Controls always slide out away from the edge, and
  every count is in the clock's digital digits, whichever layout you pick.
- **See through the HUD.** The Run Bar and the Level Card each have an opacity slider for their background, and the
  number is what you get: 100% is fully solid, the default 82% the see-through it always had. The text stays as
  solid as it was.
- **Settings that say what they do.** Point at any setting in the ATH Menu, or move the controller onto it, and a
  card on the right says what it does - the same words as the game's mod settings, for every setting alike.
- **Settings in tabs.** The settings and the gamemode setup each sit in a folder with tabs - General, Sound, HUD,
  Community and Developer; Players, Levels and Gameplay. The open tab grows into the folder, the others
  stand behind it. Click one, or flip through them with LB and RB on the controller or Q and E on the keyboard - the
  hint bar at the bottom shows them as soon as a page has tabs, and the controller never stops on a tab itself.
  Start Hunt and the Gamemode block stay under the folder of the setup. The game's mod settings show ATH in the same
  tabs.
- **The code of every run.** The RULES card of a run's recap - in the History too - always shows its rule code with
  a Copy button beside it, so you can play the same rules again or hand them on. A run from before codes says so.
- **Saved gamemodes that no longer work.** A saved gamemode whose code this version cannot read any more wears the
  Broken symbol in red, and its card says to delete it and save the rules again.
- **No falling out of a page.** On Settings and in the gamemode setup, the d-pad and the stick stop at the page's
  edge instead of dropping you back on the menu's rail. B is the way out.
- **A Start Hunt that fits.** The Start Hunt card is tall enough for its title and why it is gray, instead of
  squeezing both against its edges.
- **Room for the code buttons.** Use Code, Copy Code and Paste Code sit in a row of their own under the code field.
  And on every button with an icon, the word now stands in the room right of the icon, shrinking if it has to, so
  the two never run into each other.
- **Every sound on its own slider.** The Sound settings list every sound ATH plays, grouped by what it has to say,
  each under its own name behind a line, with a Play button beside it, Enable Sound and a volume slider - the game's own
  sounds ATH
  borrows too, like the "Blargh" and the menu clicks. Moving a volume plays the sound at it, so you hear what it is
  for. Enable All Sounds and Master Volume sit on top.
- **A sound for a free skip.** A skip that costs nothing - on the skip medal, with a free skip, or in a hunt without
  a clock - plays three quick light notes up, the cheerful counterpart to the penalty skip's "Blargh". It has its
  own row in the Sound settings.
- **Autostart.** Turned on, the Start Window counts down in its Start button and starts the hunt by itself - 5 seconds
  to 10 minutes, 30 by default. With Show Tutorial on - Skip Tutorial before, the other way round - every page of the
  tutorial counts down in its Next button first and turns by itself, Are You Ready? in its Ready button. Any button
  still goes on at once, and Back stops
  the countdown until you go forward again.
- **Reroll.** Do not like the first level? Reroll beside Start sends it back and puts the next one from the same pool
  in its place - three times a hunt unless the gamemode says otherwise, and the button says how many are left. There
  is no way back: a level rerolled
  away never comes back in that hunt. The levels a reroll would bring are downloaded while you read the window, so
  their pictures are there at once - together with the first one, four levels, never the same level twice.
- **Rerolls, the finish and the pause are rules now.** The gamemode setup can switch Rerolls off or give a hunt
  1 to 10 of them, three by default. Pause at Finish says which finish stops the clock until you respawn: any
  crossing of the line, even with a checkpoint missed - the default -, only one with every checkpoint, or none at all.
  And ATH Pause can be set to Never, for a hunt without a single break. All three are part of the rule code: a code
  only grows a word for them when they differ from the defaults, so every code shared so far still means the same.
- **Tidier settings.** The start lights' tuning, Live Times, the Casual playlist, Save Playlist on Run End and the
  two help buttons left the settings - and no empty heading is left behind in the game's mod settings, and the Lobby
  Name lives in the gamemode setup only. The Developer tab warns
  before you touch the server addresses. Every setting is one that turns something on - Enable Sound, never Disable.
- **Debug Logs.** A new switch in the Developer tab, off by default. Off, ATH writes only its warnings and errors
  into the BepInEx log; on, it writes everything it does, so a problem can be traced when you send the log along.
- **A real break.** Pause now puts up a Break Screen over the whole game: the level's picture, its times, your
  attempts, the time left and your splits. Nothing can be driven behind it - not by you, and not by a level that
  drives itself, so an AFK map cannot finish while you are away. Resume counts down from three, which does not cost
  you any time, and the level starts over with a fresh attempt. Pause only works while a level is being raced.
  The break opens with the game's own pause menu over the level's picture, Pause turned into Resume, so the
  settings are one click away. Close it and the Break Screen is there; Escape brings the menu back. And opening the
  settings during a level takes a break by itself, so nothing finishes behind them - the time in the menus goes back
  on the clock. In the ATH Menu a break puts Resume wide over the run's controls, with the focus on it, and pressing
  it closes the menu for the countdown.

### Between levels

- **A level summary** with the level's thumbnail, your time against the author's, how many tries it took, how long you
  spent there - and the run so far next to it.
- **A clear finish line.** The medal sits above its name, the name in the medal's color, in a smaller type.
- **A level summary about the run.** The thumbnail sits on the left with the level and how far you beat or missed
  the author time beside it - green when beaten, orange when missed. Below it, big, your medals and the time left,
  then the run history.
- **Level pictures as card backgrounds.** On the level summary, the level just played and the one up next each fill
  their card with the level's picture, which fades into a solid panel behind the text so every line stays readable.
  The three medal counts under them now sit exactly under the middle of the screen, and the whole screen sits a little
  lower under an "AUTHOR TIME HUNTING" title in the mod's purple.
- **More of the picture.** The panel behind a card's text lets the level's picture shine through.
- **A wrong level is covered, not shown.** When the lobby loads something other than the level the hunt asked for -
  its own Level A-05, say - the mod's picture now covers it with an orange "WRONG LEVEL" badge, which level did not
  load, and a note that a replacement is being drawn, until the hunt is back on track.
- **Every level gets its stamp.** The level summary presses a stamp onto the level's picture with how it ended:
  SUCCESS with the medal you hunted, a medal skip named after its medal - GOLD SKIP, SILVER SKIP - with that medal, in
  its color,
  FREE SKIP, FAILED with a skull, or an orange BROKEN. A broken level's picture is dimmed under it - written off by the
  Broken button or because its medals are impossible - with "time refunded" under it.
- **The score, counted.** The medal counts and the clock on the level summary are the run bar's digital display now.
  First the level's medal: a "+1" stands beside its count, slides into it and lights it up, with a soft chime. Then
  the clock: a penalty skip shows "-5:00" next to it, a broken level the time it gives back, like "+12:32", a Survival
  time bonus "+3:00" - which slides into the clock while it ticks to the new time, lighting up red or green for just
  that moment. The Run Bar keeps the old medals and time until then, so it never gives the summary away.
- **The run so far as a stack.** Under them, the run is a stack of small level cards - picture, name, author, result,
  tries and time - newest on top. The level you just played is set apart at the top and drops onto the stack as the
  screen fades in.
- **Medals on the level summary.** The run so far shows the same author, gold and penalty medals as the overlay
  while driving, instead of a line of text. Long results like "Free Skip" shrink to fit instead of being cut off.
- **Challenge History** keeps every hunt this machine has recorded, so you can go back and look at a run instead of
  remembering it. A run picked in the full menu opens its Run Recap as a page of that menu, under the same title, and
  ⏪ Back leads to the History again - the menu stays open.
- **A run report in cards.** When the run is over, your author, gold and penalty counts sit on three tiles in the
  middle, and the Overview groups the rest into cards - Time, Effort and the run's records - with every value right
  next to its label instead of across the window. Levels and past runs are tiles you click anywhere on, a level opens
  with its thumbnail beside its name, and a past run shows its medals as pictures instead of "0 / 0 / 0" - in the
  report and in the menu's History alike. The records name the mapper who haunted you: whose levels came up most
  often, beaten or not.
- **Trophies.** The report now opens the way a party game ends a round: the medals count up from zero, then the
  run's trophies are turned over one card at a time, each with a cash-register cling a step higher than the last.
  The trophies for what went well: Overtime Hero, First Try, Hot Streak, Photo Finish (your closest author time),
  Crushed It, Speedrunner, Top Speed, Spotless (taken without a crash), Never Give Up (taken after ten attempts or
  more) and Fan Club. Then the fun prizes for the rest: So Close (your nearest miss), Runner-Up (only the skip
  medal), Time Sink, Stubborn, Skip Happy, Written Off, Haunted (the mapper whose levels got away), Crash Test Dummy
  and Wheel Collector. Only what actually happened gets a card. A card shows the levels it was earned on - up to four
  thumbnails sharing its picture, and how many more there are. Press it for those levels, then a level for its page,
  with attempts, crashes, time spent and a **Play Level** button once the run is over. The show plays once per run -
  open the recap again, or a run from the Challenge History, and everything is already there, without a sound.
  Trophies are saved with the run, so a recap opened from the Challenge History has them too, along with its
  records and the medals it was hunting.

### Fixed

- **A gold you never skipped is not a gold skip.** A level that ends the run on gold, without a skip, now says
  Incomplete instead of Gold-Skipped.

- **Time Wasted means time wasted.** The recap's Time Wasted only counts the time on levels you penalty skipped in
  the end. A level you beat, or skipped for free, was worth its time.

- **Rounds a day long in every hunt lobby.** A lobby ATH opened for a hunt of your own kept the server's round timer,
  so a long hunt could have the round run out under it. Every lobby ATH opens now sets its rounds to 24 hours, like
  a Community Hunt's lobby always did.

- **No start lights on a level you are leaving.** With Quick Reset, the respawn after an author time showed the
  attempt and the start lights once more while the next level was on its way. They now only show while the hunt
  drives the level - between levels and on a level being left, nothing counts down.
- **A tie is enough.** A run that matches the author time to the millisecond now takes the medal. A fraction of a
  millisecond the clock does not show could cost it before.

- **No error right after the game starts.** Downloading the next hunt's first level ahead now waits until Steam is up,
  instead of failing once in the log before it.

- **No more stall on the finish line.** The game rewrites its whole replay file on every personal best, right as you
  cross the line - on a big file that is a second of frozen screen. During a hunt that write now waits until the
  level is over.

- **Penalties stay where you took them.** A penalty skip puts its red block right behind the level it was taken on,
  instead of at the end of the timeline, where the next level slid over it.

- **Restart and Stop want to be held.** A stray click no longer throws a hunt away: Restart, Stop and End act only
  once held for a moment - in the Run Bar, the Control Panel and the game's pause menu, with the mouse or the
  controller. The button fills up while you hold it, and a short click tells you to hold it.
- **The mouse wheel scrolls the menus properly.** One notch used to move half a line, so getting down the Play page
  took a lot of wheel. Now it moves three and a half.
- **The controller goes where you point.** Right on Normal in the gamemode cards goes to Classic, not down to Casual.

- **Fewer frog messages in the way.** Run over, overtime, time running low and a missed checkpoint no longer pop up
  over the Level Card - the Run Bar, the finish panel and the sounds already say so.

- **Overtime author times end the run.** An author time taken in overtime ends the run on the next respawn, with
  Quick Reset on or off - no more skipping to the next level first.

- **The history lives in the mod's own folder.** Your past runs are kept in Zeepkist's Mods folder
  (`%AppData%\Zeepkist\Mods\AuthorTimeHunting\history.json`) instead of between the BepInEx config files. A history
  in the old place is moved over the first time you open it.
- **Readable with light themes.** Every ATH window, menu and overlay has a light version now and picks it whenever your
  ZeepSDK theme is a light one: dark text, deeper medal, name and status colors, light panels and buttons. No more
  light on light. Light windows also let less of the race through, so it cannot drown the text. The times drawn over
  the race itself stay as they are.
- **No more frame drop at the start of a run.** While a run still had its free skip, the Skip button looked for the
  game's Supercoin picture every single frame and never found it - which could halve the frame rate, and the button
  showed a blue dot instead of the coin. ATH now loads the picture the way the game's chat does, so the Supercoin is
  there from the start, and if it ever is not, it looks again only every ten seconds.
- **The level picture is there right away.** The start window and the loading screen waited for the game to load a
  level before they could show its thumbnail, even though ATH had downloaded it long before. ATH now reads the picture
  straight from the downloaded level, so it is there as soon as the download is. And the level ATH picks for your next
  hunt while the game starts up is really downloaded now: Steam often is not ready that early, the download failed, and
  ATH never tried again. It now tries a few times, seconds apart.
- **Levels with impossible medals skip themselves.** A level whose gold time is faster than its author time - most
  often a gold time of 0 - can never hand out its medals in order, and the timer showed no medal for it at all. ATH
  now writes such a level off as broken the moment its first round starts, exactly like the Broken button, and says
  why.
- The finish verdict no longer stays on screen through the next attempt after you respawn. It goes with the countdown of
  the attempt after it, whatever the last one did - claiming an author time and respawning used to leave it up.
- **A restarted run no longer loads the level you just left.** Swapping a broken level out, or adding one to the
  playlist, told the lobby to move on before the server had the new playlist - so it moved on to the old one. The skip
  now waits for the playlist to land.
- **Toasts read at a glance.** The colour is on the toast rather than on its words, which is the only way one gets read
  from the corner of your eye at speed.
- **The medals stay medals.** From the second level of a hunt onwards, every medal in the bar turned into a plain
  coloured dot and stayed that way for the rest of the run. The mod now keeps its own copy of the game's medal art, so
  loading a level cannot take it away again.
- **The Start Window can no longer trap you.** It gives up after thirty seconds with nothing happening, and Start now
  skips the wait. Escape no longer closes it - it opens the game's menu, and closing the window started the hunt
  before you were ready.
- **No more loading screen you cannot get out of.** Some levels are filed under a different name than the one they
  answer to, and the hunt read that as a level that had failed to load - so it swapped it out, restarted, decided the
  same thing again, and left you watching the same level load forever. It now recognises the level it asked for.
- **The medals on the clock stay medals.** From the second level of a hunt onwards the author and gold rows lost their
  art. They keep it now, on every level.
- **Playlist Run plays your playlist.** Starting a Playlist Run forgot the playlist you picked, so the hunt ended at
  once, put up an empty recap and left you without controls. It now drives the playlist you picked - and a hunt that
  ends before its first level no longer shows a recap or keeps the controls.
- **A hunt that cannot find its first level ends instead of hanging.** When the random playlist failed to come together,
  the mod kept waiting for a level it never had. It now tells you and stops the run.
- **Starting from a lobby works every time.** Leaving a lobby to open the hunt's own could happen faster than the
  game forgot the old one, so the new lobby was taken for a foreign one and the start was cancelled. A start could also
  try to open the lobby before the server knew who you were, which failed inside the game and left ATH unable to start
  again. Both are waited out now.
- **A cancelled start stays cancelled.** Leaving a hunt's lobby while it was still being set up left the start waiting
  in the background, and the next lobby you joined - anybody's - got a hunt started in it. A hunt now only ever runs in
  the lobby ATH opened for it: leave that lobby and the start is cancelled, or the running hunt ends.
- **The first level is the one ATH drew.** On a fast PC, a hunt started from the main menu sent its playlist before the
  server would take another one, and the server quietly kept the lobby's default level instead - so the hunt opened on
  "Level A-01" and spent its next levels trying to swap it out. ATH now waits until the new lobby will take a playlist,
  notices when the server turns one down, sends it again, and only moves the lobby on once the server has it. It also
  keeps its own copy of the playlist and checks it against every playlist the server sends back - when the two differ,
  the next skip sends the playlist again first.
- **No more "Start cancelled" on a second start.** Starting again right after leaving a hunt could mistake the old
  lobby,
  which the game still remembered for a moment, for the new one - and then call the start off when the new one turned
  up.

### Also

- The ATH Menu shows the version you run under its title, so a bug report can say which one it was.
- Everything scales off your screen, so the UI is the same size on a laptop and on an ultrawide.
- The mod's panels are back at the game's own text size. They had been drawn a third smaller than everything around
  them, which was a squint you should not have needed.
- Every setting in the menu, where settings go - the same ones, with the same names, as the game's mod settings.
- The ATH dropdown in the top bar shows and hides the Run Bar and the Level Card with real checkboxes; the settings
  live in the ATH Menu. Above that, "Quickstart Hunt" starts classic ATH straight away, without
  opening the menu first - it is there whenever no hunt is running - and "Challenge History" opens the menu right on
  every hunt this machine has recorded.
- The button icons are Kenney's Game Icons (CC0), with Bootstrap Icons (MIT) where Kenney has no symbol and for the
  trophies' symbols.
- Every ATH window is slightly see-through, so the race stays visible behind it.
- ATH's own leaderboard window is gone. The game's leaderboard is the one to read.
- ATH no longer writes into the chat or the server message block at all. The bar and the menus say everything, so the
  lobby's chat stays the lobby's. The two settings that used to switch between them are gone with it.
