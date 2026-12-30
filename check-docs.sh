#!/bin/sh
# Checks that every file linked from the documents exists, and that REQUIREMENTS.md covers every number of the brief.
set -eu
cd "$(dirname "$0")"
failed=0

for doc in README.md REQUIREMENTS.md; do
  for link in $(grep -oE '\]\([^)#]+' "$doc" | cut -c3- | grep -v '^http' | sort -u); do
    [ -e "$link" ] || { echo "$doc links to $link, which does not exist"; failed=1; }
  done
done

for id in BR-01 BR-02 BR-03 BR-04 BR-05 BR-06 BR-07 BR-08 BR-09 BR-10 NFR-01 NFR-02 NFR-03 NFR-04 FR-01 FR-02 FR-03 FR-04 FR-05; do
  grep -q "^| $id " REQUIREMENTS.md || { echo "REQUIREMENTS.md does not cover $id"; failed=1; }
done

[ "$failed" = 0 ] && echo "Documents are consistent."
exit "$failed"
