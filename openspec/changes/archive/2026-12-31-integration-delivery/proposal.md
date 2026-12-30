# Proposal

## Why

Backend and frontend are each tested on their own. What is missing is proof that they work together as the user will run them, one command that runs every test, and the documents the submission asks for.

## What Changes

- Add end-to-end browser tests against the real stack, including a full stop and start that must keep the data.
- Add `./test.sh`, which runs all API, browser and end-to-end tests in containers and writes TRX and JUnit reports to `test-results/`.
- Complete the README: startup, testing, a clean ledger for evaluation, design decisions, known limitations, and how AI was used and checked.
- Add `REQUIREMENTS.md`, which maps every numbered requirement to its code and its tests.

**Out of scope:** automatic checks on GitHub (planned at first, then dropped because the brief does not ask for them), new features, deployment, image publishing, and any change to the contract.

## Capabilities

### New Capabilities

- `project-verification`: how anyone with Docker can check that the whole project works, and find the evidence for each requirement.

### Modified Capabilities

None.

## Impact

- New files at the repository root and in `e2e/`. No application code changes unless a test finds a fault.
