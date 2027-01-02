# First build specification

Draft for review, 29 December 2026. The plugin is built; the command line tool is not. Counts were measured on game version 2026.11.25.

## Goal

Play the quests of A Realm Reborn in Bahasa Indonesia, with every part of the text switchable on its own. The build started with the opening story of Limsa Lominsa, which is small enough to review line by line and exercises every piece the rest needs.

## Decisions

| Topic | Decision |
|---|---|
| Licence | AGPL-3.0-only instead of MIT, so we can adapt the in-memory engine of [FFXIV-Spanish-Patcher](https://github.com/JadeArkadian/FFXIV-Spanish-Patcher) v0.7.5, with credit |
| Translation | Drafted by AI, reviewed by nabil. Unreviewed lines are marked |
| Tone | Neutral narration, characters in their own style. See the [style guide](style-guide.md) |
| Names | Actions, items, jobs, places and characters stay in English, on every client |
| First content | Limsa Lominsa's main story, from "Coming to Limsa Lominsa" to "The Lominsan Envoy". All other quests of A Realm Reborn followed, then all of Heavensward, Stormblood and Shadowbringers |
| Holding a key to see English | Not in this build |

## Content

All 1,796 quests that the game files list for A Realm Reborn, and ten scripts that work like a quest but are not in that list (the arrival in each starting city and the ending of A Realm Reborn), as drafts.

| Group | Packs | Quests | Lines | English words |
|---|---|---|---|---|
| Main story | 5 | 298 | 13,277 | 275,800 |
| Chronicles | 3 | 31 | 1,767 | 43,600 |
| Class and job quests | 5 | 304 | 15,147 | 347,700 |
| Grand Company | 1 | 15 | 283 | 7,700 |
| Side stories | 6 | 64 | 5,736 | 152,300 |
| Sidequests | 5 | 455 | 9,027 | 208,400 |
| Allied societies | 6 | 191 | 6,446 | 154,100 |
| Events | 10 | 311 | 22,905 | 574,100 |
| Unlisted quests | 1 | 137 | 4,315 | 96,000 |
| **Total** | **42** | **1,806** | **78,903** | **1,859,800** |

| Type of text | Lines |
|---|---|
| Dialogue | 55,891 |
| Journal | 9,460 |
| Objectives | 6,348 |
| System messages | 2,902 |
| Choices | 2,520 |
| Quest titles | 1,782 |

A line whose Indonesian is the same as the English is left out, so 14 titles that are only a name are not counted. *Events* are the seasonal events and collaborations of every year. Most of them can no longer be played, but the game files still hold their text. The wedding quest is in *Side stories / Special quests*. *Unlisted quests* are the ones that the game puts in no category of the journal.

Everything else that the game files hold for A Realm Reborn, or without an expansion, is translated too:

| Group | What it holds | Packs | Lines |
|---|---|---|---|
| Cutscenes | the opening scenes and the voiced scenes from patch 2.2 on; older scenes belong to their quests | 1 | 1,524 |
| NPC talk outside quests | people in towns and fields, clerks, guilds, travel, events, shouts and speech balloons | 7 | 26,004 |
| Gold Saucer | talk, games and rules | 1 | 1,061 |
| Talk and objectives in duties | bosses, objectives, short messages | 1 | 2,865 |
| Deep dungeons | pomanders, magicite and other items, effects of a floor | 1 | 86 |
| FATEs | descriptions, objectives and talk | 1 | 1,386 |
| Levequests | names, letters, levemetes | 1 | 2,580 |
| Items | descriptions, key items, fish, minions, mounts, cards, orchestrion rolls, facewear, fashion accessories | 6 | 23,557 |
| Collections | conditions of achievements, sightseeing log, guardian deities | 3 | 4,188 |
| List of quests in the Unending Journey | copies of the quest titles | 1 | 1,785 |
| Remaining windows, shops, tutorials, commands, start screen, logs |  | 6 | 13,777 |
| **Total** | | **29** | **78,813** |

### Heavensward

Heavensward is complete too, as drafts. All 820 quests:

| Group | Quests | Lines | English words |
|---|---|---|---|
| Main story | 138 | 5,943 | 134,200 |
| Chronicles of a New Era (Alexander, Shadow of Mhach, Warring Triad) | 32 | 2,048 | 56,000 |
| Side stories (Hildibrand, Anima Weapons, Ishgardian Restoration and others) | 70 | 6,314 | 157,100 |
| Class, job and role quests | 166 | 10,403 | 245,100 |
| Allied societies (Vanu Vanu, Vath, Moogles) | 106 | 4,267 | 116,000 |
| Sidequests | 294 | 6,821 | 158,500 |
| Quests the journal does not list | 14 | 217 | 4,900 |
| **Total** | **820** | **36,013** | **871,700** |

And outside the quests:

| Content | Packs | Lines |
|---|---|---|
| NPC talk, shouts and speech balloons, travel | 6 | 6,805 |
| Voiced cutscenes | 1 | 2,476 |
| Duties: descriptions, talk and objectives, the Diadem | 3 | 1,985 |
| Items and fish | 2 | 2,020 |
| FATEs | 1 | 920 |
| List of quests in the Unending Journey, copies of the titles | 1 | 810 |
| Levequests | 1 | 642 |
| Effects | 1 | 427 |
| Skills and PvP skills of its three jobs | 6 | 223 |
| Sightseeing log | 1 | 124 |
| **Total** | **23** | **16,432** |

What stays English there: names, cries without words, notes of the developers, and phrases that the player has to type.

### Stormblood

Stormblood is complete in the same way, as drafts. 729 quests, besides those that start in Ishgard (see below):

| Group | Quests | Lines | English words |
|---|---|---|---|
| Main story | 162 | 7,719 | 151,800 |
| Chronicles of a New Era (Omega, Return to Ivalice, the Four Lords) | 32 | 3,279 | 69,800 |
| Side stories (Hildibrand, collaborations and the quests of Eureka, Heaven-on-High and the Doman Enclave) | 18 | 1,905 | 43,300 |
| Class and job quests | 137 | 11,093 | 277,900 |
| Allied societies (Kojin, Ananta, Namazu) | 103 | 4,432 | 96,200 |
| Sidequests | 270 | 7,833 | 168,000 |
| Quests the journal does not list | 7 | 59 | 1,500 |
| **Total** | **729** | **36,320** | **808,500** |

And outside the quests:

| Content | Lines |
|---|---|
| NPC talk, shouts and speech balloons, travel | 7,258 |
| Voiced cutscenes | 3,307 |
| Talk and menus of Eureka, Heaven-on-High and the Doman Enclave | 2,820 |
| Items and fish | 1,970 |
| Talk and objectives in duties | 1,603 |
| List of quests in the Unending Journey, copies of the titles | 718 |
| FATEs | 580 |
| Levequests | 329 |
| Sightseeing log | 130 |
| **Total** | **18,715** |

The descriptions of its duties, its effects and the skills of its jobs were there before. The 101 lines of its New Game+ chapters are in the pack of A Realm Reborn that holds that window, and 54 older texts that name one of these quests now use its Indonesian title.

### Shadowbringers

Shadowbringers is complete in the same way, from 5.0 to 5.55, as drafts. 717 quests, besides those that start in Ishgard or in the lands of Stormblood (see below):

| Group | Quests | Lines | English words |
|---|---|---|---|
| Main story | 154 | 9,927 | 179,900 |
| Chronicles of a New Era (Eden, YoRHa: Dark Apocalypse, the Sorrow of Werlyt, Tales from the Shadows) | 40 | 3,328 | 63,300 |
| Side stories (Save the Queen and the quests of the void) | 40 | 2,164 | 44,400 |
| Class and job quests (role quests, jobs, Crystalline Mean, blue mage) | 72 | 6,285 | 145,400 |
| Allied societies (Pixies, Qitari, Dwarves) | 108 | 4,044 | 96,100 |
| Sidequests | 265 | 7,517 | 148,800 |
| Quests the journal does not list | 38 | 327 | 6,200 |
| **Total** | **717** | **33,592** | **684,000** |

And outside the quests:

| Content | Lines |
|---|---|
| NPC talk, services, shouts and speech balloons, travel | 9,890 |
| Subtitles of voiced cutscenes | 4,940 |
| Items and fish | 2,042 |
| Talk and objectives in duties, texts of the look-around camera, Stone, Sky, Sea, the YoRHa archive | 1,823 |
| Talk, records and menus of the Bozjan front | 1,596 |
| List of quests in the Unending Journey, copies of the titles | 708 |
| FATEs | 476 |
| Levequests | 311 |
| Duty actions | 148 |
| Sightseeing log | 84 |
| **Total** | **22,018** |

The 89 lines of its New Game+ chapters are in the pack of A Realm Reborn that holds that window, and the older texts that name one of these quests now use its Indonesian title. The lists of critical engagements, duels, field records and Stone, Sky, Sea needed entries of their own in `Packs/Corpus.cs`. The names of critical engagements stay English, like those of FATEs.

### Endwalker

Endwalker is complete in the same way, from 6.0 to 6.55, as drafts. 653 quests, besides those that start in Ishgard, in the lands of Stormblood or in Norvrandt (see below):

| Group | Quests | Lines | English words |
|---|---|---|---|
| Main story | 149 | 12,033 | 211,800 |
| Chronicles of a New Era (Pandæmonium, Myths of the Realm, Omega: Beyond the Rift, Tales of Newfound Adventure) | 30 | 3,754 | 75,700 |
| Side stories (Hildibrand, Manderville weapons, Tataru's Grand Endeavor, variant dungeons, island sanctuary, Eureka Orthos, Cosmic Exploration) | 61 | 6,595 | 132,200 |
| Class and job quests (role quests, reaper, sage, Studium deliveries) | 73 | 6,330 | 134,200 |
| Allied societies (Arkasodara, Omicrons, Loporrits and their shared quests) | 104 | 4,628 | 93,700 |
| Sidequests | 230 | 7,566 | 150,500 |
| Quests the journal does not list | 6 | 91 | 1,900 |
| **Total** | **653** | **40,997** | **800,100** |

And outside the quests:

| Content | Lines |
|---|---|
| NPC talk, services, shouts and speech balloons, travel | 7,440 |
| Subtitles of voiced cutscenes | 7,261 |
| Talk and objectives in duties | 2,785 |
| Items and fish | 1,416 |
| FATEs | 757 |
| Windows and lists of the island sanctuary, notebook of the variant dungeons | 731 |
| List of quests in the Unending Journey, copies of the titles | 660 |
| Levequests | 240 |
| Help pages | 236 |
| Unending Codex | 106 |
| Duty actions | 93 |
| Sightseeing log | 92 |

The lines of its New Game+ chapters are in the pack of A Realm Reborn that holds that window, and the older texts that name one of these quests now use its Indonesian title. The quests of Cosmic Exploration carry the tag of Endwalker and are translated; the lists of its missions and windows belong to Dawntrail (see there).

### Dawntrail

Dawntrail is complete in the same way, from 7.0 to the game version of 2026.11.25, as drafts. 572 quests, besides those that start in the lands of older expansions (see below):

| Group | Quests | Lines | English words |
|---|---|---|---|
| Main story | 138 | 11,330 | 184,700 |
| Chronicles of a New Era (The Arcadion, Echoes of Vana'diel) | 28 | 2,491 | 47,900 |
| Side stories (Hildibrand, phantom weapons, Occult Crescent, Cosmic Exploration, collaborations) | 41 | 3,360 | 64,400 |
| Class and job quests (role quests, viper, pictomancer, beastmaster, Wachumeqimeqi) | 76 | 5,980 | 122,800 |
| Allied societies (Pelupelu, Mamool Ja, Yok Huy and their shared quests) | 104 | 3,808 | 83,100 |
| Sidequests | 179 | 5,828 | 123,500 |
| Quests the journal does not list | 6 | 74 | 1,600 |
| **Total** | **572** | **32,871** | **627,800** |

And outside the quests, 23,545 lines: NPC talk, services, shouts and speech balloons (8,997), subtitles of voiced cutscenes (5,379), the missions, windows and announcements of Cosmic Exploration, the lore and jobs of the Occult Crescent, talk and objectives in duties (2,294), items and fish (819), help pages (645), the list of quests in the Unending Journey (567), FATEs (457), the texts of the beastmaster (327), duty actions (272), levequests (190), the sightseeing log (90) and the Unending Codex.

The lines of its New Game+ chapters are in the pack of A Realm Reborn that holds that window, and the older texts that name one of these quests now use its Indonesian title. The plugin reads lists without an entry of their own in `Packs/Corpus.cs` as texts of the interface, so Cosmic Exploration (`WKS*`), the Occult Crescent (`MKD*`) and the beastmaster (`XBM*`) needed no change there.

### Later quests in finished lands

Later expansions also have quests that start in Ishgard. These 36 are translated too, 3,102 lines in six packs under `corpus/sb`, `corpus/shb` and `corpus/dt`: the job quests of machinists, dark knights, astrologians, samurai, red mages and gunbreakers that begin there, the Skysteel tools, the later quests of the Firmament, and the tank role quests of Dawntrail.

The same is true of the lands of Stormblood. The 39 later quests that start there are translated too, 4,278 lines under `corpus/shb`, `corpus/ew` and `corpus/dt`: the Sorrow of Werlyt, the opening of Save the Queen, the last samurai quest, the role quests of Endwalker in Ala Mhigo and Doma and of Dawntrail in Kugane and Gyr Abania, and single quests of the main story, Myths of the Realm, the variant dungeons, pictomancers and the sidequests of the Lochs. Five of these quests have voiced cutscenes; their subtitles are in two packs of their own, 308 lines.

And 23 later quests start in Norvrandt, 1,802 lines under `corpus/ew` and `corpus/dt`: the Splendorous tools, Pilgrim's Traverse, three sidequests, one of Hildibrand's and four of the main story of Endwalker and its patches. Three of them have voiced cutscenes; their subtitles are translated too, 188 lines.

In the lands of Endwalker, 13 quests of Dawntrail start, 1,024 lines under `corpus/dt`: the role quests in Thavnair, a quest at the start of its main story and four after it, and three of the variant dungeons. The subtitles of their voiced cutscenes are 312 lines more.

Besides these, the corpus covers skills, effects, the interface, notifications and the descriptions of duties, as described below. With those it has 476,230 lines in 388 packs.

Not included:

- short calls, sounds, names and notes of the developers that are the same in Indonesian or never seen;
- names: of FATEs, items, enemies, places, people, duties, achievements, and the titles that achievements give;
- the dictionary of the auto-translate function, and the words that text commands accept.

The packs follow the expansions. Items of A Realm Reborn are those that need no level above 50 and have an item level of 130 at most; those of the later expansions are packs of their own.

## Switches

Players get a few switches with `/xivid`. Each part stands for several types of text:

| Part | Types of text |
|---|---|
| Quest & cerita | dialogue, choices, journal, objectives, system messages, quest titles, cutscenes |
| NPC & dunia | NPC talk outside quests, shouts and speech balloons, FATEs, levequests |
| Skill & efek | skill descriptions, skill types and tooltip labels, trait descriptions, buffs and debuffs, the blue magic spellbook |
| Duty | duty descriptions, texts inside duties |
| Item & koleksi | item descriptions, achievements and collections |
| Menu & notifikasi | windows and menus, the Actions & Traits window, notifications and errors |
| Nama skill Inggris | English skill names, only on a client that is not in English |

A new type of text needs a place in this list, which is `Parts` in `Windows/MainWindow.cs`. For testing and reviewing, `/xivid detail` has every switch there is:

1. Everything on or off.
2. **Packs**, which decide what content is translated, such as *A Realm Reborn / Main story / Limsa Lominsa*. Each job's skills are a pack of their own, under the expansion that added the job, and its PvP skills are another. Buffs and debuffs are one pack per expansion, and so are the descriptions of duties. The window folds the packs by expansion and by group.
3. **Types of text**: dialogue, choices, journal, objectives, system messages, quest titles, skill descriptions, skill types and tooltip labels, the Actions & Traits window with the commands it lists, trait descriptions, buffs and debuffs, the blue magic spellbook, the other windows and menus, notifications and errors, duty descriptions, texts inside duties, cutscenes, NPC talk outside quests, shouts and speech balloons, FATEs, levequests, item descriptions, achievements and collections. A client that is not in English has one more: English skill names.
4. Reviewed lines only.
5. Mark drafts on screen, which puts a small symbol before each unreviewed line.

A pack that is off is not opened. When nothing is on, the plugin installs no hooks and leaves the game alone. Changes apply without a restart, but text already on screen changes only when the game draws it again.

## Parts of the project

```
corpus/arr/main-story/limsa-lominsa/   pack.json, and one .jsonl file per quest, named after the quest's id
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

- `key` is the game's own name for the line. It also gives the type of text and the speaker. The title has no such name in the game, so its key is `TITLE`.
- Most lines of a quest are named like `TEXT_<quest>_BADERON_000_5`. Some are not: speech during a fight (`..._QIB_001_OBORO_BATTLETALK_010`), the objectives of such a fight (`..._QIB_001_TODO`) and names with a number before the speaker (`..._300420_RAUBAHN`). The loader finds the type and the speaker in those too.
- The game keeps other dialogue in files like those of quests: cutscenes, conversations with menus, travel, duties. Such a file has the same kind of keys, and the folder it is in inside the game decides the type of text. Five of them have the name of a list as well; those files have the folder before the name, such as `transport.Aetheryte.jsonl`.
- Skills have no such names. Their files are named after the game's lists, and `key` is the row number. A row can hold several texts. Then a plain number is the text that the list is mainly used for, and `12.3` is the text in column 3 of row 12:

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
4. Switching off points the lines back to the client's own text. Unloading the plugin does the same for everything. A switch is carried out in the same small steps of 2 ms per frame, and it needs no new memory for rows the plugin holds already.

The text files are read beside the game, up to four at a time, and so is the index of lines by list and row. The plugin opens the game's lists with a reader of its own and lets go of it afterwards, because Dalamud keeps every list it has once opened. In memory a line is only its place and its bytes: the window makes readable text for the lines it shows, and gets their English from the game files. Measured on 2027-01-02 with 355,625 lines on a Japanese client, outside the game and as the middle of three runs: reading takes 4.7 s (9.7 s before these changes), the plugin keeps 123 MB (628 MB), and a click on a switch holds the game up for 0.3 ms (231 ms).

Packs are ready to use, so there is no build step inside the game. Repeated live reloads while testing use a little extra memory until the game restarts.

**Adapted from the reference:** the code patterns and layout checks, the row hooks, the search for rows already loaded, the row store, the safe memory checks, and the fake game memory for tests. Each adapted file says where it came from and what changed, and `NOTICE.md` credits Jade Arkadian and contributors.

**Not taken:** the in-game build step, the show-original key with its extra hooks, the screen refresher, textures, the Penumbra migration, and all Spanish text.

The plugin runs on the English, Japanese, German and French clients. The fingerprint and the names inside the Indonesian text follow the English on each of them; only the text that gets replaced is the client's own.

On a Japanese, German or French client the engine also puts the English names into the game's six lists of skill names. They come from the English files that every client has, so they need no text files here. The game finds a skill in commands such as `/ac`, `/pvpac` and `/micon` by comparing the typed name with these lists in memory. Macros with English names therefore work on those clients, and macros with names typed in the client's own language do not while this is on. The names of effects, items, mounts, minions and enemies' skills stay as the client has them.

## Windows

- **Settings** (`/xivid`): one small window in Indonesian. Its title bar has the switch for everything, and a double click or the arrow folds the window down to that bar. Under it are the parts and one line of status. When text is missing because of a pack or "reviewed lines only", which only the detail window can switch, one more line says so and switches it on again with a click. The window is drawn with [Glasswork](https://github.com/XeldarAlz/FFXIV-Glasswork) in the greys of [dududeshu](https://github.com/klerikdust/dududeshu), with green for a switch that is on. Glasswork starts when the window is opened for the first time and does nothing while it is closed.
- **Details** (`/xivid detail`): all switches, the reviewed share of each pack, problems in the text files, a status with translated rows, memory used and time spent in hooks, and every line with its English beside it.
- **Line viewer** (`/xivid lines`): for the dialogue line on screen, it shows the English, the Indonesian, the speaker, the status and the key. You can copy the key or flag the line, and the next review export lists flagged lines first. You can also browse by quest.

## Testing

**Automated**

- Packs read back exactly what was written.
- The checks catch a missing value, a doubled value, a changed English line and an overlong line.
- On fake game memory, switching on, off, reloading and unloading always restores the exact bytes the client had.
- The four code patterns are found exactly once in the installed game. This test is skipped where the game is not installed.

**In game**

- New Game+ replays the main story and many of the other quests. "A Realm Reborn - Part 1" has 21 of the 24 quests of Limsa Lominsa's opening.
- The first quest, both versions of "Close to Home" and the opening scenes need a new character.

**The build is done when**

- the 24 quests of Limsa Lominsa's opening can be played in Indonesian without a crash;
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
6. The remaining 22 quests, then all other quests of A Realm Reborn, in batches for review.

## Risks

- **Evercold (8.0)** launches on [23 February 2027](https://www.gematsu.com/2026/10/final-fantasy-xiv-evercold-expansion-delayed-to-february-23-2027), with early access from 19 February. All four code patterns are present exactly once in both the installed game and the Evercold benchmark. That is a good sign, not a guarantee, and Dalamud has to be updated first either way.
- **The engine we adapt is new.** It was released on 29 December 2026, so few people have used it yet.
- **Review is the slow part.** Every line needs a human look, and all quest lines are still drafts.

## Open point

**Licence of the Indonesian text.** The code will be AGPL-3.0-only. The proposal is to state in `NOTICE.md` that the translations are not covered by it, and to choose a licence for them before anyone else contributes.
