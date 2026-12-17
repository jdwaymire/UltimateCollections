# Changelog

## 1.5.0 (2026-12-17)

### Choose titles by tag, genre, studio, director and country

- **`tag`** adds the titles you tagged in Emby: `tag Jul`.
- **`genre`**, **`studio`**, **`director`** and **`country`** narrow a collection down (`release_years 1980 1989` plus
  `genre Horror` = 80's horror), or search your whole library when a collection has only these. They use what Emby already
  knows, so nothing is downloaded.
- A name nothing in your library has is reported with close ones (*did you mean Marvel Studios?*), and the collection is
  left as it is, so a typo never empties it.
- **Countries:** Emby stores the full name for most titles (*United States of America*) but a two-letter code for some
  (*us*), often older entries. The plugin treats the common ones as the same (`USA`, `US`, `UK`, `GB`, `DE`...). For other
  countries, add one line with the name and one with the code. TV shows may have no country in Emby at all. See *Countries*
  in the README.

### More control over what stays out

- **`exclude_tag`** and **`exclude_title`**, next to `exclude_genre` and `exclude_keyword`.
- **An exclude now always wins.** Before, `title` ignored every exclude and `exclude_keyword` did nothing for `mdblist` and
  `title`. **If you use those together, a collection may lose a few titles on the next run:** the ones you excluded.
- **Dry run** lists what was left out and why.

### Libraries and a limit

- **`library`** uses only the Emby libraries you name, for one collection or (in `[global]`) for all of them. Asked for in
  [#3](https://github.com/jdwaymire/UltimateCollections/issues/3).
- **`limit 100`** keeps only the best rated titles: with `release_years 1980 1989` it makes a *Top 100 of the 80's*.

Everything above is optional: collections that don't use it stay as they are.

## 1.4.1 (2026-12-17)

### Home screen rows: hide what you have already watched

- **Hide titles a user has already watched** on the Home Screen tab (off by default), for rows and the spotlight
  banner. Each user has their own: what one person watched still shows for the others. The collection itself keeps
  every title.
- **`home_hide_watched yes`** (or `no`) sets it for one collection, overriding the page setting. Changing it never
  causes a list download.
- Existing rows follow on the next run after the setting changes.
- **Good to know for seasonal collections:** Emby only knows *watched* or *not watched*, not when. Christmas movies
  watched last year stay hidden this year too, so leave this off for collections you watch again every year.

### Fix: "Could not load the status"

- On Windows, the settings page could show *Could not load the status* when it read the plugin's files at the moment a
  run was saving them, and the run itself could have failed to save them. The two now wait for each other.
- One failed status check no longer stops the page's updates: it tries again every few seconds.

## 1.4.0 (2026-10-19)

### Home screen rows: choose the order

- **Row order** on the Home Screen tab: *Collection order* (as before: release date, oldest first), *Newest first*,
  *Oldest first*, *Highest rated*, *Recently added* or *Random*. A seasonal row like Halloween can now open on this
  year's films instead of the oldest one. Fixes [#2](https://github.com/jdwaymire/UltimateCollections/issues/2).
- **`home_sort`** sets the order for one collection (`home_sort newest`), overriding the page setting. Changing it
  never causes a list download; an unknown value is a warning and the page setting is used.
- Existing rows get the new order on the next run after the setting changes. An order a user picks for a row in
  Emby's own home screen settings is kept until the setting changes again, and rows the plugin takes over keep an
  order they already have. With *Collection order* (the default) nothing changes for anyone.
- *Rows right now* shows each row's order.

## 1.3.0 (2026-10-15)

### A new settings page: status at a glance, tabs, run history

- **Status cards** at the top: *Collections* (how many are in Emby now, how many are configured, which seasonal one
  appears next; click for a list of every collection with its source, title count and season), *Home rows* (on or
  off, how many users, what is showing) and *Last run* (when, what it changed, errors). A line next to the title says
  how the last run went, and **Dry run** shows in orange there and on the card, so it is hard to leave on by accident.
- **Tabs** instead of one long form: **Settings** (opens first), **Images**, **Home Screen**, **Clean-up** and
  **History**. The page follows Emby's theme (light or dark) and fits Emby's settings page width.
- **Run now** on the Settings tab starts the sync task straight away (the same task as under Scheduled Tasks), and the
  page shows its progress and result when it finishes.
- **History** tab: every run (the last 200), quiet nights included, with when it ran, how it was started (scheduled,
  Run now, or by hand from Scheduled Tasks) and what it changed ("Halloween created with N titles", "Time Travel +2
  -0 titles"). Click a run for the details; *Changes only* hides the quiet ones. Kept in `history.json`.
- **Settings** tab: the TMDb token shows as one line (*Token saved* / *Change*) once it works, and opens again with a
  warning when TMDb refused it. The collections text is now called **Configuration text** and counts its collections.
  **Ignore seasons** is greyed out unless **Dry run** is on (it only ever worked in a dry run). *Log the matching
  titles* is now **Debug - Log Matching Titles**, at the bottom of the run options.
- **Images** tab replaces the *Custom images* popup: every collection as a poster tagged *Drawn* or *Override*; click
  one for its poster and backdrop, **Poster style...**, **Override Poster...** and **Override Backdrop...**. Previews
  of collections that are not built yet are drawn one at a time, only for the posters on screen.
- **Home Screen** tab (was the *Home screen rows* section): **Manage Home Screen** switch, users picked with name
  chips, Cards/Spotlight and where new rows go as buttons, and the rows list.
- **Clean-up** tab: *Delete unused images*, *Clear orphaned rows* and the Danger zone (*Delete All Collections*,
  folded closed) in one place.
- **Unsaved changes** shows next to Save while something on the Settings or Home Screen tab is not saved yet.
- Nothing changes in how collections are built; existing settings carry over as they are.

## 1.2.2 (2026-10-14)

### Fix: new users lost Emby's default home screen rows

Fixes [#1](https://github.com/jdwaymire/UltimateCollections/issues/1).

- A user who had never changed their home screen (for example a newly created user) ended up with **only the
  seasonal row** after the task ran: Emby's own rows (My Media, Continue Watching, Latest ...) disappeared. The plugin
  now saves Emby's default rows first, the way Emby's own home screen editor does, and adds its row after Continue
  Watching as intended.
- Users already affected are repaired on the next run: their home screen goes back to Emby's defaults and the
  collection rows are added again. Each user's home screen is backed up first.

## 1.2.1 (2026-10-14)

### Clean-up buttons and a clearer TMDb token error

- **Delete unused images** in the *Custom images* popup: shows how many image files in the plugin's `images/` folder
  no collection uses (left over from a renamed or removed collection, or extra copies of the same poster), lists
  them, and deletes them with one button.
- **Clear orphaned rows** in the *Home screen rows* section: counts and lists collection rows on your users' home
  screens whose collection no longer exists, and removes them with one button. Emby hides these empty rows, but they
  stay in each user's home screen settings and an empty first row stops a spotlight from showing full-screen. Works
  whether or not the plugin manages home screen rows; while it does, its own rows waiting for next season are kept.
  Each user's home screen is backed up first.
- **Clearer TMDb error:** a refused token now says *"TMDb refused the token (HTTP 401 Unauthorized)"* and explains
  to use the **API Read Access Token**, not the shorter API Key. After the first refusal the run stops asking TMDb
  and ends with one clear error line. The token field also warns when what you pasted looks like the API Key.

## 1.2.0 (2026-10-12)

### Home screen rows: collections on your users' home screens

- New **Home screen rows** section on the settings page (Emby 4.10 or newer). **Off by default**, so nothing changes
  until you switch it on; if you already use another plugin for home screens, let only one of them manage collection
  rows.
- Seasonal collections get a row automatically: Halloween appears on the home screen when its season starts and
  hides when it ends. Other collections get one with the new key `home_screen yes`; `home_screen no` keeps one off.
- Choose which users get the rows (all users, or a list), the style (a row of posters, or a big **spotlight** banner;
  per collection with `home_screen spotlight`), and where new rows go (after Continue Watching, at the top, or at the
  bottom).
- Rows stay put all year: out of season they are empty and hidden, and next season they come back in the same spot,
  so users can arrange their home screen and keep it that way. A row a user removes stays removed.
- Only one spotlight shows at a time; when two spotlight collections overlap, the first one in the settings keeps it.
  Optionally, a seasonal spotlight moves to the top when its season starts (the full-screen banner in the web app).
- Rows already on a home screen for one of the plugin's collections (made by hand, or copied with Emby's *Copy Data
  to Users*) are taken over instead of doubled. Rows for anything else are never touched.
- A **Rows right now** table shows each collection's row (showing, hidden until a date, or none) and how many users
  have it.
- Each user's home screen is backed up before the plugin first changes it on a day. Switching the feature off asks
  whether to remove the plugin's rows or leave them.

## 1.1.5 (2026-10-12)

### Custom images: use your own poster or backdrop for any collection

- New **Custom images...** button on the settings page: upload, replace or remove a poster and a backdrop for each
  collection (JPEG or PNG, up to 10 MB). The popup shows each image cropped the way Emby's apps show it, says how
  much is cut off, and shows the whole picture on hover or tap.
- Collections without a custom image show their current artwork, or a preview when they are not built yet (out of
  season, or new).
- Images live in the plugin's `images/` folder, named after the collection (for example `Halloween.jpg` and
  `Halloween backdrop.png`). Names are matched loosely, so files can also be copied in by hand.
- The sync uses a custom image instead of drawing one, uploads it again when the file changes, and keeps the current
  image if a file is unusable. `posters no` still applies custom images.

### Other changes

- Off-season collections now keep their list up to date, so their posters can be previewed and they appear from a
  ready list on the first day of their season.

## 1.0.0 (2026-10-09)

First public release.
