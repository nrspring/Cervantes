# Cervantes

A desktop app for planning and writing stories. You lay a story out as cards on a canvas, join them with arrows to show
how it runs, write the chapters, and print the book to PDF.

**[Watch the tutorial video](https://youtu.be/7HC9gEcGeeA)**

It is built with .NET and [Avalonia](https://avaloniaui.net/), and keeps everything in a SQLite database in a folder
you choose. Nothing is sent anywhere.

![A story on the canvas: characters on the left, scenes in the middle, chapters running down from Start and notes on the right, with the cards joined to one scene lit up](docs/images/canvas.png)

## What it does

**Plan on a canvas**

- Four kinds of card: **chapters** (where you write), **scenes** (what happens), **characters** (physical description,
  speaking style, mannerisms, arc and miscellaneous) and **notes** (a name and some text, for anything else).
- Drag from a dot on one card to another to join them. A character joins to a scene, a scene to another scene or to a
  chapter, and a chapter to the chapter that follows it. A note joins to any number of scenes, characters and chapters,
  or to none.
- A chapter lists its scenes, the characters in them and its notes, from those arrows, and shows its word count.
- Rest the pointer on a card to light up the cards it is joined to: a character's scenes and their chapters, a scene's
  characters and chapters, a chapter's scenes and their characters.
- A new card appears next to the last one of its kind that you added or moved. Scene and character cards widen, then
  grow taller, to show their whole name.

**Keep the book in order**

- The **Start** card marks where the book begins. Following the chapter arrows from it gives the reading order.
- Each chapter leads to one other at most, and never back to one already passed. An arrow that would break either rule
  turns red and says why.
- Chapters that Start doesn't lead to would be left out of the PDF. Each carries a slowly pulsing red warning icon, and
  a note in the corner counts and lists them.

![An arrow turning red because the chapter already leads elsewhere, beside a chapter that would be left out of the PDF, marked with a red icon](docs/images/path.png)

**Write**

- Changes are saved as you go: after a short pause, or every ten seconds if you don't stop.
- A word count on each chapter card and under the writing, and a word and character count for the chapters of the
  current draft.
- Spell checking with the Windows spell checker, which you can turn off for a single story in its details.

![Writing a chapter, with its scenes and characters listed beside the text](docs/images/chapter.png)

**Revise without losing work**

- A story can have several **drafts**. A new draft starts as a copy of an existing one, notes included.
- While editing a card you can look back at how it read in other drafts. Those are read only.
- A **checkpoint** keeps a draft exactly as it is now. It never changes, and can be imported as a new draft.

**Get it out**

- **PDF** of the current draft, with a choice of page size, typeface, page numbers, ornaments, borders and drop
  capitals, and optionally a title page, contents, appendices for characters, scenes and notes, and margins for
  double-sided binding.
- **Text** saves every draft (not checkpoints) as plain text files in a zip. A note's text is added to the file of each
  chapter, scene and character it is joined to, and all the notes are gathered in `Notes.txt`:

  ```text
  Draft 1/
      Chapters/
      Scenes/
      Characters/
      Notes.txt
  Draft 2/
      ...
  ```

  Chapters on the path from Start are numbered in reading order.

![Making a PDF: page, type and decoration choices beside a preview of the first chapter](docs/images/pdf.png)

## Getting started

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). The app is developed and used on Windows; it has not
been tried on macOS or Linux, and spell checking is Windows only.

```powershell
git clone https://github.com/nrspring/Cervantes.git
```

```powershell
cd Cervantes
```

```powershell
dotnet run --project Cervantes.App
```

The first time it runs, Cervantes asks where your stories should live and suggests `Documents\Cervantes`.

![The library, with each story shown as a book cover](docs/images/library.png)

On the canvas:

| To | Do this |
|---|---|
| Open a card | Click it |
| See what a card is joined to | Rest the pointer on it |
| Move a card | Drag it |
| Join two cards | Drag from a dot on one to the other |
| Remove an arrow | Click it, then press <kbd>Delete</kbd> |
| Call off an arrow you're drawing | Press <kbd>Esc</kbd> |

## Your data

| What | Where |
|---|---|
| Stories | `Cervantes.db`, in the folder you chose |
| Backups | `Backups\`, beside the database |
| Settings | `%APPDATA%\Cervantes\settings.json` |

- A copy of the database is made each day the app runs, and the last 14 days are kept.
- Another copy is made before a new version of the app updates the database. These are not removed.
- To restore one, close Cervantes and put the copy where `Cervantes.db` is, under that name. Move the old
  `Cervantes.db`, `Cervantes.db-wal` and `Cervantes.db-shm` out of the way first.

## Development

```powershell
dotnet build Cervantes.sln
```

### Layout

| Project | What is in it |
|---|---|
| `Cervantes.App` | The Avalonia app: views and view models |
| `Cervantes.Services` | Stories, drafts and cards, the path rules, backups, PDF and text export |
| `Cervantes.Data` | Entities, the EF Core context and migrations |
| `Cervantes.Data.Sqlite` | Base repositories for SQLite |
| `Cervantes.Mvvm` | Shared view models, controls and converters |
| `Cervantes.Validation` | Validation rules |
| `Cervantes.Data.Sqlite.SourceGeneration` | Source generator for the entity repositories |
| `Cervantes.Mvvm.SourceGeneration` | Source generators for DTOs, data grids and view controls |
| `Cervantes.Tests` | xUnit tests |

### Running the tests

The tests use xUnit v3 on Microsoft.Testing.Platform, which `global.json` selects for `dotnet test`.

```powershell
dotnet test
```

They touch no database or settings file, so they are safe to run beside your real stories.

### Running a copy that leaves your stories alone

Cervantes remembers its database folder in its settings. Set `CERVANTES_DATA_DIR` to keep the settings somewhere else,
and the app starts as if for the first time. Choose a scratch folder when it asks.

```powershell
$env:CERVANTES_DATA_DIR = "$env:TEMP\cervantes-test"; dotnet run --project Cervantes.App
```

The variable lasts for that terminal window. An empty value is ignored, and your real settings are used.

### Changing the database

Add a migration; the app applies it to the database the next time it starts, after backing it up.

```powershell
dotnet tool restore
```

```powershell
dotnet ef migrations add NameOfTheChange --project Cervantes.Data
```
