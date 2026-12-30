# Tasks

## 1. End-to-end tests

- [x] 1.1 Add `e2e/` with the Compose addition and a script that runs, restarts and tests again; verify it passes while the application is running, and that the application's data does not change
- [x] 1.2 Test the main flows, a refusal, a page refresh, a change from a second window and a database outage, comparing the page with the API each time; verify they pass and fail when the API returns wrong balances
- [x] 1.3 Test that data and page are unchanged after the containers are recreated; verify it fails when the volume is deleted instead

## 2. One command

- [x] 2.1 Add `./test.sh` with a summary and an optional suite name; verify it writes all reports, removes old ones, and exits with an error when one suite fails while the others finish

## 3. CI

- [ ] 3.1 Add the workflow with jobs for tests, contract check, and load and crash checks, keeping the reports; verify all jobs pass on the pull request

## 4. Documents

- [x] 4.1 Complete the README; verify every command by running it as written
- [x] 4.2 Add `REQUIREMENTS.md` with every BR, NFR and FR number, and a check that the files it names exist; verify the check fails for a wrong file name

## 5. Integration checks

- [x] 5.1 Follow the README from a fresh clone, from start to clean reset; verify each step works with nothing but Docker

## Workflow follow-up

- Open a pull request and wait for approval before merging with a merge commit.
- Archive the change after the merge.
- The author reviews the README's AI section, then gives the evaluators access to the repository.
