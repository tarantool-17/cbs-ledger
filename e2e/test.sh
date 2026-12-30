#!/bin/sh
# Tests the real stack in a browser, during a database outage and after recreating the containers.
# Uses its own containers and data, and writes test-results/e2e-*.xml.
set -eu
cd "$(dirname "$0")/.."
mkdir -p test-results
rm -f test-results/e2e-*.xml

compose() { docker compose -p cbs-ledger-e2e -f compose.yaml -f e2e/compose.e2e.yaml --profile test "$@"; }
trap 'compose down -v >/dev/null 2>&1' EXIT

start() {
  compose up -d web
  # Waits for the web app, the API and the database together.
  compose exec -T web node -e '
    (async () => {
      for (let i = 0; i < 120; i++) {
        if (await fetch("http://localhost:3000/api/ledger").then((r) => r.ok, () => false)) return;
        await new Promise((resolve) => setTimeout(resolve, 250));
      }
      throw new Error("The stack did not start within 30 seconds.");
    })()'
}

state() {
  compose exec -T web node -e '
    const get = (path) => fetch("http://api:8080" + path).then((r) => r.json());
    Promise.all([get("/api/ledger"), get("/api/suspenses")])
      .then(([ledger, transactions]) => console.log(JSON.stringify({ ledger, transactions })))'
}

# --no-deps, because otherwise this would start a database that was stopped on purpose.
run() { SUITE="$1" compose run --rm --no-deps browser; }

compose build
compose down -v >/dev/null 2>&1
start
run flows

compose stop db
run outage
compose start db
start

EXPECTED_STATE=$(state)
export EXPECTED_STATE
compose down
start
run restart
