# Test Infrastructure

**Engine**: Godot 4.7.2
**Test Framework**: GdUnit4
**CI**: `.github/workflows/tests.yml`
**Setup date**: 2026-12-06

## Directory Layout

```
tests/
  unit/           # Isolated unit tests (formulas, state machines, logic)
  integration/    # Cross-system and save/load tests
  smoke/          # Critical path test list for /smoke-check gate
```

```
production/qa/
  evidence/       # Screenshot logs and manual test sign-off records
```

> **Manual evidence lives under `production/qa/evidence/`, not `tests/`** — that
> is where every consumer reads it.

## Installing GdUnit4

GdUnit4 is not installed yet. Until it is, the test command below and CI fail.

1. Open Godot → Asset Store (AssetLib before Godot 4.7) → search "GdUnit4" → install it
2. Enable the plugin: Project → Project Settings → Plugins → GdUnit4 ✓
3. Restart the editor
4. Verify: `res://addons/gdUnit4/bin/GdUnitCmdTool.gd` exists (capital U)
5. Commit `addons/gdUnit4/` — CI runs the committed copy (`version: installed`)

## Running Tests

From the project root (the full editor path is in `project.yaml` → `commands.test`;
`godot` below stands for `E:/Steam/steamapps/common/Godot Engine/godot.windows.opt.tools.64.exe`):

```bash
godot --headless --path . --import
godot --headless -s -d --remote-debug tcp://127.0.0.1:0 res://addons/gdUnit4/bin/GdUnitCmdTool.gd -a res://tests --ignoreHeadlessMode
```

Run the import first: a fresh clone has no `.godot/` class cache, and without it
the runner does not load (exit 1, no test ran).

| Exit | Meaning |
|------|---------|
| 0 | Every test passed |
| 100 | A test failed |
| 101 | All passed, but a test leaked nodes — a warning, not a failure |
| 103 / 104 | gdUnit4 could not run (headless refused / Godot older than 4.3) |
| 105 | A test script does not parse |

- Two `ERROR:` lines about the remote port `127.0.0.1:0` are expected on every run.
- `No test cases found` with exit 0 is **not a pass** — nothing ran.

## Test Naming

Names follow the engine's language (`.claude/rules/test-standards.md`):
- **Godot**: file `[system]_[feature]_test.gd`, function `test_[scenario]_[expected]`
  — `combat_damage_test.gd` → `test_base_attack_returns_expected_damage()`

## Story Type → Test Evidence

| Story Type | Required Evidence | Location |
|---|---|---|
| Logic | Automated unit test — must pass | `tests/unit/[system]/` |
| Integration | Integration test OR playtest doc | `tests/integration/[system]/` |
| Visual/Feel | Screenshot + lead sign-off | `production/qa/evidence/` |
| UI | Retained screenshot of each screen touched | `production/qa/evidence/` |
| Config/Data | Smoke check pass | `production/qa/smoke-*.md` |

## CI

Tests run automatically on every push to `main` and on every pull request.
A failed test suite blocks merging. If you protect `main`, require the
`Run GdUnit4 Tests` job check, not `test-results` (that check run reports
success even when a test fails).
