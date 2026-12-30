# Design

## Context

`backend/test.sh`, `frontend/test.sh` and `backend/check.sh` already run in their own Compose projects. The frontend tests use a simulated API, and nothing tests the browser against the real API automatically. `compose.yaml` publishes ports 3000 and 8080, which are taken while the application runs.

## Goals / Non-Goals

**Goals:**
- An evaluator needs one command to start the application and one to test it.
- Documents short enough to be read.

**Non-Goals:**
- Repeating in the browser what the API tests already cover. The end-to-end tests check the connections between the parts.

## Decisions

**End-to-end tests use the real `compose.yaml`.** A small addition in `e2e/` removes the published ports and adds the browser container, under a separate project name. The tests therefore cover the configuration that is delivered, and can run while the application is in use.

**The browser shares the web container's network.** It then opens `http://localhost:3000`, exactly as a user does. Chromium also refuses plain HTTP for the host name `web`.

**Reuse the frontend's test image.** It already contains Playwright and the browser, so nothing more is downloaded.

**The restart is part of the test script.** The script runs the flows, removes and recreates the containers, then runs a second set of tests against the remaining data. This gives two JUnit files.

**Suites run at the same time.** Each has its own project and database. Their output goes to a log file per suite, and the command prints a summary and the full log of any suite that failed.

**Load and crash checks stay separate.** They measure time, so they should not compete with the tests. The README describes them, and CI runs them in their own job with a target of 1,000 ms, because shared CI machines are slow and uneven. The 200 ms target remains the local default.

**CI calls the same scripts as people do**, so a failure can be reproduced locally. The workflow has read-only access to the repository.

**`REQUIREMENTS.md` is separate from the README**, so that both stay short. The brief itself is not in the repository, so each row restates the requirement in a few words.

**The README says how AI was used.** The brief assesses this. The text states only what the repository can show, and the author reviews it before submission.

## Risks / Trade-offs

- [The first test run downloads about 2 GB] → The README says so.
- [Three suites at once need memory] → They run together in about 4 GB. `./test.sh backend` runs a single suite.
- [Mapping files go out of date] → A check in CI fails if a file named in `REQUIREMENTS.md` does not exist.
