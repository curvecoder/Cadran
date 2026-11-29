#!/usr/bin/env bash
# Tests of scripts/update-cadran.sh. Run with: bash tests/scripts/update-cadran.tests.sh
set -u

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$here/../../scripts/update-cadran.sh"

passed=0
failed=0

assert_eq() {
    local name="$1" expected="$2" actual="$3"
    if [[ "$expected" == "$actual" ]]; then
        passed=$((passed + 1))
    else
        failed=$((failed + 1))
        echo "FAIL $name: expected [$expected], got [$actual]"
    fi
}

assert_status() {
    local name="$1" expected="$2"
    shift 2
    "$@" >/dev/null 2>&1
    assert_eq "$name" "$expected" "$?"
}

new_dir() { mktemp -d "${TMPDIR:-/tmp}/cadran-update-tests.XXXXXX"; }

# parse_version
assert_eq "parse_version_WhenTagHasVPrefix_ReturnsVersion" "1.4.0" "$(parse_version v1.4.0)"
assert_eq "parse_version_WhenTextHasPrereleaseAndBuild_IgnoresSuffix" "1.4.1" "$(parse_version 1.4.1-alpha.0.2+9547bfa)"
assert_status "parse_version_WhenTextIsNotAVersion_Fails" 1 parse_version latest

# installed_version
dir="$(new_dir)"
printf '1.5.0' > "$dir/VERSION"
assert_eq "installed_version_WhenVersionFileExists_ReturnsItsVersion" "1.5.0" "$(installed_version "$dir")"
rm -f "$dir/VERSION"
assert_eq "installed_version_WhenVersionFileIsMissing_ReturnsEmpty" "" "$(installed_version "$dir")"
rm -rf "$dir"

# update_required
assert_status "update_required_WhenTargetIsNewer_Succeeds" 0 update_required 1.4.0 1.5.0 false
assert_status "update_required_WhenVersionsAreEqual_Fails" 1 update_required 1.5.0 1.5.0 false
assert_status "update_required_WhenTargetIsOlder_Fails" 1 update_required 1.10.0 1.9.0 false
assert_status "update_required_WhenTargetIsNewerByMinorTen_Succeeds" 0 update_required 1.9.0 1.10.0 false
assert_status "update_required_WhenInstalledVersionIsUnknown_Succeeds" 0 update_required "" 1.5.0 false
assert_status "update_required_WhenForcedOnSameVersion_Succeeds" 0 update_required 1.5.0 1.5.0 true

# tag_from_release_json
json='{ "url": "x", "tag_name": "v1.5.0", "name": "Cadran 1.5.0", "assets": [ { "name": "a" } ] }'
assert_eq "tag_from_release_json_WhenJsonHasTag_ReturnsTag" "v1.5.0" "$(printf '%s' "$json" | tag_from_release_json)"

# expected_sha256
sums=$'aaaa1111  Cadran-1.5.0-linux-x64.tar.gz\nBBBB2222  Cadran-1.5.0-win-x64.zip'
assert_eq "expected_sha256_WhenFileIsListed_ReturnsLowercaseHash" "aaaa1111" "$(expected_sha256 "$sums" Cadran-1.5.0-linux-x64.tar.gz)"
assert_status "expected_sha256_WhenFileIsNotListed_Fails" 1 expected_sha256 "$sums" other.tar.gz
# package-release.ps1 writes the file with Windows PowerShell 5.1: UTF-8 BOM and CRLF line endings.
windows_sums=$'\xEF\xBB\xBFaaaa1111  Cadran-1.5.0-linux-x64.tar.gz\r\nbbbb2222  Cadran-1.5.0-win-x64.zip\r\n'
assert_eq "expected_sha256_WhenFileHasBomAndCrlf_ReturnsHash" "aaaa1111" "$(expected_sha256 "$windows_sums" Cadran-1.5.0-linux-x64.tar.gz)"
assert_eq "expected_sha256_WhenFileHasCrlfOnLastEntry_ReturnsHash" "bbbb2222" "$(expected_sha256 "$windows_sums" Cadran-1.5.0-win-x64.zip)"

# verify_checksum
dir="$(new_dir)"
printf 'content' > "$dir/archive.tar.gz"
hash="$(sha256sum "$dir/archive.tar.gz" | cut -d' ' -f1)"
assert_status "verify_checksum_WhenHashMatches_Succeeds" 0 verify_checksum "$dir/archive.tar.gz" "$hash"
assert_status "verify_checksum_WhenHashDiffers_Fails" 1 verify_checksum "$dir/archive.tar.gz" 0000
rm -rf "$dir"

# url_from_exec_start
assert_eq "url_from_exec_start_WhenUrlsListensOnAllInterfaces_ReturnsLoopback" "http://127.0.0.1:5000" \
    "$(url_from_exec_start '{ path=/opt/cadran/Cadran ; argv[]=/opt/cadran/Cadran --urls http://0.0.0.0:5000 ; ignore_errors=no }')"
assert_eq "url_from_exec_start_WhenNoUrlsArgument_ReturnsEmpty" "" "$(url_from_exec_start '{ argv[]=/opt/cadran/Cadran }')"

# snapshot_install / restore_snapshot
install="$(new_dir)"
mkdir -p "$install/data" "$install/backups"
printf 'old' > "$install/Cadran"
printf 'old-db' > "$install/data/cadran.db"
printf 'backup' > "$install/backups/cadran_backup.db"
snapshot="$(snapshot_install "$install" "$install/update-backups" 1.4.0)"
assert_eq "snapshot_install_WhenInstallHasBackups_ExcludesBackups" "" "$(tar -tzf "$snapshot" | grep -E '(^|/)(backups|update-backups)/.' || true)"
assert_eq "snapshot_install_WhenInstallHasData_IncludesDatabase" "./data/cadran.db" "$(tar -tzf "$snapshot" | grep 'cadran.db$')"
printf 'new' > "$install/Cadran"
printf 'new-db' > "$install/data/cadran.db"
printf 'wal' > "$install/data/cadran.db-wal"
restore_snapshot "$snapshot" "$install"
assert_eq "restore_snapshot_WhenNewVersionRan_RestoresProgram" "old" "$(cat "$install/Cadran")"
assert_eq "restore_snapshot_WhenNewVersionRan_RestoresDatabase" "old-db" "$(cat "$install/data/cadran.db")"
assert_eq "restore_snapshot_WhenNewVersionLeftWalFile_RemovesIt" "no" "$([[ -e "$install/data/cadran.db-wal" ]] && echo yes || echo no)"
rm -rf "$install"

# prune_snapshots
root="$(new_dir)"
for name in a b c d; do touch "$root/pre-update-$name.tar.gz"; done
touch -d '40 minutes ago' "$root/pre-update-a.tar.gz"
touch -d '30 minutes ago' "$root/pre-update-b.tar.gz"
touch -d '20 minutes ago' "$root/pre-update-c.tar.gz"
touch -d '10 minutes ago' "$root/pre-update-d.tar.gz"
prune_snapshots "$root" 2
assert_eq "prune_snapshots_WhenMoreThanKept_KeepsNewest" "pre-update-c.tar.gz pre-update-d.tar.gz" "$(cd "$root" && ls -1 | sort | tr '\n' ' ' | sed 's/ $//')"
rm -rf "$root"

# install_archive
root="$(new_dir)"
mkdir -p "$root/content/data" "$root/content/backups" "$root/install/data"
printf 'server-new' > "$root/content/Cadran"
printf 'server-old' > "$root/install/Cadran"
printf 'db' > "$root/install/data/cadran.db"
tar -czf "$root/Cadran-1.5.0-linux-x64.tar.gz" -C "$root/content" .
install_archive "$root/Cadran-1.5.0-linux-x64.tar.gz" "$root/install" 1.5.0
assert_eq "install_archive_WhenInstallExists_ReplacesProgram" "server-new" "$(cat "$root/install/Cadran")"
assert_eq "install_archive_WhenInstallExists_KeepsDatabase" "db" "$(cat "$root/install/data/cadran.db")"
assert_eq "install_archive_WhenArchiveHasNoVersionFile_WritesVersion" "1.5.0" "$(cat "$root/install/VERSION")"
assert_eq "install_archive_WhenInstalled_MakesServerExecutable" "yes" "$([[ -x "$root/install/Cadran" ]] && echo yes || echo no)"
rm -rf "$root"

# Archives built on Windows record the owner uid 197609: as root in an unprivileged container,
# restoring it fails with "Cannot change ownership ... Invalid argument".
tar_arguments_file="$(mktemp "${TMPDIR:-/tmp}/cadran-tar-arguments.XXXXXX")"
tar() { printf '%s\n' "$*" >> "$tar_arguments_file"; command tar "$@"; }
root="$(new_dir)"
mkdir -p "$root/content" "$root/install"
printf 'server-new' > "$root/content/Cadran"
printf 'server-old' > "$root/install/Cadran"
command tar -czf "$root/Cadran-1.5.0-linux-x64.tar.gz" -C "$root/content" .
install_archive "$root/Cadran-1.5.0-linux-x64.tar.gz" "$root/install" 1.5.0
assert_eq "install_archive_WhenExtracting_DoesNotRestoreArchiveOwners" "yes" \
    "$(grep -q -- '--no-same-owner' "$tar_arguments_file" && echo yes || echo no)"
: > "$tar_arguments_file"
snapshot="$(snapshot_install "$root/install" "$root/install/update-backups" 1.4.0)"
restore_snapshot "$snapshot" "$root/install"
assert_eq "restore_snapshot_WhenExtracting_DoesNotRestoreArchiveOwners" "yes" \
    "$(grep -- '-xzf' "$tar_arguments_file" | grep -q -- '--no-same-owner' && echo yes || echo no)"
unset -f tar
rm -rf "$root" "$tar_arguments_file"

# main: a failure once Cadran is stopped puts the previous installation back and restarts it.
# Stubs stand in for GitHub (curl), systemd (systemctl) and a tar that cannot extract the release.
fake_release="$(new_dir)"
mkdir -p "$fake_release/content"
printf 'server-new' > "$fake_release/content/Cadran"
command tar -czf "$fake_release/Cadran-1.5.0-linux-x64.tar.gz" -C "$fake_release/content" .
fake_hash="$(sha256sum "$fake_release/Cadran-1.5.0-linux-x64.tar.gz" | cut -d' ' -f1)"
curl() {
    local out="" url=""
    while (($# > 0)); do
        case "$1" in -o) out="$2"; shift 2 ;; -A|-w|--max-time|-X) shift 2 ;; *) url="$1"; shift ;; esac
    done
    case "$url" in
        */releases/tags/v1.5.0) printf '{ "tag_name": "v1.5.0" }' ;;
        */Cadran-1.5.0-linux-x64.tar.gz) cp "$fake_release/Cadran-1.5.0-linux-x64.tar.gz" "$out" ;;
        */SHA256SUMS.txt) printf '%s  Cadran-1.5.0-linux-x64.tar.gz\n' "$fake_hash" > "$out" ;;
        *) return 7 ;;
    esac
}
fake_service_mode=true
systemctl() {
    case "$1" in
        cat) [[ "$fake_service_mode" == true ]] ;;
        show) [[ "$3" == WorkingDirectory ]] && printf '%s' "$install" ; return 0 ;;
        stop|start) printf '%s ' "$1" >> "$install.systemctl" ;;
    esac
}
fail_tar_on=""
tar() {
    if [[ -n "$fail_tar_on" && "$*" == *"$fail_tar_on"* ]]; then
        echo "tar: ./Cadran: Cannot change ownership to uid 197609, gid 197121: Invalid argument" >&2
        return 2
    fi
    command tar "$@"
}
new_install() {
    install="$(new_dir)"
    mkdir -p "$install/data"
    printf 'server-old' > "$install/Cadran"
    printf 'old-db' > "$install/data/cadran.db"
    printf '1.4.0' > "$install/VERSION"
}
run_main() { (main --dir "$install" --version 1.5.0 --timeout 1) > "$install.out" 2>&1; echo $?; }

new_install
fail_tar_on="Cadran-1.5.0-linux-x64.tar.gz -C"
status="$(run_main)"
assert_eq "main_WhenExtractionFailsInServiceMode_ExitsWithError" "1" "$status"
assert_eq "main_WhenExtractionFailsInServiceMode_RestoresProgram" "server-old" "$(cat "$install/Cadran")"
assert_eq "main_WhenExtractionFailsInServiceMode_RestoresDatabase" "old-db" "$(cat "$install/data/cadran.db")"
assert_eq "main_WhenExtractionFailsInServiceMode_KeepsVersion" "1.4.0" "$(cat "$install/VERSION")"
assert_eq "main_WhenExtractionFailsInServiceMode_RestartsService" "stop start " "$(cat "$install.systemctl" 2>/dev/null)"
assert_eq "main_WhenExtractionFailsInServiceMode_ReportsRestoration" "yes" \
    "$(grep -q 'previous installation was restored' "$install.out" && echo yes || echo no)"
rm -rf "$install" "$install.systemctl" "$install.out"

new_install
fail_tar_on="-czf $install/update-backups"
status="$(run_main)"
assert_eq "main_WhenSnapshotFailsInServiceMode_ExitsWithError" "1" "$status"
assert_eq "main_WhenSnapshotFailsInServiceMode_LeavesProgram" "server-old" "$(cat "$install/Cadran")"
assert_eq "main_WhenSnapshotFailsInServiceMode_RestartsService" "stop start " "$(cat "$install.systemctl" 2>/dev/null)"
rm -rf "$install" "$install.systemctl" "$install.out"

fake_service_mode=false
new_install
fail_tar_on="Cadran-1.5.0-linux-x64.tar.gz -C"
status="$(run_main)"
assert_eq "main_WhenExtractionFailsInFolderMode_ExitsWithError" "1" "$status"
assert_eq "main_WhenExtractionFailsInFolderMode_RestoresProgram" "server-old" "$(cat "$install/Cadran")"
assert_eq "main_WhenExtractionFailsInFolderMode_ReportsRestoration" "yes" \
    "$(grep -q 'previous installation was restored' "$install.out" && echo yes || echo no)"
rm -rf "$install" "$install.systemctl" "$install.out"
unset -f tar curl systemctl
rm -rf "$fake_release"

# server_pids
dir="$(new_dir)"
# A copy of bash stands in for the server; the trailing ':' stops bash from exec-ing sleep.
cp "$(command -v bash)" "$dir/Cadran"
(cd "$dir" && exec ./Cadran -c 'sleep 30; :') &
relative_pid=$!
sleep 0.5
assert_eq "server_pids_WhenServerWasStartedWithRelativePath_FindsIt" "$relative_pid" "$(server_pids "$dir")"
other="$(new_dir)"
assert_eq "server_pids_WhenServerRunsFromAnotherFolder_IgnoresIt" "" "$(server_pids "$other")"
kill "$relative_pid" 2>/dev/null
wait "$relative_pid" 2>/dev/null
rm -rf "$dir" "$other"

# assert_install_dir
dir="$(new_dir)"
assert_status "assert_install_dir_WhenServerBinaryIsMissing_Fails" 1 assert_install_dir "$dir"
rm -rf "$dir"

echo "Passed=$passed Failed=$failed"
[[ $failed -eq 0 ]]
