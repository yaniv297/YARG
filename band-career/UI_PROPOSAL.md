# Band Career: UI proposal

Menu structure, how the screens get built, and how they look, for the **first playable**. It's grounded in what YARG's interface is made of on `dev` @ 01c3a72. Mockups of the main screens are in the companion design page.

## 1. What YARG's interface is made of

Everything below already exists and is reused. Nothing here needs new art.

| Piece | What it gives us | Where |
|---|---|---|
| Menu stack | Screens are `MenuObject`s under `MenuManager` in the menu scene, opened with `PushMenu(Menu)` and closed with `PopMenu()`. They're registered in `SingletonAwake` from the children. | `Menu/MenuManager.cs` L82–86, L128–188 |
| `ListMenu<TViewType, TViewObject>` | A pooled, scrolling list with selection, wrap-around, mouse wheel, non-selectable rows, and **category header rows** (`BackgroundType.Category`). The music library, History and YARG's own career screen are all built on it. | `Menu/Common/ListMenu/` |
| `HeaderTabs` | Tabs whose list can be set from code (`Tabs` setter). | `Menu/Common/Header/HeaderTabs.cs` |
| `Navigator` + `NavigationScheme` | Maps frets to actions. The **help bar draws the fret-coloured hints by itself**, and hold-to-confirm actions are built in (`holdSeconds`). | `Menu/Navigation/` |
| `DialogManager` | Message (with TMP rich text), list, **text input** (`ShowRenameDialog`), confirm-delete, library search, song picker, image. One at a time. | `Menu/Persistent/DialogManager.cs` |
| `ToastManager` | Small notices ("Offer received"). | `Menu/Persistent/Toasts/` |
| `MenuColors` | The palette. All menus read it through `MenuData.Colors`. | `Art/Menu/Data/MenuColors.asset` |
| Fonts | Menus use **Barlow** (Regular, Medium, SemiBold). Red Hat Display ships too. | `Art/Fonts/` |
| Album art | `SongEntry.LoadAlbumData`, which the library sidebar uses. Free imagery: it's your library. | `MusicLibrary/Sidebar.cs` L594–601 |

The palette (from `MenuColors.asset`):

| Role | Colour |
|---|---|
| Selection / primary text | `#2ED9FF` cyan |
| Row text, unselected | `#9FA3C8`, secondary `#436992` |
| Dark button / panel | `#273647` |
| Confirm / positive | `#17E289` green |
| Cancel / negative | `#F32B37` red |
| Frets | green `#17E289`, red `#F32B37`, yellow `#FFBB0D`, blue `#3784F9`, orange `#FF8413` |
| **Setlist** rows | `#FFD4DA`, secondary `#996A78` |
| Headers | `#C7E0FF`, `#B2CDED`, `#5D7EA6` |

The header art is a near-black bar with a thin blue line and a soft shadow (`Art/Menu/Common/Header/Header.png`).

## 2. Menu structure

```
Game Modes ── Band Career (Yellow)
   └─ YOUR BANDS (continue one · form a new band: name → home scene)
        └─ HUB  ← everything comes back here
        ├─ Inbox item → REPORT PAGE (gig, single, rehearsal, scene news)
        ├─ Rehearse → pick songs → [YARG band setup → songs] → rehearsal report
        ├─ Gig offers → GIG SCREEN (offer + setlist builder)
        │                 → [YARG band setup → songs → score screens] → gig report
        ├─ Record a single → pick A-side (+ optional B-side) → promo choice → release
        │                 → weekly response reports arrive in the inbox
        ├─ Repertoire → REPERTOIRE (song states, mastery, what people say)
        ├─ Past reports (re-read anything)
        └─ Next week (with nothing booked)
```

Five real screens: **Your bands**, **Hub**, **Gig**, **Repertoire**, **Report page**. Everything else is a dialog YARG already has.

- **Your bands.** Every band you've formed, newest played first, plus "+ Form a new band". Each band is its own save. Starting a new band never ends another. A band can **take a break** and come back; nothing is deleted from this screen.

- **Hub.** The header shows the band name, week and cash. One list, in sections:
  - **This week:** unread inbox items and offers.
  - **Do something:** Rehearse, Gig offers, Record a single, Next week.
  - **The band:** Repertoire, Past reports.
  
  A detail panel on the right describes whatever row is selected: a report's opening line, an offer's venue and pay, and so on.
- **Gig.** The left list is the setlist: song slots with running time, then "+ add song". The right panel shows the offer (venue, scene, slot length, pay, what the promoter said) and a **time bar** that fills as songs are added.
  - Mastered songs carry a **SIM** tag: they're simulated and skipped in play.
  - Green starts the show. The real songs play as one YARG show, using the setlist code the spike already proved.
- **Repertoire.** The band's songs in sections: *In the set* (mastered), *Learning*, *Not played yet*.
  - The detail panel shows album art, **mastery (visible, it's your progress)**, times performed, and what audiences say in words.
  - Hidden numbers never appear as bars.
- **Report page.** A full-screen reading page, like a music-press clipping: headline, a crowd/press quote, a line per song, the money, and what changed. It serves gig reports, single reports and scene news.

### Controls

Guitars have strum up/down and five frets. Left/Right isn't on every guitar. So:

| Input | Everywhere |
|---|---|
| Strum up/down | Move in the list |
| Green | Open / confirm |
| Red | Back |
| Yellow, Blue, Orange | Up to three contextual actions per screen, labelled in the help bar |
| Hold | Anything destructive (drop an offer, retire the band) |
| Mouse | Clicks rows like every YARG list |

Gig screen actions: Yellow **add song** (repertoire picker first, then library search), Blue **play ↔ simulate** (mastered songs only), Orange **move up**, hold Orange **remove**.

## 3. Assumptions I'm challenging (cut or simplified for the first playable)

| Design idea | Why it's expensive | First playable |
|---|---|---|
| Tabbed screens (Inbox / Band / Songs / Calendar) | History's tabs aren't on any fret in its scheme (`HistoryMenu.cs` L56–78), so tabs mean mouse or Left/Right. | **Sections in one list**, like the library's categories. |
| A calendar screen | A whole screen for one number. | The week sits in the hub header. Every action states its cost ("takes 1 week"). |
| Drag-to-reorder setlists | Not doable on a guitar. | "Move up" on Orange. Order matters little in v1 (no pacing scoring yet). |
| Release planner (title, tracklist, order, studio, budget) | Five decisions with no simulation behind them yet. | **Single: A-side, optional B-side, promo none/small/big.** Title = A-side. |
| Fan-group screens, scene maps, charts pages | Visuals for systems that are cut from v1. | Scenes appear only as **words in reports** and one line per scene in the hub panel. |
| Stats on the score screen | `ScoreScene` is YARG's own scene. Touching it means editing its prefab. | Our gig report comes **after** YARG's score screens, back in the career. |
| Save slots as a menu feature (rename, copy, delete) | Slot management screens. | **Several bands from day one**, as a plain list (same screen clone as the hub). One DB file per band. No delete or rename in v1. A band can take a break instead of retiring. |
| Localised career text | Thousands of report lines through `Localize.Key`. | Career text is plain English in code/JSON. Only the help-bar labels get keys (`Menu.BandCareer.*` in `en-US.json`), because `NavigationScheme` requires keys. |

## 4. How the screens get built

You won't be clicking in the Unity Editor, and I write code on a Mac without Unity. Four options:

| Option | Looks native? | Built without the Editor? | Risk |
|---|---|---|---|
| **A. Clone a YARG menu at runtime and swap in our logic** | Yes: the same header, rows, highlight, scrollbar and fonts | Yes | Depends on private field names. Guarded, fails loudly. |
| B. Build every widget from code (uGUI + TMP) | Close, if fonts, colours and sprites are borrowed | Yes | Lots of layout code. Plainer. |
| C. Prefabs made in the Editor | Yes | **No**: every change needs the Editor on Windows | I can't see or edit them. You'd do Unity work. |
| D. UI Toolkit (UXML/USS) | **No**: YARG has zero of it | Yes | Separate input and focus system from `Navigator`. Layering with YARG's dialogs and help bar is uncertain. |

**Recommendation: A for the list screens, B for the panels and the report page.**

### A: the template clone (Hub, Gig, Repertoire)

YARG's **History** screen is a `ListMenu` with a header and category rows (`HistoryMenu : ListMenu<ViewType, HistoryView>`). It's the closest existing screen to the hub. At menu-scene load:

1. Find History's `MenuObject` under `MenuManager` (it's in the scene, inactive). `Instantiate` it while it's still inactive, so nothing runs yet.
2. Read History's list wiring from the clone: row prefab, row parent, scrollbar. Then remove the `HistoryMenu` component and add ours (e.g. `CareerHubMenu : ListMenu<History.ViewType, HistoryView>`), wired with the same three references. Unity remaps references inside a cloned hierarchy, so they point into the copy.
3. Set the clone's `Menu` id and register it with `MenuManager`.
4. Our rows are small classes deriving from History's `ViewType`: primary text, secondary text, category or normal. They render in History's real row prefab.
5. The detail panel (B) is added next to the list and the list is narrowed to make room.

If any step fails (a renamed field after an upstream pull), the career shows a toast and falls back to the spike's dialogs. The game never breaks.

### B: the code-built kit

- **Panel.** A dark rounded panel (`#273647` with transparency), using the dialog background sprite borrowed from an existing dialog.
- **Text.** Barlow borrowed from an existing TMP text, so no font loading. Heading, subheading, body (rich text), quote (italic), tag pill.
- **Meter.** Mastery only.
- **Album art.** A RawImage with `LoadAlbumData` on a background thread, the same way as the library sidebar.
- **Report page.** A full-screen scroll view built from the same pieces.

### Edits to YARG's own files

Only `MenuManager` changes:
- two enum values;
- the allow-list entry, so songs return to the career;
- a 5-line hook in `SingletonAwake` so our menus register at the same moment YARG's do.

That's about 15 lines. The rest lives in `Assets/Script/BandCareer/UI/`.

## 5. Visual direction

- **Look like YARG first.** Same header bar, list rows, cyan selection, help bar, Barlow, dark navy. The career should feel like a mode of the game, not a mod on top of it.
- **Career identity through YARG's own setlist colour.** YARG already uses pink (`#FFD4DA` / `#996A78`) for setlist items. A gig *is* a setlist, so that's the career's accent: section headings, the setlist on the gig screen, report headlines.
- **Colour has meaning.** Cyan = where you are. Green = good news, gold `#FFBB0D` = mastered, red = bad news. Pink = the band's own stuff.
- **Words are the readout.** Hidden values become word scales:
  - crowd: *polite → warm → loud → wild*;
  - a song's standing: *unknown → noticed → liked → requested → beloved*.
  
  Reports quote people ("someone near the bar kept shouting for *Deep Cut*"). Only **mastery, cash, week and set length** are shown as numbers or bars, because they're yours.
- **Album art is the imagery.** It sits in the detail panel, the setlist rows and the report headline strip. No new illustration work.
- **Motion:** none beyond YARG's own selection transitions in v1.

## 6. Build order for the UI

1. **Spike:** compile on Windows and run `SPIKE.md`'s checklist (dialogs only).
2. **UI spike:** the History-clone Hub with three dummy rows and a detail panel. One Windows test proves approach A. If it fails, fall back to B and I adapt; nothing else depends on it.
3. Hub, Gig and Repertoire screens, plus the report page, wired to the simulation.
4. Single release plus weekly response reports in the inbox.
5. Designer view: hold Select on any detail panel to show the hidden numbers. Dev builds only.
