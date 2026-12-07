using System;
using System.Data;
using System.Data.Common;
using System.Data.Entity.Infrastructure.Interception;
using System.Runtime.CompilerServices;

namespace AnmolDristi.ITSM.SlaMonitorIntegrationTests
{
    /// <summary>
    /// Observes every EF6 command. Optionally fires a one-shot action just
    /// before a matching command executes (used to run a competing session's
    /// write at an exact point), and optionally emulates a server whose
    /// 'user options' turn XACT_ABORT ON for every new session.
    /// </summary>
    internal sealed class CommandHook : DbCommandInterceptor
    {
        private ConditionalWeakTable<DbConnection, SessionMarker> _sessions =
            new ConditionalWeakTable<DbConnection, SessionMarker>();

        public Func<DbCommand, bool> Match { get; set; }
        public Action<DbCommand> OnMatch { get; set; }
        public bool XactAbortOnAtSessionStart { get; set; }
        public int Commands { get; private set; }
        public int WriteCommands { get; private set; }
        public int TransactionalCommands { get; private set; }
        public bool Fired { get; private set; }

        public void Reset()
        {
            Match = null;
            OnMatch = null;
            XactAbortOnAtSessionStart = false;
            Commands = 0;
            WriteCommands = 0;
            TransactionalCommands = 0;
            Fired = false;
            _sessions = new ConditionalWeakTable<DbConnection, SessionMarker>();
        }

        public override void ReaderExecuting(DbCommand command, DbCommandInterceptionContext<DbDataReader> interceptionContext)
        {
            Before(command);
        }

        public override void NonQueryExecuting(DbCommand command, DbCommandInterceptionContext<int> interceptionContext)
        {
            Before(command);
        }

        public override void ScalarExecuting(DbCommand command, DbCommandInterceptionContext<object> interceptionContext)
        {
            Before(command);
        }

        private void Before(DbCommand command)
        {
            if (XactAbortOnAtSessionStart)
            {
                InitSession(command);
            }

            Commands++;
            var text = (command.CommandText ?? string.Empty).TrimStart();
            if (text.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase))
            {
                WriteCommands++;
            }

            if (command.Transaction != null)
            {
                TransactionalCommands++;
            }

            var match = Match;
            if (match != null && match(command))
            {
                var action = OnMatch;
                Match = null;
                OnMatch = null;
                Fired = true;
                if (action != null)
                {
                    action(command);
                }
            }
        }

        private void InitSession(DbCommand command)
        {
            var connection = command.Connection;
            SessionMarker marker;
            if (!_sessions.TryGetValue(connection, out marker))
            {
                marker = new SessionMarker();
                _sessions.Add(connection, marker);
                var captured = marker;
                connection.StateChange += (s, e) =>
                {
                    if (e.CurrentState == ConnectionState.Open)
                    {
                        captured.NeedsInit = true;
                    }
                };
            }

            if (!marker.NeedsInit)
            {
                return;
            }

            marker.NeedsInit = false;
            RunOnCommandSession(command, "SET XACT_ABORT ON");
        }

        public static int RunOnCommandSession(DbCommand command, string sql)
        {
            using (var raw = command.Connection.CreateCommand())
            {
                raw.Transaction = command.Transaction;
                raw.CommandText = sql;
                return raw.ExecuteNonQuery();
            }
        }

        public static int ScalarOnCommandSession(DbCommand command, string sql)
        {
            using (var raw = command.Connection.CreateCommand())
            {
                raw.Transaction = command.Transaction;
                raw.CommandText = sql;
                return Convert.ToInt32(raw.ExecuteScalar());
            }
        }

        private sealed class SessionMarker
        {
            public SessionMarker()
            {
                NeedsInit = true;
            }

            public bool NeedsInit { get; set; }
        }
    }

    /// <summary>
    /// Records commits/rollbacks and, immediately before a commit, reads
    /// XACT_STATE() and the XACT_ABORT bit on the committing transaction.
    /// </summary>
    internal sealed class TransactionProbe : IDbTransactionInterceptor
    {
        public int Commits { get; private set; }
        public int Rollbacks { get; private set; }
        public int? XactStateAtCommit { get; private set; }
        public int? XactAbortAtCommit { get; private set; }

        public void Reset()
        {
            Commits = 0;
            Rollbacks = 0;
            XactStateAtCommit = null;
            XactAbortAtCommit = null;
        }

        public void Committing(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext)
        {
            Commits++;
            if (transaction.Connection == null)
            {
                return;
            }

            using (var cmd = transaction.Connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "SELECT CAST(XACT_STATE() AS int), CAST(@@OPTIONS & 16384 AS int)";
                using (var reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    XactStateAtCommit = reader.GetInt32(0);
                    XactAbortAtCommit = reader.GetInt32(1);
                }
            }
        }

        public void RollingBack(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext)
        {
            Rollbacks++;
        }

        public void Committed(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext) { }
        public void RolledBack(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext) { }
        public void Disposing(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext) { }
        public void Disposed(DbTransaction transaction, DbTransactionInterceptionContext interceptionContext) { }
        public void ConnectionGetting(DbTransaction transaction, DbTransactionInterceptionContext<DbConnection> interceptionContext) { }
        public void ConnectionGot(DbTransaction transaction, DbTransactionInterceptionContext<DbConnection> interceptionContext) { }
        public void IsolationLevelGetting(DbTransaction transaction, DbTransactionInterceptionContext<IsolationLevel> interceptionContext) { }
        public void IsolationLevelGot(DbTransaction transaction, DbTransactionInterceptionContext<IsolationLevel> interceptionContext) { }
    }
}
