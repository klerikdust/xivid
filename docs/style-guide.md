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

## Skill descriptions

These are read in the middle of a fight, so they are short, exact and the same for every skill. Each line of the English stays one line, and every number stays.

| English | Indonesian |
|---|---|
| names of skills, effects and gauges | unchanged, also on a Japanese client |
| damage, enmity, combo, stack, charge, recast, party, hotbar, weaponskill, spell, ability, HP, MP, KO | unchanged: players, guides and the interface use them |
| potency | potensi |
| unaspected damage | damage tanpa elemen |
| physical damage, magic damage | damage fisik, damage sihir |
| barrier | pelindung |
| action | aksi |
| Additional Effect, Duration | Efek Tambahan, Durasi |
| Cure Potency | Potensi Pemulihan |
| Combo Action, Combo Potency, Combo Bonus | Aksi Combo, Potensi Combo, Bonus Combo |
| Maximum Charges, Blood Gauge Cost | Charge Maksimum, Biaya Blood Gauge |
| under the effect of X | selama X aktif |
| 30s, 1,200 | 30 detik, 1.200 |

A code such as `<if([gnum68==32],<if([gnum72>=94],600,500)>,500)>` gives the number for the player's job and level. Copy it whole.

## Markup

- Inserted values such as `<string(gstr1)>` (the player's name) must all be kept. They can move anywhere in the sentence.
- Keep `<italic(1)>` and `<italic(0)>` around the word that carries the stress in Indonesian.
- Keep a speaker label such as `(-???-)` at the start of a line exactly as it is.
- Translate stage directions and keep the backslash: `\<sigh>` becomes `\<menghela napas>`.
- Keep the game's own dash (─) and curly quotes (“ ”).

## Names and terms

| English | Indonesian | Why |
|---|---|---|
| Actions, status effects, gauges, items, jobs, places, characters, organisations | unchanged | Matches the interface, macros and guides |
| Calamity, Echo, Ascian, primal, aether, beast tribe, elemental, Seventh Umbral Era | unchanged | World terms that players look up |
| quest, level, guild | unchanged | Already normal among Indonesian players |
| duty list, map and other interface labels | unchanged | They must match what is on screen while the interface is English |
| adventurer | petualang | |
| city-state | negara-kota | |
| pirate | bajak laut | |
| Admiral, Commodore, Captain | Laksamana, Komodor, Kapten | Ranks are ordinary words; the name after them is unchanged |
| Mother Miounne | Ibu Miounne | What people call her, not part of her name |
| seventh hell | neraka ketujuh | A curse, not a place on the map |
| madam, sir | Nona, Tuan | |
| lass, lad | Nona, Bung (Baderon); Nak (older characters) | |
