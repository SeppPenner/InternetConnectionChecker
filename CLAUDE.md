# Project rules for Claude

## What this is

InternetConnectionChecker is a small Windows Forms application that permanently checks the internet
connection and shows the result as a single picture filling the whole window: `Green.ico` when the
connection is up, `Red.ico` when it is down. There is no menu, no setting and no text output, the
window title is the only text. The repository is an application, it is **not** published as a NuGet
package: no `GeneratePackageOnBuild`, no push script. It ships as an Inno Setup installer that is
tracked in the repository.

One solution `src/InternetConnectionChecker.sln` with exactly two projects:

- `src/InternetConnectionChecker/InternetConnectionChecker.csproj`, `OutputType` `WinExe`,
  `UseWindowsForms`, `TargetFramework` `net11.0-windows`, `RuntimeIdentifiers` `win-x64`,
  `ApplicationIcon` `Connected.ico`, the application itself.
- `src/InternetConnectionChecker.Tests/InternetConnectionChecker.Tests.csproj`, MSTest, added in
  version 1.0.8.0.

Layout inside `src/InternetConnectionChecker`:

- `Program.cs`: the `[STAThread] Main`, three lines, runs `new Main()`.
- `Main.cs`: everything the user interface does. `Initialize` calls `InitializeCaptionAndImages`
  (window title plus loading `Red.ico` and `Green.ico` from disk) and `InitializeBackgroundPing`
  (starts the `BackgroundWorker`). `CheckInternetConnection` is the worker loop, `OnFormClosing`
  stops it. Keep new logic in that shape, one small private method per step.
- `Services/ConnectionChecker.cs` plus `Services/IConnectionChecker.cs`: the check itself, a `Ping`
  wrapper. `IsConnected` returns true only for `IPStatus.Success` and turns every exception into
  false. This is the only part of the application that is unit tested, which is why it sits outside
  the form.
- `Main.Designer.cs` and `Main.resx`: designer generated. The only control is the `PictureBox`
  `pictureBoxConnected`, docked `Fill`, `SizeMode` `Zoom`.
- `UiThreadInvoke.cs`: the static class `UiThreadInvokeClass` with the extension method
  `UiThreadInvoke` on `Control`, which is how the worker thread reaches the `PictureBox`.
- `GlobalUsings.cs`: all usings of the project.
- `Connected.ico` (the application and window icon), `Green.ico`, `Red.ico` and `License.txt` are
  content with `CopyToOutputDirectory=Always`.

Layout inside `src/InternetConnectionChecker.Tests`:

- `ConnectionCheckerTests.cs`: the loopback host that answers, the unroutable TEST-NET-1 address that
  does not, the empty host that throws inside the ping, the repeated call on the reused `Ping` and the
  two constructors. No test needs internet access, the loopback address answers without any network.
- `GlobalUsings.cs`: all usings of the test project.

There is nothing to test in the form itself, which is the reason the connection check lives in
`Services` and not in `Main.cs`.

`Setup` holds the whole release packaging:

- `InternetConnectionChecker-Setup.iss`: the Inno Setup script. Takes
  `..\src\InternetConnectionChecker\bin\publish\*`, writes `Setup\InternetConnectionChecker-Setup.exe`.
- `build-setup-files.bat`: deletes every `bin` and `obj` below `src`, publishes self contained for
  `win-x64`, deletes the `*.pdb` from the publish folder. It does **not** compile the installer,
  `ISCC.exe` is called separately.
- `InternetConnectionChecker-Setup.exe`: the built installer. **Not** tracked since version 1.0.8.0,
  `.gitignore` excludes `*.exe` and that now applies to it as well. It is shipped as an asset of the
  GitHub release that belongs to the tag. Never bring it back with `git add -f`.

Repository root: `README.md` (the only user documentation), `Changelog.md`, `License.txt` (MIT),
`Screenshot.PNG` and `.gitattributes`. There is no `.github` folder, no pipeline file, no
`Directory.Build.props`, no `Updating.md` and no `HowToUse.md`.

## Build

```powershell
dotnet build src/InternetConnectionChecker.sln -c Release
```

```powershell
dotnet test src/InternetConnectionChecker.sln -c Release
```

- Single target framework `net11.0-windows` in both projects, no multi-targeting.
  `RuntimeIdentifiers` is `win-x64` in the application. The test project sets `UseWindowsForms` as
  well, otherwise the test host cannot load the executable under test.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.8-1` for the first
  commit after tag `1.0.7`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. Several private feeds are configured globally on this machine. If one of
  them answers 404 for a public package, restore fails with `NU1301`. Then build with an explicit
  source: `dotnet build src/InternetConnectionChecker.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/InternetConnectionChecker.Tests`, which follows
  the same package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 6 tests,
  they need no network and no fixture outside the repository, and they leave the working tree
  untouched. Never claim a test run happened without running it.
- Beyond the tests, a behaviour change is verified by publishing and starting the executable and by
  looking at which of the two icons the window shows. Do not try to judge that from a screenshot
  taken out of a background process, `SetForegroundWindow` does not work from there and the capture
  shows whatever else is on screen.

## Code conventions

Follow the surrounding code, it is consistent in every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members and private fields included, no
  exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the namespace
  (`csharp_using_directive_placement=inside_namespace:warning`), which global usings cannot satisfy,
  that is what the pragma is for. Do not add other pragmas. The comment text in that block is German
  because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The status icons are read from disk, not from resources.** `InitializeCaptionAndImages` builds
  the path from `Assembly.GetExecutingAssembly().Location`, goes to the parent directory and calls
  `Image.FromFile` for `Red.ico` and `Green.ico`. That is why both files are content with
  `CopyToOutputDirectory=Always` and why they must end up in the installer. Only `Connected.ico`
  lives in `Main.resx` as the form icon. If a file is missing, the exception is caught and a message
  box appears, the application keeps running with the 1x1 pixel placeholder bitmaps.
- **`Image.FromFile` on an `.ico` file, cast to `Bitmap`.** Both fields are `Bitmap` and are
  initialized with `new(1, 1)` so they are never null. The cast works because `Image.FromFile`
  returns a `Bitmap` for an icon file, it is not a `System.Drawing.Icon`.
- **`Main.Designer.cs` is the one file outside the conventions.** Block namespace instead of file
  scoped, no copyright header, German doc comments, fully qualified type names. It is designer
  generated, leave it as it is.
- **The class in `UiThreadInvoke.cs` is called `UiThreadInvokeClass`**, so that the extension method
  itself can be called `UiThreadInvoke`. File name and class name do not match on purpose.
- **The window title carries the GitVersion informational version.**
  `Application.ProductName + " " + Application.ProductVersion` produces something like
  `InternetConnectionChecker 1.0.8-1+Branch.master.Sha...` for an untagged commit and
  `InternetConnectionChecker 1.0.8+Branch...` for a tagged one. A title without a prerelease suffix
  is the quickest proof that a release build picked up its tag.
- **`MinimumSize` is larger than `ClientSize`.** The designer sets `ClientSize` to 384x361 and
  `MinimumSize` to 400x400, so the form grows on the first layout pass. Harmless, do not touch the
  designer file for it.
- **The installer is a release asset, not a commit.** Up to and including version 1.0.7.0 every
  release committed `Setup/InternetConnectionChecker-Setup.exe` with `git add -f`. Since 1.0.8.0 it is
  untracked and travels as an asset of the GitHub release on the tag. The old copies stay in the
  history, they were not rewritten, so the repository keeps what it already carries but stops growing.
- **The installer is self contained since version 1.0.8.0.** The publish carries the whole runtime,
  about 275 files and 118 MB, which the installer compresses to roughly 36 MB against 1,9 MB for the
  framework dependent build of 1.0.7. The target machine needs no installed .NET runtime in exchange.
  Check `includedFrameworks` in the `runtimeconfig.json` of the publish, a `frameworks` block instead
  means the `--self-contained true` got lost. That size is the reason the installer left the
  repository, 36 MB per release in the history would have run into the GitHub limits.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/InternetConnectionChecker.sln.DotSettings`** is tracked and holds nothing but a ReSharper
  user dictionary (`H_00E4mmer`). Leave it alone.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out, the image and binary rules included. Any binary file that must not be normalized
  needs its own rule.
- **The Inno Setup script needs its BOM.** `Setup/InternetConnectionChecker-Setup.iss` is UTF-8
  **with** BOM and CRLF, it holds `Hämmer Electronics` in `MyAppPublisher`. Inno Setup 6 reads a
  script as UTF-8 only when a BOM is present, otherwise it falls back to the system code page. Any
  edit has to keep the BOM, a tool that saves "UTF-8 without BOM" puts `HÃ¤mmer Electronics` into
  the installer on a Windows-1252 machine. Verify with the `CompanyName` of the compiled installer,
  the bytes have to be `48 C3 A4 ...`.
- **One check per second, up to two seconds of waiting.** The worker loop sleeps a second between
  checks, and `ConnectionChecker.DefaultTimeout` gives the ping two seconds to answer. A working
  connection answers in milliseconds, so the icon updates about once a second. While the connection
  is down, one pass takes up to three seconds. Both values are deliberate, a shorter timeout starts
  reporting a slow connection as down.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-13)** : Short description.`
3. Set `MyAppVersion` in `Setup/InternetConnectionChecker-Setup.iss` to the same four part version.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.7`, `1.0.6`, ...). The existing
   tags are lightweight tags, create new ones the same way.
6. Push the commit and the tag.
7. Only now build the installer, because GitVersion writes the version of the checked out commit into
   the executable. Run `Setup/build-setup-files.bat`, then `ISCC.exe` on
   `Setup/InternetConnectionChecker-Setup.iss`.
8. Create the GitHub release on the tag and upload the installer as its asset. The release ends here,
   there is no installer commit any more.

The `gh` CLI is **not** installed on this machine, so the release goes through the REST API. The token
comes out of the Windows Credential Manager, the same one `git push` uses, and never gets written into
a file or printed:

```powershell
$tok = (("protocol=https`nhost=github.com`n`n" | git credential fill) | Select-String '^password=').ToString().Split('=',2)[1]
$h = @{ Authorization = "Bearer $tok"; 'X-GitHub-Api-Version' = '2022-11-28'; 'User-Agent' = 'claude-code' }
```

Then `POST /repos/SeppPenner/InternetConnectionChecker/releases` with `tag_name`, `name` and `body`,
and afterwards the asset against `https://uploads.github.com/repos/.../releases/<id>/assets?name=InternetConnectionChecker-Setup.exe`
with `-InFile` and `-ContentType application/octet-stream`. Release name and tag are the same three
part number, no `v` prefix. Verify with a `HEAD` on the `browser_download_url`, it has to answer 200.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.8-1+Branch.master.Sha...`. The order matters: the tag has to exist before the publish, otherwise
a prerelease version ends up in the shipped executable. The history shows why that rule exists, up to
1.0.7 the installer came as a commit after the tag (`6460cb0` carries tag `1.0.7`, `a2748dd
"Updated setup."` follows it). Those `Updated setup.` commits stop with 1.0.8, the installer is an
asset now, but the tag still has to come before the build.

To run the batch file from a shell here: `NoDefaultCurrentDirectoryInExePath` is set in this
environment, so cmd does not search the current directory for executables. Run it out of the `Setup`
folder as `"" | cmd /c ".\build-setup-files.bat"`, because the `cd ..\src` inside the batch is
relative to the start directory and the `pause` at its end needs an input.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
