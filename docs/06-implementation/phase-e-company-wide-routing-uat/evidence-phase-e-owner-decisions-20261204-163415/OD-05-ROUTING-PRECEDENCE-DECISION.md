# OD-05 — Agent vs Group Precedence Decision

| Field | Value |
| --- | --- |
| Status | **OPEN** — awaiting owner |
| Constraint | Do **not** change mappings in this pack |

## Dual-mapping limitation (existing config)

Active Company 1094 maps (quoted assessment / E2E):

| Category | Has agent map | Has group map |
| --- | --- | --- |
| Network | Yes | No |
| Server | No | Yes |
| Punch | Yes | No |
| Storage | Yes | No |
| Software | No | No |
| Non-SAP Apps | No | No |

**No taxonomy leaf** has both an eligible agent mapping and a group mapping. Therefore a live UI proof that “agent wins over group on the same leaf” is **not performable** without a temporary authorized dual map (or acceptance of non-UI evidence).

## Code/rules posture (for Option B)

Application design implements agent-before-group in `SupportGroupRules` / dispatch (assessment-cited). Unit/rules tests may exist; owner may accept that as Phase E standard **without** a dual-leaf UI test.

## Owner choice (select one)

| Option | Exact action | Evidence required after |
| --- | --- | --- |
| **A — UI dual-leaf** | Authorize temporary dual mapping on a named UAT-only leaf (prefer non-Production category); name Category/Sub/Item Ids; authorize create test; mandate rollback to single map | Ticket created; Assignee = agent; SupportGroupId null; screenshots + DB; rollback verified |
| **B — Rules acceptance** | Formally accept code/unit/`SupportGroupRules` evidence as sufficient for Phase E precedence; no mapping change | Written acceptance + citation of rules/unit evidence pack or file paths |

| Field | Owner entry |
| --- | --- |
| Selected option | ☐ A ☐ B |
| If A: leaf identifiers | CategoryId ____ Sub ____ Item ____ |
| If A: change ticket + rollback owner | ________ |
| If B: evidence citation accepted | ________ |
| Approver / date | ________ |

## Safe constraints for Option A

- Temporary only; rollback before other routing tests that rely on single-map semantics.
- Do not invent maps outside owner-named leaf.
- Do not leave dual map active after the test window.

## Closure impact

Conditional Phase E routing-matrix row. Until A or B is recorded, precedence UI remains **OPEN** / **DEFERRED**.
