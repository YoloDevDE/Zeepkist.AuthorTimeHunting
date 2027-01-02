# mod.io

Everything the mod page shows, kept here instead of being edited on mod.io. Each run saves what the page said before as
the artifact `page-before` on GitHub.

| What                        | File                          | Goes up                                   |
|-----------------------------|-------------------------------|-------------------------------------------|
| Summary, 250 characters max | `summary.txt`                 | with the release (`v*` tag)               |
| Description, Markdown       | `description.md`              | with the release                          |
| Tags, one per line          | `tags.txt`, if present        | with the release                          |
| Patch notes                 | `patch-notes/<version>.md`    | with the release, as the file's changelog |
| Thumbnail                   | `thumbnail/`                  | by hand: `Thumbnail` in the Actions tab   |
| Gallery                     | `media/`                      | by hand: `Media` in the Actions tab       |
| Beta project                | `beta/`                       | summary and description with every beta tag |

`CHANGELOG.md` at the top of the repo stays the long list kept during the work; the patch notes are its short form.
