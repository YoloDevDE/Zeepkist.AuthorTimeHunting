# Changelog

The release workflow reads the section matching the `v*` tag being released and sends it to mod.io as the changelog. No
section, no release - so write one before tagging.

These are patch notes, not commit messages. They are read on the mod page by people deciding whether to install the
thing, so write for a player: what they will see, what they can now do, and what it feels like. Group them under
headings, lead with the big one, keep the internals out of it.

## 2.0.0 - The Overhaul

Author Time Hunting started as a chat bot. You typed a command, the mod typed back, and you read your hunt in the same
little box the lobby was arguing in. Every version since has been an attempt to say more in a place that was never built
to say anything.

This one stops trying. ATH now draws its own game.

### A game, not a command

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
  under the pointer or the controller shows a card beside it that says what it is. Click it or press A to go in; the
  controller then starts at the top of the page. On Play, the categories come next, each with a card of its own, then
  the modes of the one you point at, then a card with a picture, what the mode is about and all its rules. Click a mode
  or press A and it starts; a mode that drives a playlist asks for the playlist first and starts once you pick one. B
  steps back one column at a time, and so does left: from a mode back to its category, from the categories out to the
  rail. Right goes in the way A does, from the rail into a page and from a category to its modes, but never starts a
  hunt: that stays with A. The hint bar shows the d-pad for moving. The title and where you are sit at the top left.
  Normal, Classic and
  the Author Time Hunting category show the mod's own picture on their card.
- **History in columns.** The runs stand in a list with a card beside it that shows the one you point at: what it
  came to and the rules it ran by. Press a run for its recap: Trophies, Overview and Levels on the left, the part
  you point at on the right. The controller reaches all of it, A on a level opens it, and B steps back one part at a
  time. Opening a recap no longer throws you back to the start of the menu.
- **Turning ATH off asks first.** Untick ATH enabled in the settings and a prompt asks whether you are sure, since the
  menu closes and only the game's General Mod Settings bring ATH back.
- **A softer look.** The menu has a font of its own, Barlow Semi Condensed, in place of the flat typewriter letters -
  only in ATH's menus, every other mod keeps its own. Behind it the picture shows faintly through a dark layer with a
  fine hex grid over it, instead of a black box. The title names its maker: by Hi Im Yolo.
- **You at the bottom.** A bar at the bottom of the menu shows your name with the author medal as your emblem, your
  best Author Time Hunt, how many hunts you played and how many author medals they took together, and whether
  GraphQL and the GTR backend are up.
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
  the hunt as a singleplayer hunt feels: the race timer counting
  down to the medal with the start lights, the finish verdict and the medal sounds, beeps through the last ten seconds
  of the clock and of a snipe window, the Level Summary after every level - with the team's medals and the hunt's clock,
  and a level the team took counts as yours - and
  the Recap at the end. The Run Bar shows the team's clock, score and what a skip costs, the Level Card the level
  with its Splits - and the host gets the singleplayer controls on both and in the pause menu: Skip, Broken, Pause,
  Restart and End Hunt, working on the whole lobby's hunt. Beside it sits the Team Panel: the team's medals and what
  the next level waits for on top, then a table of every player - names in their chat colors - with their best time on
  the level, the medal once they took
  it and their medals in the hunt, your own row lit - with their running times too, if you switch Live Times on.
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
          it in its own order, or in a new random one every run. No clock and every skip is free - the Run Bar counts the time you have played instead, and the
          hunt ends with the playlist's last level.
    - **Create Your Own** - the last card opens the Pre-Game Setup.
- **The Pre-Game Setup, step by step.** On top you pick the preset it starts from, from a list that opens under it,
  sorted under the same headings as the cards, the one in use checked - with the mouse or the controller. Under it sit
  the steps, one under the other, each behind a line. Every choice is a row of buttons - no checkboxes:
    - **Players** - singleplayer, for now.
    - **Levels** - random from a pool (any, unbeaten, uncharted, with medals), with repeats allowed or never, or a
      playlist. Once a playlist is through, the hunt ends, starts over, or starts over with only the levels you missed.
    - **Medals** - any medal from bronze to the world record, or **Any Time**: just finish, for levels nobody has
      driven yet. Whether a tie with it counts or you have to beat it. The medal under it that skips for free (or
      none), and the free skips you start with.
    - **Time Limit** - on or off. On, it brings the start time, overtime, the penalty per skip and a **time gain**:
      the time a medal puts back, the medal that earns it - the target, or any other, like Expert in an author hunt -
      and a **max clock** it cannot grow past, or none. A medal above the target pays only on the run that takes the
      target. Survival is this: 15 minutes, 3 back per author time, max 15.
    - **End** - never, after a number of medals, or after a number of levels.

  Every choice says under it what it does, in the same words the Start Window uses for the rules.

  Change any of them and the mode becomes **Custom (from Author Time Hunt)**, or from whichever preset you started on,
  and its rules on the Start Window say what you changed. Land on the rules of another preset and that one is named
  instead. Number fields are short, with what 0 means written after them, and the time limit's settings sit indented
  under it.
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
  history show the code too. The numbers in the setup move in fixed steps, so every setup has a code.
- **The medal you hunt is the medal you see.** In an Apex hunt the race timer, the finish, the Level Card, the Run Bar's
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
  The last page sums the mode up and shows the first level with its picture, its author and the times to beat. There
  is no countdown: the hunt goes when you press Start. Tick Skip the tutorial next time, there or in the settings, and
  the window opens on that last page. It closes when the game's loading screen takes over. Between two levels it says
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
  else's - a popup asks: **Unfinished run - Resume, Stop or Later?** The same question waits on the Play page until
  you answer it. Resume opens a fresh lobby with a start window of its own: the level you left, big, with your
  attempts, crashes, best time and time spent on it, then the run so far - levels, medals, skips, free skips left - and
  the time you have left. Then it puts you back on that level, with your medals, skips, attempts
  and the clock exactly where they were - the time you were away does not count. The lobby's playlist holds the levels
  you had already driven too, so a saved playlist still has the whole run. From someone else's lobby it leaves
  first and gives the game a moment before opening the new one. Should the level you left not come back, it stays in
  the run as broken, its time still on the clock, and the hunt goes on. Stop puts the run in your history, marked as
  aborted. A new hunt only starts once the old one is resumed or stopped.
- **Overtime.** This one is new, and it changes how a hunt ends: when the clock hits zero in the middle of a run,
  the hunt is no longer over on the spot. You are in **overtime**, like a tied game in Rocket League - the clock says
  OVERTIME, the Run Bar and the Level Card glow orange, and the run you are on still counts. Finish it under the author
  time and the medal is yours. The moment the author time is out of reach, or you respawn, the hunt is over - the race
  timer stops and says RUN OVER, and your next respawn brings up the recap. The last ten seconds before it beep
  once a second, so you hear it coming without looking, and a chord and a message say when overtime starts. Broken and
  Pause are off in overtime - they would hand back time the run does not have any more.
- **No more report in your face.** The run report used to jump into the middle of the screen the moment the clock
  ran out, finish line in sight or not. Now the hunt ends when you are done driving: the game's own gift jingle plays,
  the race timer says RUN OVER, a finish flag sits in the Run Bar, and the report waits for your respawn. The Run Bar
  stays where it is with the clock on zero. Under it, three buttons stay out for
  good: **Recap** opens the full report, **Restart** starts the next hunt, **End** ends this one. Nothing closes on
  its own.
- **The recap comes up over the race - trophies first.** When the run is over, the recap ends it the way a party game
  does: your trophies are handed out one at a time in the middle of the screen, each growing in with a cling a step
  higher than the last, the fun prizes after them. A or a click moves on, Skip or B jumps ahead. Then comes the
  overview, everything on one page that fits a 1080p screen: **Result** (the medals counting up), **Time & Effort**,
  **Rules** and **Records** side by side, every trophy as a card under them, and a card with all your **Levels**, a
  block in each one's color. No scrollbars anywhere; on a small screen the page still scrolls with the wheel or the
  controller. Every card can be pressed, with the mouse or the controller: a trophy opens the levels it was earned
  on, the levels card all of them, and a level its page. B steps back one page at a time. It stays until you press
  **Close**, a respawn too; respawn after closing and it comes back. **Full Report** opens the report with its tabs
  in the menu. The report, from the run or from the History, shows
  the mode and its code under the headline and the rules as a card of its own - a past run's rules come back from
  its code.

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
  as two cards with an arrow between them - the next one with its author and gold times and a "Prepare yourself!".
  Under them the medal counts, then the run so far. Everything comes in one after the other. The medals sit in the
  middle, the time left under them. Both cards are rounded on every corner, and the level's picture shows through the
  text panel more.
- **A sound for every medal.** Taking the author time plays a soft chord rolled up an octave, a new gold a shorter
  one - once per finish, however often you respawn after it. Quiet and dry, so the hundredth one does not grate.
- **The Run Bar cheers along.** A new author medal turns its count green for a moment and lets it settle back - once
  the level summary has counted it in, so the bar never gives the summary away.
- **Skip where you look.** The bar's right column is the Skip button itself, with what the next skip costs on it,
  and Broken under it. The controls that slide out are only the run's now - Pause, Restart, Stop - and every button
  is a plain one with only its symbol in color.
- **Splits you can read.** Every time in the splits now has the time it is measured against right beside it, small
  and grey, and the same for the speed - so a red number says what it lost to. A checkpoint you have not reached yet
  shows only the grey time to beat. The line above says what grey means: your fastest finish, or your best at each
  checkpoint until there is one. The difference column is "+/-" now. A level with lots of checkpoints shows ten at a
  time, the part around your car, moving along as you drive - no scrollbar, and the finish always under them.
- **The Warning Frame.** The Run Bar and the Level Card glow at the edge when the end of the run comes close: yellow
  when time gets short, red once a penalty skip would end the run, blinking red through the last ten seconds, and
  orange in overtime. No glow while there is time to spare.
- **ATH in the pause menu.** Press Escape or Start during a run and the game's own pause menu has ATH's buttons
  right above Continue, each in its own color: ATH Menu, Quick Reset, then Pause, Restart and End Hunt as icons
  side by side, then Skip and Broken side by side. Skip says what it costs right now - "Skip: Free" in the color of
  the medal that made it free, "Skip: -5:00" with a skull, or "Skip: Ends run". Each one is greyed out when it makes no
  sense right now, like Skip in overtime. The purple ATH Menu button is there in every level, hunt or not, photo
  mode included. Quick Reset says On or Off and flips right there. The clock runs on while the menu is open, but Skip and Pause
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
- **When the level came out.** The Level Card shows the day a level went up on the workshop, at the end of the
  author line. Levels from your own playlists have no date to show.
- **One card for the level.** The splits now fold out under the Level Card instead of sitting in a window of their
  own - a line sets them apart, and a small Show/Hide button next to their heading folds them out or away. The card
  grows and shrinks with them, no scrollbar, and can be dragged anywhere and stays where you put it. Once the author
  time is in, the card says "taken" for it, just like for gold.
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
- **Skips have a skull.** Penalty skips are counted next to a skull - on the bar, the level summary and the results -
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
- **Half the drawer.** The buttons are half the size they were. They are pressed a handful of times an hour and they
  were covering a third of the screen to be available for it.
- **Put the Run Bar where you want it.** Under HUD in the settings - ATH's own and the game's mod settings alike - a
  little screen shows every place the bar can take, each in the shape it takes there - click one. A lying bar hugs the
  top or bottom edge, a standing one the left or right edge: one band with the timeline along the edge, and on it the
  medals with their counts beside them, the clock, Skip with its cost and Broken. The Run Controls come out of it under
  or beside the clock as a tab of the same band, with bigger buttons. A corner square wraps the bar around that corner
  as an L, score and clock along the edge and the skips down
  the side. Offset X and Y move it from there, pixel by pixel. The Run Controls always slide out away from the edge, and
  every count is in the clock's digital digits, whichever layout you pick.
- **See through the HUD.** The Run Bar and the Level Card each have an opacity setting for their background. The
  text stays as solid as it was.
- **A real break.** Pause now puts up a Break Screen over the whole game: the level's picture, its times, your
  attempts, the time left and your splits. Nothing can be driven behind it - not by you, and not by a level that
  drives itself, so an AFK map cannot finish while you are away. Resume counts down from three, which does not cost
  you any time, and the level starts over with a fresh attempt. Pause only works while a level is being raced.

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
- **Broken levels say so.** A level written off as broken - by the Broken button or because its medals are
  impossible - gets its picture dimmed on the level summary and an orange "BROKEN" stamp pressed onto it, with
  "time refunded" under it.
- **The score, counted.** The medal counts and the clock on the level summary are the run bar's digital display now.
  First the level's medal: a "+1" stands beside its count, slides into it and lights it up, with a soft chime. Then
  the clock: a penalty skip shows "-5:00" next to it, a broken level the time it gives back, like "+12:32", a Survival
  time bonus "+3:00" - which slides into the clock while it ticks to the new time, lighting up red or green for just
  that moment. The Run Bar keeps the old medals and time until then, so it never gives the summary away.
- **The run so far as a stack.** Under them, the run is a stack of small level cards - picture, name, author, result,
  tries and time - newest on top. The level you just played is set apart at the top and drops onto the stack a moment
  after the rest has come in.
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

- Everything scales off your screen, so the UI is the same size on a laptop and on an ultrawide.
- The mod's panels are back at the game's own text size. They had been drawn a third smaller than everything around
  them, which was a squint you should not have needed.
- Every setting in the menu, where settings go - the same ones, with the same names, as the game's mod settings.
- The ATH dropdown in the top bar has two parts, UI and Settings, with real checkboxes: show and hide every window and
  flip every on/off setting in one click. Above them, "Quickstart Hunt" starts classic ATH straight away, without
  opening the menu first - it is there whenever no hunt is running - and "Challenge History" opens the menu right on
  every hunt this machine has recorded.
- A status screen for when a level will not load and you want to know whose fault it is.
- A Lobby Monitor under ATH > UI: a small window with the lobby's name, its players out of how many fit, and whether
  it is public or private - live, so a change shows the moment the server sends it.
- The button icons are Bootstrap Icons, used under the MIT licence.
- Every ATH window is slightly see-through, so the race stays visible behind it.
- ATH's own leaderboard window is gone. The game's leaderboard is the one to read.
- ATH no longer writes into the chat or the server message block at all. The bar and the menus say everything, so the
  lobby's chat stays the lobby's. The two settings that used to switch between them are gone with it.
