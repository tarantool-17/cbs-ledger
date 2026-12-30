#!/bin/sh
# Load and crash checks against a separate, throwaway stack. Takes about a minute.
# Usage: ./check.sh [load|crash]   (both by default; TARGET_MS=200 sets the load target)
set -eu
cd "$(dirname "$0")/.."

compose() { docker compose -p cbs-ledger-check -f compose.yaml -f backend/checks/compose.check.yaml "$@"; }
clean() {
  docker rm -f cbs-ledger-check-crash >/dev/null 2>&1 || true
  compose --profile check down -v >/dev/null 2>&1
}
trap clean EXIT

start() {
  clean
  compose up -d --quiet-pull api 2>/dev/null
}

load() {
  start
  compose run --rm client load
}

crash() {
  start
  compose run -d --name cbs-ledger-check-crash client crash >/dev/null
  for round in 1 2 3; do
    for service in api db; do
      sleep 3
      compose kill "$service" >/dev/null 2>&1 # SIGKILL: no clean shutdown
      echo "Crash: killed $service (round $round)"
      sleep 1
      compose start "$service" >/dev/null 2>&1
    done
  done
  sleep 3
  docker kill -s HUP cbs-ledger-check-crash >/dev/null
  status=$(docker wait cbs-ledger-check-crash)
  docker logs cbs-ledger-check-crash
  return "$status"
}

compose build api
case "${1:-all}" in
  load) load ;;
  crash) crash ;;
  all) load; crash ;;
  *) echo "Usage: $0 [load|crash]" >&2; exit 2 ;;
esac
