using System;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.TicketClosureHost
{
    /// <summary>
    /// When: 2026-12-10 (R9 Batch 2)
    /// What: Console entry for Windows Task Scheduler to run auto-close.
    /// Why:  IIS Global.asax and page-load monitors are not reliable hosts.
    ///       LIVE SQL is Express (no SQL Server Agent). Connection string and
    ///       actor come from App.config beside the EXE — never from argv secrets.
    /// When: 2026-12-10 (review corrections F2/F8)
    /// What: Drain continues while CapStoppedEarly; exit 4 signals backlog left.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                string configError;
                var options = HostOptions.Parse(args, out configError);
                if (configError != null)
                {
                    Console.Error.WriteLine(configError);
                    return TicketClosureService.HostExitConfig;
                }

                if (ConfigurationManager.ConnectionStrings["DbConn"] == null)
                {
                    Console.Error.WriteLine("DbConn connection string is missing from the host App.config.");
                    return TicketClosureService.HostExitConfig;
                }

                // Server-local wall clock (DateTime.Now), same convention as
                // TicketUpdateService.ChangeStatus when it writes ResolvedOn.
                // Not UTC. Owner may open a separate UTC migration decision.
                var service = new TicketClosureService();
                TicketClosureBatchResult last = null;
                var rounds = 0;
                do
                {
                    rounds++;
                    last = service.CloseExpired(
                        DateTime.Now,
                        options.Take,
                        options.ActorCode,
                        options.CompanyId);
                    WriteSummary(last, rounds);
                }
                while (TicketClosureService.ShouldContinueDrain(
                    options.Drain,
                    last,
                    rounds,
                    options.MaxDrainRounds));

                if (options.Drain
                    && last != null
                    && last.CapStoppedEarly
                    && rounds >= options.MaxDrainRounds)
                {
                    Console.Error.WriteLine(
                        "WARNING: drain reached MaxDrainRounds="
                        + options.MaxDrainRounds.ToString(CultureInfo.InvariantCulture)
                        + " with CapStoppedEarly=true; due Resolved rows remain.");
                }
                else if (last != null && last.CapStoppedEarly)
                {
                    Console.Error.WriteLine(
                        "WARNING: CapStoppedEarly=true; due Resolved rows remain for the next schedule.");
                }

                return TicketClosureService.ResolveScheduledExitCode(last);
            }
            catch (Exception ex)
            {
                // Host boundary: log type + message for operators; do not swallow.
                Trace.TraceError("ItsmTicketClosureHost unhandled " + ex.GetType().Name + ": " + ex.Message);
                Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message);
                return TicketClosureService.HostExitUnhandled;
            }
        }

        private static void WriteSummary(TicketClosureBatchResult batch, int round)
        {
            var line = string.Format(
                CultureInfo.InvariantCulture,
                "ItsmTicketClosureHost round={0} now={1:o} take={2} actor={3} companyFilter={4} "
                + "loaded={5} closed={6} skipped={7} failed={8} notExamined={9} capStoppedEarly={10}",
                round,
                batch.Now,
                batch.Take,
                batch.ActorCode,
                batch.CompanyIdFilter.HasValue
                    ? batch.CompanyIdFilter.Value.ToString(CultureInfo.InvariantCulture)
                    : "(all)",
                batch.CandidatesLoaded,
                batch.Closed,
                batch.Skipped,
                batch.Failed,
                batch.NotExamined,
                batch.CapStoppedEarly);
            Console.WriteLine(line);
            Trace.TraceInformation(line);

            for (var i = 0; i < batch.Rows.Count; i++)
            {
                var row = batch.Rows[i];
                var detail = string.Format(
                    CultureInfo.InvariantCulture,
                    "  ticket={0} outcome={1} reason={2} closedOn={3}",
                    row.TicketId,
                    row.Outcome,
                    row.Reason ?? string.Empty,
                    row.ClosedOn.HasValue
                        ? row.ClosedOn.Value.ToString("o", CultureInfo.InvariantCulture)
                        : string.Empty);
                Console.WriteLine(detail);
                if (row.Outcome == AutoCloseRules.OutcomeFailed)
                {
                    Trace.TraceWarning(detail);
                }
            }
        }
    }

    /// <summary>
    /// When: 2026-12-10
    /// What: CLI + App.config options for one scheduled invocation.
    /// Why:  Secrets and DbConn stay in App.config; argv only carries take,
    ///       actor code override, company filter, and drain flags.
    /// </summary>
    internal sealed class HostOptions
    {
        public int Take { get; set; }

        public string ActorCode { get; set; }

        public int? CompanyId { get; set; }

        public bool Drain { get; set; }

        public int MaxDrainRounds { get; set; }

        public static HostOptions Parse(string[] args, out string error)
        {
            error = null;
            var options = new HostOptions
            {
                Take = ReadIntSetting("ItsmAutoCloseTake", TicketClosureService.DefaultTake),
                ActorCode = ReadStringSetting("ItsmAutoCloseActorCode", TicketClosureService.DefaultActorCode),
                CompanyId = ReadOptionalIntSetting("ItsmAutoCloseCompanyId"),
                Drain = false,
                MaxDrainRounds = ReadIntSetting("ItsmAutoCloseMaxDrainRounds", 50)
            };

            if (args != null)
            {
                for (var i = 0; i < args.Length; i++)
                {
                    var arg = args[i];
                    if (string.Equals(arg, "--drain", StringComparison.OrdinalIgnoreCase))
                    {
                        options.Drain = true;
                        continue;
                    }

                    if (arg.StartsWith("--take=", StringComparison.OrdinalIgnoreCase))
                    {
                        int take;
                        if (!int.TryParse(arg.Substring(7), NumberStyles.Integer, CultureInfo.InvariantCulture, out take)
                            || take <= 0)
                        {
                            error = "--take must be a positive integer.";
                            return null;
                        }

                        options.Take = take;
                        continue;
                    }

                    if (arg.StartsWith("--actor=", StringComparison.OrdinalIgnoreCase))
                    {
                        options.ActorCode = arg.Substring(8);
                        continue;
                    }

                    if (arg.StartsWith("--companyId=", StringComparison.OrdinalIgnoreCase))
                    {
                        int companyId;
                        if (!int.TryParse(arg.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out companyId)
                            || companyId <= 0)
                        {
                            error = "--companyId must be a positive integer.";
                            return null;
                        }

                        options.CompanyId = companyId;
                        continue;
                    }

                    if (arg.StartsWith("--maxDrainRounds=", StringComparison.OrdinalIgnoreCase))
                    {
                        int maxRounds;
                        if (!int.TryParse(arg.Substring(17), NumberStyles.Integer, CultureInfo.InvariantCulture, out maxRounds)
                            || maxRounds <= 0)
                        {
                            error = "--maxDrainRounds must be a positive integer.";
                            return null;
                        }

                        options.MaxDrainRounds = maxRounds;
                        continue;
                    }

                    if (string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Usage: ItsmTicketClosureHost [--take=N] [--actor=CODE] [--companyId=N] [--drain] [--maxDrainRounds=N]";
                        return null;
                    }

                    error = "Unknown argument: " + arg;
                    return null;
                }
            }

            if (AutoCloseRules.ActorReason(options.ActorCode) != null)
            {
                error = "Actor code is missing or longer than 50 characters (ACTOR-1 / ItsmAutoCloseActorCode).";
                return null;
            }

            if (options.Take <= 0)
            {
                error = "Take must be a positive integer (ItsmAutoCloseTake / --take).";
                return null;
            }

            if (options.MaxDrainRounds <= 0)
            {
                error = "MaxDrainRounds must be a positive integer.";
                return null;
            }

            return options;
        }

        private static string ReadStringSetting(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            return value.Trim();
        }

        private static int ReadIntSetting(string key, int fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            int parsed;
            if (string.IsNullOrWhiteSpace(value)
                || !int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return fallback;
            }

            return parsed;
        }

        private static int? ReadOptionalIntSetting(string key)
        {
            var value = ConfigurationManager.AppSettings[key];
            int parsed;
            if (string.IsNullOrWhiteSpace(value)
                || !int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                || parsed <= 0)
            {
                return null;
            }

            return parsed;
        }
    }
}
