# Assets

- Own files are lowercase with dashes: `menu-pattern.png`, `war-horn.wav`.
- Files from a pack keep the pack's names (`fonts`, `icons/kenney`, `icons/noto`, `icons/svg`, `prompts`), so they can be
  found in the pack again. Each pack folder has its license.
- The code loads files by their LogicalName in `AuthorTimeHunting.csproj`: moving a file here changes only its `Include`.

| Folder           | What                                                             |
|------------------|------------------------------------------------------------------|
| `fonts`          | ATH's font                                                       |
| `icons`          | sources of the icon atlas and `icons.png`, built by `tools/iconatlas.py` |
| `images`         | pictures the mod shows: menu background and pattern, trophy art  |
| `medals`         | ATH's own medals                                                 |
| `prompts`        | controller and keyboard buttons                                  |
| `sounds`         | ATH's sounds                                                     |

What goes on the mod page - thumbnail, gallery, description, patch notes - is in `modio/`.
