#!/usr/bin/env bash
# Runs the offline Unity docs snippet tooling. See README.md in this folder.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
PROJECT="$SCRIPT_DIR/PubNub.Unity.DocsSnippets.Offline.csproj"
LOCK_DIR="/tmp/pubnub-unity-docs-snippets-live.lock"

# The dotnet that runs the tooling: the DOTNET variable when it is set, else dotnet from PATH, else the default
# install location of the .NET install script.
if [ -z "${DOTNET:-}" ]; then
    if command -v dotnet > /dev/null 2>&1; then
        DOTNET=dotnet
    elif [ -x "$HOME/.dotnet/dotnet" ]; then
        DOTNET="$HOME/.dotnet/dotnet"
    else
        DOTNET=dotnet
    fi
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

usage() {
    cat <<'USAGE'
Usage: docs-snippets.sh <command>

  build                          Build the tooling project
  offline                        Run the offline tests (no keys needed)
  manifest                       Regenerate coverage.json from the scan (offline, writes the file)
  goldens <pairs.tsv> [--ref <git ref>]
                                 Regenerate Fixtures/goldens.json from the files at a git ref (default 68113557, the commit
                                 the goldens were read from). The TSV needs repo_file and id columns. See the README.
  docs-check <docs repo> [--ref <git ref>] [--report-only]
                                 Check the Unity embeds of a docs checkout (no keys needed)
  run all | run <group> | run --filter <names>
                                 Run the live tests of every group of groups.json (all), of one group, or the named
                                 tests, in one editor launch (batch mode, live keys). One live run at a time on this
                                 machine.
  warm-up                        Start the editor once in batch mode to import the project, before the tests (live)
  compile                        Compile the project with the docs sample define, without running tests or needing keys
  janitor                        Run the janitor tests (live, Janitor category)
  return-license                 Return the Unity license seat (needs the license variables, otherwise does nothing)
  redact                         Replace the keys and license values in the files of out/, for upload
USAGE
}

# Unity editor that opens the project. The project pins this version in ProjectSettings/ProjectVersion.txt. CI sets
# UNITY_EDITOR to the editor installed on the runner.
UNITY_EDITOR_PATH="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/2021.3.8f1/Unity.app/Contents/MacOS/Unity}"
UNITY_PROJECT="$REPO_ROOT/PubNubUnity"
# The pinned version is the one committed at HEAD. An older editor rewrites the working copy of ProjectVersion.txt when it
# opens the project (on the CI runner, the janitor does that first), so the working copy is only the fallback.
pinned_version() {
    local text
    text="$(git -C "$REPO_ROOT" show "HEAD:PubNubUnity/ProjectSettings/ProjectVersion.txt" 2>/dev/null)" \
        || text="$(cat "$UNITY_PROJECT/ProjectSettings/ProjectVersion.txt" 2>/dev/null || true)"
    printf '%s\n' "$text" | tr -d '\r' | sed -n 's/^m_EditorVersion: *\([^[:space:]]*\).*/\1/p' | head -n 1
}
UNITY_VERSION="$(pinned_version)"
[ -n "$UNITY_VERSION" ] || { echo "no m_EditorVersion in ProjectVersion.txt" >&2; exit 1; }
# The live tests compile only when PUBNUB_DOCS_SNIPPETS is defined (the define constraint of their assembly). Each live
# run writes this compiler response file with the define, and removes it on exit.
CSC_RSP="$UNITY_PROJECT/Assets/csc.rsp"
OUT_DIR="$SCRIPT_DIR/out"
GROUPS_FILE="$SCRIPT_DIR/groups.json"

# Prints the test classes of one group, or of every group for the name all, joined with semicolons for --testFilter. Each
# class is printed once, in the order of groups.json.
GROUP_CLASSES_PY='
import json, sys
path, group = sys.argv[1], sys.argv[2]
with open(path, encoding="utf-8") as handle:
    groups = json.load(handle).get("groups", [])
if group == "all":
    selected = groups
else:
    selected = [item for item in groups if item.get("name") == group]
    if not selected:
        sys.exit("unknown group: " + group)
classes = []
for item in selected:
    for name in item.get("classes", []):
        if name not in classes:
            classes.append(name)
if not classes:
    sys.exit("group has no test classes: " + group)
print(";".join(classes))
'

# Prints a path that the .NET tests can open from an environment variable. Git Bash prints paths such as /c/Users/...,
# which .NET reads as relative to the current drive, so the path goes through cygpath when that tool exists. Other
# systems print the path unchanged.
native_path() {
    if command -v cygpath > /dev/null 2>&1; then
        cygpath -m "$1"
    else
        printf '%s\n' "$1"
    fi
}

# Redacts the values that must never reach a log or an artifact: the keys and the license values from the environment
# (never printed), and any pub-c-, sub-c- or sec-c- string. Every Python snippet that prints or writes text starts with it.
PY_REDACT='
import os, re
SECRET_NAMES = ["UNITY_PUBLISH_KEY", "UNITY_SUBSCRIBE_KEY", "UNITY_PAM_PUBLISH_KEY", "UNITY_PAM_SUBSCRIBE_KEY",
                "UNITY_PAM_SECRET_KEY", "UNITY_DS_PUBLISH_KEY", "UNITY_DS_SUBSCRIBE_KEY", "UNITY_DS_SECRET_KEY",
                "UNITY_LICENSE_USERNAME", "UNITY_LICENSE_PASSWORD", "UNITY_LICENSE_SERIAL"]
SECRET_VALUES = sorted({os.environ[name] for name in SECRET_NAMES if os.environ.get(name)}, key=len, reverse=True)
PREFIXED_KEY = re.compile(r"(pub|sub|sec)-c-[A-Za-z0-9_-]+")

def redact(text):
    for value in SECRET_VALUES:
        text = text.replace(value, "[redacted]")
    return PREFIXED_KEY.sub(lambda found: found.group(1) + "-c-[redacted]", text)
'

# Reads a Unity NUnit results file. Prints the counts, then each test that did not pass with its failure message, and
# exits 1 unless every test passed.
PY_SUMMARY='
import sys
import xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
counts = {}
not_passed = []
for case in root.iter("test-case"):
    result = case.get("result", "Unknown")
    counts[result] = counts.get(result, 0) + 1
    if result != "Passed":
        message = ""
        detail = case.find("failure")
        if detail is None:
            detail = case.find("reason")
        if detail is not None:
            message_node = detail.find("message")
            if message_node is not None and message_node.text:
                message = message_node.text.strip()
        not_passed.append((result, case.get("fullname") or case.get("name") or "?", message))
total = sum(counts.values())
passed = counts.get("Passed", 0)
failed = counts.get("Failed", 0)
skipped = counts.get("Skipped", 0) + counts.get("Ignored", 0) + counts.get("NotRunnable", 0)
print("tests %d, passed %d, failed %d, skipped %d" % (total, passed, failed, skipped))
for result, name, message in not_passed:
    print(redact(result.upper() + " " + name))
    for line in redact(message).splitlines()[:20]:
        print("    " + line)
sys.exit(0 if total > 0 and passed == total else 1)
'

# Replaces the secrets in every file under a folder, in place. Prints how many files changed.
PY_REDACT_FILES='
import os, sys
root = sys.argv[1]
changed = 0
for folder, _, names in os.walk(root):
    for name in names:
        path = os.path.join(folder, name)
        with open(path, encoding="utf-8", errors="surrogateescape", newline="") as handle:
            text = handle.read()
        cleaned = redact(text)
        if cleaned != text:
            with open(path, "w", encoding="utf-8", errors="surrogateescape", newline="") as handle:
                handle.write(cleaned)
            changed += 1
print("redact: %d file(s) changed" % changed)
'

# Prints the Unity version of the editor app that UNITY_EDITOR_PATH runs, from CFBundleVersion of its Info.plist.
PY_EDITOR_VERSION='
import plistlib, sys
with open(sys.argv[1], "rb") as handle:
    print(plistlib.load(handle).get("CFBundleVersion", ""))
'

# Exits unless the editor app at UNITY_EDITOR_PATH is the version that the project pins. CI sets UNITY_EDITOR to an
# editor on the CI runner, so the check guards that path too. A newer editor would upgrade the project files.
# UNITY_EDITOR_VERSION_OVERRIDE accepts one more exact version, for the runner's editor. It does not change the pin.
check_editor_version() {
    local app version
    app="$(dirname "$(dirname "$(dirname "$UNITY_EDITOR_PATH")")")"
    version="$(python3 -I -c "$PY_EDITOR_VERSION" "$app/Contents/Info.plist" 2>/dev/null || true)"
    if [ "$version" = "$UNITY_VERSION" ]; then
        return 0
    fi
    if [ -n "${UNITY_EDITOR_VERSION_OVERRIDE:-}" ] && [ "$version" = "$UNITY_EDITOR_VERSION_OVERRIDE" ]; then
        echo "editor $version accepted by UNITY_EDITOR_VERSION_OVERRIDE, the project is pinned to $UNITY_VERSION"
        return 0
    fi
    echo "the editor at $app is version '${version:-unknown}', the project is pinned to $UNITY_VERSION" >&2
    exit 1
}

# The license needs all three variables or none. A partial set cannot activate, so it stops the script before a run.
check_license_vars() {
    local set_count=0
    if [ -n "${UNITY_LICENSE_USERNAME:-}" ]; then set_count=$((set_count + 1)); fi
    if [ -n "${UNITY_LICENSE_PASSWORD:-}" ]; then set_count=$((set_count + 1)); fi
    if [ -n "${UNITY_LICENSE_SERIAL:-}" ]; then set_count=$((set_count + 1)); fi
    if [ "$set_count" -ne 0 ] && [ "$set_count" -ne 3 ]; then
        echo "set all of UNITY_LICENSE_USERNAME, UNITY_LICENSE_PASSWORD and UNITY_LICENSE_SERIAL, or none" >&2
        exit 1
    fi
}

# True when the three license variables are set. Call check_license_vars first.
license_set() {
    [ -n "${UNITY_LICENSE_USERNAME:-}" ] && [ -n "${UNITY_LICENSE_PASSWORD:-}" ] && [ -n "${UNITY_LICENSE_SERIAL:-}" ]
}

CSC_CREATED=0
CSC_META_EXISTED=0

# Writes the response file that defines PUBNUB_DOCS_SNIPPETS. Exits when a file of that name is already there, because
# the file may belong to someone's local work, and then the run does not remove it.
write_csc_rsp() {
    if [ -e "$CSC_RSP" ]; then
        echo "$CSC_RSP exists, remove it before a live run" >&2
        exit 1
    fi
    if [ -e "$CSC_RSP.meta" ]; then
        CSC_META_EXISTED=1
    fi
    printf '%s\n' '-define:PUBNUB_DOCS_SNIPPETS' > "$CSC_RSP"
    CSC_CREATED=1
}

# Runs the Unity play mode tests in batch mode with the live keys. Sets TEST_EXIT. The results and the log go to out/.
# Fails before starting the editor when another Unity editor is running, or when the project is not the pinned version.
run_unity() {
    local name="$1" filter="$2" category="$3" stamp results log unity_status
    local -a args
    [ -x "$UNITY_EDITOR_PATH" ] || { echo "no Unity editor at $UNITY_EDITOR_PATH" >&2; exit 1; }
    check_editor_version
    check_license_vars
    if pgrep -x Unity > /dev/null; then
        echo "a Unity editor is running, close it before a live run" >&2
        exit 1
    fi
    write_csc_rsp

    mkdir -p "$OUT_DIR"
    stamp="$(date +%Y%m%d-%H%M%S)"
    results="$OUT_DIR/$name-$stamp.xml"
    log="$OUT_DIR/$name-$stamp.log"
    args=(-batchmode -projectPath "$UNITY_PROJECT" -runTests -testPlatform PlayMode -testResults "$results" -logFile "$log")
    if license_set; then
        args+=(-username "$UNITY_LICENSE_USERNAME" -password "$UNITY_LICENSE_PASSWORD" -serial "$UNITY_LICENSE_SERIAL")
    fi
    if [ -n "$filter" ]; then
        args+=(-testFilter "$filter")
    fi
    if [ -n "$category" ]; then
        args+=(-testCategory "$category")
    fi

    echo "unity $name: starting the editor in batch mode"
    set +e
    "$UNITY_EDITOR_PATH" "${args[@]}"
    unity_status=$?
    set -e
    echo "unity exit code $unity_status, log: $log"
    if [ ! -f "$results" ]; then
        echo "no results file was written, see $log" >&2
        TEST_EXIT=1
        return
    fi

    TEST_EXIT=0
    python3 -I -c "$PY_REDACT$PY_SUMMARY" "$results" || TEST_EXIT=$?
    echo "results: $results"
    grep -E "^(roles|janitor):" "$log" || true
}

cmd_run() {
    local group="" filter="" classes
    while [ "$#" -gt 0 ]; do
        case "$1" in
            --filter)
                [ "$#" -ge 2 ] || { echo "--filter needs test names" >&2; exit 1; }
                filter="$2"
                shift 2
                ;;
            --filter=*)
                filter="${1#--filter=}"
                shift
                ;;
            -*)
                echo "unknown option: $1" >&2
                usage >&2
                exit 1
                ;;
            *)
                [ -z "$group" ] || { echo "only one group can be given" >&2; exit 1; }
                group="$1"
                shift
                ;;
        esac
    done

    if [ -n "$group" ] && [ -n "$filter" ]; then
        echo "give a group or --filter, not both" >&2
        exit 1
    fi
    if [ -n "$group" ]; then
        classes="$(python3 -I -c "$GROUP_CLASSES_PY" "$GROUPS_FILE" "$group")" || exit 1
        filter="$classes"
    fi
    if [ -z "$filter" ]; then
        echo "run needs all, a group from groups.json or --filter" >&2
        usage >&2
        exit 1
    fi

    acquire_lock
    run_unity "run-${group:-filtered}" "$filter" ""
    exit "$TEST_EXIT"
}

# Starts the editor once in batch mode without tests, before the tests. The import lets Unity's API updater rewrite
# package code, so the first test run starts from an imported project. A failure is only a warning, and the workflow
# continues. The log goes to out/.
cmd_warm_up() {
    local stamp log unity_status
    local -a args
    [ -x "$UNITY_EDITOR_PATH" ] || { echo "no Unity editor at $UNITY_EDITOR_PATH" >&2; exit 1; }
    check_editor_version
    check_license_vars
    acquire_lock
    if pgrep -x Unity > /dev/null; then
        echo "a Unity editor is running, close it before a warm-up" >&2
        exit 1
    fi
    write_csc_rsp

    mkdir -p "$OUT_DIR"
    stamp="$(date +%Y%m%d-%H%M%S)"
    log="$OUT_DIR/warm-up-$stamp.log"
    args=(-quit -batchmode -nographics -logFile "$log" -projectPath "$UNITY_PROJECT")
    if license_set; then
        args+=(-username "$UNITY_LICENSE_USERNAME" -password "$UNITY_LICENSE_PASSWORD" -serial "$UNITY_LICENSE_SERIAL")
    fi

    echo "warm-up: starting the editor in batch mode"
    set +e
    "$UNITY_EDITOR_PATH" "${args[@]}"
    unity_status=$?
    set -e
    if [ "$unity_status" -ne 0 ]; then
        echo "warning: warm-up exited with code $unity_status, the tests run anyway, log: $log" >&2
    else
        echo "warm-up: unity exit code 0, log: $log"
    fi
    exit 0
}

# The docs snippet assembly that compile must rebuild. The name is the asmdef name in Assets/DocsSnippets.
DOCS_SNIPPETS_DLL="$UNITY_PROJECT/Library/ScriptAssemblies/PubNub.DocsSnippets.Tests.dll"

# Prints the modification time of a path as seconds since the epoch. Tries GNU stat (Linux), then BSD stat (macOS).
path_mtime() {
    local mtime
    mtime="$(stat -c %Y "$1" 2>/dev/null || stat -f %m "$1" 2>/dev/null || true)"
    case "$mtime" in
        ''|*[!0-9]*) return 1 ;;
    esac
    echo "$mtime"
}

# Prints the size of a path in bytes. Tries GNU stat (Linux), then BSD stat (macOS).
path_size() {
    stat -c %s "$1" 2>/dev/null || stat -f %z "$1" 2>/dev/null
}

# Prints an epoch time as a local date and time. Tries BSD date (macOS), then GNU date (Linux).
format_time() {
    date -r "$1" "+%Y-%m-%d %H:%M:%S" 2>/dev/null || date -d "@$1" "+%Y-%m-%d %H:%M:%S"
}

# Fails unless the docs snippet assembly exists and was written at or after the start of this run. The start is an epoch
# time taken before the editor launches. A compile that rebuilds nothing leaves an older file, or no file at all.
check_assembly_rebuilt() {
    local started="$1" mtime
    if [ ! -f "$DOCS_SNIPPETS_DLL" ]; then
        echo "the docs snippet assembly was not compiled in this run" >&2
        echo "compile: Library/ScriptAssemblies/PubNub.DocsSnippets.Tests.dll does not exist" >&2
        return 1
    fi
    mtime="$(path_mtime "$DOCS_SNIPPETS_DLL" || true)"
    if [ -z "$mtime" ] || [ "$mtime" -lt "$started" ]; then
        echo "the docs snippet assembly was not compiled in this run" >&2
        echo "compile: Library/ScriptAssemblies/PubNub.DocsSnippets.Tests.dll was not written by this run" >&2
        return 1
    fi
    echo "compile: docs snippet assembly $(path_size "$DOCS_SNIPPETS_DLL") bytes, written $(format_time "$mtime")"
}

# Compiles the project in the editor, with the docs sample define, and runs no tests. It needs no keys. The samples
# compile only with PUBNUB_DOCS_SNIPPETS, which only the live commands define, so the required Tests workflow runs this
# to keep the samples compiling. It fails on a compile error in the log, or when the editor exits with an error. It also
# fails unless the docs snippet assembly was rebuilt in this run. The log goes to out/.
cmd_compile() {
    local stamp log unity_status compile_started
    local -a args
    [ -x "$UNITY_EDITOR_PATH" ] || { echo "no Unity editor at $UNITY_EDITOR_PATH" >&2; exit 1; }
    check_editor_version
    check_license_vars
    acquire_lock
    if pgrep -x Unity > /dev/null; then
        echo "a Unity editor is running, close it before a compile" >&2
        exit 1
    fi
    write_csc_rsp

    mkdir -p "$OUT_DIR"
    stamp="$(date +%Y%m%d-%H%M%S)"
    log="$OUT_DIR/compile-$stamp.log"
    args=(-batchmode -nographics -quit -projectPath "$UNITY_PROJECT" -logFile "$log")
    if license_set; then
        args+=(-username "$UNITY_LICENSE_USERNAME" -password "$UNITY_LICENSE_PASSWORD" -serial "$UNITY_LICENSE_SERIAL")
    fi

    compile_started="$(date +%s)"
    echo "compile: starting the editor in batch mode"
    set +e
    "$UNITY_EDITOR_PATH" "${args[@]}"
    unity_status=$?
    set -e
    echo "compile: unity exit code $unity_status, log: $log"
    if [ ! -f "$log" ]; then
        echo "compile: no log was written, the compile did not run" >&2
        exit 1
    fi
    if grep -E "error CS[0-9]{4}|Scripts have compiler errors|Compilation failed" "$log" > /dev/null; then
        grep -E "error CS[0-9]{4}|Scripts have compiler errors|Compilation failed" "$log" | head -n 50 >&2
        echo "compile: the project has compile errors, see $log" >&2
        exit 1
    fi
    if [ "$unity_status" -ne 0 ]; then
        echo "compile: the editor exited with code $unity_status, see $log" >&2
        exit 1
    fi
    if ! check_assembly_rebuilt "$compile_started"; then
        exit 1
    fi
    echo "compile: no compile errors"
    exit 0
}

cmd_janitor() {
    acquire_lock
    run_unity janitor "" "Janitor"
    exit "$TEST_EXIT"
}

# Prints the age of a path in seconds. Tries GNU stat (Linux), then BSD stat (macOS).
path_age() {
    local mtime
    mtime="$(stat -c %Y "$1" 2>/dev/null || stat -f %m "$1" 2>/dev/null || true)"
    case "$mtime" in
        ''|*[!0-9]*) return 1 ;;
    esac
    echo $(( $(date +%s) - mtime ))
}

# Removes the lock only when pid still names this process.
release_lock() {
    if [ "$(cat "$LOCK_DIR/pid" 2>/dev/null || true)" = "$$" ]; then
        rm -rf "$LOCK_DIR"
    fi
}

# Runs on exit. Removes the response file and its meta when this run wrote them, then releases the lock. The meta is
# kept when it existed before the run. The lock goes last, so no other run starts while the file is still there.
on_exit() {
    if [ "$CSC_CREATED" = 1 ]; then
        rm -f "$CSC_RSP"
        if [ "$CSC_META_EXISTED" = 0 ]; then
            rm -f "$CSC_RSP.meta"
        fi
    fi
    release_lock
}

# Takes the machine-wide lock. The trap releases it on exit.
# A lock dir is stale only when its pid file names a process that is not running.
# A lock dir without a pid file is held, unless it is over 60 seconds old.
acquire_lock() {
    if ! mkdir "$LOCK_DIR" 2>/dev/null; then
        local holder="" age="" reason
        if [ -f "$LOCK_DIR/pid" ]; then
            holder="$(cat "$LOCK_DIR/pid" 2>/dev/null || true)"
        fi
        if [ -n "$holder" ]; then
            if kill -0 "$holder" 2>/dev/null; then
                echo "another live run holds the lock (pid $holder)" >&2
                exit 2
            fi
            reason="pid $holder is not running"
        else
            age="$(path_age "$LOCK_DIR" || true)"
            if [ -z "$age" ] || [ "$age" -lt 60 ]; then
                echo "another live run holds the lock (no pid written yet)" >&2
                exit 2
            fi
            reason="no pid written after ${age} seconds"
        fi
        echo "removing stale lock ($reason)" >&2
        rm -rf "$LOCK_DIR"
        mkdir "$LOCK_DIR" || { echo "could not take the lock $LOCK_DIR" >&2; exit 2; }
    fi
    local pid_tmp
    pid_tmp="$(mktemp "$LOCK_DIR/pid.XXXXXX")"
    echo "$$" > "$pid_tmp"
    mv -f "$pid_tmp" "$LOCK_DIR/pid"
    trap on_exit EXIT
    trap 'exit 130' INT TERM HUP
}

cmd_build() {
    "$DOTNET" build "$PROJECT"
}

# Runs the built tests with one filter. Sets TEST_EXIT and TEST_NO_MATCH.
run_tests() {
    local filter="$1" log
    log="$(mktemp)"
    set +e
    "$DOTNET" test "$PROJECT" --no-build --filter "$filter" --logger "console;verbosity=normal" 2>&1 | tee "$log"
    TEST_EXIT=${PIPESTATUS[0]}
    set -e
    TEST_NO_MATCH=0
    if grep -q "No test matches" "$log"; then
        TEST_NO_MATCH=1
    fi
    rm -f "$log"
}

cmd_offline() {
    cmd_build
    run_tests "FullyQualifiedName~PubNub.Unity.DocsSnippets.Offline"
    if [ "$TEST_NO_MATCH" = 1 ]; then
        echo "0 offline tests"
        exit 0
    fi
    exit "$TEST_EXIT"
}

# Regenerates coverage.json. The manifest test writes the file when LIVE_MANIFEST_WRITE is 1.
cmd_manifest() {
    cmd_build
    export LIVE_MANIFEST_WRITE=1
    run_tests "FullyQualifiedName~PubNub.Unity.DocsSnippets.Offline.ManifestTests"
    unset LIVE_MANIFEST_WRITE
    if [ "$TEST_NO_MATCH" = 1 ]; then
        echo "manifest: no manifest tests matched"
        exit 1
    fi
    exit "$TEST_EXIT"
}

# Regenerates goldens.json from a pairs TSV (repo_file and id columns, one row per id of each docs embed). The files are
# read from a git archive of the ref, so the working tree and its uncommitted changes do not affect the goldens.
GOLDENS_TMP=""
cmd_goldens() {
    local pairs="" ref="68113557" commit
    while [ "$#" -gt 0 ]; do
        case "$1" in
            --ref)
                [ "$#" -ge 2 ] || { echo "--ref needs a git ref" >&2; exit 1; }
                ref="$2"
                shift 2
                ;;
            --ref=*)
                ref="${1#--ref=}"
                shift
                ;;
            -*)
                echo "unknown option: $1" >&2
                usage >&2
                exit 1
                ;;
            *)
                [ -z "$pairs" ] || { echo "only one pairs file can be given" >&2; exit 1; }
                pairs="$1"
                shift
                ;;
        esac
    done
    [ -n "$pairs" ] || { echo "goldens needs the pairs TSV (repo_file and id columns)" >&2; usage >&2; exit 1; }
    [ -f "$pairs" ] || { echo "no pairs file: $pairs" >&2; exit 1; }
    pairs="$(cd "$(dirname "$pairs")" && pwd)/$(basename "$pairs")"

    commit="$(git -C "$REPO_ROOT" rev-parse --verify "$ref^{commit}")"
    GOLDENS_TMP="$(mktemp -d)"
    trap 'rm -rf "$GOLDENS_TMP"' EXIT
    git -C "$REPO_ROOT" archive "$ref" PubNubUnity/Assets/Snippets | tar -x -C "$GOLDENS_TMP"

    cmd_build
    export LIVE_GOLDENS_WRITE=1 GOLDENS_PAIRS="$(native_path "$pairs")" GOLDENS_SOURCE_ROOT="$(native_path "$GOLDENS_TMP")"
    export GOLDENS_REF="$ref" GOLDENS_COMMIT="$commit"
    run_tests "FullyQualifiedName~PubNub.Unity.DocsSnippets.Generate"
    unset LIVE_GOLDENS_WRITE GOLDENS_PAIRS GOLDENS_SOURCE_ROOT GOLDENS_REF GOLDENS_COMMIT
    if [ "$TEST_NO_MATCH" = 1 ]; then
        echo "goldens: no generator test matched" >&2
        exit 1
    fi
    exit "$TEST_EXIT"
}

# Checks the Unity embeds of a docs checkout. With --ref, the two docs paths come from that git ref in a temp folder.
DOCS_CHECK_TMP=""
cmd_docs_check() {
    local docs="" ref="" report_only=0 root
    while [ "$#" -gt 0 ]; do
        case "$1" in
            --ref)
                [ "$#" -ge 2 ] || { echo "--ref needs a git ref" >&2; exit 1; }
                ref="$2"
                shift 2
                ;;
            --ref=*)
                ref="${1#--ref=}"
                shift
                ;;
            --report-only)
                report_only=1
                shift
                ;;
            -*)
                echo "unknown option: $1" >&2
                usage >&2
                exit 1
                ;;
            *)
                [ -z "$docs" ] || { echo "only one docs repo can be given" >&2; exit 1; }
                docs="$1"
                shift
                ;;
        esac
    done
    [ -n "$docs" ] || { echo "docs-check needs the docs repo folder" >&2; usage >&2; exit 1; }

    if [ -n "$ref" ]; then
        DOCS_CHECK_TMP="$(mktemp -d)"
        trap 'rm -rf "$DOCS_CHECK_TMP"' EXIT
        git -C "$docs" archive "$ref" docs | tar -x -C "$DOCS_CHECK_TMP"
        root="$DOCS_CHECK_TMP"
    else
        # The tests run from the test output folder, so the path must be absolute.
        root="$(cd "$docs" && pwd)"
    fi

    cmd_build
    export DOCS_CHECK_ROOT="$(native_path "$root")"
    if [ "$report_only" = 1 ]; then
        export DOCS_CHECK_REPORT_ONLY=1
    else
        export DOCS_CHECK_REPORT_ONLY=0
    fi
    run_tests "FullyQualifiedName~PubNub.Unity.DocsSnippets.DocsCheck"
    if [ "$TEST_NO_MATCH" = 1 ]; then
        echo "0 docs check tests"
        exit 1
    fi
    exit "$TEST_EXIT"
}

# Returns the Unity license seat that the live runs activate. It takes the lock, so it never returns a seat that a run
# is using. Without the license variables it does nothing. A failed return is a warning that exits 0, so the workflow
# still runs its clean up steps.
cmd_return_license() {
    check_license_vars
    if ! license_set; then
        echo "return-license: no license variables set, nothing to return"
        exit 0
    fi
    [ -x "$UNITY_EDITOR_PATH" ] || { echo "no Unity editor at $UNITY_EDITOR_PATH" >&2; exit 1; }
    check_editor_version
    acquire_lock
    local stamp log unity_status
    mkdir -p "$OUT_DIR"
    stamp="$(date +%Y%m%d-%H%M%S)"
    log="$OUT_DIR/return-license-$stamp.log"
    set +e
    "$UNITY_EDITOR_PATH" -quit -batchmode -nographics -returnlicense -logFile "$log"
    unity_status=$?
    set -e
    echo "return-license: unity exit code $unity_status, log: $log"
    if [ "$unity_status" -ne 0 ]; then
        echo "warning: return-license failed with exit code $unity_status, the license seat may stay active, log: $log" >&2
    fi
    exit 0
}

# Redacts the files under out/ in place. The workflow runs it before it uploads the folder.
cmd_redact() {
    if [ ! -d "$OUT_DIR" ]; then
        echo "redact: no $OUT_DIR, nothing to do"
        exit 0
    fi
    python3 -I -c "$PY_REDACT$PY_REDACT_FILES" "$OUT_DIR"
}

case "${1:-}" in
    build)
        cmd_build
        ;;
    offline)
        cmd_offline
        ;;
    manifest)
        cmd_manifest
        ;;
    goldens)
        shift
        cmd_goldens "$@"
        ;;
    run)
        shift
        cmd_run "$@"
        ;;
    warm-up)
        cmd_warm_up
        ;;
    compile)
        cmd_compile
        ;;
    janitor)
        cmd_janitor
        ;;
    return-license)
        cmd_return_license
        ;;
    redact)
        cmd_redact
        ;;
    docs-check)
        shift
        cmd_docs_check "$@"
        ;;
    -h|--help|help)
        usage
        ;;
    *)
        usage >&2
        exit 1
        ;;
esac
