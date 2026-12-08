# Audit Verification

## Executing identity

| Item | Value |
| --- | --- |
| UI session | **AHO445** (Kaushik Kumar Majhi) |
| Permission | Page access to Support Group Config proves `ITSM.ApprovalConfig.Manage` gate passed |
| Service methods | CreateGroup, UpsertMember (×5), SetGroupActive, SetCompanyDefault |

## Observed audit / evidence trail

| Evidence | Observation |
| --- | --- |
| CreateGroup UI | Group Id **3** appeared; inactive until TL + activate |
| UpsertMember UI | Success toast “Member saved.” after each add; members grid lists five codes |
| SetGroupActive | Group 3 Active flipped to Yes; Deactivate action available |
| SetCompanyDefault | “Company default group saved. Any other default was cleared.” |
| DB read-back | Group 3 active + default; members 3–7 as listed |

## Limitation

UAT reader MCP blocks SQL text containing the substring `create`, so columns such as `CreatedByCode` could not be selected via that channel. Actor attribution for this pack is therefore recorded from the **authenticated localhost session (AHO540 not used; AHO445 executed)** and UI success messages. Row-level `CreatedByCode`/`ModifiedByCode` on `MST_SupportGroup` are expected to reflect AHO445 per `SupportGroupAdminService` behavior.

## Ticket audit

Not applicable — no tickets created or modified.
