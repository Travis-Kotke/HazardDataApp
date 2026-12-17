# HazardDataApp

.NET 10 MAUI Android and Windows admin companion to the student safety app.
The app opens on a full-page admin login screen. After sign-in, the Reports tab
lists and filters reports, Article manages safety articles, Buildings manages
campus buildings, and Stats summarizes reports.
On Article, select a row to edit its title and contents in the right-hand panel.
Save changes updates that article in Supabase without changing its publication
status or creation date. New article opens a blank creation form. Switching
articles or choosing New article asks before discarding unsaved changes. The
three row buttons publish/unpublish, download, or delete the article; selecting
a row does not save anything until Save changes is pressed.

### Article formatting

The Article editor stores Markdown directly in the existing `articles.body` text
column. No schema change or conversion of existing articles is required. Select
text and use Bold, Italic, Heading, List, or Link, then choose Preview to check
the result. Edit returns to the same text; saving preserves the Markdown source.
Heading and list buttons apply to the current line or selected lines. Link inserts
an editable `https://example.com` placeholder. Preview does not save the article.

The student app must render `body` as **CommonMark Markdown**, supporting `**bold**`,
`*italic*`, `## Heading`, `- bullets`, `1. numbered lists`, and `[label](https://...)`.
The admin preview uses Markdig with raw HTML disabled and soft line breaks shown
as line breaks to preserve existing plain-text articles. Match those settings in
the student app. Render article titles as plain text. Keep raw HTML disabled and
allow only safe link schemes such as HTTPS/HTTP when students open links. The
admin preview blocks scripts, remote content, and link navigation. It is a format
preview; the student app controls its own fonts and layout. Existing downloads
continue to contain the article title and Markdown source as text.

Reports and Article follow the Stats page's blue-gray, white-card, and teal palette.
Shared card, field, and button styles are defined in `HazardDataApp.UI/App.xaml`
with explicit colors so controls remain readable in both Windows themes.
The Buildings tab lists rows from `campus_buildings`; select a building to edit
`name`, `Lat`, `Long`, `floors`, or `basement`, or use New building and the row's
delete action. Name, Latitude, Longitude, and Floors are required; Basement is
always saved as an explicit on/off value. The table uses `name` as its unique key,
with case-sensitive `Lat` and `Long` column names. The signed-in admin's Supabase
policies must allow select, insert, update, and delete on this table. Latitude and
Longitude are range-validated; buildings more than one mile from the UW Oshkosh
campus reference coordinates require confirmation before saving.
App-controlled alerts, confirmations, report details, and export choices share
`AppDialogs` / `AppDialogPage`, including scrollable content and safe cancellation.
System file-sharing dialogs retain their native Windows/Android appearance.
See [FILES.md](FILES.md) for every created file, including copied platform files/assets.

```text
HazardDataApp.sln
  HazardDataApp.UI             pages, Shell navigation, startup/DI
          |
          v
  HazardDataApp.BusinessLogic  services, models, statistics/rules
          |
          v
  HazardDataApp.Database       repositories, table mappings, shared Supabase client
          |
          v
       Supabase
```

UI references only BusinessLogic. `IAuthService` validates sign-in and admin
access; `IAuthRepository` handles Supabase authentication inside Database. Reports
and authentication share one initialized Supabase client, so report queries use
the signed-in session. `IReportService` and `IReportRepository` handle report, article, and campus
building data. Services are registered through `AddHazardBusinessLogic()`.

## Admin login

Sign in using the email and password of an existing Supabase Auth administrator.
The account must have the boolean `is_admin: true` in its server-managed
`app_metadata`, matching the existing reports RLS policy. A signed-in non-admin
is signed out of this app and remains on the login screen. No signup or role
assignment is performed by the app, and no policy changes are required.

Login fills the startup window with no report tabs. Successful admin sign-in
replaces it with AppShell, which opens Reports as its first declared tab. There is
no back-navigation path from Reports to a populated login form. Passwords are masked
and cleared after each attempt; they are never saved or logged. This first pass
requires sign-in on each app launch and does not persist sessions between runs.
The admin header includes Log out on every tab. It signs out this app's session
and replaces the entire Shell with a fresh login page. Screens are created anew
on the next login so report data, filters, and selections are not reused across
users. If sign-out fails, the app reports the failure instead of claiming success.

To verify with real credentials, run the Windows or Android app and sign in
locally. Confirm that an admin sees the reports allowed by its RLS policy. Invalid
credentials or a non-admin account must remain on login. Do not put passwords in
source files, shared configuration, or tests.

## Supabase setup

The shared `HazardDataApp.Database/SupabaseConfig.defaults.cs` contains this
project's public API URL and publishable key. Teammates can pull, build, and run
without editing a configuration file. These are public client settings; access
still depends on Supabase policies. Never use a service_role or secret key here.

For an optional local override (for example, a different development project):

1. Copy `HazardDataApp.Database/SupabaseConfig.example.cs` to
   `HazardDataApp.Database/SupabaseConfig.cs` in the same folder.
2. Replace the placeholders with your alternate URL and publishable/anon key.
   This local file is ignored by Git and takes precedence over the shared defaults.

Use the existing `public.reports` schema. Counts include only rows visible to
the signed-in Supabase role through row level security (RLS). Keep existing
protections; do not enable anonymous access to private reports.

The report timestamps are mapped as `DateTime` because the supplied schema says
`timestamp`; nullable floor/date_resolved are preserved. Severity and floor remain
strings matching the existing database values. Reports supports flag/unflag updates;
resolution updates are still pending team decisions.

## Build and run

Install the .NET 10 SDK and MAUI workloads for the platforms you plan to build:

```powershell
dotnet restore HazardDataApp.sln
dotnet build HazardDataApp.UI/HazardDataApp.UI.csproj -f net10.0-windows10.0.19041.0
dotnet build HazardDataApp.UI/HazardDataApp.UI.csproj -f net10.0-android
```

The Android target requires the .NET Android workload, JDK, and Android SDK.
Run from Visual Studio by selecting `Windows Machine` or an Android emulator.

Reports is Shell's first declared tab. Its route remains `//main/home`; navigate
using the tabs, or Shell routes `//main/home`, `//main/add-article`, and
`//main/buildings` or `//main/quick-stats`.

Quick Stats currently shows sample reports and a generated seven-day trend.
After configuring Supabase and switching its page registration, it will use
permitted report reads instead. No live backend credentials are included.

## Homepage work (`feature/homepage`)

Windows desktop preview is also supported. Install the Windows workload and run
the unpackaged app (no MSIX signing needed):

```powershell
dotnet workload install maui-windows
dotnet build HazardDataApp.UI/HazardDataApp.UI.csproj -t:Run -f net10.0-windows10.0.19041.0
```

The homepage follows the team's table-and-filter sketch. It loads reports through
`IReportService`, supports incident-title search, optional inclusive date ranges,
severity, resolved status, and public-only filtering (`is_published`). Reports sort
newest first. Clear filters restores all loaded reports; Refresh reloads Supabase.
The filter panel moves above the horizontally scrollable table on small screens.
Select one or more table rows and use Export to share them as CSV or Excel files.
If any selected reports are flagged, choose whether to include them; the choice
applies to either format.

Flag/Unflag marks a suspicious report without resolving it. Run
`sql/add_report_flag.sql` before using it to add
`is_flagged boolean not null default false`. The existing publication column is
`is_published boolean`.
Resolve/Reopen updates `is_resolved`; resolving records the current UTC time in
`date_resolved`, and reopening clears it. Existing admin SELECT/UPDATE policies
must allow these actions. Failed writes leave the displayed report unchanged;
the app does not change policies or run SQL. Each report row has a separate
checkbox on the left for export selection and highlighting, independent of the flag and
Resolve/Reopen actions.

Location filtering replaces the unused Type control. Choices come from the
loaded report locations, with All locations to remove the restriction. It works
together with the other filters and is reset by Clear filters. No new database
column is required. Resolved-status filtering works alongside Location filtering
and the report action buttons described above.

After integrating the latest main, Android and Windows builds pass with no
errors; existing warnings remain. Twelve isolated integration checks passed for
location filtering, flag and resolution updates, selection preservation, UI
notifications, clearing filters, and invalid report IDs. These checks use a fake
repository; live admin interactions still require testing in the running app.

## Proposed articles table

Review and run `sql/create_articles.sql` manually in the Supabase SQL editor.
The proposed fields are `id`, `title`, `body`, `author`, `date_published`, matching
`BusinessLogic/Models/Article.cs`. The SQL enables RLS and grants no client
policies. The team must define student read/admin write policies before adding
article persistence. Add Article currently maintains an in-memory list only;
it does not save articles to Supabase. The app does not execute SQL.

The root `Platforms`, `Resources`, and `Properties` folders were already present;
copies under UI are used by the new project. The original files are preserved.

References: [Supabase C# client](https://www.nuget.org/packages/Supabase) and
[MAUI installation](https://learn.microsoft.com/en-us/dotnet/maui/get-started/installation?view=net-maui-10.0).
