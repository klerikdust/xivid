# Technical notes

How xivid works and how its text files are organised. Last checked against the code on 2 January 2027, with game version 2026.11.25. How the Indonesian should read is in the [style guide](style-guide.md).

xivid is a Dalamud plugin that shows the text of Final Fantasy XIV in Bahasa Indonesia. It replaces text in the game's memory and never changes the game's files. Each type of text and each pack of content can be switched on its own.

## Decisions

| Topic | Decision |
|---|---|
| Licence | AGPL-3.0-only, so the in-memory engine of [FFXIV-Spanish-Patcher](https://github.com/JadeArkadian/FFXIV-Spanish-Patcher) v0.7.5 could be adapted, with credit |
| Translation | Drafted by AI, reviewed by klerikdust. Each line says whether it is reviewed |
| Tone | Neutral narration, characters in their own style |
| Names | Skills, items, jobs, places and characters stay in English, on every client |
| Voices | The audio is left alone. Subtitles are translated |

## Parts of the project

```
corpus/<expansion>/<group>/<pack>/   pack.json and the .jsonl text files
src/Xivid.Plugin/Plugin.cs           start, commands and windows
src/Xivid.Plugin/Translation.cs      connects the switches, the text files and the engine
src/Xivid.Plugin/Packs/              reads the text files and matches them with the game's own files
src/Xivid.Plugin/Engine/             the only code that touches game memory
src/Xivid.Plugin/Windows/            the settings and the detail window
scripts/release.ps1                  builds latest.zip and repo.json
docs/                                these notes and the style guide
```

The windows never touch game memory. A Debug build reads `corpus/` straight from the repository, so *Reload text files* in `/xivid detail` shows an edit without a rebuild. A Release build carries its own copy. Pushing a tag such as `v0.4.0` makes GitHub build and publish that version.

## Content

All expansions from A Realm Reborn to Dawntrail are translated. Every line is still a draft.

| Expansion | Folder | Packs | Lines |
|---|---|---|---|
| A Realm Reborn, and texts without an expansion | `arr` | 122 | 177,828 |
| Heavensward | `hw` | 57 | 52,481 |
| Stormblood | `sb` | 52 | 57,616 |
| Shadowbringers | `shb` | 49 | 59,752 |
| Endwalker | `ew` | 56 | 67,312 |
| Dawntrail | `dt` | 52 | 61,241 |
| **Total** | | **388** | **476,230** |

They cover quests, subtitles of cutscenes, NPC talk, duties, FATEs, levequests, skills, effects, items, collections, windows and notifications.

Where things are:

- A quest is filed under the expansion it belongs to, not under the land it starts in. Ishgard, for example, also has quests in `sb`, `shb` and `dt`. To check whether a land is complete, look for later quests that start there too.
- The New Game+ chapters of every expansion are in the pack of A Realm Reborn that holds that window.
- Key items, fish, cards and other lists that carry no expansion are in `arr`. Other items of A Realm Reborn are those that need no level above 50 and have an item level of 130 at most.
- The seasonal events of every year are in `arr/events`. Most can no longer be played, but the game files still hold their text.

Left in English on purpose:

- short calls, sounds, names and notes of the developers that are the same in Indonesian or never seen;
- names: of FATEs, items, enemies, places, people, duties, achievements, and the titles that achievements give;
- the dictionary of the auto-translate function, and the words that text commands accept;
- phrases that the player has to type.

A line whose Indonesian is the same as the English is left out of the files.

## Switches

`/xivid` has a few switches. Each part stands for several types of text:

| Part | Types of text |
|---|---|
| Quest & cerita | dialogue, choices, journal, objectives, system messages, quest titles, cutscenes |
| NPC & dunia | NPC talk outside quests, shouts and speech balloons, FATEs, levequests |
| Skill & efek | skill descriptions, skill types and tooltip labels, trait descriptions, buffs and debuffs, the blue magic spellbook |
| Duty | duty descriptions, texts inside duties |
| Item & koleksi | item descriptions, achievements and collections |
| Menu & notifikasi | windows and menus, the Actions & Traits window, notifications and errors |
| Nama skill Inggris | English skill names, only on a client that is not in English |

`/xivid detail` has every switch there is, for testing and reviewing:

1. Everything on or off.
2. **Packs**, which decide what content is translated, folded by expansion and group. Each job's skills are a pack of their own, under the expansion that added the job, and so are its PvP skills. Buffs and debuffs are one pack per expansion, and so are the descriptions of duties.
3. **Types of text**, one switch for each.
4. Reviewed lines only. Nothing is reviewed yet, so this hides all Indonesian text.
5. Mark drafts on screen, which puts `※` before each unreviewed line.

The files of a pack that is off are not opened. While nothing is switched on, no hook is active. Changes apply without a restart, but most text already on screen changes only when the game draws it again.

A new type of text goes last in `TextKind` in `Packs/Line.cs`, because the settings save the numbers. It also needs a place in `Parts` in `Windows/MainWindow.cs` and in `Kinds` in `Windows/DetailWindow.cs`.

## Corpus files

`pack.json` gives a pack its id, expansion, group and name. The id is what the settings remember. The text is in `.jsonl` files, one line of text per row, so a review shows exactly what changed:

```json
{"key":"TEXT_MANSEA001_00107_BADERON_000_5","src":"568ca2f2ed139174","status":"draft","text":"Namaku Baderon, dan kedai paling ramah sejagat ini namanya Drowning Wench."}
```

- `key` is the game's own name for the line. It also gives the type of text and the speaker. The title of a quest has no such name in the game, so its key is `TITLE`.
- `src` is a fingerprint of the English line: the first 16 characters of its SHA-256. If a patch changes the English, the line is not shown until someone looks at it again.
- `status` is `todo`, `draft` or `reviewed`. Lines marked `todo` are never shown.
- `text` is the Indonesian. Inserted values use Lumina's readable form, such as `<string(gstr1)>` for the player's name. This form rebuilt all 1,624,527 English strings in the game byte for byte.

The repository does not contain the game's English lines. The plugin reads them from the local game files.

### Files of quests and conversations

- Most lines of a quest are named like `TEXT_<quest>_BADERON_000_5`. Some are not: speech during a fight (`..._QIB_001_OBORO_BATTLETALK_010`), the objectives of such a fight (`..._QIB_001_TODO`) and names with a number before the speaker (`..._300420_RAUBAHN`). The loader finds the type and the speaker in those too.
- The game keeps other dialogue in files like those of quests: cutscenes, conversations with menus, travel, duties. Such a file has the same kind of keys, and the folder it is in inside the game decides the type of text. Five of them have the name of a list as well; those files have the folder before the name, such as `transport.Aetheryte.jsonl`.

### Files of the game's lists

Skills, items, windows and the like have no such names. Their files are named after the game's lists, and `key` is the row number. A row can hold several texts. Then a plain number is the text that the list is mainly used for, and `12.3` is the text with number 3 in row 12, counting only the texts of the row and starting at 0.

`Lists` in `Packs/Corpus.cs` says which text of a list is meant and which type it is. A list that is not named there is read as texts of the interface, with its first text, so it needs no change in the code. These are the most important files:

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
| `ConfigKey.jsonl`, `Hud.jsonl`, `AddonTransient.jsonl`, `ItemUICategory.jsonl` and many more | smaller lists that those windows show, such as keybinds, parts of the HUD, gamepad hints and kinds of items. A list that `Corpus.cs` does not name is taken as one of these, with its first text |
| `DefaultTalk.jsonl` | what people say outside quests, up to three texts in a row |
| `NpcYell.jsonl`, `Balloon.jsonl` | shouts, and the balloons above heads |
| `ContentTalk.jsonl`, `InstanceContentTextData.jsonl`, `PublicContentTextData.jsonl`, `GimmickYesNo.jsonl` | talk, messages and questions inside duties |
| `PartyContentTextData.jsonl`, `SkyIsland2Mission.jsonl`, `SkyIsland2MissionDetail.jsonl` | messages and missions of smaller duties and of the Diadem |
| `HWDAnnounce.jsonl`, `HWDInfoBoardArticleTransient.jsonl` | announcements and the notice board of the Ishgardian Restoration |
| `AnimaWeapon5SpiritTalkParam.jsonl`, `AnimaWeaponFUITalkParam.jsonl` | what the spirit of an anima weapon says |
| `Fate.jsonl`, `FateEvent.jsonl` | FATEs: description, objective, counter, talk |
| `Leve.jsonl`, `LeveClient.jsonl`, `CraftLeveTalk.jsonl` | levequests: name, letter, client, talk |
| `Item.jsonl`, `EventItemHelp.jsonl`, `FishParameter.jsonl`, `SpearfishingItem.jsonl`, `CompanionTransient.jsonl`, `MountTransient.jsonl`, `TripleTriadCard.jsonl` | descriptions of items, key items, fish, minions, mounts and cards |
| `DeepDungeonItem.jsonl`, `DeepDungeonMagicStone.jsonl`, `DeepDungeonEquipment.jsonl`, `DeepDungeonDemiclone.jsonl` | what the items of the deep dungeons do |
| `IKDContentBonus.jsonl`, `IKDPlayerMissionCondition.jsonl`, `AOZScore.jsonl` | bonuses and missions of ocean fishing, and the scores of the Masked Carnivale |
| `Achievement.jsonl`, `Adventure.jsonl` | conditions of achievements, and the sightseeing log |
| `HowTo.jsonl`, `HowToPage.jsonl`, `TextCommand.jsonl`, `Lobby.jsonl` | tutorials, explanations of text commands, start screen |
| `CustomTalk.jsonl`, `Warp.jsonl`, `GoldSaucerTalk.jsonl` | menu entries of conversations, questions before travel, talk in the Gold Saucer |
| `DynamicEvent.jsonl`, `DynamicEventSingleBattle.jsonl`, `MYCWarResultNotebook.jsonl` | critical engagements, duels and field records of the Bozjan front |
| `WKS*.jsonl`, `MKD*.jsonl`, `XBM*.jsonl` | Cosmic Exploration, the Occult Crescent and the beastmaster |

### How the packs were divided

- Skills that several jobs share, such as role actions and limit breaks, are in `corpus/arr/skills/role-actions/`, and the PvP ones in `corpus/arr/pvp/role-actions/`. The skills of mounts, fashion accessories and seasonal events are in `corpus/arr/skills/mounts/`. No line is in two packs.
- `Addon` is the game's list of interface texts. The rows in `Addon.SkillTooltip.jsonl` are the ones the game's tooltip code asks for, so other windows keep theirs. The game puts most of them in again each time a tooltip opens. Three are part of the window's layout, and the game puts them in only once after login: *Acquired*, *Affinity* and *More: Ctrl+Alt*.
- The windows that the main menu and the extras open are in `corpus/arr/interface/`, one pack per group of that menu. `windows-shared` has the texts that several groups use. Notifications are two packs, `messages` and `errors`. The rows of `Addon` were chosen by the layouts of those windows and by the rows between them. The remaining rows, such as those of shops and the market board, are in `windows-other`.
- The texts of the Duty Finder, its settings, its confirmation and queue windows and the Raid Finder were found in the game's code: every row of `Addon` that the functions of these windows ask for is translated. The names of categories and roulettes are in `ContentType`, `ContentUICategory` and `ContentRoulette`, and "Disciples of War or Magic" and the like in `ClassJobCategory`. The names of duties stay in English.
- The commands of the right-click menus are in `corpus/arr/interface/right-click-menus`, with the questions that some of them ask. They were found in the game's code as well: every row of `Addon` that is handed to the functions that add a line to such a menu, and the table of labels of the item menu, which the *Subcommand Settings* window shows too. Rows that a window's pack already had stay there. The menu of the character selection screen uses the list `Lobby`.
- A duty belongs to the expansion of the area it takes place in, so the first floors of the Palace of the Dead are in A Realm Reborn and the others in Heavensward.
- The battle log and the lines that emotes write are a pack of their own, `log`. Everything else in `LogMessage` is in `messages` and `errors`, including the messages of large separate features (Cosmic Exploration, the island sanctuary, the Occult Crescent, Eureka, deep dungeons, the beastmaster's Crucible, the PvP battlefields) and the story-like messages of single duties and quests. A few rows that read the same in both languages have no line. In these messages the names of enemies, objects, places and followed characters stay in English, and the titles that a client gives the player are translated.
- Many windows stay in memory after they are closed, with the labels of their layout as they were. After every change of the switches the plugin goes through the windows in memory and puts in again each label that still shows a former text of its row. The number of the row is in the label itself, but for the title of a window and the text of a button it is in the part they belong to. A former text is only known if it was in the text files since the plugin started, or is the English one. Text that the game set itself is left alone. It changes when the game draws it again.
- The title and tabs of the *Actions & Traits* window are part of its layout too. No other window's layout uses these rows.
- The names of main commands, extras, squadron orders and instruments are translated, because no text command looks them up by name. The names of general actions such as Sprint stay in English like those of skills: `/ac` and `/gaction` look them up, and `/pac` and `/cac` do the same for orders to a pet and a companion.
- The game does not say which expansion an effect belongs to, but it adds new ones at the end of the list. So the packs are cut at the first effect of each expansion's new skills: row 725 for Heavensward, 1174 for Stormblood, 1814 for Shadowbringers, 2586 for Endwalker and 3645 for Dawntrail.
- Some effects have only a Japanese text in the English files. They are translated from that. Effects whose text is a stand-in (`_rsv_`) until the server sends the real one are left out.

## Checks

While reading the files, the plugin leaves out a line, so that the game keeps its own text, when:

- the game has no text with that key;
- the English no longer matches the fingerprint;
- a code such as `<br>` cannot be read, or the line uses a code or value that its English does not have;
- the entry is not valid or a field is missing.

These lines are listed in `/xivid detail` and in the Dalamud log. The other lines of the file are not affected.

Nothing checks for a value that was left out, for a line that is too long, or for a name that was translated. The repository has no automated tests either. When writing or reviewing, keep to these lengths, which come from the game's English text:

| Type of text | 99% are shorter than (characters) | Longest (characters) |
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

1. At start the plugin reads the text files and looks for four code patterns in the game. Each must be found exactly once. Otherwise it changes nothing and says so in its window.
2. Three hooks follow the game as it stores and frees rows of text. When it stores a row that has a line, the engine compares the text with the client's own files. Only if they are the same does it give the game a copy of the row that holds both languages, and point the line at the Indonesian.
3. Rows loaded before are found in small steps of about 2 ms per frame. After that, nothing of the engine runs every frame.
4. Switching off points the lines back to the client's own text, in the same small steps. Unloading the plugin does the same for everything at once.
5. If the memory is not laid out as expected, the engine stops replacing text and the window says why.

The text files are read beside the game, up to four at a time, and so is the index of lines by list and row. The plugin opens the game's lists with a reader of its own and lets go of it afterwards, because Dalamud keeps every list it has once opened. In memory a line is only its place and its bytes: the window makes readable text for the lines it shows, and gets their English from the game files. Measured on 2027-01-02 with 355,625 lines on a Japanese client, outside the game and as the middle of three runs: reading takes 4.7 s (9.7 s before these changes), the plugin keeps 123 MB (628 MB), and a click on a switch holds the game up for 0.3 ms (231 ms).

The plugin runs on the English, Japanese, German and French clients. The fingerprint and the names inside the Indonesian text follow the English on each of them; only the text that gets replaced is the client's own.

On a Japanese, German or French client the engine also puts the English names into the game's six lists of skill names. They come from the English files that every client has, so they need no text files here. The game finds a skill in commands such as `/ac`, `/pvpac` and `/micon` by comparing the typed name with these lists in memory. Macros with English names therefore work on those clients, and macros with names typed in the client's own language do not while this is on. The names of effects, items, mounts, minions and enemies' skills stay as the client has them.

**Adapted from FFXIV-Spanish-Patcher:** `GameCode.cs`, `GameHooks.cs`, `LoadedRows.cs`, `RowStore.cs` and `SafeMemory.cs`. The head of each file says where it came from and what changed. The README credits Jade Arkadian and contributors.

## Windows

- **Settings** (`/xivid`, `Windows/MainWindow.cs`): one small window in Indonesian. Its title bar has the switch for everything, and a double click or the arrow folds the window down to that bar. Under it are the parts, the progress per expansion and one line of status. When text is missing because of a pack or "reviewed lines only", which only the detail window can switch, one more line says so and switches it on again with a click. The window is drawn with [Glasswork](https://github.com/XeldarAlz/FFXIV-Glasswork), in the colours of `Windows/Theme.cs`. Glasswork starts when the window is opened for the first time and does nothing while it is closed.
- **Details** (`/xivid detail`, `Windows/DetailWindow.cs`): all switches, the reviewed share of each pack, problems in the text files, a status with loaded lines, memory used and time spent, and a list of lines with search. The list shows each line's English, Indonesian, status and whether the game has it loaded.

The progress per expansion is written by hand, in `Coverage` in `MainWindow.cs` and in the README. Change both together.

## Testing in the game

- New Game+ replays the main story and many of the other quests. Its first part has a list of its own for each starting city.
- The first quest of a city and the opening scenes need a new character.

## After a patch

1. Check that the plugin still starts. If a code pattern is no longer found, the engine needs an update first.
2. Look at the problems in `/xivid detail`: lines whose English changed are listed there.
3. Translate what is new.

**Evercold (8.0)** launches on [23 February 2027](https://www.gematsu.com/2026/10/final-fantasy-xiv-evercold-expansion-delayed-to-february-23-2027), with early access from 19 February. All four code patterns are present exactly once in both the installed game and the Evercold benchmark. That is a good sign, not a guarantee, and Dalamud has to be updated first either way.

## Still open

- **Review.** Every line needs a human look, and all 476,230 are drafts.
- **Licence of the Indonesian text.** The repository has only the AGPL-3.0, and nothing says whether it is meant to cover the translations too. This should be decided before anyone else contributes.
