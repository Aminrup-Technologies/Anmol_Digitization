# Deployment order and dependencies — NOT APPROVED FOR EXECUTION

```
01 PREFLIGHT
    │
    ├─► 02 R6 SupportGroups ─────────────────────────────┐
    │         │                                          │
    │         └─► 05 PhaseE (requires R6 objects) ───────┤
    ├─► 03 R8 ResolutionAttachment ──────────────────────┤
    ├─► 04 R7 SLA + SortOrder ───────────────────────────┤
    │                                                    ▼
    │                                         06 MigrationHistory
    │                                                    │
    ├─► 07 Roles (usp_CreateRole) ───────────────────────┤
    │         │                                          │
    │         ├─► 08 Permissions ─► 09 Grants ───────────┤
    │         └─► 10 Agent inventory (no grants) ────────┤
    │                                                    ▼
    └─► Owner seeds 21–27 (separate approval) ─► 90 POSTFLIGHT
```

## Why this order

| Dependency | Reason |
|---|---|
| R6 before Phase E | Phase E alters SupportGroup* / SupportMapping; asserts R6 objects |
| R8 before app that writes AttachmentPurpose | Column must exist; independent of R6/R7 |
| R7 before ticket create | `SlaClockService.BindClocksForNewTicket` requires SLA tables |
| History after schema | Insert only when objects exist; avoids partial history |
| Roles before grants | Grants fail-closed if RoleKey/PermissionKey missing |
| Seeds after schema | Seed FKs target R6/R7/Phase E objects |
| Full app cut-over only after R6+R7+R8+PhaseE | Gate 1 build needs all four |

## Stage discipline

1. Set `@ConfirmApply = 1` on **one** script only.  
2. Execute.  
3. Confirm post-check PASS / expected counts.  
4. Reset confirmation; proceed to next stage.  
5. Any unexpected count → stop; prefer restore from backup.
