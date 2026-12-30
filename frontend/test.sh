#!/bin/sh
# Runs the browser tests in containers and writes test-results/frontend.xml.
# Also fails when lib/api-types.ts no longer matches the contract.
set -eu
cd "$(dirname "$0")"
mkdir -p ../test-results
rm -f ../test-results/frontend.xml

compose() { docker compose -f compose.test.yaml "$@"; }
trap 'compose down -v >/dev/null 2>&1' EXIT

compose build tests
compose run --rm tests
