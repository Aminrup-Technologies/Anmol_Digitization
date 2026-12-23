using System;
using System.Collections.Generic;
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

                SrReportingManagerIsItHeadCreatesOneManagerRow();
                SrFlagsFollowApprovalConfig();
                CrFlagsFollowApprovalConfig();
                HiddenChangeRequestIsRejectedAndOmittedFromCreateList();
                CompanyItTeamMemberCanCreateHiddenChangeRequest();
                ItHeadChangeRequestNeedsValidReportingManager();
                MappedParentHidesUnmappedRequestTypeAndRejectsItsCategory();
                AdminParentSplitSaveHidesUnmappedRequestType();
                SharedParentKeepsDifferentItems();
                MissingReportingManagerServiceRequestSeedsItHeadOnly();
                IrManagerFlagMissingReportingManagerRollsBack();
                MissingActiveItHeadRollsBack();
                InvalidReportingManagerServiceRequestSeedsItHeadOnly();
                IrFlagsDisabledCreatesNoApprovalRows();
                ManagerThenItHeadApprovalCompletesTicket();
                SameEmployeeSingleApprovalCompletesTicket();
                DetailManagerIsItHeadShowsApprove();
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

        private static void SrReportingManagerIsItHeadCreatesOneManagerRow()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "SR same-employee approver",
                    "Reporting manager equals IT Head",
                    1, 1, null, 1, 1);

                Expect(
                    id > 0
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval
                    && ApprovalDb.CountApprovalsForTicket(id) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ItHead) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 0,
                    "SR ReportingManager=IT Head → one Manager row; duplicate ItHead row skipped");
            }
            finally
            {
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void SrFlagsFollowApprovalConfig()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            var enabled = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR flags on",
                "Manager then IT Head",
                1, 1, null, 1, 1);

            Expect(
                enabled > 0
                && ApprovalDb.TicketStatusId(enabled) == ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(enabled) == 2
                && ApprovalDb.CountApprovalsForTicket(enabled, "Manager", ApprovalDb.ManagerDistinct) == 1
                && ApprovalDb.CountApprovalsForTicket(enabled, "ItHead", ApprovalDb.ItHead) == 1,
                "SR both flags enabled → Manager and ItHead rows");

            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            var disabled = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR flags off",
                "Approval Config switches drive seeding",
                1, 1, null, 1, 1);

            Expect(
                disabled > 0
                && ApprovalDb.TicketStatusId(disabled) != ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(disabled) == 0,
                "SR both flags disabled → no approval rows; not Pending Approval");
        }

        private static void CrFlagsFollowApprovalConfig()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeCr, false, true);
            ApprovalDb.SetRequestTypeVisibleOnCreate(ApprovalDb.RequestTypeCr, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);
            ApprovalDb.AddCompanyItTeamMember(ApprovalDb.Company, ApprovalDb.Requester, true);

            var itHeadOnly = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeCr,
                "CR IT Head flag on",
                "IT Head only",
                1, 1, null, 1, 1);

            Expect(
                itHeadOnly > 0
                && ApprovalDb.TicketStatusId(itHeadOnly) == ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(itHeadOnly) == 1
                && ApprovalDb.CountApprovalsForTicket(itHeadOnly, "ItHead", ApprovalDb.ItHead) == 1
                && ApprovalDb.CountApprovalsForTicket(itHeadOnly, "Manager", ApprovalDb.ManagerDistinct) == 0,
                "CR Manager off, IT Head on → exactly one ItHead row");

            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeCr, false, false);
            var none = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeCr,
                "CR flags off",
                "Approval Config switches drive seeding",
                1, 1, null, 1, 1);

            Expect(
                none > 0
                && ApprovalDb.TicketStatusId(none) != ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(none) == 0,
                "CR both flags disabled → no approval rows; not Pending Approval");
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

        private static void CompanyItTeamMemberCanCreateHiddenChangeRequest()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeVisibleOnCreate(ApprovalDb.RequestTypeCr, false);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);
            ApprovalDb.AddCompanyItTeamMember(ApprovalDb.Company, ApprovalDb.Requester, true);
            ApprovalDb.AddCompanyItTeamMember(ApprovalDb.Company, ApprovalDb.ItHead, true);
            ApprovalDb.AddCompanyItTeamMember(ApprovalDb.Company, ApprovalDb.OtherCompanyEmployee, true);
            ApprovalDb.AddCompanyItTeamMember(ApprovalDb.Company, ApprovalDb.UnassignedEmployee, false);

            var memberTypes = new TicketMasterDataService().GetRequestTypes(ApprovalDb.Requester);
            var anonymousTypes = new TicketMasterDataService().GetRequestTypes();
            var memberSeesCr = false;
            var anonymousSeesCr = false;
            foreach (var type in memberTypes)
            {
                if (type.Id == ApprovalDb.RequestTypeCr) memberSeesCr = true;
            }

            foreach (var type in anonymousTypes)
            {
                if (type.Id == ApprovalDb.RequestTypeCr) anonymousSeesCr = true;
            }

            var allowed = new TicketMasterDataService().ValidateMasterDataIds(
                1, 1, ApprovalDb.RequestTypeCr, ApprovalDb.Requester);
            var refused = new TicketMasterDataService().ValidateMasterDataIds(
                1, 1, ApprovalDb.RequestTypeCr, ApprovalDb.UnassignedEmployee);

            var created = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeCr,
                "CR member",
                "Hidden flag, active membership",
                1, 1, null, 1, 1);

            var ticketsAfterMember = ApprovalDb.CountTickets();
            Exception outsider = null;
            Exception inactive = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.OtherCompanyEmployee,
                    ApprovalDb.RequestTypeCr,
                    "CR other company",
                    "Membership company does not match the employee",
                    1, 1, null, 1, 1);
            }
            catch (InvalidOperationException ex)
            {
                outsider = ex;
            }

            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.UnassignedEmployee,
                    ApprovalDb.RequestTypeCr,
                    "CR inactive member",
                    "Inactive membership does not grant CR",
                    1, 1, null, 1, 1);
            }
            catch (InvalidOperationException ex)
            {
                inactive = ex;
            }

            Expect(
                memberSeesCr
                && !anonymousSeesCr
                && allowed.IsValid
                && !refused.IsValid
                && created > 0
                && outsider != null
                && outsider.Message == CompanyItTeamRules.CrNotEligibleMessage
                && inactive != null
                && inactive.Message == CompanyItTeamRules.CrNotEligibleMessage
                && ApprovalDb.CountTickets() == ticketsAfterMember,
                "Active company IT team member can create a hidden CR; other company and inactive member cannot");
        }

        private static void ItHeadChangeRequestNeedsValidReportingManager()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeCr, false, true);
            ApprovalDb.SetRequestTypeVisibleOnCreate(ApprovalDb.RequestTypeCr, false);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.ItHead, null);
                var itHeadSeesCr = false;
                foreach (var type in new TicketMasterDataService().GetRequestTypes(ApprovalDb.ItHead))
                {
                    if (type.Id == ApprovalDb.RequestTypeCr) itHeadSeesCr = true;
                }

                var ticketsBefore = ApprovalDb.CountTickets();
                var approvalsBefore = ApprovalDb.CountApprovals();
                var missing = CreateItHeadChangeRequestError("CR IT Head, no manager");
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.ItHead, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetEmployeeStatus(ApprovalDb.ManagerDistinct, "Inactive");
                var inactive = CreateItHeadChangeRequestError("CR IT Head, inactive manager");
                ApprovalDb.SetEmployeeStatus(ApprovalDb.ManagerDistinct, "Active");

                Expect(
                    itHeadSeesCr
                    && missing != null
                    && missing.Message == ApprovalSeedingRules.GlobalItHeadCrRequiresManagerMessage
                    && inactive != null
                    && inactive.Message == ApprovalSeedingRules.GlobalItHeadCrRequiresManagerMessage
                    && ApprovalDb.CountTickets() == ticketsBefore
                    && ApprovalDb.CountApprovals() == approvalsBefore,
                    "IT Head without membership sees CR; missing or inactive manager → rollback");

                var id = new TicketService().CreateTicket(
                    ApprovalDb.ItHead,
                    ApprovalDb.RequestTypeCr,
                    "CR IT Head, valid manager",
                    "Reporting manager approves instead of the IT Head",
                    1, 1, null, 1, 1);

                Expect(
                    id > 0
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval
                    && ApprovalDb.CountApprovalsForTicket(id) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ManagerDistinct) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 0,
                    "IT Head CR with a valid manager → one Manager row, no ItHead row");
            }
            finally
            {
                ApprovalDb.SetEmployeeStatus(ApprovalDb.ManagerDistinct, "Active");
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.ItHead, null);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeCr, false, false);
            }
        }

        private static Exception CreateItHeadChangeRequestError(string title)
        {
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.ItHead,
                    ApprovalDb.RequestTypeCr,
                    title,
                    "Must fail closed",
                    1, 1, null, 1, 1);
            }
            catch (InvalidOperationException ex)
            {
                return ex;
            }

            return null;
        }

        private static void MappedParentHidesUnmappedRequestTypeAndRejectsItsCategory()
        {
            ApprovalDb.ResetData();
            ApprovalDb.AddUnmappedCategory();
            ApprovalDb.AddParentAvailability(ApprovalDb.RequestTypeSr, 1);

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
            var hiddenIr = master.ValidateMasterDataIds(1, 1, ApprovalDb.RequestTypeIr);
            var visibleSr = master.ValidateMasterDataIds(1, 1, ApprovalDb.RequestTypeSr);
            var wrongParent = master.ValidateHierarchy(2, 2, null, ApprovalDb.RequestTypeSr);
            var rightParent = master.ValidateHierarchy(1, 1, null, ApprovalDb.RequestTypeSr);
            var ticketsBefore = ApprovalDb.CountTickets();
            Exception rejectedCategory = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "SR wrong parent",
                    "Must not be created",
                    2, 2, null, 1, 1);
            }
            catch (InvalidOperationException ex)
            {
                rejectedCategory = ex;
            }

            var created = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                "SR mapped parent",
                "Allowed parent",
                1, 1, null, 1, 1);

            Expect(
                showsSr && !showsIr && !showsCr
                && !hiddenIr.IsValid
                && visibleSr.IsValid
                && !wrongParent.IsValid
                && rightParent.IsValid
                && rejectedCategory != null
                && rejectedCategory.Message == TaxonomyAvailabilityRules.InvalidRequestTypeTaxonomyMessage
                && ApprovalDb.CountTickets() == ticketsBefore + 1
                && created > 0,
                "SR parent mapping → IR hidden, other parent refused, mapped parent created");
        }

        private static void AdminParentSplitSaveHidesUnmappedRequestType()
        {
            ApprovalDb.ResetData();
            var service = new TaxonomyAvailabilityAdminService();
            var saved = service.SaveParentAvailability(new List<TaxonomyParentAssignment>
            {
                Assignment(ApprovalDb.RequestTypeSr, 1, true),
                Assignment(ApprovalDb.RequestTypeIr, 1, false),
                Assignment(ApprovalDb.RequestTypeCr, 1, false)
            }, ApprovalDb.Requester);

            var showsIr = false;
            var showsSr = false;
            var showsCr = false;
            foreach (var type in new TicketMasterDataService().GetRequestTypes())
            {
                if (type.Id == ApprovalDb.RequestTypeIr) showsIr = true;
                if (type.Id == ApprovalDb.RequestTypeSr) showsSr = true;
                if (type.Id == ApprovalDb.RequestTypeCr) showsCr = true;
            }

            var matrix = service.GetMatrix();
            var srOn = CellAvailable(matrix, ApprovalDb.RequestTypeSr, 1);
            var irOff = !CellAvailable(matrix, ApprovalDb.RequestTypeIr, 1);
            var listsHiddenCr = false;
            foreach (var row in matrix.RequestTypes)
            {
                if (row.RequestTypeId == ApprovalDb.RequestTypeCr && !row.IsVisibleOnCreate)
                {
                    listsHiddenCr = true;
                }
            }

            var cleared = service.SaveParentAvailability(new List<TaxonomyParentAssignment>
            {
                Assignment(ApprovalDb.RequestTypeSr, 1, false),
                Assignment(ApprovalDb.RequestTypeIr, 1, false),
                Assignment(ApprovalDb.RequestTypeCr, 1, false)
            }, ApprovalDb.Requester);
            var activeParents = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1");
            var showsIrAfter = false;
            var showsSrAfter = false;
            foreach (var type in new TicketMasterDataService().GetRequestTypes())
            {
                if (type.Id == ApprovalDb.RequestTypeIr) showsIrAfter = true;
                if (type.Id == ApprovalDb.RequestTypeSr) showsSrAfter = true;
            }

            var restored = service.SaveParentAvailability(new List<TaxonomyParentAssignment>
            {
                Assignment(ApprovalDb.RequestTypeSr, 1, true)
            }, ApprovalDb.Requester);
            var activeParentRows = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1");
            var storedParentRows = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND SubCategoryId IS NULL AND ItemId IS NULL");

            ApprovalDb.Exec(
                "INSERT itsm.MST_RequestTypeTaxonomyAvailability "
                + "(RequestTypeId, CategoryId, SubCategoryId, IsActive, CreatedOn) "
                + "VALUES (" + ApprovalDb.RequestTypeSr + ", 1, 1, 1, GETDATE())");
            var parentCleared = service.SaveParentAvailability(new List<TaxonomyParentAssignment>
            {
                Assignment(ApprovalDb.RequestTypeSr, 1, false)
            }, ApprovalDb.Requester);
            var specificStillActive = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND SubCategoryId = 1 AND IsActive = 1");
            var parentsAfterSpecific = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1");
            var refused = service.SaveParentAvailability(new List<TaxonomyParentAssignment>
            {
                Assignment(ApprovalDb.RequestTypeSr, 99, true)
            }, ApprovalDb.Requester);
            var activeParentRowsAfterRefuse = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1");

            Expect(
                saved.Succeeded
                && showsSr && !showsIr && !showsCr
                && srOn && irOff && listsHiddenCr
                && cleared.Succeeded
                && activeParents == 0
                && showsIrAfter && showsSrAfter
                && restored.Succeeded
                && activeParentRows == 1
                && storedParentRows == 1
                && parentCleared.Succeeded
                && specificStillActive == 1
                && parentsAfterSpecific == 0
                && !refused.Succeeded
                && activeParentRowsAfterRefuse == 0,
                "Admin parent split → SR only, category row kept, clear restores the shared list, unknown parent refused");
        }

        private static void SharedParentKeepsDifferentItems()
        {
            ApprovalDb.ResetData();
            ApprovalDb.Exec(
                "SET IDENTITY_INSERT itsm.MST_Item ON; "
                + "INSERT itsm.MST_Item (Id, SubCategoryId, Name, SortOrder, IsActive) VALUES "
                + "(1, 1, N'Scroll', 1, 1), (2, 1, N'Click', 2, 1); "
                + "SET IDENTITY_INSERT itsm.MST_Item OFF;");

            var service = new TaxonomyAvailabilityAdminService();
            var saved = service.SaveCatalog(new List<TaxonomyParentSelection>
            {
                ParentSelection(ApprovalDb.RequestTypeSr, 1, true, Leaf(1, 1, true), Leaf(1, 2, false)),
                ParentSelection(ApprovalDb.RequestTypeIr, 1, true, Leaf(1, 1, false), Leaf(1, 2, true))
            }, ApprovalDb.Requester);

            var master = new TicketMasterDataService();
            var srScroll = master.ValidateHierarchy(1, 1, 1, ApprovalDb.RequestTypeSr);
            var srClick = master.ValidateHierarchy(1, 1, 2, ApprovalDb.RequestTypeSr);
            var irClick = master.ValidateHierarchy(1, 1, 2, ApprovalDb.RequestTypeIr);
            var irScroll = master.ValidateHierarchy(1, 1, 1, ApprovalDb.RequestTypeIr);
            var srOptional = master.ValidateHierarchy(1, 1, null, ApprovalDb.RequestTypeSr);
            var catalog = master.GetEnforcedParentCategoriesByRequestType();

            var opened = service.SaveCatalog(new List<TaxonomyParentSelection>
            {
                ParentSelection(ApprovalDb.RequestTypeSr, 1, true, Leaf(1, 1, true), Leaf(1, 2, true))
            }, ApprovalDb.Requester);
            var parentRows = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND SubCategoryId IS NULL AND ItemId IS NULL AND IsActive = 1");
            var itemRows = ApprovalDb.Scalar(
                "SELECT COUNT(*) FROM itsm.MST_RequestTypeTaxonomyAvailability "
                + "WHERE RequestTypeId = " + ApprovalDb.RequestTypeSr
                + " AND ItemId IS NOT NULL AND IsActive = 1");
            var srClickAfterOpen = master.ValidateHierarchy(1, 1, 2, ApprovalDb.RequestTypeSr);
            var irScrollStillBlocked = master.ValidateHierarchy(1, 1, 1, ApprovalDb.RequestTypeIr);

            Expect(
                saved.Succeeded
                && srScroll.IsValid && !srClick.IsValid
                && irClick.IsValid && !irScroll.IsValid
                && srOptional.IsValid
                && ScopeHasItem(catalog, ApprovalDb.RequestTypeSr, 1, 1)
                && !ScopeHasItem(catalog, ApprovalDb.RequestTypeSr, 1, 2)
                && ScopeHasItem(catalog, ApprovalDb.RequestTypeIr, 1, 2)
                && opened.Succeeded
                && parentRows == 1
                && itemRows == 0
                && srClickAfterOpen.IsValid
                && !irScrollStillBlocked.IsValid,
                "Shared parent → SR and IR keep different items, ticking every item returns that request type to the whole parent");
        }

        private static TaxonomyParentSelection ParentSelection(
            int requestTypeId,
            int categoryId,
            bool isAvailable,
            params TaxonomyLeafSelection[] leaves)
        {
            return new TaxonomyParentSelection
            {
                RequestTypeId = requestTypeId,
                CategoryId = categoryId,
                IsAvailable = isAvailable,
                Leaves = new List<TaxonomyLeafSelection>(leaves)
            };
        }

        private static TaxonomyLeafSelection Leaf(int subCategoryId, int itemId, bool isSelected)
        {
            return new TaxonomyLeafSelection
            {
                SubCategoryId = subCategoryId,
                ItemId = itemId,
                IsSelected = isSelected
            };
        }

        private static bool ScopeHasItem(
            List<RequestTypeTaxonomyClientDto> catalog,
            int requestTypeId,
            int categoryId,
            int itemId)
        {
            if (catalog == null)
            {
                return false;
            }

            foreach (var entry in catalog)
            {
                if (entry.RequestTypeId != requestTypeId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    || entry.Scope == null)
                {
                    continue;
                }

                foreach (var row in entry.Scope)
                {
                    if (row.ParentId == 1 && row.CategoryId == categoryId && row.ItemId == itemId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static TaxonomyParentAssignment Assignment(int requestTypeId, int categoryId, bool isAvailable)
        {
            return new TaxonomyParentAssignment
            {
                RequestTypeId = requestTypeId,
                CategoryId = categoryId,
                IsAvailable = isAvailable
            };
        }

        private static bool CellAvailable(TaxonomyAvailabilityMatrix matrix, int requestTypeId, int categoryId)
        {
            foreach (var row in matrix.RequestTypes)
            {
                if (row.RequestTypeId != requestTypeId)
                {
                    continue;
                }

                foreach (var cell in row.Cells)
                {
                    if (cell.CategoryId == categoryId)
                    {
                        return cell.IsAvailable;
                    }
                }
            }

            return false;
        }

        private static void MissingReportingManagerServiceRequestSeedsItHeadOnly()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.RequesterNoManager,
                    ApprovalDb.RequestTypeSr,
                    "SR missing RM",
                    "QUEUE-1 fallback",
                    1, 1, null, 1, 1);

                Expect(
                    id > 0
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval
                    && ApprovalDb.CountApprovalsForTicket(id) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1,
                    "SR missing Reporting Manager → IT Head row only (QUEUE-1)");
            }
            finally
            {
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void IrManagerFlagMissingReportingManagerRollsBack()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeIr, true, false);
            ApprovalDb.SetItHeadActive(true);

            var ticketsBefore = ApprovalDb.CountTickets();
            var approvalsBefore = ApprovalDb.CountApprovals();
            var auditsBefore = ApprovalDb.CountAudits();
            Exception caught = null;
            try
            {
                new TicketService().CreateTicket(
                    ApprovalDb.RequesterNoManager,
                    ApprovalDb.RequestTypeIr,
                    "IR missing RM",
                    "Must fail closed",
                    1, 1, null, 1, 1);
            }
            catch (Exception ex)
            {
                caught = ex;
            }
            finally
            {
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeIr, false, false);
            }

            Expect(
                caught is InvalidOperationException
                && caught.Message.IndexOf(ApprovalSeedingRules.IrManagerMissingMessage, StringComparison.Ordinal) >= 0
                && ApprovalDb.CountTickets() == ticketsBefore
                && ApprovalDb.CountApprovals() == approvalsBefore
                && ApprovalDb.CountAudits() == auditsBefore,
                "IR Manager flag on, missing Reporting Manager → rollback leaves no ticket, approval, or audit row");
        }

        private static void InvalidReportingManagerServiceRequestSeedsItHeadOnly()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetEmployeeStatus(ApprovalDb.ManagerDistinct, "Inactive");
                ExpectItHeadOnly(
                    "SR inactive reporting manager → IT Head row only");

                ApprovalDb.ResetData();
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.OtherCompanyEmployee);
                ExpectItHeadOnly(
                    "SR reporting manager in another company → IT Head row only");
            }
            finally
            {
                ApprovalDb.SetEmployeeStatus(ApprovalDb.ManagerDistinct, "Active");
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void ExpectItHeadOnly(string name)
        {
            var id = new TicketService().CreateTicket(
                ApprovalDb.Requester,
                ApprovalDb.RequestTypeSr,
                name,
                "QUEUE-1 fallback",
                1, 1, null, 1, 1);

            Expect(
                id > 0
                && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval
                && ApprovalDb.CountApprovalsForTicket(id) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 1
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ManagerDistinct) == 0
                && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.OtherCompanyEmployee) == 0,
                name);
        }

        private static void MissingActiveItHeadRollsBack()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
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
            finally
            {
                ApprovalDb.SetItHeadActive(true);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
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

        private static void ManagerThenItHeadApprovalCompletesTicket()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "SR sequential approval",
                    "Manager then IT Head",
                    1, 1, null, 1, 1);

                var update = new TicketUpdateService();
                var early = update.ApproveTicket(id, ApprovalDb.ItHead, "Too early", ApprovalDb.RowVersion(id));
                Expect(
                    !early.Success
                    && ApprovalDb.ApprovalStatus(id, "ItHead") == "Pending"
                    && ApprovalDb.ApprovalStatus(id, "Manager") == "Pending",
                    "IT Head ApproveTicket while Manager pending is refused");

                var first = update.ApproveTicket(id, ApprovalDb.ManagerDistinct, "Manager level", ApprovalDb.RowVersion(id));
                Expect(
                    first.Success
                    && ApprovalDb.ApprovalStatus(id, "Manager") == "Approved"
                    && ApprovalDb.ApprovalStatus(id, "ItHead") == "Pending"
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusPendingApproval,
                    "Manager ApproveTicket completes Manager only; ItHead still Pending");

                var second = update.ApproveTicket(id, ApprovalDb.ItHead, "ItHead level", ApprovalDb.RowVersion(id));
                Expect(
                    second.Success
                    && ApprovalDb.ApprovalStatus(id, "ItHead") == "Approved"
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusInProgress,
                    "IT Head ApproveTicket completes ItHead; assigned ticket moves to In Progress");
            }
            finally
            {
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void SameEmployeeSingleApprovalCompletesTicket()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "SR same employee",
                    "Reporting manager equals IT Head; one approval",
                    1, 1, null, 1, 1);

                var only = new TicketUpdateService().ApproveTicket(
                    id, ApprovalDb.ItHead, "Single level", ApprovalDb.RowVersion(id));
                Expect(
                    only.Success
                    && ApprovalDb.ApprovalStatus(id, "Manager") == "Approved"
                    && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 0
                    && ApprovalDb.TicketStatusId(id) == ApprovalDb.StatusInProgress,
                    "Same employee single ApproveTicket completes the ticket; status leaves Pending Approval");
            }
            finally
            {
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void DetailManagerIsItHeadShowsApprove()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ItHead);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "Detail manager is IT Head",
                    "Single Manager row visibility",
                    1, 1, null, 1, 1);

                var dto = new TicketDetailService().GetTicketDetail(
                    id, ApprovalDb.ItHead, false, ApprovalDb.Company);

                Expect(
                    dto != null
                    && dto.CanApprove
                    && dto.CanReject
                    && ApprovalDb.CountApprovalsForTicket(id, "Manager", ApprovalDb.ItHead) == 1
                    && ApprovalDb.CountApprovalsForTicket(id, "ItHead", ApprovalDb.ItHead) == 0,
                    "Detail: Reporting Manager is IT Head → one Manager row; approval action visible");
            }
            finally
            {
                ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
        }

        private static void DetailAfterManagerShowsItHeadApprove()
        {
            ApprovalDb.ResetData();
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);
            try
            {
                var id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "Detail after manager",
                    "ItHead becomes actionable",
                    1, 1, null, 1, 1);

                var first = new TicketUpdateService().ApproveTicket(
                    id, ApprovalDb.ManagerDistinct, "Manager done", ApprovalDb.RowVersion(id));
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
            finally
            {
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }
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
            ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, true, true);
            ApprovalDb.SetRequesterReportingManager(ApprovalDb.Requester, ApprovalDb.ManagerDistinct);
            ApprovalDb.SetItHeadActive(true);

            int id;
            try
            {
                id = new TicketService().CreateTicket(
                    ApprovalDb.Requester,
                    ApprovalDb.RequestTypeSr,
                    "Detail other approver",
                    "Assignee may view but is not ApproverCode",
                    1, 1, null, 1, 1);
            }
            finally
            {
                ApprovalDb.SetRequestTypeFlags(ApprovalDb.RequestTypeSr, false, false);
            }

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
