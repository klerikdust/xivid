# Style guide

Draft for review, 29 December 2026.

Narration is neutral. Characters speak in their own style. Names stay in English, whatever language the client runs in.

## Who says "aku", "saya", "kamu" and "kau"

| Who | "I" | "You" | How they sound |
|---|---|---|---|
| Journal, objectives, system messages | none | kamu | Standard Indonesian, short and clear |
| Baderon | aku | kau | Relaxed tavern talk: *nggak*, *'kan*, *sini*; opens with *Hoi*, *Nah*, *Walah*; the joke matters more than the exact words |
| Pirates and dock workers (Sevrin, corsairs) | aku | kau | Rough and short, swears |
| Staelwyrn | aku | kau, Nak | Gruff older boss, protective, little slang |
| Yellowjackets, Reyner | saya | Anda (*kau* to suspects) | Official and polite |
| Miounne | aku | kamu | Warm, motherly and refined, teases gently, no slang |
| Wood Wailers such as Bertennant | saya | Anda | Stiff and wary of outsiders. The hostile ones say *aku* and *kau* |
| Galfrid | saya | Anda | Courteous soldier, solemn about the forest |
| Merlwyb | aku | kau | Formal and commanding, no slang |
| Y'shtola | aku | kau | Precise, slightly literary |
| Kan-E-Senna | saya | Anda | Gentle and formal |
| Raubahn | aku | kau | Blunt soldier, short sentences |
| Merchants such as Swozblaet | saya | Tuan, Nona | Overdone sales talk |
| Serpent Reavers and their allies | kami | kau | Cold, formal, threatening |

A character not listed gets the style of their group. When a new recurring character appears, add a row here first.

## Sample lines

These are real lines from the first pack. Each one was encoded with the same library the tools will use.

| Who | Line | Indonesian |
|---|---|---|
| Journal | `ManSea001_00107` SEQ_00 | Untuk diakui sebagai petualang di negara-kota Limsa Lominsa, kamu harus mendaftar dulu di Adventurers' Guild. |
| Objective | `ManSea001_00107` TODO_00 | Bicara dengan Grehfarr di Crow's Lift. |
| Baderon | `ManSea001_00107` BADERON_000_1 | Hoi, selamat datang, `<if(gnum4,Nona,Bung)>`. |
| Baderon | `ManSea001_00107` BADERON_000_5 | Namaku Baderon, dan kedai paling ramah sejagat ini namanya Drowning Wench. |
| Baderon | `ManSea001_00107` BADERON_000_35 | Nah, iya! Selamat datang di Limsa Lominsa, tempat lautnya sehijau muka langgananku sehabis kebanyakan menenggak wiski Blackbelly! |
| Yellowjacket | `ManSea001_00107` YELLOWJACKETARMY_000_25 | Kau yang di sana, petualang. Kau datang dengan feri terakhir, bukan? |
| Swozblaet | `ManSea002_00108` SWOZBLAET_000_31 | Selamat `<if([gnum11<12],<if([gnum11<4],malam,pagi)>,<if([gnum11<17],siang,malam)>)>`, `<if(gnum4,Nona,Tuan)>`! Selamat datang di pasar terlengkap di seantero Eorzea, tempat setiap rak sampai mengerang menahan beban barang-barang ajaib dari empat penjuru dunia! |
| Staelwyrn | `SubSea050_00462` STAELWYRN_000_11 | Ah, kau pasti petualang yang dijanjikan Baderon. `<string(gstr1)>`, kalau tak salah? |
| Sevrin | `SubSea053_00465` SEVRIN_000_11 | Iya, aku Sevrin. Jadi sekarang kau pesuruhnya si tua itu? |
| Y'shtola | `SubSea057_00469` YSHTOLA_000_122 | Entah mengapa, kau tampak...`<br>`Maafkan aku. Barangkali kita bisa berbincang lagi setelah pikiranku lebih tertata. |
| Reyner | `ManSea007_00544` REYNER_000_102 | Anda telah menunjukkan tangan yang mantap, semangat yang teguh, dan pertimbangan yang matang. Andai saja Limsa Lominsa punya lebih banyak orang seperti Anda. |
| Merlwyb | `ManSea200_00546` MERLWYB_000_12 | Sudah lima tahun sejak kami yang selamat bangkit dari abu dan memandang Eorzea yang nyaris tak kami kenali... Lima tahun, dan rakyat masih juga menderita. |

## Rules

1. **Meaning before words.** Translate what a line does: a joke stays a joke, a threat stays a threat.
2. **Local wisdom through idiom.** When an English idiom has a natural Indonesian saying, use it. Don't force one into every line.
3. **No regional stereotypes.** A pirate sounds rough through word choice, not through one ethnic group's accent. Single words everyone knows (*juragan*, *awak*) are fine.
4. **No *gue* and *lu*.** They sound like present-day Jakarta, not Eorzea.
5. **Swearing keeps its strength.** *Sialan*, *keparat* and *brengsek* are fine where the English swears. No slurs.
6. **Gender.** Use *dia* for he and she. Older characters say *Nak* where the English has lass or lad. Keep the condition only when the address itself changes: `<if(gnum4,Nona,Tuan)>`.
7. **Length.** Aim for no more than 20% longer than the English. Shorten the sentence before shortening the character.
8. **Quest titles** are translated and have their own switch.

## Skill and trait descriptions

These are read in the middle of a fight, so they are short, exact and the same for every skill. Each line of the English stays one line, and every number stays.

| English | Indonesian |
|---|---|
| names of skills, effects and gauges | unchanged, also on a Japanese client |
| damage, enmity, combo, stack, charge, party, hotbar, weaponskill, spell, ability, HP, MP, KO | unchanged: players, guides and the interface use them |
| potency | potensi |
| unaspected damage | damage tanpa elemen |
| physical damage, magic damage | damage fisik, damage sihir |
| barrier | pelindung |
| recast, recast time | cooldown |
| cast time and recast time | waktu cast dan cooldown |
| action | skill. Only an act that is not a skill has another word: "tindakan", or "tombol aksi" for the four buttons of a gamepad |
| Additional Effect, Duration | Efek Tambahan, Durasi |
| Cure Potency, X Potency | Potensi Pemulihan, Potensi X |
| X Effect, X Duration, X Cost | Efek X, Durasi X, Biaya X |
| Combo Action, Combo Potency, Combo Bonus | Skill Combo, Potensi Combo, Bonus Combo |
| Maximum Charges, Blood Gauge Cost | Charge Maksimum, Biaya Blood Gauge |
| under the effect of X | selama X aktif |
| fire, ice, wind, earth, lightning, water damage | damage elemen api, es, angin, tanah, petir, air |
| damage over time | damage berkala |
| for the first enemy, and 50% less for all remaining enemies | untuk musuh pertama dan 50% lebih kecil untuk musuh lainnya |
| to all nearby enemies | semua musuh di sekitar |
| in a cone, in a straight line before you | dalam area kerucut, dalam garis lurus di depanmu |
| self or target party member | dirimu atau satu anggota party |
| upgrades X to Y | meningkatkan X menjadi Y |
| cast immediately | dirapal seketika |
| progress, quality, durability, CP, GP, integrity, collectability, synthesis, gathering, mooch, swimbait | unchanged: the crafting and gathering windows show them |
| Efficiency, Success Rate (crafting) | Efisiensi, Peluang Berhasil |
| step (crafting), step (dancer) | langkah, step |
| 30s, 1,200 | 30 detik, 1.200 |

A code such as `<if([gnum68==32],<if([gnum72>=94],600,500)>,500)>` gives the number for the player's job and level. Copy it whole. Where it chooses between words, translate the words and keep the conditions. A comma inside it is written `\,`.

A label ends in a colon and a space, both inside its colour: `Durasi: `.

### Labels in the tooltip

The labels around the description are short, and the types of skills stay in English, as they do inside a description. Each label has a box of fixed width, so a longer word may not fit: 50 pixels for range and radius, 86 for the last two rows and 114 for cast, recast and cost.

| English | Indonesian |
|---|---|
| Spell, Weaponskill, Ability, Auto-attack, DoL Ability, DoH Ability | unchanged, also on a Japanese client |
| Trait | Pasif |
| Range, Radius | Jarak, Radius |
| Cast | unchanged |
| Recast | Cooldown |
| Instant | Instan |
| 2.50s | 2.50 dtk (the game writes the number itself; descriptions say *detik*) |
| MP Cost | Biaya MP |
| Acquired | Dipelajari |
| Affinity | Untuk Job |

### Buffs and debuffs

These say what is happening to the player now, so most have no subject: "Damage yang diterima berkurang", not "Damage yang kamu terima dikurangi". An effect on an enemy is written the same way.

| English | Indonesian |
|---|---|
| damage dealt, damage taken | damage yang diberikan, damage yang diterima |
| is increased, is reduced | meningkat, berkurang |
| significantly, greatly, dramatically | drastis |
| sustaining, taking, suffering damage over time | menerima damage berkala |
| regenerating HP over time | HP pulih secara bertahap |
| HP recovery via healing actions | pemulihan HP dari skill penyembuhan |
| unable to execute actions, unable to move | tidak bisa menggunakan skill, tidak bisa bergerak |
| able to execute X | bisa menggunakan X |
| next X will require no time to cast | X berikutnya dirapal seketika |
| when this effect expires | saat efek ini habis |
| impervious, invulnerable, immune to | kebal terhadap |
| a barrier is nullifying damage | pelindung menangkal damage |
| status afflictions that can be removed by X | status merugikan yang bisa dihapus dengan X |
| fire resistance, slashing resistance | resistansi elemen api, resistansi tebasan |
| certain death when counter reaches zero | pasti mati saat hitungan mencapai nol |
| knockback, draw-in, evasion, parry, critical hit, direct hit | unchanged |

### Blue mage spellbook

| English | Indonesian |
|---|---|
| Type: Magic, Physical | Jenis: Sihir, Fisik |
| Aspect: Fire, None | Elemen: Api, Tidak ada |
| Damage: Slashing, Piercing, Blunt | Damage: Tebasan, Tusukan, Hantaman |
| Rank | Peringkat |

The story of a spell is told with a wink, in the voice of someone who collects monsters' tricks. Names of spells, monsters and places stay in English.

## Markup

- Inserted values such as `<string(gstr1)>` (the player's name) must all be kept. They can move anywhere in the sentence.
- Keep `<italic(1)>` and `<italic(0)>` around the word that carries the stress in Indonesian.
- Keep a speaker label such as `(-???-)` at the start of a line exactly as it is.
- Translate stage directions and keep the backslash: `\<sigh>` becomes `\<menghela napas>`.
- Keep the game's own dash (─) and curly quotes (“ ”).

## Actions & Traits window

A tab has room for 172 pixels in the game's large font, about 16 letters. The names of main commands and extras are translated, and a description uses the same name as the command (Inventaris, Perekam Duty, Panel Perintah). A name may be 169 pixels wide in the small font, as wide as the longest English one. The names of general actions such as Sprint stay in English, because macros look them up by name. So do the terms players use for crafting and gathering (progress, quality, durability, collectable, soul crystal).

| English | Indonesian |
|---|---|
| Actions & Traits | Skill & Pasif |
| Role, Class, Job, Pet, Companion, Squadron, Specialist, Spearfishing | unchanged |
| Weaponskills, Spells, Abilities, Duties | Weaponskill, Spell, Ability, Duty |
| General, Extras, Other | Umum, Ekstra, Lainnya |
| Main Commands, Orders, Performance | Perintah Utama, Perintah, Pertunjukan |
| Upgrades | Peningkatan |
| recast timer | cooldown |
| User Macros, Inventory, Journal, Map | Makro, Inventaris, Jurnal, Peta |
| ... Log | Log ...: Log Perburuan, Log Crafting, Log Tantangan |
| ... Finder | Pencari ...: Pencari Duty, Pencari Party, Pencari Raid |
| ... Guide | Panduan ...: Panduan Mount, Panduan Ikan |
| Friend List, Blacklist, Mute List | Daftar Teman, Daftar Blacklist, Daftar Mute |
| muted (a character), muted (sound) | di-mute, dibisukan |
| ... Configuration | Konfigurasi ...: Konfigurasi Sistem, Konfigurasi Karakter |
| fashion accessory, facewear | aksesori fashion, aksesori wajah |
| Free Company, Linkshell, Fellowship, Gold Saucer, Hall of the Novice, New Game+, Trust | unchanged |
| Character, Logs, Travel, Social, System | Karakter, Log, Perjalanan, Sosial, Sistem |

## Other windows and notifications

- A button or tab is as short as the English. Where the box is known, the text has to fit in it. Three labels have no room for the usual word and use another: *New* and *Place* stay in English, *Help* on the New Game+ window is "Info".
- Titles, tabs and buttons use capitals like the English (Simpan Pengaturan). Sentences do not.
- A window or button named in a sentence has the name it shows on screen.
- `<ennoun(Item,3,lnum1,1,1)>` prints a noun without an article. Choices that only served English grammar (a/an, his/her, was/were) are dropped.
- "your" becomes "-mu", with a hyphen after an English word: karaktermu, party-mu, retainer-mu.

| English | Indonesian |
|---|---|
| Unable to execute command. | Perintah tidak bisa dijalankan. |
| Unable to X. | Tidak bisa X. |
| You are not authorized to X. | Kamu tidak punya izin untuk X. |
| X canceled. Insufficient X. | X dibatalkan. X tidak cukup. |
| Settings, Configuration | Pengaturan, Konfigurasi |
| Apply, Cancel, Close, Save, Discard | Terapkan, Batal, Tutup, Simpan, Buang |
| default, toggle, cycle | bawaan, alihkan, gilir |
| enhancements, enfeeblements | buff, debuff |
| progress | progres, but the crafting stat stays "progress" |
| cross-world | lintas world |
| application, recruitment | lamaran, perekrutan |
| crest, furnishing, fixture, storeroom | lambang, perabot, komponen, gudang |
| company chest, saddlebag, treasure coffer | peti company, tas pelana, peti harta |
| waymark, strategy board, share code | penanda lokasi, papan strategi, kode berbagi |
| portrait, frame, accent | potret, bingkai, aksen |
| unconscious, incapacitated | KO |
| Adventurer Plate, and "plate" in its editor (Base Plate = Dasar Plate) | unchanged |
| gear set, glamour, glamour plate, hotbar, party, duty, retainer, venture, orchestrion, market board, estate hall | unchanged |
| h, m after a number | unchanged, as in the timers the game draws itself |

### Right-click menus

A command is a verb without "me-", as on a button.

| English | Indonesian |
|---|---|
| Send Tell, Examine, Follow, Mark | Kirim Tell, Periksa, Ikuti, Tandai |
| Trade (with a player), Trade (an item) | Ajak Trade, Masukkan ke Trade |
| Invite to X, Kick from X, Quit X, Disband X | Undang ke X, Keluarkan dari X, Keluar dari X, Bubarkan X |
| Promote to Leader, Demote from Leader | Jadikan Leader, Copot dari Leader |
| Equip, Unequip, Use, Discard, Split, Sort | Pakai, Lepas, Gunakan, Buang, Bagi, Urutkan |
| Try On, Dye, Link, Repair | Coba Pakai, Warnai, Tautkan, Perbaiki |
| Meld, Extract Materia, Retrieve Materia | Pasang Materia, Ekstrak Materia, Lepas Materia |
| Entrust to Retainer, Retrieve from Retainer | Titipkan ke Retainer, Ambil dari Retainer |
| Mount, Dismount, Ride Pillion | Naik, Turun dari Mount, Naik Boncengan |
| Summon, Dismiss (minion) | Panggil, Pulangkan |
| outfit (glamour) | setelan |
| Emote, Focus Target, Target, Status, Edit | unchanged |
| Away, Withdraw, Desynthesis, Aetherial Reduction, Decipher | unchanged: names of orders and actions |

## Duty descriptions

- A storyteller speaks to the player as *kamu*. The text may be a little literary, but never stiff. It stays within about 115% of the English.
- Names have no "the" before them: "Vault", "di Omphalos". "the Twelve" is the exception.
- A rank before a name is Indonesian (Uskup Agung Thordan VII, Laksamana Merlwyb, Kapten Carvallain), unless the game uses it as the name of an enemy or a person players know by it (King Thordan, Queen Eternal, Lord Hien).
- Sentences that return in several duties are the same each time.

| English | Indonesian |
|---|---|
| wandering minstrel | penyair pengelana |
| your mind's eye | mata batinmu |
| realm, star (the planet) | negeri ini, bintang ini |
| aetherial sea | lautan aether |
| great wyrm, dragonkind | wyrm agung, kaum naga |
| Light, Darkness (as powers) | Cahaya, Kegelapan |
| the Empire, imperial | Kekaisaran, kekaisaran; Garlean Empire is unchanged |
| the Far East | Timur Jauh |
| sky pirate, airship | bajak langit, kapal udara |
| simulacrum | tiruan |
| fiend, foe, comrades | makhluk jahat, musuh, rekan-rekan |
| cave | gua |
| Duty Roulette | Tugas Harian: "Tugas Harian: Leveling" |
| Daily Challenge | PvP: "PvP: Frontline" |
| Main Scenario | Skenario Utama, in a sentence "skenario utama" |
| Alliance Raid, Chaotic Alliance Raid | Raid Aliansi, Raid Aliansi Chaotic, in a sentence "raid aliansi" |
| quest battle, dungeon, trial, raid | unchanged; Raid Normal, Raid Savage, Raid Ultimate, Trial High-end |
| level sync, item level sync | sinkron level, sinkron item level |
| Explorer Mode, Silence Echo, World Visit | Mode Penjelajah, Echo Senyap, Kunjungan World |
| Unrestricted Party, Minimum IL, Greed Only, Lootmaster | unchanged |
| Limited Leveling Roulette | Tugas Harian Leveling Terbatas |
| adventurer in need | Role Dibutuhkan |
| casual, ranked, custom match | pertandingan santai, ranked, kustom |

## Names and terms

| English | Indonesian | Why |
|---|---|---|
| Actions, status effects, gauges, items, jobs, places, characters, organisations | unchanged | Matches the interface, macros and guides |
| Calamity, Echo, Ascian, primal, aether, beast tribe, elemental, Seventh Umbral Era | unchanged | World terms that players look up |
| quest, level, guild | unchanged | Already normal among Indonesian players |
| duty list, map and other interface labels | unchanged, except where that window is translated: "daftar duty", "Pencari Duty" | They must match what is on screen |
| adventurer | petualang | |
| city-state | negara-kota | |
| pirate | bajak laut | |
| Admiral, Commodore, Captain | Laksamana, Komodor, Kapten | Ranks are ordinary words; the name after them is unchanged |
| Mother Miounne | Ibu Miounne | What people call her, not part of her name |
| seventh hell | neraka ketujuh | A curse, not a place on the map |
| madam, sir | Nona, Tuan | |
| lass, lad | Nona, Bung (Baderon); Nak (older characters) | |
