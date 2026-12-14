using System;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.ApprovalSeedingIntegrationTests
{
    /// <summary>
    /// EF6 LocalDB tests for TicketService.CreateTicket approval-row seeding
    /// and same-employee sequential ApproveTicket. Disposable catalog only.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            var blocked = ApprovalDb.GuardFailure() ?? ApprovalDb.ProbeLocalDb();
            if (blocked != null)
            {
                Console.WriteLine("BLOCKED " + blocked);
                return 2;
            }

            ApprovalDb.DropDatabase();
            try
            {
                ApprovalDb.CreateSchema();
                ApprovalDb.Seed();

                SrSameEmployeeCreatesTwoDistinctRows();
                SrFlagsDisabledStillCreatesTwoRows();
                CrFlagsDisabledCreatesOnlyItHeadRow();
                HiddenChangeRequestIsRejectedAndOmittedFromCreateList();
                MissingReportingManagerRollsBack();
                MissingActiveItHeadRollsBack();
                IrFlagsDisabledCreatesNoApprovalRows();
                SameEmployeeSequentialApprovalCompletesBothLevels();
                DetailSameEmployeeBothPendingShowsManagerApprove();
                DetailAfterManagerShowsItHeadApprove();
                DetailUnassignedEmployeeHasNoApprovalAction();
                DetailUnauthorizedEmployeeHasNoApprovalAction();
                DetailOtherCompanyDenied();

                if (_failures == 0)
                {
                    Console.WriteLine("All ITSM approval-seeding integration tests passed.");
                    return 0;
                }

                Console.WriteLine(_failures + " ITSM approval-seeding integration test(s) failed.");
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL setup threw " + ex.GetType().FullName + ": " + ex.Message);
                return 1;
            }
            finally
            {
                try
                {
                    ApprovalDb.DropDatabase();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("WARN drop database: " + ex.Message);
                }
            }
        }

        private static void SrSameEmployeeCreatesTwoDistinctRows()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR same-employee approver",
                "Reporting manager equals IT Head",
                1, 1, null, 1, 1);

            Expect(
                id > 0
                && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(id) == 2
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ItHead) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1,
                "SR ReportingManager=IT Head → two distinct Manager and ItHead pending rows");
        }

        private static void SrFlagsDisabledStillCreatesTwoRows()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR flags off",
                "Mandatory routing despite disabled flags",
                1, 1, null, 1, 1);

            Expect(
                id > 0
                && ApprovalDb.CountApprovalsForTicket(id) == 2
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ManagerDistinct) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1,
                "SR both flags disabled → two approval rows still persisted");
        }

        private static void CrFlagsDisabledCreatesOnlyItHeadRow()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeCr, false, false);
            ApprovalDb.SetRequestTypeVisibleOnCreate(ApprovalDb.RequestTypeCr, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeCr,
                "CR flags off",
                "Mandatory IT Head only",
                1, 1, null, 1, 1);

            Expect(
                id > 0
                && ApprovalDb.CountApprovalsForTicket(id) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ManagerDistinct) == 0,
                "CR both flags disabled → exactly one ItHead row");
        }

        private static void HiddenChangeRequestIsRejectedAndOmittedFromCreateList()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeVisibleOnCreate(ApprovalDb.RequestTypeCr, false);

            var types = new TicketMasterDataService().GetRequestTypes();
            var showsIr = false;
            var showsSr = false;
            var showsCr = false;
            foreach (var type in types)
            {
                if (type.Id == ApprovalDb.RequestTypeIr) showsIr = true;
                if (type.Id == ApprovalDb.RequestTypeSr) showsSr = true;
                if (type.Id == ApprovalDb.RequestTypeCr) showsCr = true;
            }

            var master = new TicketMasterDataService();
            var hiddenCr = master.ValidateMasterDataIds(1, 1, ApprovalDb.RequestTypeCr);
            var visibleIr = master.ValidateMasterDataIds(1, 1, ApprovalDb.RequestTypeIr);
            var ticketsBefore = ApprovalDb.CountTickets();
            Exception caught = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeCr,
                    "Hidden CR",
                    "Must not be created",
                    1, 1, null, 1, 1);
            }
            catch (InvalidOperationException ex)
            {
                caught = ex;
            }

            Expect(
                showsIr && showsSr && !showsCr
                && visibleIr.IsValid
                && !hiddenCr.IsValid
                && caught != null
                && ApprovalDb.CountTickets() == ticketsBefore,
                "CR hidden on create → omitted from the list, submit refused, no ticket written");
        }

        private static void MissingReportingManagerRollsBack()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetItHeadActive(true);

            var ticketsBefore = ApprovalDb.CountTickets();
            var approvalsBefore = ApprovalDb.CountApprovals();
            var auditsBefore = ApprovalDb.CountAudits();
            Exception caught = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.RequesterNoManager,
                    ApprovalDb.RequestTypeSr,
                    "SR missing RM",
                    "Must fail closed",
                    1, 1, null, 1, 1);
            }
            catch (Exception ex)
            {
                caught = ex;
            }

            Expect(
                caught is InvalidOperationException
                && caught.Message.IndexOf("ReportingManagerCode", StringComparison.Ordinal) >= 0
                && ApprovalDb.CountTickets() == ticketsBefore
                && ApprovalDb.CountApprovals() == approvalsBefore
                && ApprovalDb.CountAudits() == auditsBefore,
                "Missing Reporting Manager → rollback leaves no ticket, approval, or audit row");
        }

        private static void MissingActiveItHeadRollsBack()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(false);

            var ticketsBefore = ApprovalDb.CountTickets();
            var approvalsBefore = ApprovalDb.CountApprovals();
            var auditsBefore = ApprovalDb.CountAudits();
            Exception caught = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "SR missing IT Head",
                    "Must fail closed",
                    1, 1, null, 1, 1);
            }
            catch (Exception ex)
            {
                caught = ex;
            }

            Expect(
                caught is InvalidOperationException
                && caught.Message.IndexOf("IT Head", StringComparison.Ordinal) >= 0
                && ApprovalDb.CountTickets() == ticketsBefore
                && ApprovalDb.CountApprovals() == approvalsBefore
                && ApprovalDb.CountAudits() == auditsBefore,
                "Missing active IT Head → rollback leaves no ticket, approval, or audit row");
        }

        private static void IrFlagsDisabledCreatesNoApprovalRows()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeIr, false, false);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeIr,
                "IR flags off",
                "Flag-driven IR preserves no-approval create",
                1, 1, null, 1, 1);

            Expect(
                id > 0
                && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusNew
                && ApprovalDb.CountApprovalsForTicket(id) == 0,
                "IR both flags disabled → no approval rows; status New");
        }

        private static void SameEmployeeSequentialApprovalCompletesBothLevels()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR sequential same employee",
                "Approve Manager then ItHead as same ApproverCode",
                1, 1, null, 1, 1);

            var update = new TicketUpdateService();
            var first = update.ApproveTicket(id, ApprovalDb.ItHead, "Manager level", ApprovalDb.RowVersion(id));
            Expect(
                first.Success
                && ApprovalDb.ApprovalStatus(id, "Manager") == "Approved"
                && ApprovalDb.ApprovalStatus(id, "ItHead") == "Pending"
                && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval,
                "Same employee first ApproveTicket completes Manager only; ItHead still Pending");

            var second = update.ApproveTicket(id, ApprovalDb.ItHead, "ItHead level", ApprovalDb.RowVersion(id));
            Expect(
                second.Success
                && ApprovalDb.ApprovalStatus(id, "Manager") == "Approved"
                && ApprovalDb.ApprovalStatus(id, "ItHead") == "Approved"
                && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusInProgress,
                "Same employee second ApproveTicket completes ItHead; status leaves Pending Approval");
        }

        private static void DetailSameEmployeeBothPendingShowsManagerApprove()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "Detail both pending",
                "Manager-first visibility",
                1, 1, null, 1, 1);

            var dto = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.ItHead, false, ApprovalDb.Company);

            Expect(
                dto != null
                && dto.CanApprove
                && dto.CanReject
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ItHead) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1,
                "Detail: same employee both levels pending → Manager approval action visible");
        }

        private static void DetailAfterManagerShowsItHeadApprove()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "Detail after manager",
                "ItHead becomes actionable",
                1, 1, null, 1, 1);

            var update = new TicketUpdateService();
            var first = update.ApproveTicket(
                id, ApprovalDb.ItHead, "Manager done", ApprovalDb.RowVersion(id));
            var dto = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.ItHead, false, ApprovalDb.Company);

            Expect(
                first.Success
                && dto != null
                && dto.CanApprove
                && dto.CanReject
                && ApprovalDb.ApprovalStatus(id, "Manager") == "Approved"
                && ApprovalDb.ApprovalStatus(id, "ItHead") == "Pending",
                "Detail: Manager approved, ItHead pending → ItHead approval action visible");
        }

        private static void DetailUnassignedEmployeeHasNoApprovalAction()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "Detail unassigned actor",
                "No pending mapping",
                1, 1, null, 1, 1);

            // Unmapped employee lacks pending approval; without Ticket.View the
            // detail load is denied (null). With Ticket.View, actions stay off.
            var denied = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.UnassignedEmployee, false, ApprovalDb.Company);
            var viewed = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.UnassignedEmployee, true, ApprovalDb.Company);

            Expect(
                denied == null
                && viewed != null
                && !viewed.CanApprove
                && !viewed.CanReject,
                "Detail: unassigned employee → no approval action");
        }

        private static void DetailUnauthorizedEmployeeHasNoApprovalAction()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "Detail other approver",
                "Assignee may view but is not ApproverCode",
                1, 1, null, 1, 1);

            // MappedAgent is create-time assignee (can view) but is not ApproverCode.
            var asAssignee = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.MappedAgent, false, ApprovalDb.Company);
            // Distinct manager can approve; IT Head is a different ApproverCode here.
            var asItHeadWhileManagerPending = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.ItHead, false, ApprovalDb.Company);

            Expect(
                asAssignee != null
                && !asAssignee.CanApprove
                && !asAssignee.CanReject
                && asItHeadWhileManagerPending != null
                && !asItHeadWhileManagerPending.CanApprove
                && asItHeadWhileManagerPending.CanReject,
                "Detail: unauthorized assignee has no approve; IT Head blocked while Manager pending");
        }

        private static void DetailOtherCompanyDenied()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);

            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "Detail company isolation",
                "Other company cannot open",
                1, 1, null, 1, 1);

            var otherCompany = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.OtherCompanyEmployee, true, ApprovalDb.OtherCompany);
            var wrongAuthorizedCompany = new TicketDetailService().GetTicketDetail(
                id, ApprovalDb.ItHead, false, ApprovalDb.OtherCompany);

            Expect(
                otherCompany == null
                && wrongAuthorizedCompany == null,
                "Detail: other-company / wrong authorized company → denied (isolation unchanged)");
        }

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + message);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL " + message);
        }
    }
}
