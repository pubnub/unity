# Unity docs snippet tooling

The published docs embed code samples from this repository by URL, so a sample that breaks or drifts from its published
text breaks the docs. The live tests that run the samples against real keysets are in `PubNubUnity/Assets/DocsSnippets/`.
This folder holds the offline checks, which need no keys and no Unity Editor, and the commands that start the live
tests in the editor.

The folder is a plain .NET project, `PubNub.Unity.DocsSnippets.Offline.csproj`, which targets net10.0. It references no
PubNub assembly. It sits outside `PubNubUnity/`, so Unity never compiles it.

## Prerequisites

- The .NET SDK 10.0. `docs-snippets.sh` runs `dotnet` from `PATH`. Set `DOTNET` to the path of another install to use that
  one instead. Only when no `dotnet` is on `PATH` does the script fall back to `$HOME/.dotnet/dotnet`. A `dotnet` that has no
  10.0 runtime fails the test run, so point `DOTNET` at a 10.0 install in that case.
- Platforms: the commands run on macOS and Linux. The live commands need macOS, because they read the editor version from the
  `Info.plist` of the editor app. Windows is not verified. Git Bash or WSL may run the offline commands, started with `bash`,
  since the script file is not executable on a Windows checkout. No run has been made there.
- A git checkout of the docs repository for `docs-check`, and of this repository for `goldens`.
- For the live commands: Unity 2021.3.8f1 (the version committed in `PubNubUnity/ProjectSettings/ProjectVersion.txt`), a Unity
  license that activates in batch mode, and the keys (see Live tests). By default the script runs the editor from
  `/Applications/Unity/Hub/Editor/2021.3.8f1/Unity.app`. Set `UNITY_EDITOR` to run another install. The script reads the
  version of that app and stops unless it is 2021.3.8f1, because another version upgrades the project files. The CI
  workflow sets `UNITY_EDITOR_VERSION_OVERRIDE` to 2021.2.2f1, the version of its runner's editor. The script then prints
  a line that says it accepted that version.

## Commands

Run everything from the repository root or from this folder.

| Command | What it does | Keys |
| --- | --- | --- |
| `docs-snippets.sh build` | Builds the project | No |
| `docs-snippets.sh offline` | Runs the offline tests (`PubNub.Unity.DocsSnippets.Offline`) | No |
| `docs-snippets.sh manifest` | Regenerates `coverage.json` from the scan | No |
| `docs-snippets.sh goldens <pairs.tsv> [--ref <git ref>]` | Regenerates `Fixtures/goldens.json` from the old sample files at a git ref (default `68113557`, the commit the goldens were read from). See [Goldens](#goldens) | No |
| `docs-snippets.sh docs-check <docs repo> [--ref <git ref>] [--report-only]` | Checks the Unity embeds of a docs checkout | No |
| `docs-snippets.sh run all` | Runs the live tests of every group in `groups.json` in one editor launch. CI uses this | Open role |
| `docs-snippets.sh run <group>` | Runs the live tests of one group from `groups.json` in the editor | Open role |
| `docs-snippets.sh run --filter <names>` | Runs the named tests (a `;`-separated list of class or test names, or a regular expression) | Per test |
| `docs-snippets.sh warm-up` | Starts the editor once in batch mode without tests, to import the project before the tests. A failure is a warning | License |
| `docs-snippets.sh compile` | Compiles the project with `PUBNUB_DOCS_SNIPPETS`, runs no tests, and fails on a compile error. See [Compile check](#compile-check) | License |
| `docs-snippets.sh janitor` | Runs the janitor (the tests in the `Janitor` category) | Open role |
| `docs-snippets.sh return-license` | Returns the license seat, when the license variables are set. A failure is a warning | License |
| `docs-snippets.sh redact` | Replaces the keys and license values in the files of `out/` | No |

`offline` builds first and runs every test in the `PubNub.Unity.DocsSnippets.Offline` namespace. The generator test
in `Generate/` runs only through `goldens`, and the docs check only through `docs-check`.

## Live tests

`run` and `janitor` start the Unity editor in batch mode. They run the PlayMode tests with `-runTests`, the tests of
`PubNubUnity/Assets/DocsSnippets/Live` and `.../Maintenance`, and never run the existing `Tests` assembly. Each run:

- takes the lock `/tmp/pubnub-unity-docs-snippets-live.lock`, and stops with exit code 2 when another run holds it,
- fails before starting the editor when a Unity editor is already running (`pgrep -x Unity`),
- writes `PubNubUnity/Assets/csc.rsp` with `-define:PUBNUB_DOCS_SNIPPETS`, which compiles the live tests. It stops when a
  `csc.rsp` already exists. On exit it removes `csc.rsp`, and its `.meta` when the run created that too,
- writes the results (NUnit XML) and the editor log to `Tools/DocsSnippets/out/`,
- passes the license variables to the editor when they are set (see Continuous integration),
- prints the counts, then the name and the failure message of every test that did not pass, with the keys redacted.
  The run fails on a failed test, a skipped test, or no test at all.

The license variables are `UNITY_LICENSE_USERNAME`, `UNITY_LICENSE_PASSWORD` and `UNITY_LICENSE_SERIAL`. Set all three or
none. With none, the editor uses the license it already has. A local live run needs a license that activates in batch
mode. Where batch mode does not activate the license, run the live tests in CI.

Keys come from the process environment first, then from the file at `LIVE_ENV_FILE`, or `.env.local` in the repository
root when that is not set. The names are `UNITY_PUBLISH_KEY`, `UNITY_SUBSCRIBE_KEY`, `UNITY_PAM_PUBLISH_KEY`,
`UNITY_PAM_SUBSCRIBE_KEY`, `UNITY_PAM_SECRET_KEY`, `UNITY_DS_PUBLISH_KEY`, `UNITY_DS_SUBSCRIBE_KEY` and
`UNITY_DS_SECRET_KEY`. A missing key fails the test that needs it, and names the key. The values are never printed.
In CI the workflow passes the keys from repository secrets, and sets `LIVE_ENV_FILE` to `/dev/null`.

Before the first test, `LiveRun` checks the open keys and runs the janitor once. A run of `all` is one editor session, so
it runs the janitor once for every group. Set `LIVE_JANITOR=off` to skip the janitor. Every test runs in a fresh client
with a recording transport, and its teardown runs its cleanups and destroys its clients. A run does not run the janitor
after the tests, so run `janitor` again after a run when it matters.

Live tests use the `DocsSnippets` folder layout: `Live/` holds the marked test classes, `Samples/` holds the whole-file
copies of published samples, `Support/` holds the helpers, and `Maintenance/` holds the janitor. `Support/Resources.cs`
lists every channel and group name a test uses, so the janitor can clean it.

## Support helpers

The live tests share these helpers in `PubNubUnity/Assets/DocsSnippets/Support/`:

- `DocsClients`: builds the tracked clients, each with a recording transport. `Recording` takes an optional action that
  changes the configuration before the client is built, such as its log level. `Observer` builds a client on a keyset for
  reads and observation. `Track` keeps a client that a sample built. The teardown unsubscribes every tracked client, waits
  one second, and destroys them.
- `RecordingHttpClientService.WaitFor`: waits for the first recorded call of an operation at or after a mark. The optional
  match picks one call when a test runs two of the same operation. Take `Mark()` before the action, so earlier calls do not
  count.
- `Wait.Eventually`: polls a read until its value passes the accept check, for state that takes a moment to show.
- `SampleHost`: puts a whole-file sample on its own GameObject. `WithKeys` adds a `PNManagerBehaviour` that holds a keyset
  through a `PNConfigAsset`, and `AddSample` adds the sample and sets its `pubnubManager` field. `SampleHost.SetSerializedField`
  sets the other serialized fields of a sample.
- `Cleanup.AfterTest`: registers a step that runs in the teardown, newest first, before the clients are destroyed.
- `MessagingWatch`: records the events of a client for the messaging tests and waits for them.

## Layout

- `Support/`: the scanner (`SnippetScan`), the extractor (`SnippetExtractor`), the lint (`LintMarkers`), the
  equivalence check (`Equivalence`), the docs check (`DocsCheck`), the coverage manifest (`Manifest`) and the groups
  check (`GroupsCheck`).
- `Offline/`: the offline tests for each of those.
- `DocsCheck/`: the docs check test, which needs a docs checkout in `DOCS_CHECK_ROOT`.
- `Generate/`: the goldens generator, which writes `Fixtures/goldens.json` only when `LIVE_GOLDENS_WRITE=1`.
- `Fixtures/`: `extractor-fixtures.json` and `remove-fixtures.json`, copied from the docs' TypeScript extractor, and
  `goldens.json`. The build copies all three to the output folder.
- `groups.json`, `coverage.json`, `repoint.json`, `snippet-exceptions.json`: data files. `coverage.json` is generated
  by `manifest`. The others are written by hand.
- `docs-snippets.sh`: the offline commands, and the `run`, `janitor`, `warm-up`, `compile` and `return-license` commands
  that start the editor.

The root `.gitattributes` checks out both this folder and `PubNubUnity/Assets/DocsSnippets/` with LF line endings. The docs
fetch these files raw from GitHub, and the offline checks compare their bytes with the goldens, so a CRLF copy fails them.
Keep the rule for any new text file in these trees.

The tests read the Unity folders as text. `PubNubUnity/Assets/DocsSnippets/Live` and `.../Samples` hold the marked
tests and whole-file samples, and `.../Support/Resources.cs` holds the fixed names. A missing folder counts as empty, so
the offline tests pass before those folders exist.

The live tests are compiled by Unity, not by this project. They are in the assembly `PubNub.DocsSnippets.Tests`, which
has the define constraints `UNITY_INCLUDE_TESTS` and `PUBNUB_DOCS_SNIPPETS`. The second one keeps the live tests out of
the play mode test run of `run-tests.yml`, which does not define it. Only `run`, `janitor` and `compile` define it.

## Compile check

The docs samples compile only with `PUBNUB_DOCS_SNIPPETS`, so a plain Unity run leaves them out. `compile` restores their
compile check without running any test and without keys. It writes the same `csc.rsp` as the live commands, starts the
editor in batch mode with `-batchmode -nographics -quit`, and writes the log to `out/compile-<time>.log`. It fails when the
log has a compile error (`error CS` lines) or when the editor exits with an error. It also checks that the editor rebuilt
`Library/ScriptAssemblies/PubNub.DocsSnippets.Tests.dll` in this run, and fails when that file is missing or was written
before the command started. It prints the size and the time of the file on success. It removes `csc.rsp` on exit.

The required `Tests` workflow (`run-tests.yml`) runs `compile` after its integration tests. The live workflow runs the docs
tests themselves, in its own jobs.

Each whole-file sample in `Samples/` is a byte-identical copy of the file that the docs embed. Copy it without edits, so
the published text and the file stay the same. A whole-file sample has no test method of its own, so
`snippet-exceptions.json` lists its region, and its test class names the sample class (rule H5).

## Continuous integration

`.github/workflows/docs-snippets-live.yml` runs on each pull request into `master`, except drafts. It has no manual or scheduled
trigger.

- `offline` runs on the `organization/Default` runner group, with .NET 10 installed by `actions/setup-dotnet`. It builds the
  project and runs the offline tests with `LIVE_EQUIVALENCE_STRICT=1`. It does not run the docs check, because that needs a
  checkout of the docs repository. Run `docs-snippets.sh docs-check <docs repo> --ref origin/master` locally against one.
- One `live` job runs on the `organization/macos-gh` runner group. It runs `warm-up` first, then the janitor, then
  `run all`, then the janitor and `return-license` again, also after a failure or a cancel. A failed `warm-up` or
  `return-license` prints a warning and does not fail the job. It redacts `out/` and uploads it as the `docs-snippets-out`
  artifact.
- Draft pull requests run nothing. Pull requests from forks run the offline job only, because fork code must not see the
  keys.

`.github/workflows/run-tests.yml` (the required `Tests` workflow) compiles the docs sample assembly with `compile`, after
its integration tests. It runs no docs test and uses no keys. The live workflow runs those tests, so the required workflow
catches a sample that stops compiling, and the docs tests stay optional.

The live job holds the concurrency group `unity_run`, which `run-tests.yml` also uses. Both jobs use the same runner
group and the same Unity license seat, and the docs tests use fixed resource names on shared keysets, so no two live jobs
may overlap. `docs-snippets-cancel-superseded.yml` cancels the older live runs of a pull request when it gets a new commit.

The live steps read these repository secrets: the keys `SDK_DOCS_UNITY_OPEN_PUBLISH_KEY`, `SDK_DOCS_UNITY_OPEN_SUBSCRIBE_KEY`,
`SDK_DOCS_UNITY_PAM_{PUBLISH,SUBSCRIBE,SECRET}_KEY` and `SDK_DOCS_UNITY_DS_{PUBLISH,SUBSCRIBE,SECRET}_KEY`, and the license
secrets `UNITYCI_NEW_USER`, `UNITYCI_NEW_PASS` and `UNITYCI_NEW_SERIAL`. Each step gets only the variables it uses.

`PubNubUnity/Assets/csc.rsp` and its `.meta` exist only while `run`, `janitor` or `compile` works, and `.gitignore` lists both.

## Marker rules

A region starts with `// snippet.<id>` and ends with `// snippet.end`. A hidden block holds the lines between
`// snippet.hide` and `// snippet.show`, which readers do not see. The scanner is line based. It blanks comments and
strings with a small lexer and tracks braces, so it reads the marker, brace and call shapes it sees and nothing more.

### Lint rules

- M1: a marker is exactly `// snippet.<id>` alone on its line, and the id uses only `[a-zA-Z0-9_-]`.
- M2: every start has one end, no start sits inside an open region, and no end lacks a start.
- M3: every hide has a show, and every show has a hide.
- M4: an id appears once in each file.
- M5: a region has at least one visible line that is not blank.
- M6: the visible text holds no test-only code. The list covers `Assert.`, `Wait.`, `Watch`, `DocsClients`, `AsCoroutine(`,
  `WaitFor(` and the names of the test helpers.
- M7: a region with a `catch` has a `.WaitFor(` call after its end marker in the same method. Exception regions are exempt,
  and so are compile-only regions, which no test runs. A no-request comment exempts a region too (see Escape comments).
- M8: a hidden block holds 1 to 3 lines.
- H1: a region is in a `[Test]` or `[UnityTest]` method, or it is the `using` region, or a lint comment after its end marker
  accepts it (see Escape comments), or its id is listed in `snippet-exceptions.json` for its file. A region in a method
  without `[Test]` is accepted only by `// lint: compile-only`.
- H2: a live region has an assertion after its end marker in the same method.
- H3: no `return` sits at the depth of a region's start, so no return skips the assertions. Compile-only regions are exempt,
  because they run no assertion.
- H4: no `[Ignore`, `[Explicit`, `[UnityPlatform`, `Assert.Ignore`, `Assert.Inconclusive`, `Assume.That` or `Assert.Pass`
  under `PubNubUnity/Assets/DocsSnippets`.
- H5: a whole-file sample, a file with markers and no test method, is named by the class of some test method. A file whose
  regions are all compile-only is exempt, because no test runs it.
- H6: no region sits inside an open `Retry.`, `Wait.Eventually` or `Wait.Settled` call. Compile-only regions are exempt,
  because nothing runs them, so nothing repeats them.
- H7: a region in a `[Test]` or `[UnityTest]` method has no `// lint: compile-only` comment after its end marker. The test
  runs the region, so the comment would contradict it.
- W1 (warning): a test method is named the PascalCase of the first region it holds. The comparison ignores case.
- R1: a string literal that is an argument of a channel, group, user or device call in the visible text of a region is
  written in `PubNubUnity/Assets/DocsSnippets/Support/Resources.cs`. Compile-only regions are exempt, because no run creates
  the names that the janitor cleans.

### Escape comments

- `// lint: used-by <MethodName>` right after `// snippet.end` of a class member or file-scope region names the
  `[Test]` or `[UnityTest]` method in the same file that runs it.
- `// lint: compile-only <reason>` right after `// snippet.end` marks a region that is compiled but not run by a test of its
  own. It works for a class member, a file-scope region, or a region in a method without `[Test]`, such as a helper method.
  The coverage manifest records such a region as `compile-only`, and rules M7, H3, H6 and R1 skip it, since they concern a
  run. A region in a `[Test]` or `[UnityTest]` method cannot use
  it (rule H7), because that test runs the region. The reason is required.
- `// lint: no-request <reason>` right after `// snippet.end` says the region sends no request. A catch in such a region
  needs no `.WaitFor(` call under rule M7. The reason is required.
- A region listed in `snippet-exceptions.json` needs no lint comment. Its file is the `path` of the entry, its id is in
  `ids`, and an empty `ids` list covers the whole file. Its mode in `coverage.json` is `exception`.

### Self-test

`Offline/LintTests.cs` writes one defective file per rule into a temporary tree, checks that each rule reports on the
right line, and checks that a clean example and the brace tracker cases pass. The test output lists the rule ids it
proved.

## Manifest

`coverage.json` lists each region with its class, test method, group, role and mode, and each whole-file sample with
the test that names it. Regenerate it after any marker change:

```bash
Tools/DocsSnippets/docs-snippets.sh manifest
```

`ManifestIsCurrent` fails with "coverage.json is stale" when the committed file differs from the scan. The role of a
region is the first `Role.Open`, `Role.Pam` or `Role.DataSync` in its test method, then in its class, else `open`.

## Groups

`groups.json` assigns each test class to one group, and each group lists the roles its classes use. CI runs every group in
one editor session with `run all`, and `run <group>` runs one group for local work. The groups check requires that:

- each test class is in exactly one group,
- each class named in a group exists,
- each role a class uses is listed by its group,
- each group holds at least one class, and
- no group is named `all`, because `run all` uses that name for every group.

## Equivalence and docs check

These checks need no keys. They prove that the published text of each docs sample is what the sample files contain,
and that every Unity embed in the docs is covered by a test.

| Check | Test class | What it proves |
| --- | --- | --- |
| Extractor | `Offline/ExtractorFixtureTests` | `Support/SnippetExtractor.cs` returns the stored `expected`, `resolved` and `missingIds` of every case in `Fixtures/extractor-fixtures.json`. Those values come from the docs' TypeScript `extractSnippets` and `resolveSnippet`. |
| Remove | `Offline/RemoveFixtureTests` | `ApplyRemove` gives the stored text for each case in `Fixtures/remove-fixtures.json`. |
| Equivalence | `Offline/EquivalenceTests` | Each golden in `Fixtures/goldens.json` equals the text the extractor extracts from its new location, byte for byte. A new location is an entry in `repoint.json`. Each whole-file golden equals its file in `Samples/` after the entry's `remove` patterns, so a one-byte change to a sample fails. |
| Docs check | `DocsCheck/DocsCheckTests`, `Offline/DocsCheckRepointTests`, `Offline/DocsCheckScopeTests` | Every `<EmbeddedCode>` tag in `docs/**/*.md(x)` whose url points at `pubnub/unity` is covered. Tags of other repositories, such as `pubnub/unity-chat`, are not read. Its file and id exist, the extractor finds the id with the tag's `remove` and `prefixes`, and `coverage.json` lists it as `live`, `compile-only` or `exception`. Every ref must be `refs/heads/master`. |

### Goldens

`Fixtures/goldens.json` holds `source` (the git ref and commit it was read from), `snippets` and `wholeFiles`. Each
snippet entry is `{ "path", "id", "found", "text" }`.

The goldens come from a pairs TSV with `repo_file` and `id` columns, one row per id of each docs embed that points at this
repository. An embed is an `<EmbeddedCode>` tag whose `url` is a `raw.githubusercontent.com/pubnub/unity/` url. Its
`repo_file` is the path after the ref in that url, and its `id` is each value of the `snippets` prop. `docs-check` reads
the same tags. The `repo_file` must exist at the goldens ref, so take the rows from a docs checkout whose tags still name
the old `PubNubUnity/Assets/Snippets` files. Each unique pair becomes one entry. The pairs must also cover every `entries` pair of `repoint.json`,
because the generator fails when one is missing, so its golden would otherwise be dropped. The generator reads the files
from a git archive of the ref, so uncommitted changes in the working tree do not affect it, and it refuses CRLF line
endings, because the docs fetch LF bytes.

The old sample files live at `PubNubUnity/Assets/Snippets` in the history, before the samples moved to
`PubNubUnity/Assets/DocsSnippets`. Regenerate from a ref that still holds that folder. The default is `68113557`, the
commit that the goldens were read from. It is the last commit that changed the folder, and it holds the fixed
`DataSyncSample.cs`, which the published `set_membership_basic_usage` and `update_membership_basic_usage` regions follow.
The folder is byte-identical at `91c46612` except for that file, so the goldens of every other id are the same at both
refs. The goldens hold one ref for all their entries. When the folder changes again, regenerate them from the newer ref.

```bash
Tools/DocsSnippets/docs-snippets.sh goldens <pairs.tsv>
```

The `wholeFiles` goldens come from the `wholeFiles` entries of `repoint.json`, read at the same ref. Each golden holds
the file with the entry's `remove` patterns applied, and it records those patterns in its `remove` list. The whole-file
samples have no remove patterns, so their goldens are the complete original files.

`repoint.json` holds `entries` and `wholeFiles`. An id entry is below. The entries for ids that moved out of the old
`PubNubUnity/Assets/Snippets` folder keep that folder as their `oldPath`, which records where the text came from:

```json
{ "oldPath": "PubNubUnity/Assets/Snippets/<Area>/<File>.cs", "oldId": "<id>",
  "newPath": "PubNubUnity/Assets/DocsSnippets/Live/<Area>/<File>DocsTests.cs", "newId": "<id>",
  "approved": null }
```

A whole-file entry is `{ "oldPath", "newPath", "remove": [...], "approved": null }` in `wholeFiles`. Its `oldPath` is the
`Assets/Snippets` file, and its `newPath` is the copy in `Samples/`. When a docs text
changes on purpose, set `approved` to `{ "date": "YYYY-MM-DD", "note": "...", "text": "<the approved new text>" }`. The
approved text then replaces the golden for that entry.

`LIVE_EQUIVALENCE_STRICT=1` makes `offline` fail on each golden that has no new location. CI sets it, because every id has a
new location. Without it, as on a local run, those goldens are only counted (`not yet ported: <n> ids`).

### Docs check

`docs-check` reads every Markdown and MDX page under `docs/` of a docs checkout, including the partials. With `--ref`, it
reads them from that git ref into a temporary folder, which it removes on exit. Without `--ref`, it reads the working
tree. A tag points at this repository when its url is a `raw.githubusercontent.com/pubnub/unity/` url, so the tags of
`pubnub/unity-chat` are not counted.

The check fails on any `NOT COVERED` or `REF` line. `--report-only` prints the same report without failing. Each
`NOT COVERED` line names the tag location, the target and the reason. The counts table counts each (tag, id) pair.

