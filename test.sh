#!/bin/sh
# Runs every test in containers and writes reports and logs to test-results/. Needs only Docker with Compose.
# Usage: ./test.sh [backend|frontend|e2e]...   (all of them by default, at the same time)
set -u
cd "$(dirname "$0")"
[ $# -gt 0 ] || set -- backend frontend e2e
for suite in "$@"; do
  case "$suite" in
    backend | frontend | e2e) ;;
    *) echo "Unknown suite: $suite. Use backend, frontend or e2e." >&2; exit 2 ;;
  esac
done

rm -rf test-results
mkdir -p test-results
echo "Running: $*. The first run downloads about 2 GB."

pids=""
for suite in "$@"; do
  "$suite/test.sh" >"test-results/$suite.log" 2>&1 &
  pids="$pids $!"
done
trap 'kill $pids 2>/dev/null' INT TERM

failed=0
for suite in "$@"; do
  pid=${pids# }
  pid=${pid%% *}
  pids=${pids# }
  pids=${pids#"$pid"}
  if wait "$pid"; then
    echo "PASSED  $suite"
  else
    failed=1
    echo "FAILED  $suite, full output:"
    cat "test-results/$suite.log"
  fi
  grep -E '^ +(Passed|Failed): +[0-9]|^ +[0-9]+ (passed|failed)' "test-results/$suite.log"
done
echo "Reports: test-results/*.trx and test-results/*.xml"
exit "$failed"
