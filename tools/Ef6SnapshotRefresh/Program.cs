using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using AnmolDristi.ITSM.DAL;

namespace Ef6SnapshotRefresh
{
    /// <summary>
    /// Regenerates 202611262145000_AddSlaTatMonitoring.resx Target from the live
    /// Code First model (EdmxWriter + EF6 gzip/base64 envelope). No Update-Database.
    /// </summary>
    internal static class Program
    {
        private const string R7Id = "202611262145000_AddSlaTatMonitoring";
        private const string R6Id = "202611261430000_AddSupportGroups";

        private static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--write-target")
            {
                return WriteOneTarget(args);
            }

            var worktree = args.Length > 0
                ? args[0]
                : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));

            var migrationsDir = Path.Combine(worktree, "AnmolDristi", "ITSM", "DAL", "Migrations");
            var r7Resx = Path.Combine(migrationsDir, R7Id + ".resx");
            var r6Resx = Path.Combine(migrationsDir, R6Id + ".resx");
            var catalogCs = Path.Combine(migrationsDir, "202611260458188_AddCatalogDisplayOrder.cs");

            if (!File.Exists(r7Resx) || !File.Exists(r6Resx))
            {
                Console.Error.WriteLine("Missing migration resx under " + migrationsDir);
                return 2;
            }

            Console.WriteLine("Empty AddCatalogDisplayOrder present (untracked expected)? " + File.Exists(catalogCs));

            Database.SetInitializer<ItsmDbContext>(null);

            var beforeR7 = ReadDataValue(r7Resx, "Target");
            var r6Target = ReadDataValue(r6Resx, "Target");
            Console.WriteLine("Before: R7 Target == AddSupportGroups Target? "
                + string.Equals(beforeR7, r6Target, StringComparison.Ordinal));
            Console.WriteLine("Before R6 Target SHA256: " + Sha256(r6Target));
            Console.WriteLine("Before R7 Target SHA256: " + Sha256(beforeR7));

            string newTarget;
            byte[] newEdmxUtf8;
            try
            {
                newEdmxUtf8 = WriteCurrentModelEdmxUtf8WithBom();
                newTarget = CompressTargetBytes(newEdmxUtf8);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("BLOCKER: Failed to build current Code First EDMX/Target.");
                Console.Error.WriteLine(ex.ToString());
                return 4;
            }

            var newEdmxText = Encoding.UTF8.GetString(newEdmxUtf8);
            Console.WriteLine("Current model EDMX UTF-8 bytes: " + newEdmxUtf8.Length);
            Console.WriteLine("EDMX head hex: " + BitConverter.ToString(newEdmxUtf8, 0, Math.Min(8, newEdmxUtf8.Length)));
            Console.WriteLine("EDMX has UTF-8 BOM? "
                + (newEdmxUtf8.Length >= 3
                    && newEdmxUtf8[0] == 0xEF
                    && newEdmxUtf8[1] == 0xBB
                    && newEdmxUtf8[2] == 0xBF));
            Console.WriteLine("EDMX declares utf-8? " + newEdmxText.Contains("encoding=\"utf-8\""));
            Console.WriteLine("Contains MST_SlaCalendar? " + newEdmxText.Contains("MST_SlaCalendar"));
            Console.WriteLine("Contains TicketSlaClock? " + newEdmxText.Contains("TicketSlaClock"));
            Console.WriteLine("Contains TicketSlaMonitorEvent? " + newEdmxText.Contains("TicketSlaMonitorEvent"));
            Console.WriteLine("Contains MST_SupportGroup? " + newEdmxText.Contains("MST_SupportGroup"));
            Console.WriteLine("Contains SortOrder? " + newEdmxText.Contains("SortOrder"));
            Console.WriteLine("New Target SHA256: " + Sha256(newTarget));

            if (!newEdmxText.Contains("MST_SlaCalendar")
                || !newEdmxText.Contains("TicketSlaClock")
                || !newEdmxText.Contains("TicketSlaMonitorEvent"))
            {
                Console.Error.WriteLine("BLOCKER: Current model EDMX is missing R7 SLA entity sets.");
                return 5;
            }

            if (!newEdmxText.Contains("encoding=\"utf-8\"") || newEdmxText.Contains("encoding=\"utf-16\""))
            {
                Console.Error.WriteLine("BLOCKER: Regenerated EDMX encoding declaration is not utf-8-only.");
                return 8;
            }

            if (newEdmxUtf8.Length < 3
                || newEdmxUtf8[0] != 0xEF
                || newEdmxUtf8[1] != 0xBB
                || newEdmxUtf8[2] != 0xBF)
            {
                Console.Error.WriteLine("BLOCKER: Regenerated EDMX is missing UTF-8 BOM.");
                return 9;
            }

            if (string.Equals(newTarget, r6Target, StringComparison.Ordinal))
            {
                Console.Error.WriteLine("BLOCKER: Regenerated Target is still identical to AddSupportGroups.");
                return 6;
            }

            WriteDataValue(r7Resx, "Target", newTarget);
            var after = ReadDataValue(r7Resx, "Target");
            Console.WriteLine("After write equals new Target? "
                + string.Equals(after, newTarget, StringComparison.Ordinal));
            Console.WriteLine("After R7 == R6? "
                + string.Equals(after, r6Target, StringComparison.Ordinal));
            Console.WriteLine("After R7 SHA256: " + Sha256(after));

            var roundTrip = DecompressTarget(after);
            Console.WriteLine("Round-trip contains TicketSlaClock? " + roundTrip.Contains("TicketSlaClock"));
            Console.WriteLine("Round-trip declares utf-8? " + roundTrip.Contains("encoding=\"utf-8\""));

            var migrationIds = typeof(ItsmDbContext).Assembly.GetTypes()
                .Where(t => typeof(System.Data.Entity.Migrations.Infrastructure.IMigrationMetadata).IsAssignableFrom(t)
                    && !t.IsAbstract)
                .Select(t =>
                {
                    var meta = (System.Data.Entity.Migrations.Infrastructure.IMigrationMetadata)Activator.CreateInstance(t);
                    return meta.Id;
                })
                .OrderBy(id => id)
                .ToList();

            Console.WriteLine("Discovered migration ids:");
            foreach (var id in migrationIds)
            {
                Console.WriteLine("  " + id);
            }

            // Empty catalog stubs are untracked and may or may not compile into the DLL.
            if (!migrationIds.Contains(R7Id))
            {
                Console.Error.WriteLine("BLOCKER: AddSlaTatMonitoring metadata type not discovered.");
                return 7;
            }

            if (!migrationIds.Contains(R6Id))
            {
                Console.Error.WriteLine("BLOCKER: AddSupportGroups metadata type not discovered.");
                return 7;
            }

            Console.WriteLine("SUCCESS: AddSlaTatMonitoring Target regenerated from current ItsmDbContext model.");
            Console.WriteLine("NOTE: Empty AddCatalogDisplayOrder remains untracked; do not apply twice on Dev.");
            Console.WriteLine("NOTE: Target includes live model (incl. SortOrder if entities declare it).");
            return 0;
        }

        private static int WriteOneTarget(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("Usage: Ef6SnapshotRefresh --write-target <MigrationId> [worktree]");
                return 2;
            }

            var migrationId = args[1];
            var worktree = args.Length > 2
                ? args[2]
                : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));
            var resx = Path.Combine(worktree, "AnmolDristi", "ITSM", "DAL", "Migrations", migrationId + ".resx");
            if (!File.Exists(resx))
            {
                Console.Error.WriteLine("Missing resx " + resx);
                return 2;
            }

            Database.SetInitializer<ItsmDbContext>(null);
            var edmx = WriteCurrentModelEdmxUtf8WithBom();
            var text = Encoding.UTF8.GetString(edmx);
            if (!text.Contains("AttachmentPurpose"))
            {
                Console.Error.WriteLine("BLOCKER: current model EDMX has no AttachmentPurpose.");
                return 5;
            }

            // Phase E migration must capture post-Phase-E shape (N-02).
            if (string.Equals(migrationId, "202612041200000_CompanyWideCategoryRouting", StringComparison.Ordinal)
                && (!text.Contains("IsCompanyDefault") || !text.Contains("MST_SupportMapping")))
            {
                Console.Error.WriteLine("BLOCKER: Phase E EDMX missing IsCompanyDefault / MST_SupportMapping markers.");
                return 5;
            }

            var target = CompressTargetBytes(edmx);
            WriteDataValue(resx, "Target", target);
            var roundTrip = DecompressTarget(ReadDataValue(resx, "Target"));
            Console.WriteLine("Wrote Target for " + migrationId);
            Console.WriteLine("Round-trip contains AttachmentPurpose? " + roundTrip.Contains("AttachmentPurpose"));
            Console.WriteLine("Round-trip contains IsCompanyDefault? " + roundTrip.Contains("IsCompanyDefault"));
            Console.WriteLine("Target SHA256: " + Sha256(target));
            var ok = roundTrip.Contains("AttachmentPurpose");
            if (string.Equals(migrationId, "202612041200000_CompanyWideCategoryRouting", StringComparison.Ordinal))
            {
                ok = ok && roundTrip.Contains("IsCompanyDefault");
            }
            return ok ? 0 : 5;
        }

        private static byte[] WriteCurrentModelEdmxUtf8WithBom()
        {
            using (var context = new ItsmDbContext())
            using (var stream = new MemoryStream())
            {
                var settings = new XmlWriterSettings
                {
                    Indent = true,
                    Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)
                };

                using (var writer = XmlWriter.Create(stream, settings))
                {
                    EdmxWriter.WriteEdmx(context, writer);
                }

                return stream.ToArray();
            }
        }

        private static string CompressTargetBytes(byte[] utf8EdmxBytes)
        {
            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(output, CompressionMode.Compress, true))
                {
                    gzip.Write(utf8EdmxBytes, 0, utf8EdmxBytes.Length);
                }

                return Convert.ToBase64String(output.ToArray());
            }
        }

        private static string DecompressTarget(string target)
        {
            var compressed = Convert.FromBase64String(target);
            using (var input = new MemoryStream(compressed))
            using (var gzip = new GZipStream(input, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzip, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static string Sha256(string value)
        {
            if (value == null)
            {
                return "(null)";
            }

            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(bytes).Replace("-", string.Empty);
            }
        }

        private static string ReadDataValue(string resxPath, string name)
        {
            var doc = XDocument.Load(resxPath);
            var data = doc.Root.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "data"
                    && (string)e.Attribute("name") == name);
            if (data == null)
            {
                return null;
            }

            var value = data.Elements().FirstOrDefault(e => e.Name.LocalName == "value");
            return value == null ? null : value.Value;
        }

        private static void WriteDataValue(string resxPath, string name, string newValue)
        {
            var doc = XDocument.Load(resxPath);
            var data = doc.Root.Elements()
                .FirstOrDefault(e => e.Name.LocalName == "data"
                    && (string)e.Attribute("name") == name);
            if (data == null)
            {
                throw new InvalidOperationException("resx missing data " + name);
            }

            var value = data.Elements().FirstOrDefault(e => e.Name.LocalName == "value");
            if (value == null)
            {
                throw new InvalidOperationException("resx data missing value " + name);
            }

            value.Value = newValue;
            doc.Save(resxPath);
        }
    }
}
