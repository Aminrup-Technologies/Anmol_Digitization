// When: 2026-12-04 (DEF-001)
// What: Deterministic checks that ItsmDbContext EF6 initializer is disabled and
//       Application_Start registers the disable before other startup work.
// Why:  Guard against regression of CreateDatabaseIfNotExists model checks on
//       the DBA-owned Phase E schema path. No database connection required.
// Style mirrors other ITSM console test projects under tests/.

using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.EfInitializerTests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            DisableClearsCreateDatabaseIfNotExists();
            ContextStaticCtorRegistersDisable();
            ApplicationStartRegistersDisableBeforeTimer();
            NoMigrateDatabaseToLatestVersionInAppStartup();
            AutomaticMigrationsRemainDisabled();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM EF initializer tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM EF initializer test(s) failed.");
            return 1;
        }

        private static void DisableClearsCreateDatabaseIfNotExists()
        {
            Database.SetInitializer(new CreateDatabaseIfNotExists<ItsmDbContext>());
            ItsmDbContext.DisableDatabaseInitializer();

            var initializer = ResolveInitializer();
            if (IsCreateDatabaseIfNotExists(initializer))
            {
                Fail("DisableDatabaseInitializer left CreateDatabaseIfNotExists registered.");
                return;
            }

            if (!IsNullOrNullDatabaseInitializer(initializer))
            {
                Fail("DisableDatabaseInitializer did not register a null/NullDatabaseInitializer strategy. Got: "
                    + (initializer == null ? "(null)" : initializer.GetType().FullName));
            }
        }

        private static void ContextStaticCtorRegistersDisable()
        {
            // Static constructors run once; verify the source registers Disable before
            // the instance constructor so the first ItsmDbContext() cannot race ahead.
            RuntimeHelpers.RunClassConstructor(typeof(ItsmDbContext).TypeHandle);

            var contextPath = FindRepoFile(Path.Combine("AnmolDristi", "ITSM", "DAL", "ItsmDbContext.cs"));
            var text = File.ReadAllText(contextPath);
            var staticIdx = text.IndexOf("static ItsmDbContext()", StringComparison.Ordinal);
            var disableInStatic = text.IndexOf("DisableDatabaseInitializer();", StringComparison.Ordinal);
            var instanceIdx = text.IndexOf("public ItsmDbContext()", StringComparison.Ordinal);

            if (staticIdx < 0 || disableInStatic < 0 || instanceIdx < 0)
            {
                Fail("ItsmDbContext must have a static constructor that calls DisableDatabaseInitializer.");
                return;
            }

            if (!(staticIdx < disableInStatic && disableInStatic < instanceIdx))
            {
                Fail("DisableDatabaseInitializer must be invoked from the static constructor before the instance constructor.");
            }

            Database.SetInitializer(new CreateDatabaseIfNotExists<ItsmDbContext>());
            ItsmDbContext.DisableDatabaseInitializer();
            if (IsCreateDatabaseIfNotExists(ResolveInitializer()))
            {
                Fail("DisableDatabaseInitializer did not clear a re-armed CreateDatabaseIfNotExists.");
            }
        }

        private static void ApplicationStartRegistersDisableBeforeTimer()
        {
            var globalPath = FindRepoFile(Path.Combine("AnmolDristi", "Global.asax.cs"));
            var text = File.ReadAllText(globalPath);
            var disableIdx = text.IndexOf("ItsmDbContext.DisableDatabaseInitializer()", StringComparison.Ordinal);
            var timerIdx = text.IndexOf("CleanupStaleSessions", StringComparison.Ordinal);
            var startIdx = text.IndexOf("Application_Start", StringComparison.Ordinal);

            if (startIdx < 0)
            {
                Fail("Application_Start not found in Global.asax.cs.");
                return;
            }

            if (disableIdx < 0)
            {
                Fail("Application_Start does not call ItsmDbContext.DisableDatabaseInitializer().");
                return;
            }

            if (disableIdx < startIdx)
            {
                Fail("DisableDatabaseInitializer call appears before Application_Start.");
                return;
            }

            if (timerIdx < 0 || disableIdx > timerIdx)
            {
                Fail("DisableDatabaseInitializer must be registered before the CleanupStaleSessions timer setup.");
            }
        }

        private static void NoMigrateDatabaseToLatestVersionInAppStartup()
        {
            var globalPath = FindRepoFile(Path.Combine("AnmolDristi", "Global.asax.cs"));
            var contextPath = FindRepoFile(Path.Combine("AnmolDristi", "ITSM", "DAL", "ItsmDbContext.cs"));
            var globalText = File.ReadAllText(globalPath);
            var contextText = File.ReadAllText(contextPath);

            // Registration forms only — comments may name the type when documenting DEF-001.
            if (ContainsCodeRegistration(globalText, "new MigrateDatabaseToLatestVersion")
                || ContainsCodeRegistration(contextText, "new MigrateDatabaseToLatestVersion")
                || ContainsCodeRegistration(globalText, "SetInitializer(new MigrateDatabaseToLatestVersion")
                || ContainsCodeRegistration(contextText, "SetInitializer(new MigrateDatabaseToLatestVersion"))
            {
                Fail("MigrateDatabaseToLatestVersion must not be registered for ItsmDbContext.");
            }

            if (ContainsCodeRegistration(globalText, "new CreateDatabaseIfNotExists"))
            {
                Fail("Global.asax.cs must not register CreateDatabaseIfNotExists.");
            }
        }

        private static bool ContainsCodeRegistration(string source, string token)
        {
            using (var reader = new StringReader(source))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var trimmed = line.TrimStart();
                    if (trimmed.StartsWith("//", StringComparison.Ordinal)
                        || trimmed.StartsWith("*", StringComparison.Ordinal)
                        || trimmed.StartsWith("///", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (line.IndexOf(token, StringComparison.Ordinal) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void AutomaticMigrationsRemainDisabled()
        {
            var configPath = FindRepoFile(Path.Combine(
                "AnmolDristi", "ITSM", "DAL", "Migrations", "Configuration.cs"));
            var text = File.ReadAllText(configPath);
            if (text.IndexOf("AutomaticMigrationsEnabled = false", StringComparison.Ordinal) < 0)
            {
                Fail("Migrations Configuration must keep AutomaticMigrationsEnabled = false.");
            }
        }

        private static object ResolveInitializer()
        {
            // EF6 registers NullDatabaseInitializer when SetInitializer(null) is used.
            // Prefer the public DependencyResolver surface; fall back to a typed GetService.
            try
            {
                var configType = typeof(DbConfiguration);
                var depProp = configType.GetProperty(
                    "DependencyResolver",
                    BindingFlags.Public | BindingFlags.Static);
                if (depProp != null)
                {
                    var resolver = depProp.GetValue(null, null);
                    if (resolver != null)
                    {
                        var getService = resolver.GetType().GetMethod(
                            "GetService",
                            new[] { typeof(Type) });
                        if (getService != null)
                        {
                            return getService.Invoke(
                                resolver,
                                new object[] { typeof(IDatabaseInitializer<ItsmDbContext>) });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Fail("Could not resolve IDatabaseInitializer via DbConfiguration: " + ex.Message);
            }

            return null;
        }

        private static bool IsCreateDatabaseIfNotExists(object initializer)
        {
            if (initializer == null)
            {
                return false;
            }

            var t = initializer.GetType();
            return t.IsGenericType
                && t.GetGenericTypeDefinition() == typeof(CreateDatabaseIfNotExists<>);
        }

        private static bool IsNullOrNullDatabaseInitializer(object initializer)
        {
            if (initializer == null)
            {
                return true;
            }

            // EF6.4 uses NullDatabaseInitializer<TContext> for SetInitializer(null).
            return string.Equals(
                initializer.GetType().Name,
                "NullDatabaseInitializer`1",
                StringComparison.Ordinal);
        }

        private static string FindRepoFile(string relativePath)
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                // Walk up from bin/Release or bin/Debug.
                var alt = Path.Combine(dir.FullName, "..", "..", "..", "..", relativePath);
                if (File.Exists(Path.GetFullPath(alt)))
                {
                    return Path.GetFullPath(alt);
                }

                dir = dir.Parent;
            }

            throw new FileNotFoundException("Could not locate " + relativePath);
        }

        private static void Fail(string message)
        {
            _failures++;
            Console.WriteLine("FAIL: " + message);
        }
    }
}
