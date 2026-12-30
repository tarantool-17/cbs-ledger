#!/bin/sh
# Runs the API tests in containers and writes test-results/backend.trx.
# Extra arguments go to "dotnet test", for example: ./test.sh --filter ConcurrencyTests
set -eu
cd "$(dirname "$0")"
mkdir -p ../test-results
rm -f ../test-results/backend.trx

compose() { docker compose -f compose.test.yaml "$@"; }
trap 'compose down -v >/dev/null 2>&1' EXIT

compose build --quiet tests
compose run --rm tests "$@"
