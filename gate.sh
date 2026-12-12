#!/usr/bin/env bash
# The single authority on whether rook-core is green. Run it before every push and after every
# slice; CI, when a remote exists, runs exactly this and nothing of its own.
#
# What it holds that `dotnet test` alone does not: the SKIP COUNT against a recorded baseline, in
# BOTH directions, and the TEST COUNT against a checked-in floor. A new skip means a promise was
# parked without a decision; a vanished skip means a parked promise was deleted rather than kept,
# which is the one edit the invariant files forbid. A suite that discovers nothing satisfies a skip
# baseline trivially, so a zero count is its own failure. Changing either number is therefore a
# commit, reviewable on its own.
set -euo pipefail

cd "$(dirname "$0")"

# The workspace is several repositories, but project references share obj/bin. Serialize the whole
# gate when the conductor is checked out beside this repository; a standalone checkout (CI's gate
# job) has no sibling to race with and runs directly.
if [ -z "${ROOK_BUILD_LOCK_HELD:-}" ] && [ -x ../rook/workspace/with-build-lock.sh ]; then
    exec ../rook/workspace/with-build-lock.sh "$0" "$@"
fi

# Deliberate, not incidental: raise it only together with the Skip that justifies it, and lower it
# only when the mechanism arrived and the test turned green on its own.
EXPECTED_SKIPS=0

# The checked-in floor for how many tests must run. A repository with zero tests — or one whose test
# projects silently stopped being discovered — must fail here rather than report green. Raise it
# when tests are added; lower it only in a commit that names the deleted tests and says why.
MIN_TESTS=18

fail() { printf '\n\033[31mGATE FAILED\033[0m — %s\n' "$1" >&2; exit 1; }
step() { printf '\n\033[1m» %s\033[0m\n' "$1"; }

enforce_skip_baseline() {
    [ "$1" -eq "$2" ] || fail \
      "skip count is $1, baseline is $2. A new skip needs a recorded reason; a
      missing one needs proof the mechanism arrived. Change EXPECTED_SKIPS in its own commit."
}

enforce_test_floor() {
    # $1 = observed test total, $2 = checked-in floor.
    [ "$1" -gt 0 ] || fail \
      'the suite ran zero tests — a gate with nothing to run must never report green'
    [ "$1" -ge "$2" ] || fail \
      "test count is $1, floor is $2. A suite that shrank or vanished must not report green;
      restore the tests or lower MIN_TESTS in a commit that explains the deletion."
}

case "${1:-}" in
    --probe-skip-baseline)
        if (enforce_skip_baseline 0 1) >/dev/null 2>&1; then
            fail 'skip-baseline self-check accepted unequal counts'
        fi
        printf 'skip-baseline self-check rejected unequal counts\n'
        exit 0
        ;;
    --probe-test-baseline)
        if (enforce_test_floor 0 "$MIN_TESTS") >/dev/null 2>&1; then
            fail 'test-baseline self-check accepted an empty suite'
        fi
        if (enforce_test_floor "$((MIN_TESTS - 1))" "$MIN_TESTS") >/dev/null 2>&1; then
            fail 'test-baseline self-check accepted a count below the floor'
        fi
        printf 'test-baseline self-check rejected an empty suite and a dropped count\n'
        exit 0
        ;;
    '')
        ;;
    *)
        fail "unknown gate option: $1"
        ;;
esac

step 'english-only content'
# A rule about prose is the easiest rule to forget, so it is mechanical: no Cyrillic in a tracked
# file. Other non-ASCII is deliberate and stays — this script prints » and some docs quote
# section names. Binary assets are skipped: an icon can contain any byte sequence.
if git rev-parse --git-dir >/dev/null 2>&1; then
    # U+0400 through U+04FF encode as D0-D3 followed by 80-BF in UTF-8. Match bytes so
    # the check does not depend on an installed UTF-8 locale, and fail if the scan errors.
    if offenders=$(LC_ALL=C git grep -IlP '[\xD0-\xD3][\x80-\xBF]' --); then
        fail "Cyrillic in tracked files (repository content is English):
$offenders"
    elif [ "$?" -ne 1 ]; then
        fail 'could not scan tracked files for Cyrillic'
    fi
else
    printf '  not a git repository — content check skipped\n'
fi

step 'contract fingerprints'
# The approval tests regenerate their baseline when an environment variable is set. A gate that
# inherits that variable would rewrite the evidence it is supposed to check, so it refuses to run.
[ -z "${UPDATE_API_APPROVALS:-}" ] || fail \
  'UPDATE_API_APPROVALS is set. Regenerate the baseline deliberately, record the change with
  scripts/contracts.sh update, then unset the variable before running the gate.'
[ -f contracts.lock.json ] || fail 'contracts.lock.json is missing'
./scripts/contracts.sh verify || fail 'an approved public surface does not match its recorded lock'

step 'dependency direction'
# The core is the SDK half: it must stay consumable without the launcher checkout. A RookRoot or
# ../rook reference is the one edit that would turn a package build into a workspace build.
core_refs=$(git grep -nE 'RookRoot|(\.\./)+rook/|(\.\.\\)+rook\\' -- '*.csproj' '*.props' '*.targets' 2>/dev/null || true)
[ -z "$core_refs" ] || fail "rook-core references the launcher:
$core_refs"

step 'build (warnings are errors)'
dotnet build --nologo || fail 'build'

step 'test'
log=$(mktemp)
trap 'rm -f "$log"' EXIT
dotnet test --nologo --no-build 2>&1 | tee "$log" || fail 'tests'

# One summary line per test assembly: "Failed: 0, Passed: 19, Skipped: 0, Total: 19".
# `|| true` on purpose: a missing summary must reach the explicit check below with its own message,
# not die on `set -e` with none.
sum() { grep -oE "$1: *[0-9]+" "$log" | grep -oE '[0-9]+' | paste -sd+ - | bc || true; }
skipped=$(sum Skipped)
passed=$(sum Passed)
total=$(sum Total)
[ -n "$skipped" ] && [ -n "$passed" ] && [ -n "$total" ] ||
  fail 'no test summary found — the runner changed its output, so this script must be fixed rather
  than trusted: a gate that cannot read the result must never report green'

# An assembly that still prints a summary but ran no tests is the quietest hole of all: the global
# total can stay above the floor while one package silently lost its coverage.
assemblies=$(awk '/^(Passed|Failed|Skipped)!/ {
    total = ""; name = "";
    for (i = 1; i <= NF; i++) {
        if ($i == "Total:") total = $(i + 1);
        if ($i ~ /\.dll$/) name = $i;
    }
    gsub(/,/, "", total);
    if (name != "" && total != "") print name "=" total;
}' "$log")
[ -n "$assemblies" ] ||
  fail 'could not read per-assembly test totals — the runner changed its output format'
while IFS='=' read -r assembly count; do
    [ -n "$assembly" ] || continue
    case "$count" in
        ''|*[!0-9]*) fail "could not read the test total for ${assembly}: '$count'" ;;
    esac
    [ "$count" -gt 0 ] || fail "test assembly ${assembly} ran zero tests — fix discovery in that project"
done <<< "$assemblies"

step "result: ${passed} passed, ${skipped} skipped, ${total} total (skip baseline ${EXPECTED_SKIPS}, test floor ${MIN_TESTS})"
enforce_skip_baseline "$skipped" "$EXPECTED_SKIPS"
enforce_test_floor "$total" "$MIN_TESTS"

printf '\n\033[32mGATE GREEN\033[0m — rook-core: %s passed, %s skipped, %s total\n' \
  "$passed" "$skipped" "$total"
