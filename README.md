![Valkyrie, Valquiria, Valchiria, Walküre: Lenneth Recomp in French, Spanish, Italian and German](images/banner.png)

# Lenneth Recomp – French, Spanish, Italian and German

Unofficial translations for [Lenneth Recomp](https://github.com/jeffboiardee/Lenneth-Recomp), the native PC version of
**VALKYRIE PROFILE: LENNETH** (Android). One small Windows tool switches the game between English, French, Spanish,
Italian and German.

[Version française plus bas](#français)

**No game files are included.** You need your own copy of the game, already imported into Lenneth Recomp. This project
is not affiliated with Square Enix or with the authors of Lenneth Recomp.

Banner illustration: GhstBstrd. Unofficial fan art; the character belongs to Square Enix.

## The official project comes first

This is only an add-on. The PC version itself is **[Lenneth Recomp](https://github.com/jeffboiardee/Lenneth-Recomp) by jeffboiardee**, who did the work of
bringing the game to PC. Start there:

- Download and install the port: [official releases](https://github.com/jeffboiardee/Lenneth-Recomp/releases)
- Problems with the port itself (crashes, graphics, controllers): [official issues](https://github.com/jeffboiardee/Lenneth-Recomp/issues). Please switch the game
  back to English first and check that the problem is still there.
- Problems with a translation or with `Langue.exe`: the issues of **this** repository, not theirs.

## What is translated

- Dialogue, menus, items, skills, characters, tutorials
- Text drawn in images (title screen, menus, battle, credits)
- The options menu added by the port (Display & Voices, Cheats & Unlocks, achievements)

Not translated: the launcher window.

## Examples

These are the translated help screens of the game.

![The combo help screen in French, Spanish, Italian and German](images/example-combat.png)

![The world map help screen in the four languages](images/example-map.png)

<details><summary>English and French side by side</summary>

![Two combat help screens, English on the left, French on the right](images/example-before-after.png)

</details>

## State of the translations

They were made with the help of an AI, then checked by scripts (nothing missing, line lengths, consistent names).

| Language | State |
|---|---|
| French | Played in part, corrected from player feedback |
| Spanish, Italian, German | **Not yet read by a native speaker, not yet played through** |

Corrections are very welcome: open an issue with a screenshot and your suggestion.

## Install

You need Windows 10 or 11 (64-bit), Lenneth Recomp 0.1.1 with the game already imported, and about 450 MB of free space.

1. Close the game and its launcher.
2. Download the files: green **Code** button at the top of this page, then **Download ZIP** (about 120 MB). Unzip it and open
   its [`download`](download) folder. Copy `Langue.exe` and the `lenneth-<code>.patch` files you want
   (`fr`, `es`, `it`, `de`) into the Lenneth Recomp folder, the one that contains `game-data`.
3. Open `Langue.exe` and click a language. **English** puts the original files back.

**Updating from 1.0:** close the game, replace your `lenneth-<code>.patch` files with the new ones, open `Langue.exe` and
click your language again.

![The Langue.exe window with one button per language](images/tool.png)

`Langue.exe` is not signed, so Windows may show a warning. Its source is in [`src`](src/Langue.cs), and `src/build.cmd`
builds it with the compiler included in Windows.

**Game edition:** the translations were made and tested with the Crunchyroll edition, 0.1.9. The Square Enix edition has
not been tested. If its files differ, the tool says so and changes nothing. Please tell us in an issue either way.

## How it works

**Patches.** A `lenneth-<code>.patch` file is a zip: a list of files with their SHA-256 before and after, and for each
one only what differs from your own original (translated text and redrawn text images). The tool
1. checks every file against the list, and changes nothing if a data file is unknown;
2. keeps your originals in `langues\en` (do not delete that folder);
3. rebuilds each translated file from your original, and checks its SHA-256 before putting it in place.

Going from one language to another always starts from the originals. Saves are not touched.

**The port's own menu.** Those texts are inside `LennethRecomp-Game.exe`. The tool adds a section with the translated
texts at the end of the program and points the references to it. The rest of the program is not changed.

**After an update of Lenneth Recomp.** The game stays translated, but the port's menu goes back to English. Open
`Langue.exe` and click your language again: it looks for the known English texts in the new program and redirects them.
New or doubtful texts stay in English, and if fewer than 60 % are found the program is left alone. This was checked on
other builds of the port by reading the modified programs, not yet on a real later release.
If an update changes the game data itself, new patches will be needed.

## Changes

**1.0.1**
- Shorter names in the four languages for menu entries wider than the English ones: chapters, places, classes, skills,
  traits, spells, monsters and items. The same names were updated in dialogues, descriptions and on the world map.
- Two German item descriptions no longer run wider than the English text.
- `Langue.exe` is the same as in 1.0. Widths were checked by calculation, not yet on every screen in the game.

**1.0:** first release.

## Adding or correcting a language

The texts of the port's menu are in [`port-menu`](port-menu): `English|translation`, `~` for a new line, `¦` for a `|`.
To build a patch from two folders, one with original files and one with the translated ones:

```
Langue.exe --creer <originals> <translated> lenneth-xx.patch port-menu\xx.txt
```

Any `lenneth-xx.patch` next to `Langue.exe` gets its own button.

---

## Français

Traductions non officielles pour [Lenneth Recomp](https://github.com/jeffboiardee/Lenneth-Recomp), la version PC native
de **VALKYRIE PROFILE: LENNETH** (Android). Un petit outil Windows fait passer le jeu de l'anglais au français, à
l'espagnol, à l'italien ou à l'allemand.

**Aucun fichier du jeu n'est fourni.** Il faut posséder le jeu et l'avoir déjà importé dans Lenneth Recomp. Projet sans
lien avec Square Enix ni avec les auteurs de Lenneth Recomp.

Illustration de la bannière : GhstBstrd. Dessin de fan non officiel ; le personnage appartient à Square Enix.

**Le projet officiel d'abord :** ceci n'est qu'un complément. La version PC est **[Lenneth Recomp](https://github.com/jeffboiardee/Lenneth-Recomp), de
jeffboiardee**, à qui revient le travail de portage. Installez-la d'abord depuis sa
[page officielle](https://github.com/jeffboiardee/Lenneth-Recomp/releases). Un problème de traduction ou de `Langue.exe` se signale ici ; un problème du portage se
signale [chez lui](https://github.com/jeffboiardee/Lenneth-Recomp/issues), après avoir vérifié qu'il existe aussi en anglais.

**Ce qui est traduit :** dialogues, menus, objets, compétences, personnages, didacticiels, textes dessinés dans les images,
générique et menu d'options du portage. La fenêtre du lanceur reste en anglais.

**État :** traductions faites avec l'aide d'une IA, puis contrôlées par des scripts. Le français a été joué en partie et
corrigé. L'espagnol, l'italien et l'allemand n'ont **pas encore été relus par une personne dont c'est la langue**, ni
joués en entier. Signalez les erreurs dans les « Issues », avec une capture.

**Installation** (Windows 10 ou 11, Lenneth Recomp 0.1.1, environ 450 Mo libres)

1. Fermez le jeu et son lanceur.
2. Téléchargez les fichiers : bouton vert **Code** en haut de cette page, puis **Download ZIP** (environ 120 Mo).
   Décompressez-le et ouvrez son dossier [`download`](download). Copiez `Langue.exe` et les fichiers `lenneth-<code>.patch` voulus dans le dossier
   de Lenneth Recomp, celui qui contient `game-data`.
3. Ouvrez `Langue.exe` et cliquez sur une langue. **English** remet les fichiers d'origine.

**Depuis la 1.0 :** fermez le jeu, remplacez vos fichiers `lenneth-<code>.patch` par les nouveaux, ouvrez `Langue.exe` et
recliquez sur votre langue. La 1.0.1 raccourcit les noms de menu trop longs dans les quatre langues.

**Édition du jeu :** traductions faites et testées avec l'édition Crunchyroll 0.1.9. L'édition Square Enix n'a pas été
testée ; si ses fichiers diffèrent, l'outil le dit et ne modifie rien.

**Fonctionnement :** les patchs ne gardent que les différences avec vos propres fichiers. L'outil reconnaît chaque fichier
par son empreinte, garde les originaux dans `langues\en`, reconstruit les fichiers traduits et les vérifie avant de les
poser. Les sauvegardes ne sont pas touchées.

**Après une mise à jour du portage :** son menu d'options repasse en anglais. Rouvrez `Langue.exe` et recliquez sur votre
langue : les textes connus sont retraduits, les nouveaux restent en anglais.
