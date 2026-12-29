// ========================================================================
// When: 2026-12-28
// What: Pure input rules and texts for SKU and tare weight requests.
// Why:  The popup, the service and the tests must agree on what is a valid
//       SKU name and tare weight. dbo.MST_Brand_SKU keeps both as text
//       (SKU_name, SKU_details1), so they are normalized here.
// Language level: C# 5 compatible. No EF, no System.Web.
// ========================================================================

using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    public static class SkuRequestRules
    {
        public const string KindNewSku = "NewSku";
        public const string KindTareCorrection = "TareCorrection";

        public const string FinalApproved = "Approved";
        public const string FinalRejected = "Rejected";

        /// <summary>Category under which these tickets are raised (deployment script).</summary>
        public const string CategoryName = "SKU Master Data";

        /// <summary>Audit action written when the SKU master was changed.</summary>
        public const string AppliedAuditAction = "SkuMasterApplied";

        /// <summary>Lock shared with dbo.usp_ApplyApprovedSkuRequest.</summary>
        public const string LockName = "ITSM.SkuMaster";

        public const int OrientationMax = 50;
        public const int ReasonMax = 500;
        public const int TitleMax = 200;

        /// <summary>
        /// A new SKU within this many grams of an active SKU on the same brand
        /// is a near match. The request is still allowed. Same brand name on
        /// another plant, line or category is a different brand record.
        /// </summary>
        public const decimal NearMatchGrams = 0.10m;

        private const decimal LargestWeight = 1000000m;

        public static bool IsKnownKind(string kind)
        {
            return string.Equals(kind, KindNewSku, StringComparison.Ordinal)
                || string.Equals(kind, KindTareCorrection, StringComparison.Ordinal);
        }

        /// <summary>SKU name: the pack weight in grams, up to four decimals.</summary>
        public static bool TryParseSkuWeight(string text, out decimal weight, out string skuName, out string error)
        {
            skuName = null;
            if (!TryParse(text, 4, "SKU name", out weight, out error))
            {
                return false;
            }

            skuName = weight.ToString("0.####", CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>Packet tare weight in grams, up to two decimals.</summary>
        public static bool TryParseTare(string text, out decimal tare, out string error)
        {
            return TryParse(text, 2, "Packet tare weight", out tare, out error);
        }

        /// <summary>
        /// The tare is the empty packet. It must be lighter than the pack,
        /// otherwise the net weight cannot be the product weight.
        /// Returns null when the tare is allowed.
        /// </summary>
        public static string TareLighterThanPackError(decimal tare, decimal packWeight)
        {
            if (packWeight <= 0m)
            {
                return "The SKU weight could not be read, so the tare weight cannot be checked.";
            }

            if (tare >= packWeight)
            {
                return "Packet tare weight must be less than the SKU weight of "
                    + packWeight.ToString("0.####", CultureInfo.InvariantCulture) + " g.";
            }

            return null;
        }

        /// <summary>
        /// True when the two pack weights are different, and no more than
        /// NearMatchGrams apart. An exact match is a duplicate, not a near match.
        /// </summary>
        public static bool IsNearMatch(decimal requestedWeight, decimal existingWeight)
        {
            var difference = Math.Abs(requestedWeight - existingWeight);
            return difference > 0m && difference <= NearMatchGrams;
        }

        /// <summary>Reads the pack weight stored as the SKU name.</summary>
        public static bool TryReadPackWeight(string skuName, out decimal packWeight)
        {
            string name;
            string error;
            return TryParseSkuWeight(skuName, out packWeight, out name, out error);
        }

        /// <summary>
        /// Tare weight as stored in SKU_details1. Missing, zero, negative and
        /// text values all count as "no tare weight" and return 0.
        /// </summary>
        public static decimal ReadMasterWeight(string stored)
        {
            decimal value;
            return decimal.TryParse(
                    stored == null ? null : stored.Trim(),
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out value)
                ? value
                : 0m;
        }

        public static string Grams(decimal? value)
        {
            return (value ?? 0m).ToString("0.00", CultureInfo.InvariantCulture) + " g";
        }

        public static string Title(string kind, string skuName, string brandName)
        {
            var text = (kind == KindTareCorrection ? "Tare weight for SKU " : "New SKU ")
                + skuName + " g - " + (brandName ?? string.Empty).Trim();
            return text.Length <= TitleMax ? text : text.Substring(0, TitleMax);
        }

        /// <summary>What was changed, for the resolution text and the audit trail.</summary>
        public static string AppliedText(
            string kind, string skuName, string brandName, string skuId, decimal? oldTare, decimal newTare)
        {
            if (kind == KindTareCorrection)
            {
                return "Tare weight of SKU " + skuName + " g (" + skuId + ") for " + brandName
                    + " changed from " + Grams(oldTare) + " to " + Grams(newTare) + ".";
            }

            return "SKU " + skuName + " g (" + skuId + ") added to the SKU master for " + brandName
                + " with a packet tare weight of " + Grams(newTare) + ".";
        }

        public static string OptionalTextError(string text, int max, string label)
        {
            return text != null && text.Trim().Length > max
                ? label + " must be " + max + " characters or fewer."
                : null;
        }

        private static bool TryParse(string text, int decimals, string label, out decimal value, out string error)
        {
            value = 0m;
            error = null;
            var trimmed = text == null ? string.Empty : text.Trim();
            if (trimmed.Length == 0)
            {
                error = label + " is required.";
                return false;
            }

            decimal parsed;
            if (!decimal.TryParse(trimmed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsed))
            {
                error = label + " must be a number in grams, for example 36.5. Do not type the unit.";
                return false;
            }

            if (parsed <= 0m)
            {
                error = label + " must be more than 0.";
                return false;
            }

            if (parsed >= LargestWeight)
            {
                error = label + " is too large.";
                return false;
            }

            if (decimal.Round(parsed, decimals) != parsed)
            {
                error = label + " can have at most " + decimals + " decimals.";
                return false;
            }

            value = parsed;
            return true;
        }
    }
}
