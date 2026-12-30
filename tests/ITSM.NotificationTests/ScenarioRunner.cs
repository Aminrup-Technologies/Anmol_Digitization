using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>
    /// Runs every notification path against the disposable database once per
    /// configuration mode. ConfigurationManager.AppSettings is read once per
    /// AppDomain, so each mode gets its own AppDomain whose config file holds
    /// the appSettings under test (and the same disposable DbConn). Inside the
    /// domain the real TicketService and TicketUpdateService run unchanged.
    /// </summary>
    public sealed class ScenarioRunner : MarshalByRefObject
    {
        private const string VmsHost = "https://vms-other.example.invalid";
        private const string ItsmHost = "https://itsm-notify.example.invalid";

        private sealed class Mode
        {
            public string Name;
            public string ConfiguredValue;
            public string ExpectedOrigin;
        }

        private static readonly Mode[] Modes = new Mode[]
        {
            // VMS points elsewhere in every mode: a valid ITSM value must win and
            // a missing or invalid ITSM value must never fall back to it.
            new Mode { Name = "valid ITSM origin, VMS elsewhere", ConfiguredValue = "  " + ItsmHost + "/ ", ExpectedOrigin = ItsmHost },
            new Mode { Name = "ITSM origin missing, VMS valid", ConfiguredValue = null, ExpectedOrigin = null },
            new Mode { Name = "ITSM origin 'auto', VMS valid", ConfiguredValue = "auto", ExpectedOrigin = null },
            new Mode { Name = "ITSM origin blank, VMS valid", ConfiguredValue = "   ", ExpectedOrigin = null },
            new Mode { Name = "ITSM origin invalid scheme, VMS valid", ConfiguredValue = "ftp://itsm-notify.example.invalid", ExpectedOrigin = null }
        };

        // ------------------------------------------------------------------
        // Parent side
        // ------------------------------------------------------------------

        public static void RunAllDomains(Action<bool, string> expect, Action<string> block)
        {
            var blocked = NotificationDb.GuardFailure() ?? NotificationDb.ProbeLocalDb();
            if (blocked != null)
            {
                block("Notification scenarios: " + blocked);
                return;
            }

            NotificationDb.DropDatabase();
            try
            {
                NotificationDb.CreateSchema();
                NotificationDb.Seed();
                foreach (var mode in Modes)
                {
                    RunInDomain(mode, expect);
                }
            }
            catch (Exception ex)
            {
                expect(false, "NOTIF-SETUP threw " + ex.GetType().FullName + ": " + ex.Message);
            }
            finally
            {
                NotificationDb.DropDatabase();
            }
        }

        private static void RunInDomain(Mode mode, Action<bool, string> expect)
        {
            var configFile = Path.Combine(Path.GetTempPath(), "itsm-notification-tests-" + Guid.NewGuid().ToString("N") + ".config");
            AppDomain domain = null;
            try
            {
                File.WriteAllText(configFile, BuildConfig(mode));

                var setup = new AppDomainSetup();
                setup.ApplicationBase = AppDomain.CurrentDomain.BaseDirectory;
                setup.ConfigurationFile = configFile;
                domain = AppDomain.CreateDomain("itsm-notification-" + Guid.NewGuid().ToString("N"), null, setup);

                var runner = (ScenarioRunner)domain.CreateInstanceAndUnwrap(
                    typeof(ScenarioRunner).Assembly.FullName,
                    typeof(ScenarioRunner).FullName);
                var lines = runner.Run(mode.Name, mode.ExpectedOrigin, mode.ConfiguredValue);
                foreach (var line in lines)
                {
                    expect(line.StartsWith("PASS ", StringComparison.Ordinal), line.Substring(5));
                }
            }
            catch (Exception ex)
            {
                expect(false, "[" + mode.Name + "] domain threw " + ex.GetType().FullName + ": " + ex.Message);
            }
            finally
            {
                if (domain != null)
                {
                    AppDomain.Unload(domain);
                }

                if (File.Exists(configFile))
                {
                    File.Delete(configFile);
                }
            }
        }

        /// <summary>Copy of this process's config (disposable DbConn, EF provider) with the appSettings under test.</summary>
        private static string BuildConfig(Mode mode)
        {
            var doc = XDocument.Load(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile);
            var settings = new XElement("appSettings",
                new XElement("add", new XAttribute("key", "VmsPublicBaseUrl"), new XAttribute("value", VmsHost)));
            if (mode.ConfiguredValue != null)
            {
                settings.Add(new XElement("add", new XAttribute("key", "ItsmPublicBaseUrl"), new XAttribute("value", mode.ConfiguredValue)));
            }

            doc.Root.Element("startup").AddAfterSelf(settings);
            return doc.ToString();
        }

        // ------------------------------------------------------------------
        // Child-domain side
        // ------------------------------------------------------------------

        private readonly List<string> _lines = new List<string>();
        private readonly CaptureListener _trace = new CaptureListener();
        private string _mode;
        private string _expectedOrigin;
        private string _configuredValue;
        private int _ticketSeq;

        public string[] Run(string mode, string expectedOrigin, string configuredValue)
        {
            _mode = mode;
            _expectedOrigin = expectedOrigin;
            _configuredValue = configuredValue;
            Trace.Listeners.Add(_trace);

            Step("configuration layer", ConfigurationLayer);
            Step("N-1 ticket created", TicketCreated);
            Step("N-2/N-3 manager approval requested; IT Head waits for L1", ApprovalRequested);
            Step("N-4 assigned", Assigned);
            Step("N-5 reassigned", Reassigned);
            Step("N-6 approved", Approved);
            Step("N-7 rejected", Rejected);
            Step("N-8 on hold", OnHold);
            Step("N-9 resolved", Resolved);
            Step("N-10 closed", Closed);
            Step("N-11 reopened", Reopened);

            return _lines.ToArray();
        }

        private void Step(string name, Action scenario)
        {
            NotificationDb.ResetData();
            _trace.Messages.Clear();
            try
            {
                scenario();
            }
            catch (Exception ex)
            {
                Expect(false, name + " threw " + ex.GetType().FullName + ": " + ex.Message);
            }
        }

        // ---- scenarios ----

        private void ConfigurationLayer()
        {
            var vmsRaw = ConfigurationManager.AppSettings["VmsPublicBaseUrl"];
            var itsmRaw = ConfigurationManager.AppSettings["ItsmPublicBaseUrl"];
            Expect(
                vmsRaw == VmsHost && itsmRaw == _configuredValue,
                "C-0 this AppDomain really holds the configuration under test (VMS valid and different; ITSM as set)");

            var url = ItsmNotification.TicketUrl(42);
            var expected = _expectedOrigin == null
                ? null
                : _expectedOrigin + "/ITSM/UI/TicketDetail.aspx?id=42";
            Expect(
                url == expected,
                "C-1 ItsmNotification.TicketUrl is " + (expected ?? "null (no VMS fallback)")
                + (url == expected ? string.Empty : " [actual=" + (url ?? "(null)") + "]"));
        }

        private void TicketCreated()
        {
            var id = new TicketService().CreateTicket(
                NotificationDb.Requester, NotificationDb.RequestTypeIncident,
                "Printer jams", "Paper keeps jamming", 1, 1, null, 1, 1);

            Expect(
                id > 0
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusNew
                && NotificationDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + id + " AND ActionType = 'Created'") == 1,
                "N-1 ticket creation succeeds and commits the ticket and its audit row");
            Notice("N-1 ticket created", id, NotificationDb.MappedAgent, "ITSM Ticket Created: ");
            Total("N-1 ticket created", 1);
            Diagnostics("N-1 ticket created");
        }

        private void ApprovalRequested()
        {
            var id = new TicketService().CreateTicket(
                NotificationDb.Requester, NotificationDb.RequestTypeServiceRequest,
                "New monitor", "Need a second monitor", 1, 1, null, 1, 1);

            Expect(
                id > 0
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusPendingApproval
                && NotificationDb.Scalar("SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = " + id + " AND ApprovalStatus = 'Pending'") == 2,
                "N-2/N-3 service-request creation succeeds with Manager and IT Head approvals pending");
            Notice("N-2 manager approval requested", id, NotificationDb.Manager, "ITSM Approval Requested: ");
            Notice("N-2/N-3 ticket created", id, NotificationDb.MappedAgent, "ITSM Ticket Created: ");
            Total("N-2/N-3 service request at create", 2);
            Expect(
                NotificationDb.Queue().Count(r => r.TicketId == id
                    && r.Recipient == NotificationDb.EmailOf(NotificationDb.ItHead)
                    && r.Subject.StartsWith("ITSM Approval Requested:", StringComparison.Ordinal)) == 0,
                "N-3 sequential default does not mail the IT Head while Manager approval is pending");
            Diagnostics("N-2/N-3 service request at create");

            var approved = new TicketUpdateService().ApproveTicket(
                id, NotificationDb.Manager, "Approved for purchase", NotificationDb.RowVersion(id));
            Expect(
                approved.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusPendingApproval
                && NotificationDb.Scalar("SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = " + id + " AND ApprovalLevel = 'Manager' AND ApprovalStatus = 'Approved'") == 1
                && NotificationDb.Scalar("SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = " + id + " AND ApprovalLevel = 'ItHead' AND ApprovalStatus = 'Pending'") == 1,
                "N-3 manager approval leaves the IT Head step pending" + Detail(approved));
            Notice("N-3 IT Head approval requested after L1", id, NotificationDb.ItHead, "ITSM Approval Requested: ");
            Total("N-3 IT Head after L1", 3);
            Diagnostics("N-3 IT Head after L1");
        }

        private void Assigned()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusNew, null, null);
            var result = new TicketUpdateService().TakeOwnership(id, NotificationDb.MappedAgent, NotificationDb.RowVersion(id));

            Expect(
                result.Success
                && NotificationDb.Text("SELECT AssigneeCode FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.MappedAgent,
                "N-4 taking ownership succeeds" + Detail(result));
            Notice("N-4 assigned", id, NotificationDb.MappedAgent, "ITSM Ticket Assigned: ");
            Total("N-4 assigned", 1);
            Diagnostics("N-4 assigned");
        }

        private void Reassigned()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusInProgress, NotificationDb.MappedAgent, null);
            var result = new TicketUpdateService().ReassignTicket(
                id, NotificationDb.OtherAgent, NotificationDb.MappedAgent, NotificationDb.RowVersion(id), "Workload balancing");

            Expect(
                result.Success
                && NotificationDb.Text("SELECT AssigneeCode FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.OtherAgent,
                "N-5 reassignment succeeds" + Detail(result));
            Notice("N-5 reassigned", id, NotificationDb.OtherAgent, "ITSM Ticket Reassigned: ");
            Total("N-5 reassigned", 1);
            Diagnostics("N-5 reassigned");
        }

        private void Approved()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusPendingApproval, NotificationDb.MappedAgent, null);
            NotificationDb.SeedPendingApproval(id, "Manager", NotificationDb.Manager);
            var result = new TicketUpdateService().ApproveTicket(
                id, NotificationDb.Manager, "Approved for purchase", NotificationDb.RowVersion(id));

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusInProgress
                && NotificationDb.Scalar("SELECT COUNT(*) FROM itsm.TicketApprovals WHERE TicketId = " + id + " AND ApprovalStatus = 'Approved'") == 1,
                "N-6 final approval succeeds and moves the assigned ticket to In Progress" + Detail(result));
            Notice("N-6 approved (requester)", id, NotificationDb.Requester, "ITSM Ticket Approved: ");
            Notice("N-6 approved (assignee)", id, NotificationDb.MappedAgent, "ITSM Ticket Approved: ");
            Total("N-6 approved", 2);
            Diagnostics("N-6 approved");
        }

        private void Rejected()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusPendingApproval, NotificationDb.MappedAgent, null);
            NotificationDb.SeedPendingApproval(id, "Manager", NotificationDb.Manager);
            var result = new TicketUpdateService().RejectTicket(
                id, NotificationDb.Manager, "Not justified for this role", NotificationDb.RowVersion(id));

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusRejected,
                "N-7 rejection succeeds and the ticket is Rejected" + Detail(result));
            Notice("N-7 rejected", id, NotificationDb.Requester, "ITSM Ticket Rejected: ");
            Total("N-7 rejected", 1);
            Diagnostics("N-7 rejected");
        }

        private void OnHold()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusInProgress, NotificationDb.MappedAgent, null);
            var result = new TicketUpdateService().ChangeStatus(
                id, NotificationDb.StatusOnHold, NotificationDb.MappedAgent, null, NotificationDb.RowVersion(id), "Requester");

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusOnHold,
                "N-8 placing the ticket on hold (waiting on requester) succeeds" + Detail(result));
            Notice("N-8 on hold", id, NotificationDb.Requester, "ITSM Ticket On Hold: ");
            Total("N-8 on hold", 1);
            Diagnostics("N-8 on hold");
        }

        private void Resolved()
        {
            var id = NotificationDb.SeedTicket(Number(), NotificationDb.StatusInProgress, NotificationDb.MappedAgent, null);
            var result = new TicketUpdateService().ChangeStatus(
                id, NotificationDb.StatusResolved, NotificationDb.MappedAgent,
                "Replaced the faulty power adapter and confirmed the laptop boots normally.",
                NotificationDb.RowVersion(id), null);

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusResolved,
                "N-9 resolving the ticket succeeds" + Detail(result));
            Notice("N-9 resolved", id, NotificationDb.Requester, "ITSM Ticket Resolved: ");
            Total("N-9 resolved", 1);
            Diagnostics("N-9 resolved");
        }

        private void Closed()
        {
            var id = NotificationDb.SeedTicket(
                Number(), NotificationDb.StatusResolved, NotificationDb.MappedAgent, DateTime.Now.AddHours(-1));
            var result = new TicketUpdateService().ChangeStatus(
                id, NotificationDb.StatusClosed, NotificationDb.Requester, null, NotificationDb.RowVersion(id), null);

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusClosed,
                "N-10 the requester closing a resolved ticket succeeds" + Detail(result));
            Notice("N-10 closed", id, NotificationDb.MappedAgent, "ITSM Ticket Closed: ");
            Total("N-10 closed", 1);
            Diagnostics("N-10 closed");
        }

        private void Reopened()
        {
            var id = NotificationDb.SeedTicket(
                Number(), NotificationDb.StatusResolved, NotificationDb.MappedAgent, DateTime.Now.AddHours(-1));
            var result = new TicketUpdateService().ChangeStatus(
                id, NotificationDb.StatusInProgress, NotificationDb.Requester,
                "The problem returned after the fix.", NotificationDb.RowVersion(id), null);

            Expect(
                result.Success
                && NotificationDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + id) == NotificationDb.StatusInProgress,
                "N-11 the requester reopening a resolved ticket succeeds" + Detail(result));
            Notice("N-11 reopened", id, NotificationDb.MappedAgent, "ITSM Ticket Reopened: ");
            Total("N-11 reopened", 1);
            Diagnostics("N-11 reopened");
        }

        // ---- assertions ----

        /// <summary>
        /// Valid origin: exactly one matching row whose body links to the
        /// expected URL and never to the VMS host. Otherwise: no matching row.
        /// </summary>
        private void Notice(string name, int ticketId, string recipientCode, string subjectPrefix)
        {
            var matches = NotificationDb.Queue()
                .Where(r => r.TicketId == ticketId
                    && r.Recipient == NotificationDb.EmailOf(recipientCode)
                    && r.Subject.StartsWith(subjectPrefix, StringComparison.Ordinal))
                .ToList();

            if (_expectedOrigin != null)
            {
                var link = _expectedOrigin + "/ITSM/UI/TicketDetail.aspx?id=" + ticketId;
                var ok = matches.Count == 1
                    && matches[0].Body.IndexOf("href=\"" + link + "\"", StringComparison.Ordinal) >= 0
                    && matches[0].Body.IndexOf(VmsHost, StringComparison.OrdinalIgnoreCase) < 0;
                Expect(ok, name + " notice is queued once to " + recipientCode + " linking to " + link);
            }
            else
            {
                Expect(matches.Count == 0, name + " writes no queue row for " + recipientCode + " (fail closed)");
            }
        }

        private void Total(string name, int expectedWhenValid)
        {
            var count = NotificationDb.Queue().Count;
            var expected = _expectedOrigin != null ? expectedWhenValid : 0;
            Expect(
                count == expected,
                name + " queue holds " + expected + " row(s)" + (count == expected ? string.Empty : " [actual=" + count + "]"));
        }

        /// <summary>
        /// Valid origin: no "skipped" warning. Otherwise: a warning names the
        /// setting, and no trace text contains the VMS host or the configured value.
        /// </summary>
        private void Diagnostics(string name)
        {
            var messages = _trace.Messages.ToList();
            var skipped = messages.Where(m => m.IndexOf("skipped", StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (_expectedOrigin != null)
            {
                Expect(skipped.Count == 0, name + " emits no 'skipped' warning for a valid origin");
                return;
            }

            var named = skipped.Any(m => m.IndexOf("ItsmPublicBaseUrl", StringComparison.Ordinal) >= 0);
            var leaked = messages.Any(m => m.IndexOf(VmsHost, StringComparison.OrdinalIgnoreCase) >= 0)
                || (!string.IsNullOrWhiteSpace(_configuredValue)
                    && messages.Any(m => m.IndexOf(_configuredValue.Trim(), StringComparison.OrdinalIgnoreCase) >= 0));
            Expect(named && !leaked, name + " warns that ItsmPublicBaseUrl is unusable without printing any configured address");
        }

        private string Number()
        {
            _ticketSeq++;
            return "NT" + _ticketSeq.ToString("D6");
        }

        private static string Detail(TicketUpdateResult result)
        {
            return result.Success ? string.Empty : " [error=" + result.Error + "]";
        }

        private void Expect(bool condition, string name)
        {
            _lines.Add((condition ? "PASS " : "FAIL ") + "[" + _mode + "] " + name);
        }

        private sealed class CaptureListener : TraceListener
        {
            public readonly List<string> Messages = new List<string>();

            public override void Write(string message)
            {
                Messages.Add(message ?? string.Empty);
            }

            public override void WriteLine(string message)
            {
                Messages.Add(message ?? string.Empty);
            }
        }
    }
}
