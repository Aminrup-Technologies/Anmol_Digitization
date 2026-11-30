-- ========================================================================
-- ITSM: ensure lifecycle statuses required by Phase 1 workflows
-- When: 2026-11-30
-- What: Inserts On Hold, Cancelled, and Rejected when missing.
-- Why: Empty-only EF seed left environments that already had New /
--      Pending Approval / In Progress / Resolved / Closed without the
--      later terminal and hold rows. Approval requires Rejected (or
--      Cancelled fallback). Does not update existing IsActive/IsTerminal.
-- Usage: Run only with named-environment authorization. Not executed by
--        application code or this workstream.
-- ========================================================================

SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM itsm.MST_TicketStatus WHERE Name = N'On Hold')
BEGIN
    INSERT INTO itsm.MST_TicketStatus (Name, IsTerminal, IsActive)
    VALUES (N'On Hold', 0, 1);
END;

IF NOT EXISTS (SELECT 1 FROM itsm.MST_TicketStatus WHERE Name = N'Cancelled')
BEGIN
    INSERT INTO itsm.MST_TicketStatus (Name, IsTerminal, IsActive)
    VALUES (N'Cancelled', 1, 1);
END;

IF NOT EXISTS (SELECT 1 FROM itsm.MST_TicketStatus WHERE Name = N'Rejected')
BEGIN
    INSERT INTO itsm.MST_TicketStatus (Name, IsTerminal, IsActive)
    VALUES (N'Rejected', 1, 1);
END;

SELECT Id, Name, IsActive, IsTerminal
FROM itsm.MST_TicketStatus
ORDER BY Id;
