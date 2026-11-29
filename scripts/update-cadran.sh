#!/usr/bin/env bash
# Updates a Linux installation of Cadran to the latest (or a given) GitHub release.
#
# Downloads the linux-x64 archive of the release and SHA256SUMS.txt, checks the archive hash,
# stops Cadran (systemd service, or the process started from the folder), keeps a snapshot of
# the installation, extracts the new version over it, restarts the service and checks that the
# server answers. If the new files cannot be installed or the new version does not answer, the
# snapshot is put back and Cadran is started again on the previous version.
#
# The database (data/), the backups (backups/) and the saved database key
# (data/Cadran/dbkey.dat under the systemd unit) are kept: the archive contains none of them.
#
# Usage: sudo bash update-cadran.sh [options]
#   --dir DIR        folder that holds the Cadran executable (default: folder of this script)
#   --version X.Y.Z  release to install (default: latest); an older one goes back
#   --force          reinstall even if the installed version is the same or newer
#   --check          only report whether an update is available
#   --service NAME   systemd unit running Cadran (default: cadran.service)
#   --url URL        local address of the server (default: from the unit's --urls, or http://127.0.0.1:5000)
#   --repo OWNER/REPO, --keep N (snapshots kept, default 3), --timeout S (health check, default 90)

readonly USER_AGENT="Cadran-Updater"
readonly SNAPSHOT_FOLDER="update-backups"

log() { printf '%s\n' "$*"; }
warn() { printf 'WARNING: %s\n' "$*" >&2; }
die() { printf 'ERROR: %s\n' "$*" >&2; exit 1; }

parse_version() {
    local text="$1"
    if [[ "$text" =~ ^v?([0-9]+\.[0-9]+\.[0-9]+) ]]; then
        printf '%s' "${BASH_REMATCH[1]}"
        return 0
    fi
    return 1
}

installed_version() {
    local file="$1/VERSION"
    [[ -f "$file" ]] || return 0
    parse_version "$(tr -d '[:space:]' < "$file")"
}

update_required() {
    local installed="$1" target="$2" force="$3"
    [[ "$force" == true || -z "$installed" ]] && return 0
    [[ "$installed" == "$target" ]] && return 1
    [[ "$(printf '%s\n%s\n' "$installed" "$target" | sort -V | tail -n1)" == "$target" ]]
}

tag_from_release_json() {
    grep -o '"tag_name"[[:space:]]*:[[:space:]]*"[^"]*"' | head -n1 | sed 's/.*"\([^"]*\)"$/\1/'
}

expected_sha256() {
    local sums="$1" file="$2" hash
    # The published file comes from Windows PowerShell: strip its UTF-8 BOM and carriage returns.
    hash="$(printf '%s\n' "$sums" | sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' |
        awk -v f="$file" '{ name = $2; sub(/^\*/, "", name); if (name == f) { print tolower($1); exit } }')"
    [[ -n "$hash" ]] || return 1
    printf '%s' "$hash"
}

verify_checksum() {
    local path="$1" expected="$2" actual
    actual="$(sha256sum "$path" | cut -d' ' -f1)"
    [[ "$actual" == "${expected,,}" ]]
}

url_from_exec_start() {
    local urls
    urls="$(printf '%s' "$1" | grep -o -- '--urls[= ][^ ;]*' | head -n1 | sed 's/^--urls[= ]//')"
    [[ -n "$urls" ]] || return 0
    urls="${urls%%;*}"
    printf '%s' "$urls" | sed -e 's#//0\.0\.0\.0#//127.0.0.1#' -e 's#//\[::\]#//127.0.0.1#' -e 's#//\*#//127.0.0.1#' -e 's#//+#//127.0.0.1#'
}

assert_install_dir() {
    [[ -f "$1/Cadran" ]] || { printf 'No Cadran installation in %s (Cadran executable not found). Pass --dir.\n' "$1" >&2; return 1; }
}

# The functions below run while Cadran is stopped and are called from "if" conditions, where
# set -e does not apply: each failure is returned explicitly so that main can put Cadran back.
snapshot_install() {
    local dir="$1" root="$2" label="$3" snapshot
    mkdir -p "$root" || return 1
    snapshot="$root/pre-update-$label-$(date +%Y%m%d-%H%M%S).tar.gz"
    tar -czf "$snapshot" --exclude="./backups" --exclude="./$SNAPSHOT_FOLDER" -C "$dir" . || { rm -f "$snapshot"; return 1; }
    printf '%s' "$snapshot"
}

restore_snapshot() {
    local snapshot="$1" dir="$2"
    # WAL and SHM files written by the newer version belong to its database: left next to the
    # restored database, SQLite would replay them onto it.
    rm -f "$dir"/data/cadran.db "$dir"/data/cadran.db-wal "$dir"/data/cadran.db-shm || return 1
    tar -xzf "$snapshot" -C "$dir" --no-same-owner
}

restore_owner() {
    local owner="$1" dir="$2"
    [[ "$(id -u)" -ne 0 ]] || chown -R "$owner" "$dir"
}

prune_snapshots() {
    local root="$1" keep="$2"
    [[ -d "$root" ]] || return 0
    find "$root" -maxdepth 1 -name 'pre-update-*.tar.gz' -printf '%T@ %p\n' | sort -rn | tail -n +"$((keep + 1))" | cut -d' ' -f2- |
        while IFS= read -r old; do rm -f "$old"; done
}

install_archive() {
    local archive="$1" dir="$2" version="$3"
    # Archives up to 1.5.0 were built on Windows and record its owners (uid 197609): as root, tar
    # would try to give the files to that uid, which an unprivileged container cannot map.
    tar -xzf "$archive" -C "$dir" --no-same-owner || return 1
    # Archives up to 1.4.0 have no VERSION file.
    printf '%s' "$version" > "$dir/VERSION" || return 1
    chmod +x "$dir/Cadran" || return 1
    [[ ! -f "$dir/update-cadran.sh" ]] || chmod +x "$dir/update-cadran.sh"
}

# Called once the new files failed to install or to answer: Cadran is stopped at that point.
roll_back() {
    local snapshot="$1" dir="$2" owner="$3"
    restore_snapshot "$snapshot" "$dir" && restore_owner "$owner" "$dir" && return 0
    die "The previous installation could not be restored. Restore it by hand: tar -xzf $snapshot -C $dir --no-same-owner"
}

restart_previous() {
    local service_mode="$1" service="$2" dir="$3" url="$4"
    if [[ "$service_mode" == true ]]; then
        log "Starting $service..."
        systemctl start "$service" || warn "$service did not start: see systemctl status $service."
        return 0
    fi
    log "Start Cadran again with: cd $dir && ./Cadran --urls $url"
}

server_answers() {
    local code
    code="$(curl -s -o /dev/null -w '%{http_code}' --max-time 5 -A "$USER_AGENT" "$1")" || true
    [[ "$code" != "000" && -n "$code" ]]
}

wait_for_server() {
    local url="$1" timeout="$2" deadline=$((SECONDS + $2))
    while ((SECONDS < deadline)); do
        server_answers "$url" && return 0
        sleep 2
    done
    return 1
}

server_pids() {
    # The command line does not identify the server (it may be ./Cadran), its executable does.
    # Once the archive has replaced the file, the kernel reports it as "<path> (deleted)".
    local exe="$1/Cadran" pid target
    for pid in $(pgrep -x Cadran || true); do
        target="$(readlink "/proc/$pid/exe" 2>/dev/null || true)"
        [[ "$target" == "$exe" || "$target" == "$exe (deleted)" ]] && printf '%s\n' "$pid"
    done
    return 0
}

stop_folder_process() {
    local dir="$1" url="$2" deadline
    local -a pids
    [[ -n "$(server_pids "$dir")" ]] || return 0
    log "Stopping the Cadran server..."
    curl -s -o /dev/null -X POST --max-time 5 -A "$USER_AGENT" "$url/api/system/shutdown" ||
        warn "The server did not accept the shutdown request; it will be stopped after the grace period."
    deadline=$((SECONDS + 15))
    while ((SECONDS < deadline)) && [[ -n "$(server_pids "$dir")" ]]; do sleep 1; done
    mapfile -t pids < <(server_pids "$dir")
    ((${#pids[@]} > 0)) || return 0
    kill -9 "${pids[@]}" 2>/dev/null || true
    sleep 1
}

main() {
    set -euo pipefail
    local dir repo version force check service url keep timeout
    dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
    repo="curvecoder/Cadran" version="" force=false check=false
    service="cadran.service" url="" keep=3 timeout=90

    while (($# > 0)); do
        case "$1" in
            --dir) dir="$2"; shift 2 ;;
            --version) version="$2"; shift 2 ;;
            --force) force=true; shift ;;
            --check) check=true; shift ;;
            --service) service="$2"; shift 2 ;;
            --url) url="$2"; shift 2 ;;
            --repo) repo="$2"; shift 2 ;;
            --keep) keep="$2"; shift 2 ;;
            --timeout) timeout="$2"; shift 2 ;;
            -h|--help) sed -n '2,20p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; return 0 ;;
            *) die "Unknown option: $1 (see --help)" ;;
        esac
    done

    command -v curl >/dev/null || die "curl is required."
    assert_install_dir "$dir" || exit 1
    dir="$(cd "$dir" && pwd)"

    local installed api release_json tag target
    installed="$(installed_version "$dir")"
    api="https://api.github.com/repos/$repo/releases"
    if [[ -n "$version" ]]; then
        version="$(parse_version "$version")" || die "'$version' is not a Cadran version (expected X.Y.Z)."
        release_json="$(curl -fsSL -A "$USER_AGENT" "$api/tags/v$version")" || die "Release v$version not found in $repo."
    else
        release_json="$(curl -fsSL -A "$USER_AGENT" "$api/latest")" || die "Cannot read the latest release of $repo."
    fi
    tag="$(printf '%s' "$release_json" | tag_from_release_json)"
    target="$(parse_version "$tag")" || die "Unexpected release tag '$tag'."
    log "Installed version: ${installed:-unknown}. Release: $target."

    if ! update_required "$installed" "$target" "$force"; then
        log "Cadran is up to date."
        return 0
    fi
    if [[ "$check" == true ]]; then
        log "Version $target is available. Run this script without --check to install it."
        return 0
    fi
    [[ -w "$dir" ]] || die "No write access to $dir: run this script with sudo."

    local service_mode=false
    if command -v systemctl >/dev/null && systemctl cat "$service" >/dev/null 2>&1 &&
        [[ "$(systemctl show -p WorkingDirectory --value "$service")" == "$dir" ]]; then
        service_mode=true
        [[ -n "$url" ]] || url="$(url_from_exec_start "$(systemctl show -p ExecStart --value "$service")")"
    fi
    url="${url:-http://127.0.0.1:5000}"
    url="${url%/}"

    local archive_name base download owner snapshot
    archive_name="Cadran-$target-linux-x64.tar.gz"
    base="https://github.com/$repo/releases/download/v$target"
    download="$(mktemp -d)"
    # Expanded now: the EXIT trap runs after main has returned and its locals are gone.
    trap "rm -rf '$download'" EXIT
    log "Downloading $archive_name..."
    curl -fsSL -A "$USER_AGENT" -o "$download/$archive_name" "$base/$archive_name" || die "Download of $archive_name failed."
    curl -fsSL -A "$USER_AGENT" -o "$download/SHA256SUMS.txt" "$base/SHA256SUMS.txt" || die "Download of SHA256SUMS.txt failed."
    local expected
    expected="$(expected_sha256 "$(cat "$download/SHA256SUMS.txt")" "$archive_name")" || die "SHA256SUMS.txt has no line for $archive_name."
    verify_checksum "$download/$archive_name" "$expected" ||
        die "Checksum mismatch for $archive_name: the download is corrupt or was altered."
    log "Checksum verified."

    owner="$(stat -c '%U:%G' "$dir")"
    if [[ "$service_mode" == true ]]; then
        log "Stopping $service..."
        systemctl stop "$service"
    else
        stop_folder_process "$dir" "$url"
    fi

    if ! snapshot="$(snapshot_install "$dir" "$dir/$SNAPSHOT_FOLDER" "${installed:-unknown}")"; then
        restart_previous "$service_mode" "$service" "$dir" "$url"
        die "Cannot take a snapshot of $dir; the installation was not changed."
    fi
    log "Snapshot of the current installation: $snapshot"
    if ! { install_archive "$download/$archive_name" "$dir" "$target" && restore_owner "$owner" "$dir"; }; then
        warn "Installation of Cadran $target failed. Restoring the previous installation."
        roll_back "$snapshot" "$dir" "$owner"
        restart_previous "$service_mode" "$service" "$dir" "$url"
        die "Update to $target failed; the previous installation was restored from $snapshot."
    fi

    if [[ "$service_mode" != true ]]; then
        prune_snapshots "$dir/$SNAPSHOT_FOLDER" "$keep"
        log "Cadran $target is installed. Start it again with: cd $dir && ./Cadran --urls $url"
        return 0
    fi

    log "Starting $service..."
    systemctl start "$service"
    if ! wait_for_server "$url" "$timeout"; then
        warn "Cadran $target did not answer on $url within $timeout s. Restoring the previous installation."
        systemctl stop "$service"
        roll_back "$snapshot" "$dir" "$owner"
        restart_previous "$service_mode" "$service" "$dir" "$url"
        die "Update to $target failed; the previous installation was restored from $snapshot."
    fi
    prune_snapshots "$dir/$SNAPSHOT_FOLDER" "$keep"
    log "Cadran $target is installed and answers on $url."
}

# Sourcing (tests) only loads the functions. Bash reads a script as it runs: keeping the call and
# the exit on one line means nothing is read from this file after the archive has replaced it.
if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then main "$@"; exit $?; fi
