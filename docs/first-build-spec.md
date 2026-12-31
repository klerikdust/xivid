# First build specification

Draft for review, 29 December 2026. The plugin is built; the command line tool is not. Counts were measured on game version 2026.11.25.

## Goal

Play the opening story of Limsa Lominsa in Bahasa Indonesia, with every part of the text switchable on its own. The story is small enough to review line by line, and building it exercises every piece the rest of A Realm Reborn needs.

## Decisions

| Topic | Decision |
|---|---|
| Licence | AGPL-3.0-only instead of MIT, so we can adapt the in-memory engine of [FFXIV-Spanish-Patcher](https://github.com/JadeArkadian/FFXIV-Spanish-Patcher) v0.7.5, with credit |
| Translation | Drafted by AI, reviewed by nabil. Unreviewed lines are marked |
| Tone | Neutral narration, characters in their own style. See the [style guide](style-guide.md) |
| Names | Actions, items, jobs, places and characters stay in English, on every client |
| First content | Limsa Lominsa's main story, from "Coming to Limsa Lominsa" to "The Lominsan Envoy" |
| Holding a key to see English | Not in this build |

## Content

24 quests plus the opening scenes, before the story joins the other cities.

| Type of text | Lines | English words |
|---|---|---|
| Dialogue | 881 | 18,867 |
| Journal | 124 | 3,955 |
| Objectives | 82 | 520 |
| Choices | 63 | 183 |
| System messages | 25 | 477 |
| Opening scenes | 94 | 1,580 |
| Quest titles | 24 | |
| **Total** | **1,293** | **25,582** |

About 110 of the quest lines are repeats, mostly because "Close to Home" exists in two versions for different starting classes. 211 quest lines contain inserted values or markup.

Not included: idle NPC chatter, FATEs, sidequests, class quests and the interface.

## Switches

1. Everything on or off.
2. **Packs**, which decide what content is translated, such as *A Realm Reborn / Main story / Limsa Lominsa*. Each job's skills are a pack of their own, under the expansion that added the job, and its PvP skills are another. Buffs and debuffs are one pack per expansion, and so are the descriptions of duties. The window folds the packs by expansion and by group.
3. **Types of text**: dialogue, choices, journal, objectives, system messages, quest titles, skill descriptions, skill types and tooltip labels, the Actions & Traits window with the commands it lists, trait descriptions, buffs and debuffs, the blue magic spellbook, the other windows and menus, notifications and errors, duty descriptions. A client that is not in English has one more: English skill names.
4. Reviewed lines only.
5. Mark drafts on screen, which puts a small symbol before each unreviewed line.

A pack that is off is not opened. When nothing is on, the plugin installs no hooks and leaves the game alone. Changes apply without a restart, but text already on screen changes only when the game draws it again.

## Parts of the project

```
corpus/arr/main-story/limsa-lominsa/   pack.json, and one .jsonl file per quest
src/Xivid.Core/                        pack file format and text types
src/Xivid.Cli/                         command line tool
src/Xivid.Plugin/Engine/               the only code that touches game memory
src/Xivid.Plugin/Packs/                finds, opens and switches pack files
src/Xivid.Plugin/Windows/              settings and line viewer
tests/
docs/
```

`Xivid.Core` contains no game or Dalamud code. The engine knows nothing about files or windows, and the windows never touch game memory. Adding more quests needs only a new corpus folder. Other kinds of text, such as items or the interface, also need a rule that tells the tool which columns to read.

## Corpus files

One line of text per row, so a review shows exactly what changed:

```json
{"key":"TEXT_MANSEA001_00107_BADERON_000_5","src":"568ca2f2ed139174","status":"draft","text":"Namaku Baderon, dan kedai paling ramah sejagat ini namanya Drowning Wench."}
```

- `key` is the game's own name for the line. It also gives the type of text and the speaker.
- Skills have no such names. Their files are named after the game's lists, and `key` is the row number:

  | File | What it translates |
  |---|---|
  | `ActionTransient.jsonl` | actions, PvP actions, and the skills that pets use on their own |
  | `ActionComboRouteTransient.jsonl` | PvP combos |
  | `CraftAction.jsonl` | the crafters' own actions |
  | `TraitTransient.jsonl` | traits |
  | `Status.jsonl` | buffs and debuffs |
  | `PetAction.jsonl`, `BuddyAction.jsonl` | orders to a pet and to the companion chocobo |
  | `AozActionTransient.jsonl`, `AozActionTransient.Details.jsonl` | the blue mage's spellbook: the story of a spell, and its type, aspect and rank |
  | `XBMPet.First.jsonl`, `XBMPet.Second.jsonl` | the two skills of each beastmaster familiar |
  | `Addon.SkillTooltip.jsonl` | the labels in a skill's tooltip, such as range and cast, and the unit after a time |
  | `ActionCategory.jsonl` | the type of a skill |
  | `GeneralAction.jsonl`, `BgcArmyActionTransient.jsonl` | general actions such as Sprint and Teleport, and orders to the squadron |
  | `Addon.ActionsWindow.jsonl` | the tabs, headings and messages of the *Actions & Traits* window and of the two small windows it opens |
  | `ClassJobActionUICategory.jsonl`, `ClassJobActionUICategory.Details.jsonl` | the headings that group the skills in that window, and the sentence under some of them |
  | `MainCommandCategory.jsonl` | the groups of main commands, which the game's main menu uses too |
  | `MainCommand.jsonl`, `ExtraCommand.jsonl` | what the main commands and the extras in that window do |
  | `MainCommand.Names.jsonl`, `ExtraCommand.Names.jsonl` | the names of those commands, which the main menu and the hotbars show too |
  | `BgcArmyAction.jsonl`, `Perform.jsonl` | the names of the orders to the squadron, and of the musical instruments |
  | `Addon.jsonl` | the texts of all other windows: titles, tabs, buttons, settings, help and questions |
  | `ContentFinderConditionTransient.jsonl` | the description of a dungeon, trial, raid or other duty in the Duty Finder |
  | `LogMessage.jsonl` | what the game reports in the chat log and on the screen |
  | `ConfigKey.jsonl`, `Hud.jsonl`, `AddonTransient.jsonl`, `ItemUICategory.jsonl` and about 60 more | smaller lists that those windows show, such as keybinds, parts of the HUD, gamepad hints and kinds of items. `Lists` in `Corpus.cs` names them all |

- Skills that several jobs share, such as role actions and limit breaks, are in `corpus/arr/skills/role-actions/`, and the PvP ones in `corpus/arr/pvp/role-actions/`. No line is in two packs.
- `Addon` is the game's list of interface texts. The rows in `Addon.SkillTooltip.jsonl` are the ones the game's tooltip code asks for, so other windows keep theirs. The game puts most of them in again each time a tooltip opens. Three are part of the window's layout, and the game puts them in only once after login: *Acquired*, *Affinity* and *More: Ctrl+Alt*.
- The windows that the main menu and the extras open are in `corpus/arr/interface/`, one pack per group of that menu. `windows-shared` has the texts that several groups use. Notifications are two packs, `messages` and `errors`. The rows of `Addon` were chosen by the layouts of those windows and by the rows between them, so windows outside that menu, such as shops and the market board, are still in English.
- The texts of the Duty Finder, its settings, its confirmation and queue windows and the Raid Finder were found in the game's code: every row of `Addon` that the functions of these windows ask for is translated. The names of categories and roulettes are in `ContentType`, `ContentUICategory` and `ContentRoulette`, and "Disciples of War or Magic" and the like in `ClassJobCategory`. The names of duties stay in English.
- The commands of the right-click menus are in `corpus/arr/interface/right-click-menus`, with the questions that some of them ask. They were found in the game's code as well: every row of `Addon` that is handed to the functions that add a line to such a menu, and the table of labels of the item menu, which the *Subcommand Settings* window shows too. Rows that a window's pack already had stay there. The menu of the character selection screen uses the list `Lobby`, which is not translated.
- A duty belongs to the expansion of the area it takes place in, so the first floors of the Palace of the Dead are in A Realm Reborn and the others in Heavensward.
- Left out of the notifications: the battle log, the lines that emotes write, and the story-like messages of single duties and quests. The messages of large separate features are not translated yet either: Cosmic Exploration, the island sanctuary, the Occult Crescent, Eureka, deep dungeons, the beastmaster's Crucible and the PvP battlefields. The rows were chosen by reading the whole list, because a first selection by words had missed many.
- Many windows stay in memory after they are closed, with the labels of their layout as they were. After every change of the switches the plugin goes through the windows in memory and puts in again each label that still shows a former text of its row. Text that the game set itself is left alone. It changes when the game draws it again.
- The title and tabs of the *Actions & Traits* window are part of its layout too. No other window's layout uses these rows.
- The names of main commands, extras, squadron orders and instruments are translated, because no text command looks them up by name. The names of general actions such as Sprint stay in English like those of skills: `/ac` and `/gaction` look them up, and `/pac` and `/cac` do the same for orders to a pet and a companion.
- The game does not say which expansion an effect belongs to, but it adds new ones at the end of the list. So the packs are cut at the first effect of each expansion's new skills: row 725 for Heavensward, 1174 for Stormblood, 1814 for Shadowbringers, 2586 for Endwalker and 3645 for Dawntrail.
- Some effects have only a Japanese text in the English files. They are translated from that. Effects whose text is a stand-in (`_rsv_`) until the server sends the real one are left out.
- `src` is a fingerprint of the English line. If a patch changes the English, the line stays English until someone looks at it again.
- `status` is `todo`, `draft` or `reviewed`. Lines marked `todo` are never shown.
- `text` is the Indonesian. Inserted values use Lumina's readable form, such as `<string(gstr1)>` for the player's name. This form rebuilt all 1,624,527 English strings in the game byte for byte.

The repository never contains the game's English text. The tool and the line viewer read it from the local game files.

## Command line tool

| Command | What it does |
|---|---|
| `xivid extract <pack>` | Adds new lines as `todo`. Lines whose English changed return to `todo` and keep their old Indonesian for reference |
| `xivid check [pack]` | Runs the checks below |
| `xivid pack [pack] [--watch]` | Builds the pack file. With `--watch` it rebuilds on every save |
| `xivid review export <pack>` | Writes a spreadsheet with speaker, English, Indonesian, status and notes side by side. It is ignored by git because it contains English |
| `xivid review import <pack>` | Reads your corrections and approvals back into the corpus |

## Checks

An **error** keeps the line out of the pack:

- the English no longer matches the fingerprint;
- an inserted value is missing, doubled or unknown. Their order is free, and markup that only serves English grammar (gender, plural, soft hyphens) may be dropped;
- the line is longer than the longest English line of that type in the game.

A **warning** only lists the line:

- it is longer than 99% of the game's English lines of that type;
- a name from the glossary is missing or translated;
- the same English line has two different translations;
- it uses a character the game's English text never uses.

| Type of text | Warning above (characters) | Error above (characters) |
|---|---|---|
| Dialogue | 287 | 781 |
| Journal | 990 | 3,757 |
| Objective | 116 | 168 |
| Choice | 83 | 172 |
| System message | 256 | 455 |
| Quest title | 36 | 51 |
| Skill or trait | 673 | 965 |
| Buff or debuff | 162 | 322 |
| Blue magic spellbook | 306 | 311 |

## Engine

1. At start it looks for four code patterns in the game. Each must be found exactly once. Otherwise the plugin changes nothing and says so in its window.
2. When the game loads a row that an active pack covers, the engine compares its text with the client's own files. It then gives the game a copy of the row that holds both languages and points the line at the Indonesian.
3. Rows loaded before the plugin started are found in small steps of at most 2 ms per frame. After that, nothing runs every frame, except the line viewer while it is open.
4. Switching off points the lines back to the client's own text. Unloading the plugin does the same for everything.

Packs are ready to use, so there is no build step inside the game. Repeated live reloads while testing use a little extra memory until the game restarts.

**Adapted from the reference:** the code patterns and layout checks, the row hooks, the search for rows already loaded, the row store, the safe memory checks, and the fake game memory for tests. Each adapted file says where it came from and what changed, and `NOTICE.md` credits Jade Arkadian and contributors.

**Not taken:** the in-game build step, the show-original key with its extra hooks, the screen refresher, textures, the Penumbra migration, and all Spanish text.

The plugin runs on the English, Japanese, German and French clients. The fingerprint and the names inside the Indonesian text follow the English on each of them; only the text that gets replaced is the client's own.

On a Japanese, German or French client the engine also puts the English names into the game's six lists of skill names. They come from the English files that every client has, so they need no text files here. The game finds a skill in commands such as `/ac`, `/pvpac` and `/micon` by comparing the typed name with these lists in memory. Macros with English names therefore work on those clients, and macros with names typed in the client's own language do not while this is on. The names of effects, items, mounts, minions and enemies' skills stay as the client has them.

## Windows

- **Settings** (`/xivid`): the switches above, the reviewed share of each pack, and one line of status. The status shows translated rows, memory used, time spent in hooks, and any problem.
- **Line viewer** (`/xivid lines`): for the dialogue line on screen, it shows the English, the Indonesian, the speaker, the status and the key. You can copy the key or flag the line, and the next review export lists flagged lines first. You can also browse by quest.

## Testing

**Automated**

- Packs read back exactly what was written.
- The checks catch a missing value, a doubled value, a changed English line and an overlong line.
- On fake game memory, switching on, off, reloading and unloading always restores the exact bytes the client had.
- The four code patterns are found exactly once in the installed game. This test is skipped where the game is not installed.

**In game**

- New Game+ "A Realm Reborn - Part 1" replays 21 of the 24 quests.
- The first quest, both versions of "Close to Home" and the opening scenes need a new character.

**The build is done when**

- all 24 quests can be played in Indonesian without a crash;
- each switch works without a restart, and switching everything off removes every hook;
- a saved correction appears in game without a restart;
- every line in the pack passes the checks.

## Order of work

Each step ends with something to review before the next one starts.

1. Licence change, credits and an empty plugin that loads.
2. Command line tool.
3. Drafts of two quests, to settle the tone: "Coming to Limsa Lominsa" (57 lines, mostly Baderon) and "On to Summerford" (15 lines, replayable in New Game+).
4. Engine with those two quests in game: on, off and unload.
5. Settings, live reload and line viewer.
6. The remaining 22 quests and the opening scenes, in batches for review.

## Risks

- **Evercold (8.0)** launches on [23 February 2027](https://www.gematsu.com/2026/10/final-fantasy-xiv-evercold-expansion-delayed-to-february-23-2027), with early access from 19 February. All four code patterns are present exactly once in both the installed game and the Evercold benchmark. That is a good sign, not a guarantee, and Dalamud has to be updated first either way.
- **The engine we adapt is new.** It was released on 29 December 2026, so few people have used it yet.
- **Review is the slow part.** Every line needs a human look, and the next packs are larger.

## Open point

**Licence of the Indonesian text.** The code will be AGPL-3.0-only. The proposal is to state in `NOTICE.md` that the translations are not covered by it, and to choose a licence for them before anyone else contributes.
