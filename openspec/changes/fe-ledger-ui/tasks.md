# Tasks

## 1. Foundations

- [ ] 1.1 Generate and commit `lib/api-types.ts` from the contract; verify the type check passes and that a changed contract is detected
- [ ] 1.2 Add `frontend/test.sh` with Playwright in containers, a simulated API and JUnit output, and document it in `frontend/README.md`; verify it runs from a clean state, writes the report, and fails when a test fails
- [ ] 1.3 Add euro parsing and formatting; verify tests cover every accepted and refused amount in the spec, and convert every amount from €0.01 to €1,000.00 correctly

## 2. Showing the ledger

- [ ] 2.1 Show balances and the transaction table, with loading, empty and failed states; verify tests cover each state and that missing values are never shown as zero
- [ ] 2.2 Reload when the window becomes active and ignore outdated answers; verify tests cover both

## 3. Operations

- [ ] 3.1 Add the creation form with field messages; verify tests cover success, replay, invalid input and Enter to submit
- [ ] 3.2 Add Commit and Unwind; verify tests cover both, that final rows have no buttons, and that a double click sends one request
- [ ] 3.3 Add a message for every error code and for unknown outcomes; verify tests cover each code, a 503, a plain 500 and a broken connection

## 4. Appearance

- [ ] 4.1 Add SpotlightCard with its licence for the balances, and style the page for desktop, phone, light and dark; verify with screenshots of each

## 5. Integration checks

- [ ] 5.1 Run the full frontend test suite; verify it passes
- [ ] 5.2 Start the Compose stack and go through create, commit, unwind, a rejection and a page refresh in a real browser on port 3000; verify the page matches the API each time

## Workflow follow-up

- Open a pull request and wait for approval before merging with a merge commit.
- Archive the change after the merge.
