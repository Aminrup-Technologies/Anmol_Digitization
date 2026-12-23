using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Web.XmlTransform;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>
    /// Source guards, publish-profile and project-registration checks, and
    /// transform tests. Reads only the tracked transform files, profiles, the
    /// project file, and ITSM source. The protected AnmolDristi/Web.config is
    /// never opened; transforms run against synthetic base XML held in memory.
    /// </summary>
    internal static class ConfigurationTests
    {
        private const string Msbuild = "http://schemas.microsoft.com/developer/msbuild/2003";
        private const string UatOrigin = "https://appsuat.anmolindustries.com";
        private const string LiveOrigin = "https://apps.anmolindustries.com";
        private const string Key = "ItsmPublicBaseUrl";

        // ------------------------------------------------------------------
        // Source, publish profiles, project registration
        // ------------------------------------------------------------------

        public static void RunStatic(Action<bool, string> expect, Action<string> block)
        {
            var root = RepoRoot();
            if (root == null)
            {
                block("Repository root (AnmolDristi\\AnmolDristi.csproj) was not found above the test binary.");
                return;
            }

            var app = Path.Combine(root, "AnmolDristi");
            var bll = Path.Combine(app, "ITSM", "BLL");

            // ---- source guards ----
            var notification = File.ReadAllText(Path.Combine(bll, "ItsmNotification.cs"));
            expect(
                !Contains(notification, "VmsPublicBaseUrl") && !Contains(notification, "VmsHelper")
                && !Contains(notification, "GetPublicBaseUrl"),
                "G-1 ItsmNotification has no reference to the VMS origin setting or VmsHelper");
            expect(
                Contains(notification, "\"ItsmPublicBaseUrl\"")
                && Contains(notification, "ItsmNotificationUrlRules"),
                "G-2 ItsmNotification reads ItsmPublicBaseUrl and delegates to ItsmNotificationUrlRules");

            var rules = File.ReadAllText(Path.Combine(bll, "ItsmNotificationUrlRules.cs"));
            expect(
                !Contains(rules, "using System.Web") && !Contains(rules, "ConfigurationManager.")
                && !Contains(rules, "AppSettings") && !Contains(rules, "VmsHelper")
                && !Contains(rules, "VmsPublicBaseUrl") && !Contains(rules, "HttpContext"),
                "G-3 ItsmNotificationUrlRules has no System.Web, ConfigurationManager, or VMS dependency");

            var offenders = new List<string>();
            foreach (var file in Directory.GetFiles(Path.Combine(app, "ITSM"), "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".cs" && ext != ".aspx" && ext != ".ascx" && ext != ".master" && ext != ".ashx")
                {
                    continue;
                }

                var text = File.ReadAllText(file);
                // The setting key and calls into VmsHelper are what could re-introduce
                // the fallback; a comment that merely names VmsHelper is not one.
                if (Contains(text, "VmsPublicBaseUrl") || Contains(text, "VmsHelper.")
                    || Contains(text, "GetPublicBaseUrl"))
                {
                    offenders.Add(file.Substring(app.Length + 1));
                }
            }

            expect(
                offenders.Count == 0,
                "G-4 no ITSM source or page reads the VMS origin setting or calls VmsHelper"
                + (offenders.Count == 0 ? string.Empty : " [" + string.Join(", ", offenders.ToArray()) + "]"));

            // ---- publish profiles ----
            var profiles = Path.Combine(app, "Properties", "PublishProfiles");
            const string expectedUat = @"D:\DeployPackages-UAT";
            const string expectedLive = @"D:\DeployPackages-LIVE";
            CheckProfile(expect, profiles, "UAT", expectedUat);
            CheckProfile(expect, profiles, "LIVE", expectedLive);

            var uatUrl = ProfileValue(Path.Combine(profiles, "UAT.pubxml"), "publishUrl");
            var liveUrl = ProfileValue(Path.Combine(profiles, "LIVE.pubxml"), "publishUrl");
            var localUrl = ProfileValue(Path.Combine(profiles, "LocalDeploy.pubxml"), "publishUrl");
            expect(
                AreMutuallyNonNested(uatUrl, liveUrl)
                && AreMutuallyNonNested(uatUrl, localUrl)
                && AreMutuallyNonNested(liveUrl, localUrl),
                "P-5 UAT, LIVE, and LocalDeploy publish to distinct directories with no ancestor of another in either direction");

            // The previous arrangement nested UAT and LIVE under LocalDeploy's
            // deletion root. That layout must fail the mutual non-nested check.
            const string previousLocal = @"D:\DeployPackages";
            const string previousUat = @"D:\DeployPackages\UAT";
            const string previousLive = @"D:\DeployPackages\LIVE";
            expect(
                !AreMutuallyNonNested(previousUat, previousLocal)
                && !AreMutuallyNonNested(previousLive, previousLocal)
                && IsSameOrAncestor(previousLocal, previousUat)
                && IsSameOrAncestor(previousLocal, previousLive),
                "P-5N the previous nested layout (D:\\DeployPackages\\UAT and \\LIVE under LocalDeploy) fails the mutual non-nested check");

            expect(
                File.Exists(Path.Combine(app, "Web.UAT.config")) && File.Exists(Path.Combine(app, "Web.LIVE.config"))
                && File.Exists(Path.Combine(app, "Web.Release.config")),
                "P-6 UAT and LIVE each have a matching Web.<profile>.config transform next to Web.config");

            // ---- project registration ----
            var project = XDocument.Load(Path.Combine(app, "AnmolDristi.csproj"));
            XNamespace ns = Msbuild;
            var includes = project.Descendants()
                .Where(e => e.Attribute("Include") != null)
                .Select(e => new { Kind = e.Name.LocalName, Path = e.Attribute("Include").Value, Element = e })
                .ToList();

            Func<string, string, bool> has = (kind, path) =>
                includes.Any(i => i.Kind == kind && string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase));

            expect(
                has("Compile", @"ITSM\BLL\ItsmNotificationUrlRules.cs"),
                "R-1 project compiles ItsmNotificationUrlRules.cs");
            expect(
                File.Exists(Path.Combine(bll, "ItsmNotificationUrlRules.cs")),
                "R-2 ItsmNotificationUrlRules.cs exists on disk");
            expect(
                has("None", @"Properties\PublishProfiles\UAT.pubxml")
                && has("None", @"Properties\PublishProfiles\LIVE.pubxml")
                && !has("None", @"Properties\PublishProfiles\Development.pubxml"),
                "R-3 project registers UAT.pubxml and LIVE.pubxml only (Development excluded from RC)");
            expect(
                !includes.Any(i => i.Path.IndexOf("LIVE_Deploy.pubxml", StringComparison.OrdinalIgnoreCase) >= 0),
                "R-4 the dangling LIVE_Deploy.pubxml reference is gone");
            var liveConfig = includes.FirstOrDefault(i => i.Kind == "None"
                && string.Equals(i.Path, "Web.LIVE.config", StringComparison.OrdinalIgnoreCase));
            var depends = liveConfig == null ? null : liveConfig.Element.Element(ns + "DependentUpon");
            expect(
                depends != null && depends.Value == "Web.config",
                "R-5 Web.LIVE.config is registered as a Web.config child so it is not published");
            expect(
                has("None", "Web.UAT.config") && has("None", "Web.Release.config")
                && has("None", "Web.LIVE.config")
                && !has("None", "Web.Development.config"),
                "R-6 Web.UAT.config, Web.LIVE.config, and Web.Release.config are registered; Web.Development.config is not");
            expect(
                !has("Compile", "ClaimAuditorRouting.cs")
                || File.Exists(Path.Combine(app, "ClaimAuditorRouting.cs")),
                "R-7 ClaimAuditorRouting.cs, when compiled, exists on disk");
        }

        private static void CheckProfile(Action<bool, string> expect, string dir, string name, string expectedUrl)
        {
            var path = Path.Combine(dir, name + ".pubxml");
            if (!File.Exists(path))
            {
                expect(false, "P-" + name + " " + name + ".pubxml exists");
                return;
            }

            var method = ProfileValue(path, "WebPublishMethod");
            var configuration = ProfileValue(path, "LastUsedBuildConfiguration");
            var platform = ProfileValue(path, "LastUsedPlatform");
            var precompile = ProfileValue(path, "PrecompileBeforePublish");
            var deleteExisting = ProfileValue(path, "DeleteExistingFiles");
            var url = ProfileValue(path, "publishUrl");
            expect(
                method == "FileSystem" && configuration == "Release" && platform == "Any CPU"
                && precompile == "True" && deleteExisting == "True"
                && string.Equals(url, expectedUrl, StringComparison.OrdinalIgnoreCase),
                "P-" + name + " " + name + ".pubxml is FileSystem, Release, Any CPU, precompiled, delete-existing, output " + expectedUrl);
        }

        private static string ProfileValue(string path, string element)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            XNamespace ns = Msbuild;
            var e = XDocument.Load(path).Descendants(ns + element).FirstOrDefault();
            return e == null ? null : e.Value.Trim();
        }

        /// <summary>
        /// True when neither path is null/empty, they differ, and neither is an
        /// ancestor of the other (either direction). Equal paths fail.
        /// </summary>
        internal static bool AreMutuallyNonNested(string pathA, string pathB)
        {
            if (string.IsNullOrWhiteSpace(pathA) || string.IsNullOrWhiteSpace(pathB))
            {
                return false;
            }

            if (string.Equals(NormalizeDirectory(pathA), NormalizeDirectory(pathB), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return !IsSameOrAncestor(pathA, pathB) && !IsSameOrAncestor(pathB, pathA);
        }

        /// <summary>
        /// True when <paramref name="possibleAncestor"/> is the same directory as
        /// <paramref name="possibleDescendant"/> or a parent of it (case-insensitive,
        /// trailing separators ignored).
        /// </summary>
        internal static bool IsSameOrAncestor(string possibleAncestor, string possibleDescendant)
        {
            if (string.IsNullOrWhiteSpace(possibleAncestor) || string.IsNullOrWhiteSpace(possibleDescendant))
            {
                return false;
            }

            var ancestor = NormalizeDirectory(possibleAncestor);
            var descendant = NormalizeDirectory(possibleDescendant);
            if (string.Equals(ancestor, descendant, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Require a directory boundary after the ancestor so that
            // D:\DeployPackages-UAT is not treated as under D:\DeployPackages.
            var prefix = ancestor + Path.DirectorySeparatorChar;
            return descendant.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeDirectory(string path)
        {
            var value = path.Trim().Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            return value.TrimEnd(Path.DirectorySeparatorChar);
        }

        // ------------------------------------------------------------------
        // Config transforms (real transform files, synthetic base XML)
        // ------------------------------------------------------------------

        public static void RunTransforms(Action<bool, string> expect, Action<string> block)
        {
            var root = RepoRoot();
            if (root == null)
            {
                block("Repository root was not found above the test binary.");
                return;
            }

            var release = Path.Combine(root, "AnmolDristi", "Web.Release.config");
            var uat = Path.Combine(root, "AnmolDristi", "Web.UAT.config");
            var live = Path.Combine(root, "AnmolDristi", "Web.LIVE.config");

            const string localDev = "http://localhost:53713";
            const string staleVms = "https://base-vms.example.invalid";

            // X-1 / X-2 Release
            var r1 = Apply(Base(true, localDev), release);
            expect(Values(r1, Key).Count == 0, "X-1 Release removes an ItsmPublicBaseUrl inherited from the base file");
            var r2 = Apply(Base(true, null), release);
            expect(Values(r2, Key).Count == 0, "X-2 Release on a base without the key applies cleanly and adds none");
            expect(
                Values(r1, "VmsPublicBaseUrl").SequenceEqual(new[] { LiveOrigin })
                && Values(r2, "VmsPublicBaseUrl").SequenceEqual(new[] { LiveOrigin }),
                "X-3 Release still sets VmsPublicBaseUrl to the LIVE host exactly as before (unchanged)");
            expect(
                Values(r1, "Other").SequenceEqual(new[] { "keep" })
                && r1.SelectSingleNode("/configuration/system.web/compilation").Attributes["debug"] == null,
                "X-4 Release keeps unrelated keys and still strips compilation debug");

            // X-5 Release then UAT
            foreach (var withKey in new[] { true, false })
            {
                var d = Apply(Base(true, withKey ? localDev : null), release, uat);
                expect(
                    Values(d, Key).SequenceEqual(new[] { UatOrigin }),
                    "X-5 Release then UAT yields exactly one ItsmPublicBaseUrl = Appsuat when the base key "
                    + (withKey ? "exists" : "is absent"));
                expect(
                    Values(d, "VmsPublicBaseUrl").SequenceEqual(new[] { UatOrigin }),
                    "X-6 Release then UAT keeps the existing VmsPublicBaseUrl = Appsuat transform ("
                    + (withKey ? "key existed" : "key absent") + ")");
            }

            // X-7 Release then LIVE
            foreach (var withKey in new[] { true, false })
            {
                var d = Apply(Base(true, withKey ? localDev : null), release, live);
                expect(
                    Values(d, Key).SequenceEqual(new[] { LiveOrigin }),
                    "X-7 Release then LIVE yields exactly one ItsmPublicBaseUrl = LIVE when the base key "
                    + (withKey ? "exists" : "is absent"));
                expect(
                    Values(d, "VmsPublicBaseUrl").SequenceEqual(new[] { LiveOrigin }),
                    "X-8 Release then LIVE leaves VmsPublicBaseUrl at the Release (LIVE) value ("
                    + (withKey ? "key existed" : "key absent") + ")");
            }

            // X-9 UAT and LIVE standalone, key present with another value and absent
            foreach (var withKey in new[] { true, false })
            {
                var du = Apply(Base(true, withKey ? "https://wrong.example.invalid" : null), uat);
                var dl = Apply(Base(true, withKey ? "https://wrong.example.invalid" : null), live);
                expect(
                    Values(du, Key).SequenceEqual(new[] { UatOrigin }),
                    "X-9 UAT transform alone is correct when the key " + (withKey ? "exists with another value" : "is absent"));
                expect(
                    Values(dl, Key).SequenceEqual(new[] { LiveOrigin }),
                    "X-10 LIVE transform alone is correct when the key " + (withKey ? "exists with another value" : "is absent"));
                expect(
                    Values(dl, "VmsPublicBaseUrl").SequenceEqual(new[] { staleVms }),
                    "X-11 LIVE transform does not touch VmsPublicBaseUrl ("
                    + (withKey ? "key existed" : "key absent") + ")");
            }

            // X-12 idempotent
            var twice = Apply(Base(true, null), release, uat, uat);
            expect(
                Values(twice, Key).SequenceEqual(new[] { UatOrigin }),
                "X-12 applying the UAT transform twice still yields exactly one key");
            var liveTwice = Apply(Base(true, localDev), release, live, live);
            expect(
                Values(liveTwice, Key).SequenceEqual(new[] { LiveOrigin }),
                "X-13 applying the LIVE transform twice still yields exactly one key");

            // X-14 no cross-environment leak (UAT vs LIVE only in this RC)
            var uatDoc = Apply(Base(true, null), release, uat);
            var liveDoc = Apply(Base(true, null), release, live);
            expect(
                !Values(uatDoc, Key).Contains(LiveOrigin) && !Values(liveDoc, Key).Contains(UatOrigin),
                "X-14 the UAT result never carries the LIVE ITSM origin and the LIVE result never carries the UAT one");

            expect(
                Values(uatDoc, "ItsmNotificationMode").SequenceEqual(new[] { "Test" }),
                "X-15 Release then UAT sets ItsmNotificationMode to Test");
            expect(
                Values(uatDoc, "ItsmNotificationTestRequesterEmail").SequenceEqual(new[] { "dgtlautomation@anmolindustries.com" })
                && Values(uatDoc, "ItsmNotificationTestExecutorEmail").SequenceEqual(new[] { "apps.support@anmolindustries.com" }),
                "X-16 Release then UAT sets the requester and executor test mailboxes");
            expect(
                Values(liveDoc, "ItsmNotificationMode").SequenceEqual(new[] { "Live" })
                && Values(liveDoc, "ItsmNotificationTestRequesterEmail").Count == 0
                && Values(liveDoc, "ItsmNotificationTestExecutorEmail").Count == 0,
                "X-17 Release then LIVE sets ItsmNotificationMode to Live and removes both test mailboxes");

            var withTestMode = Base(true, null)
                .Replace(
                    "</appSettings>",
                    "<add key=\"ItsmNotificationMode\" value=\"Test\" />"
                    + "<add key=\"ItsmNotificationTestRequesterEmail\" value=\"dgtlautomation@anmolindustries.com\" />"
                    + "<add key=\"ItsmNotificationTestExecutorEmail\" value=\"apps.support@anmolindustries.com\" />"
                    + "</appSettings>");
            var stripped = Apply(withTestMode, release);
            expect(
                Values(stripped, "ItsmNotificationMode").Count == 0
                && Values(stripped, "ItsmNotificationTestRequesterEmail").Count == 0
                && Values(stripped, "ItsmNotificationTestExecutorEmail").Count == 0,
                "X-18 Release removes a Test mode and both test mailboxes inherited from the base file");
            var liveOverTest = Apply(withTestMode, release, live);
            expect(
                Values(liveOverTest, "ItsmNotificationMode").SequenceEqual(new[] { "Live" })
                && Values(liveOverTest, "ItsmNotificationTestRequesterEmail").Count == 0
                && Values(liveOverTest, "ItsmNotificationTestExecutorEmail").Count == 0,
                "X-19 Release then LIVE does not keep a Test mode inherited from the base file");
        }

        private static string Base(bool withVms, string itsmValue)
        {
            var settings = "<add key=\"Other\" value=\"keep\" />";
            if (withVms)
            {
                settings += "<add key=\"VmsPublicBaseUrl\" value=\"https://base-vms.example.invalid\" />";
            }

            if (itsmValue != null)
            {
                settings += "<add key=\"ItsmPublicBaseUrl\" value=\"" + itsmValue + "\" />";
            }

            return "<?xml version=\"1.0\" encoding=\"utf-8\"?><configuration><appSettings>" + settings
                + "</appSettings><system.web><compilation debug=\"true\" targetFramework=\"4.8\" /></system.web></configuration>";
        }

        private static XmlTransformableDocument Apply(string baseXml, params string[] transformFiles)
        {
            var doc = new XmlTransformableDocument();
            doc.PreserveWhitespace = true;
            doc.LoadXml(baseXml);
            foreach (var file in transformFiles)
            {
                using (var transformation = new XmlTransformation(file))
                {
                    if (!transformation.Apply(doc))
                    {
                        throw new InvalidOperationException("Transform did not apply: " + Path.GetFileName(file));
                    }
                }
            }

            return doc;
        }

        private static List<string> Values(System.Xml.XmlDocument doc, string key)
        {
            var result = new List<string>();
            var nodes = doc.SelectNodes("/configuration/appSettings/add[@key='" + key + "']");
            foreach (System.Xml.XmlNode node in nodes)
            {
                var attribute = node.Attributes["value"];
                result.Add(attribute == null ? string.Empty : attribute.Value);
            }

            return result;
        }

        private static bool Contains(string text, string value)
        {
            return text.IndexOf(value, StringComparison.Ordinal) >= 0;
        }

        /// <summary>Walks up from the test binary to the folder holding AnmolDristi\AnmolDristi.csproj.</summary>
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "AnmolDristi", "AnmolDristi.csproj"))
                    && Directory.Exists(Path.Combine(dir.FullName, "tests")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            return null;
        }
    }
}
