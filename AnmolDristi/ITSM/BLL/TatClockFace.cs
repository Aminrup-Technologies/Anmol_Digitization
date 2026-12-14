// ========================================================================
// When: 2026-12-14
// What: Dial reading for one TAT card. The hand marks how much of the
//       business-hour window has been used. The centre figure is the
//       hours still left, or the measured hours once the clock has stopped.
// Why:  A wall-clock second hand would count nights and weekends. The
//       page draws this face from the SLA window already calculated.
// ========================================================================

using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class TatClockFace
    {
        private TatClockFace()
        {
        }

        public string State { get; private set; }

        public string Figure { get; private set; }

        public string Unit { get; private set; }

        /// <summary>0 is the start of the window. 1 is the whole window used.</summary>
        public double ConsumedFraction { get; private set; }

        public bool ShowHand { get; private set; }

        public static TatClockFace NotStarted()
        {
            return new TatClockFace
            {
                State = "not-started",
                Figure = "—",
                Unit = "Not started",
                ConsumedFraction = 0,
                ShowHand = false
            };
        }

        public static TatClockFace Paused()
        {
            return new TatClockFace
            {
                State = "paused",
                Figure = "Paused",
                Unit = "clock held",
                ConsumedFraction = 0,
                ShowHand = false
            };
        }

        public static TatClockFace Running(string breachState, double? remainingBusinessHours, double? windowBusinessHours)
        {
            var face = new TatClockFace
            {
                State = StateFor(breachState, remainingBusinessHours),
                Figure = remainingBusinessHours.HasValue ? FormatHours(remainingBusinessHours.Value) : "—",
                Unit = "hours left",
                ConsumedFraction = 0,
                ShowHand = false
            };

            if (remainingBusinessHours.HasValue && remainingBusinessHours.Value <= 0)
            {
                face.ConsumedFraction = 1;
                face.ShowHand = true;
                face.State = "breached";
                return face;
            }

            if (!remainingBusinessHours.HasValue
                || !windowBusinessHours.HasValue
                || windowBusinessHours.Value <= 0)
            {
                return face;
            }

            var left = remainingBusinessHours.Value / windowBusinessHours.Value;
            if (left < 0)
            {
                left = 0;
            }
            else if (left > 1)
            {
                left = 1;
            }

            face.ConsumedFraction = 1 - left;
            face.ShowHand = true;
            return face;
        }

        public static TatClockFace Stopped(string breachState)
        {
            var breached = IsBreached(breachState);
            return new TatClockFace
            {
                State = breached ? "breached" : "done",
                Figure = breached ? "Late" : "Met",
                Unit = breached ? "breached" : "on time",
                ConsumedFraction = 1,
                ShowHand = true
            };
        }

        public static TatClockFace Measured(double businessHours, string breachState, double? windowBusinessHours)
        {
            var breached = IsBreached(breachState);
            var consumed = 1d;
            if (windowBusinessHours.HasValue && windowBusinessHours.Value > 0)
            {
                consumed = businessHours <= 0 ? 0 : businessHours / windowBusinessHours.Value;
                if (consumed < 0)
                {
                    consumed = 0;
                }
                else if (consumed > 1)
                {
                    consumed = 1;
                }
            }

            return new TatClockFace
            {
                State = breached ? "breached" : "done",
                Figure = FormatHours(businessHours),
                Unit = "hrs used",
                ConsumedFraction = consumed,
                ShowHand = true
            };
        }

        private static string StateFor(string breachState, double? remainingBusinessHours)
        {
            if (IsBreached(breachState) || (remainingBusinessHours.HasValue && remainingBusinessHours.Value <= 0))
            {
                return "breached";
            }

            if (string.Equals(breachState, "Warning", StringComparison.OrdinalIgnoreCase))
            {
                return "at-risk";
            }

            return "on-track";
        }

        private static bool IsBreached(string breachState)
        {
            return string.Equals(breachState, "Breached", StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatHours(double hours)
        {
            if (hours <= 0)
            {
                return "0";
            }

            return hours.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
