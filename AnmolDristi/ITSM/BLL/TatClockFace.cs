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

        /// <summary>Business-hour length of the dial. Null when the face has no scale.</summary>
        public double? WindowHours { get; private set; }

        public bool HasScale
        {
            get { return ShowHand && WindowHours.HasValue && WindowHours.Value > 0; }
        }

        public string TraversedText
        {
            get
            {
                if (!HasScale)
                {
                    return string.Empty;
                }

                return FormatHours(ConsumedFraction * WindowHours.Value) + "h";
            }
        }

        public string MarkText(int index, int marks)
        {
            if (!WindowHours.HasValue || marks <= 0)
            {
                return string.Empty;
            }

            return FormatHours(WindowHours.Value * index / marks);
        }

        /// <summary>
        /// Index of the last scale mark the hand has reached.
        /// A full window returns -1 so the start mark is not treated as the end.
        /// </summary>
        public int HotMajor(int majors)
        {
            if (!HasScale || majors <= 0 || ConsumedFraction >= 0.995)
            {
                return -1;
            }

            var index = (int)Math.Floor((ConsumedFraction * majors) + 0.0001);
            if (index < 0)
            {
                return 0;
            }

            if (index >= majors)
            {
                return majors - 1;
            }

            return index;
        }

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
                ShowHand = false,
                WindowHours = windowBusinessHours.HasValue && windowBusinessHours.Value > 0
                    ? windowBusinessHours
                    : null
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
                ShowHand = true,
                WindowHours = windowBusinessHours.HasValue && windowBusinessHours.Value > 0
                    ? windowBusinessHours
                    : null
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
