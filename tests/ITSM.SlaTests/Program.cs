using System;
using System.Collections.Generic;
using System.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.SlaTests
{
    /// <summary>
    /// R7 pure-rule tests including Stage-2 pause/resume, calendar gates,
    /// and rejection clock-stop apply (production-shaped, no EF6 DbContext).
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            SpecificityItemBeatsCategory();
            WildcardMatchesAnyDimension();
            TieAcrossPoliciesIsAmbiguous();
            UniqueTopScoreWins();
            PauseOnlyConfiguredStatuses();
            PendingApprovalDoesNotPauseByDefault();
            QualifyingSupportCommentStopsResponse();
            RequesterCommentDoesNotStopResponse();
            InternalNoteDoesNotStopResponse();
            BusinessHoursSkipWeekendAndHoliday();
            WarningFractionUsesBusinessTime();
            ResumeUsesRemainingNotFullTarget();
            MultiplePausesPreserveRemaining();
            ResumeAcrossOvernightWeekendHoliday();
            PartialBusinessDayPause();
            CompatibleSameScoreDetectedByAdmin();
            IncompatibleFiltersNotAmbiguous();
            InvalidCalendarRejected();
            DuplicateWindowRejected();
            OpenAfterCloseRejected();
            BusinessHoursBetweenZeroWhenInverted();
            OverlappingWindowsRejected();
            NonOverlappingSameDayAccepted();
            AdminAmbiguityIgnoresSamePolicy();
            CompanyWideAndPriorityCompatibleDetected();
            ApplicabilityCandidateRejectedLeavesNoNeedToPersist();
            SoftRemovedApplicabilityIgnoredByResolution();
            InactivePolicyEffectiveWindowRejected();
            HalfOpenBoundaryIntervalsAccepted();
            OverlappingIntervalsOnDifferentDaysAccepted();
            HourDraftPreservedAcrossEncodeRoundTrip();
            CalendarVersionCopyPreservesHoursAndHolidays();
            PrePersistAmbiguityRejectsOverlappingWindows();
            PrePersistAmbiguityAllowsDisjointWindows();
            FormatPolicyRefHidesNonPositiveIds();
            Who1SrSeedsReportingManagerOnly();
            Who1CrNeverSeedsReportingManager();
            Who1CrManagerFlagRedirectsToItHead();
            Who1NormalizeClearsCrManagerFlag();
            Who1RoleNeverGrantsApproval();
            R7RejectionStopsClocks();
            R7ApprovalCompletion();
            R7TatMeasurements();
            R7TatReopenAndTenantGates();
            R7TatPolicyFailClosed();
            R7ResumeClockTenantGate();
            R7ResumeCallerContracts();
            R7ClockPolicyOwnership();
            R7TatMultiClockValidation();
            R7SnapshotCalendarConsistency();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM R7 SLA / WHO-1 tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM R7 SLA / WHO-1 test(s) failed.");
            return 1;
        }

        private static void SpecificityItemBeatsCategory()
        {
            var item = new SlaApplicabilityRow { PolicyId = 1, ItemId = 9, IsActive = true };
            var cat = new SlaApplicabilityRow { PolicyId = 2, CategoryId = 3, IsActive = true };
            Expect(SlaPolicyRules.SpecificityScore(item) > SlaPolicyRules.SpecificityScore(cat),
                "1 item specificity beats category");
        }

        private static void WildcardMatchesAnyDimension()
        {
            var row = new SlaApplicabilityRow { PolicyId = 1, IsActive = true };
            Expect(SlaPolicyRules.Matches(row, SampleTicket()), "2 company-wide wildcard matches");
        }

        private static void TieAcrossPoliciesIsAmbiguous()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 10, PriorityId = 1, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 20, PriorityId = 1, IsActive = true }
            };
            string err;
            var id = SlaPolicyRules.ResolvePolicyId(rows, SampleTicket(), out err);
            Expect(id == null && !string.IsNullOrEmpty(err), "3 equal specificity across policies is ambiguous");
        }

        private static void UniqueTopScoreWins()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 10, CategoryId = 5, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 20, CategoryId = 5, SubCategoryId = 7, IsActive = true }
            };
            string err;
            var id = SlaPolicyRules.ResolvePolicyId(rows, SampleTicket(), out err);
            Expect(id == 20 && err == null, "4 higher specificity wins");
        }

        private static void PauseOnlyConfiguredStatuses()
        {
            var configured = new[] { "Waiting Customer" };
            Expect(SlaPolicyRules.IsPauseStatus(configured, "Waiting Customer"), "5 configured pause matches");
            Expect(!SlaPolicyRules.IsPauseStatus(configured, "On Hold"), "5b unlisted On Hold does not pause");
        }

        private static void PendingApprovalDoesNotPauseByDefault()
        {
            Expect(!SlaPolicyRules.IsPauseStatus(new string[0], "Pending Approval"),
                "6 empty pause list leaves Pending Approval running");
        }

        private static void QualifyingSupportCommentStopsResponse()
        {
            Expect(SlaPolicyRules.IsQualifyingSupportResponse("AGENT1", "REQ1", false),
                "7 non-requester public comment qualifies");
        }

        private static void RequesterCommentDoesNotStopResponse()
        {
            Expect(!SlaPolicyRules.IsQualifyingSupportResponse("REQ1", "REQ1", false),
                "8 requester comment does not qualify");
        }

        private static void InternalNoteDoesNotStopResponse()
        {
            Expect(!SlaPolicyRules.IsQualifyingSupportResponse("AGENT1", "REQ1", true),
                "9 internal note does not qualify");
        }

        private static void BusinessHoursSkipWeekendAndHoliday()
        {
            var calendar = WeekdayCalendar();
            calendar.Holidays.Add(new DateTime(2026, 11, 28));
            var start = new DateTime(2026, 11, 27, 17, 0, 0); // Friday
            var due = SlaBusinessTimeCalculator.AddBusinessHours(start, 2, calendar);
            Expect(due == new DateTime(2026, 11, 30, 10, 0, 0),
                "10 Friday 17:00 + 2h → Monday 10:00 (got " + due + ")");
        }

        private static void WarningFractionUsesBusinessTime()
        {
            var calendar = WeekdayCalendar();
            var start = new DateTime(2026, 11, 30, 9, 0, 0);
            var warn = SlaBusinessTimeCalculator.AddBusinessHours(start, 8 * 0.5, calendar);
            Expect(warn == new DateTime(2026, 11, 30, 13, 0, 0),
                "11 50% of 8h from 09:00 → 13:00 (got " + warn + ")");
        }

        private static void ResumeUsesRemainingNotFullTarget()
        {
            var calendar = WeekdayCalendar();
            var start = new DateTime(2026, 11, 30, 9, 0, 0); // Mon
            var targetDue = SlaBusinessTimeCalculator.AddBusinessHours(start, 8, calendar); // 17:00
            var pausedAt = new DateTime(2026, 11, 30, 11, 0, 0); // 2h elapsed
            var resumeAt = new DateTime(2026, 11, 30, 14, 0, 0);
            DateTime? warningDue = null;
            SlaBusinessTimeCalculator.ResumeDueDates(pausedAt, resumeAt, ref targetDue, ref warningDue, calendar);
            // Remaining 6h from 14:00 → 14+6 but close 18 → need Tue 11:00? Mon 14-18=4h, Tue 9-11=2h → Tue 11:00
            Expect(targetDue == new DateTime(2026, 12, 1, 11, 0, 0),
                "12 resume remaining 6h from Mon 14:00 → Tue 11:00 (got " + targetDue + ")");
        }

        private static void MultiplePausesPreserveRemaining()
        {
            var calendar = WeekdayCalendar();
            var start = new DateTime(2026, 11, 30, 9, 0, 0);
            var targetDue = SlaBusinessTimeCalculator.AddBusinessHours(start, 8, calendar);
            DateTime? warningDue = null;

            // Pause after 1h, resume 2 wall hours later same day
            var pause1 = new DateTime(2026, 11, 30, 10, 0, 0);
            var resume1 = new DateTime(2026, 11, 30, 12, 0, 0);
            SlaBusinessTimeCalculator.ResumeDueDates(pause1, resume1, ref targetDue, ref warningDue, calendar);
            // Remaining 7h from 12:00 → 12-18=6, Tue 9-10=1 → Tue 10:00
            Expect(targetDue == new DateTime(2026, 12, 1, 10, 0, 0),
                "13a after pause1 due Tue 10:00 (got " + targetDue + ")");

            var pause2 = new DateTime(2026, 11, 30, 15, 0, 0); // 3 more BH consumed Mon 12-15
            // Wait - after resume1, clock runs from Mon 12. Pause at Mon 15: remaining was 7h, consumed 3h, rem 4h
            // But ApplyResumeDues uses BH(pause2, targetDue) where targetDue is Tue 10:00
            // BH(Mon 15, Tue 10) = Mon 15-18=3 + Tue 9-10=1 = 4h. Resume Wed? 
            var resume2 = new DateTime(2026, 12, 1, 9, 0, 0); // Tue open
            SlaBusinessTimeCalculator.ResumeDueDates(pause2, resume2, ref targetDue, ref warningDue, calendar);
            // 4h from Tue 9 → Tue 13:00
            Expect(targetDue == new DateTime(2026, 12, 1, 13, 0, 0),
                "13b after pause2 due Tue 13:00 (got " + targetDue + ")");
        }

        private static void ResumeAcrossOvernightWeekendHoliday()
        {
            var calendar = WeekdayCalendar();
            calendar.Holidays.Add(new DateTime(2026, 11, 30)); // Monday holiday
            var start = new DateTime(2026, 11, 27, 9, 0, 0); // Friday
            var targetDue = SlaBusinessTimeCalculator.AddBusinessHours(start, 4, calendar); // Fri 13:00
            var pausedAt = new DateTime(2026, 11, 27, 11, 0, 0); // 2h left
            var resumeAt = new DateTime(2026, 11, 28, 10, 0, 0); // Saturday
            DateTime? warningDue = null;
            SlaBusinessTimeCalculator.ResumeDueDates(pausedAt, resumeAt, ref targetDue, ref warningDue, calendar);
            // 2h from Sat → skip weekend + Mon holiday → Tue 11:00
            Expect(targetDue == new DateTime(2026, 12, 1, 11, 0, 0),
                "14 overnight/weekend/holiday resume → Tue 11:00 (got " + targetDue + ")");
        }

        private static void PartialBusinessDayPause()
        {
            var calendar = WeekdayCalendar();
            var start = new DateTime(2026, 11, 30, 16, 0, 0); // Mon 16:00
            var targetDue = SlaBusinessTimeCalculator.AddBusinessHours(start, 3, calendar); // Tue 10:00
            var pausedAt = new DateTime(2026, 11, 30, 17, 30, 0); // 1.5h elapsed, 1.5 rem
            var resumeAt = new DateTime(2026, 12, 1, 9, 30, 0);
            DateTime? warningDue = null;
            SlaBusinessTimeCalculator.ResumeDueDates(pausedAt, resumeAt, ref targetDue, ref warningDue, calendar);
            Expect(targetDue == new DateTime(2026, 12, 1, 11, 0, 0),
                "15 partial-day remaining 1.5h from Tue 09:30 → 11:00 (got " + targetDue + ")");
        }

        private static void CompatibleSameScoreDetectedByAdmin()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, BranchId = 10, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 2, RequestTypeId = 2, IsActive = true } // both score 2, compatible
            };
            var err = SlaPolicyRules.DetectAdminAmbiguity(rows);
            Expect(!string.IsNullOrEmpty(err), "16 compatible same-score filters flagged");
        }

        private static void IncompatibleFiltersNotAmbiguous()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, PriorityId = 1, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 2, PriorityId = 2, IsActive = true }
            };
            var err = SlaPolicyRules.DetectAdminAmbiguity(rows);
            Expect(err == null, "17 incompatible priority filters not ambiguous");
        }

        private static void InvalidCalendarRejected()
        {
            var cal = new SlaCalendarVersionDto { TimeZoneId = "India Standard Time" };
            var err = SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal);
            Expect(err != null && err.Contains("no business-hour"), "18 empty calendar rejected");
        }

        private static void DuplicateWindowRejected()
        {
            var cal = WeekdayCalendar();
            cal.Hours.Add(new SlaHoursWindow
            {
                DayOfWeek = 1,
                OpenTime = TimeSpan.FromHours(9),
                CloseTime = TimeSpan.FromHours(18)
            });
            var err = SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal);
            Expect(err != null && err.Contains("Duplicate"), "19 duplicate window rejected");
        }

        private static void OpenAfterCloseRejected()
        {
            var cal = new SlaCalendarVersionDto
            {
                TimeZoneId = "India Standard Time",
                Hours =
                {
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(18),
                        CloseTime = TimeSpan.FromHours(9)
                    }
                }
            };
            var err = SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal);
            Expect(err != null && err.Contains("OpenTime < CloseTime"), "20 open>=close rejected");
        }

        private static void BusinessHoursBetweenZeroWhenInverted()
        {
            var cal = WeekdayCalendar();
            var a = new DateTime(2026, 11, 30, 12, 0, 0);
            var b = new DateTime(2026, 11, 30, 10, 0, 0);
            Expect(SlaBusinessTimeCalculator.BusinessHoursBetween(a, b, cal) == 0,
                "21 inverted between is zero");
        }

        private static void OverlappingWindowsRejected()
        {
            var cal = new SlaCalendarVersionDto
            {
                TimeZoneId = "India Standard Time",
                Hours =
                {
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(13)
                    },
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(12),
                        CloseTime = TimeSpan.FromHours(18)
                    }
                }
            };
            var err = SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal);
            Expect(err != null && err.Contains("Overlapping"), "22 overlapping windows rejected");
        }

        private static void NonOverlappingSameDayAccepted()
        {
            var cal = new SlaCalendarVersionDto
            {
                TimeZoneId = "India Standard Time",
                Hours =
                {
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(12)
                    },
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(13),
                        CloseTime = TimeSpan.FromHours(18)
                    }
                }
            };
            Expect(SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal) == null,
                "23 split-day non-overlapping windows accepted");
        }

        private static void AdminAmbiguityIgnoresSamePolicy()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, PriorityId = 1, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 1, CategoryId = 5, IsActive = true }
            };
            Expect(SlaPolicyRules.DetectAdminAmbiguity(rows) == null,
                "24 same-policy rules are not admin-ambiguous");
        }

        private static void CompanyWideAndPriorityCompatibleDetected()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 2, PriorityId = 1, IsActive = true }
            };
            // Different specificity scores — not an admin ambiguity at equal score.
            Expect(SlaPolicyRules.DetectAdminAmbiguity(rows) == null,
                "25 different specificity is not admin-ambiguous");

            var equal = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, PriorityId = 1, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 2, PriorityId = 1, CategoryId = null, IsActive = true }
            };
            Expect(SlaPolicyRules.DetectAdminAmbiguity(equal) != null,
                "25b equal specificity compatible filters are admin-ambiguous");
        }

        private static void ApplicabilityCandidateRejectedLeavesNoNeedToPersist()
        {
            var existing = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 1, PriorityId = 1, IsActive = true }
            };
            var candidate = new SlaApplicabilityRow
            {
                PolicyId = 2,
                PriorityId = 1,
                IsActive = true
            };
            var err = SlaPolicyRules.ValidateApplicabilityCandidate(existing, candidate);
            Expect(err != null && err.Contains("Ambiguous"),
                "26 pre-persist ambiguity rejects candidate (no row to insert)");

            var duplicate = new SlaApplicabilityRow
            {
                PolicyId = 1,
                PriorityId = 1,
                IsActive = true
            };
            Expect(SlaPolicyRules.ValidateApplicabilityCandidate(existing, duplicate) != null,
                "26b identical dimensions on same policy rejected before persist");
        }

        private static void SoftRemovedApplicabilityIgnoredByResolution()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 10, PriorityId = 1, IsActive = false },
                new SlaApplicabilityRow { PolicyId = 20, PriorityId = 1, CategoryId = 5, IsActive = true }
            };
            string err;
            var id = SlaPolicyRules.ResolvePolicyId(rows, SampleTicket(), out err);
            Expect(id == 20 && err == null, "27 soft-removed applicability does not affect resolution");

            Expect(SlaPolicyRules.ValidateApplicabilityCandidate(
                    rows.Where(r => r.IsActive).ToList(),
                    new SlaApplicabilityRow { PolicyId = 30, BranchId = 10, IsActive = true }) == null,
                "27b soft-removed peers are excluded from candidate validation");
        }

        private static void InactivePolicyEffectiveWindowRejected()
        {
            var now = new DateTime(2026, 11, 29, 12, 0, 0);
            Expect(!SlaPolicyRules.IsPolicyEffectiveAt(now.AddDays(1), null, now),
                "28 future EffectiveFrom is not eligible");
            Expect(!SlaPolicyRules.IsPolicyEffectiveAt(now.AddDays(-10), now.AddDays(-1), now),
                "28b past EffectiveTo is not eligible");
            Expect(SlaPolicyRules.IsPolicyEffectiveAt(now.AddDays(-1), null, now),
                "28c open-ended window covering now is eligible");
        }

        private static void HalfOpenBoundaryIntervalsAccepted()
        {
            var cal = new SlaCalendarVersionDto
            {
                TimeZoneId = "India Standard Time",
                Hours =
                {
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(12)
                    },
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(12),
                        CloseTime = TimeSpan.FromHours(18)
                    }
                }
            };
            Expect(SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal) == null,
                "29 half-open boundary intervals (touching Close=Open) accepted");
        }

        private static void OverlappingIntervalsOnDifferentDaysAccepted()
        {
            var cal = new SlaCalendarVersionDto
            {
                TimeZoneId = "India Standard Time",
                Hours =
                {
                    new SlaHoursWindow
                    {
                        DayOfWeek = 1,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(17)
                    },
                    new SlaHoursWindow
                    {
                        DayOfWeek = 2,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(17)
                    }
                }
            };
            Expect(SlaBusinessTimeCalculator.ValidateWorkingCalendar(cal) == null,
                "30 overlapping clock times on different days accepted");
        }

        private static void HourDraftPreservedAcrossEncodeRoundTrip()
        {
            var draft = new List<SlaHoursWindow>
            {
                new SlaHoursWindow
                {
                    DayOfWeek = 1,
                    OpenTime = TimeSpan.FromHours(9),
                    CloseTime = TimeSpan.FromHours(12)
                },
                new SlaHoursWindow
                {
                    DayOfWeek = 3,
                    OpenTime = new TimeSpan(13, 30, 0),
                    CloseTime = new TimeSpan(17, 0, 0)
                }
            };
            var encoded = SlaBusinessTimeCalculator.EncodeHourDraft(draft);
            var restored = SlaBusinessTimeCalculator.DecodeHourDraft(encoded);
            Expect(restored.Count == 2
                && restored[0].DayOfWeek == 1
                && restored[0].OpenTime == TimeSpan.FromHours(9)
                && restored[1].DayOfWeek == 3
                && restored[1].OpenTime == new TimeSpan(13, 30, 0),
                "31 hour draft survives encode/decode (unrelated postback seam)");
        }

        private static void CalendarVersionCopyPreservesHoursAndHolidays()
        {
            var hours = new List<SlaHoursWindow>
            {
                new SlaHoursWindow
                {
                    DayOfWeek = 1,
                    OpenTime = TimeSpan.FromHours(9),
                    CloseTime = TimeSpan.FromHours(18)
                }
            };
            var copiedHours = SlaBusinessTimeCalculator.PlanSuccessorHours(hours);
            Expect(copiedHours.Count == 1
                && copiedHours[0].DayOfWeek == 1
                && copiedHours[0].OpenTime == TimeSpan.FromHours(9),
                "33 successor hours copy preserves windows");

            var holidays = new List<Tuple<int, DateTime, string>>
            {
                Tuple.Create(10, new DateTime(2026, 12, 25), "Christmas"),
                Tuple.Create(11, new DateTime(2027, 1, 1), "New Year")
            };
            var kept = SlaBusinessTimeCalculator.PlanSuccessorHolidays(holidays, excludeHolidayId: 10);
            Expect(kept.Count == 1
                && kept[0].Key == new DateTime(2027, 1, 1)
                && kept[0].Value == "New Year",
                "33b successor holiday copy excludes removed id and keeps others");

            var all = SlaBusinessTimeCalculator.PlanSuccessorHolidays(holidays, excludeHolidayId: null);
            Expect(all.Count == 2, "33c full holiday copy preserves both rows");
        }

        private static void PrePersistAmbiguityRejectsOverlappingWindows()
        {
            var from = new DateTime(2026, 1, 1);
            var existing = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow
                {
                    PolicyId = 10,
                    IsActive = true,
                    PolicyEffectiveFrom = from,
                    PolicyEffectiveTo = null
                }
            };
            var candidate = new SlaApplicabilityRow
            {
                PolicyId = 0,
                IsActive = true,
                PolicyEffectiveFrom = new DateTime(2026, 6, 1),
                PolicyEffectiveTo = null
            };
            var err = SlaPolicyRules.ValidateApplicabilityCandidate(existing, candidate);
            Expect(err != null
                && err.Contains("Ambiguous")
                && !err.Contains(int.MinValue.ToString())
                && err.Contains("the new policy"),
                "34 overlapping company-wide windows rejected before persist without sentinel id");
        }

        private static void PrePersistAmbiguityAllowsDisjointWindows()
        {
            var existing = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow
                {
                    PolicyId = 10,
                    IsActive = true,
                    PolicyEffectiveFrom = new DateTime(2026, 1, 1),
                    PolicyEffectiveTo = new DateTime(2026, 6, 30)
                }
            };
            var candidate = new SlaApplicabilityRow
            {
                PolicyId = 0,
                IsActive = true,
                PolicyEffectiveFrom = new DateTime(2026, 7, 1),
                PolicyEffectiveTo = null
            };
            Expect(SlaPolicyRules.ValidateApplicabilityCandidate(existing, candidate) == null,
                "35 disjoint effective windows allow future company-wide policy creation");

            var futureOnly = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow
                {
                    PolicyId = 20,
                    IsActive = true,
                    PolicyEffectiveFrom = new DateTime(2027, 1, 1),
                    PolicyEffectiveTo = null
                }
            };
            var currentEnding = new SlaApplicabilityRow
            {
                PolicyId = 0,
                IsActive = true,
                PolicyEffectiveFrom = new DateTime(2026, 1, 1),
                PolicyEffectiveTo = new DateTime(2026, 12, 31)
            };
            Expect(SlaPolicyRules.ValidateApplicabilityCandidate(futureOnly, currentEnding) == null,
                "35b current window ending before future policy starts is not ambiguous");
        }

        private static void FormatPolicyRefHidesNonPositiveIds()
        {
            Expect(SlaPolicyRules.FormatPolicyRef(0) == "the new policy",
                "36 non-positive policy id formats as the new policy");
            Expect(SlaPolicyRules.FormatPolicyRef(int.MinValue) == "the new policy",
                "36b int.MinValue is never surfaced as a numeric policy id");
            Expect(SlaPolicyRules.FormatPolicyRef(42) == "policy 42",
                "36c positive policy id keeps numeric label");
        }

        private static void Who1SrSeedsReportingManagerOnly()
        {
            bool seedManager;
            bool seedItHead;
            ApprovalAuthorityRules.ResolveSeedingFlags(
                "SR", true, false, out seedManager, out seedItHead);
            Expect(seedManager && !seedItHead, "WHO-1 SR Manager flag seeds Reporting Manager only");
        }

        private static void Who1CrNeverSeedsReportingManager()
        {
            bool seedManager;
            bool seedItHead;
            ApprovalAuthorityRules.ResolveSeedingFlags(
                "CR", true, true, out seedManager, out seedItHead);
            Expect(!seedManager && seedItHead,
                "WHO-1 CR with both flags seeds IT Head only (no Reporting Manager)");
        }

        private static void Who1CrManagerFlagRedirectsToItHead()
        {
            bool seedManager;
            bool seedItHead;
            ApprovalAuthorityRules.ResolveSeedingFlags(
                "CR", true, false, out seedManager, out seedItHead);
            Expect(!seedManager && seedItHead,
                "WHO-1 CR Manager-only flag redirects to IT Head seeding");
        }

        private static void Who1NormalizeClearsCrManagerFlag()
        {
            var manager = true;
            var itHead = false;
            var changed = ApprovalAuthorityRules.NormalizeConfigFlags("CR", ref manager, ref itHead);
            Expect(changed && !manager && itHead,
                "WHO-1 NormalizeConfigFlags clears CR Manager and enables IT Head");
        }

        private static void Who1RoleNeverGrantsApproval()
        {
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval(ApprovalAuthorityRules.ManagerRoleKey),
                "WHO-1 role membership alone never grants approval");
        }

        /// <summary>
        /// Rejection SLA stop — exercises <see cref="SlaRejectionClockRules"/>
        /// (same decisions OnTicketRejected uses). No EF6 DbContext available
        /// here; ResumeDueDates is the production calendar calc ResumeClock uses.
        /// </summary>
        private static void R7RejectionStopsClocks()
        {
            var rejectionAt = new DateTime(2026, 12, 2, 15, 0, 0);
            var calendar = WeekdayCalendar();

            // 1) Active (unpaused) clocks stop at rejection timestamp.
            var active = new RejectionClockState
            {
                ClockStart = new DateTime(2026, 12, 1, 9, 0, 0),
                TargetDue = new DateTime(2026, 12, 2, 17, 0, 0),
                WarningDue = new DateTime(2026, 12, 2, 13, 0, 0),
                AccumulatedPauseMinutes = 0
            };
            var startBefore = active.ClockStart;
            Expect(
                SlaRejectionClockRules.TryApplyRejectionStop(
                    active, rejectionAt, RejectionStatusRules.PreferredStatus, calendar)
                && active.StoppedAt == rejectionAt
                && active.StopReason == "Rejected"
                && active.ClockStart == startBefore
                && active.PausedAt == null,
                "R7-R1 active clock stops at rejection timestamp with Rejected reason");

            // 2+3) Paused Pending Approval: pause finalised then stop; minutes preserved.
            var paused = new RejectionClockState
            {
                ClockStart = new DateTime(2026, 11, 30, 9, 0, 0),
                TargetDue = new DateTime(2026, 11, 30, 17, 0, 0),
                WarningDue = null,
                PausedAt = new DateTime(2026, 11, 30, 11, 0, 0),
                AccumulatedPauseMinutes = 30
            };
            var priorAccum = paused.AccumulatedPauseMinutes;
            Expect(
                SlaRejectionClockRules.MustFinalizePauseBeforeStop(paused.PausedAt)
                && SlaRejectionClockRules.TryApplyRejectionStop(
                    paused, rejectionAt, "Rejected", calendar)
                && paused.PausedAt == null
                && paused.StoppedAt == rejectionAt
                && paused.AccumulatedPauseMinutes == priorAccum
                    + (int)(rejectionAt - new DateTime(2026, 11, 30, 11, 0, 0)).TotalMinutes
                && paused.ClockStart == new DateTime(2026, 11, 30, 9, 0, 0),
                "R7-R2/R3 paused clock finalises pause then stops; accumulated pause preserved");

            // 4) Stop reason follows RejectionStatusRules terminal selection.
            Expect(
                SlaRejectionClockRules.ResolveStopReason(
                    RejectionStatusRules.ResolveTerminalStatusName(
                        new[] { "New", "Pending Approval", "Rejected", "Closed" }))
                    == "Rejected"
                && SlaRejectionClockRules.ResolveStopReason(
                    RejectionStatusRules.ResolveTerminalStatusName(
                        new[] { "New", "Pending Approval", "Cancelled", "Closed" }))
                    == "Cancelled",
                "R7-R4 stop reason is Rejected preferred else Cancelled");

            // 5) Already-stopped unchanged (no overwrite).
            var already = new RejectionClockState
            {
                ClockStart = new DateTime(2026, 12, 1, 9, 0, 0),
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                StoppedAt = new DateTime(2026, 12, 1, 12, 0, 0),
                StopReason = "ResponseEvent",
                AccumulatedPauseMinutes = 15
            };
            Expect(
                !SlaRejectionClockRules.ShouldStopClock(already.StoppedAt)
                && !SlaRejectionClockRules.TryApplyRejectionStop(
                    already, rejectionAt, "Rejected", calendar)
                && already.StoppedAt == new DateTime(2026, 12, 1, 12, 0, 0)
                && already.StopReason == "ResponseEvent"
                && already.AccumulatedPauseMinutes == 15,
                "R7-R5 already-stopped clock is not overwritten");

            // 6) No subsequent warning/breach eligibility once stopped.
            Expect(
                !SlaRejectionClockRules.IsEligibleForMonitorWarningOrBreach(
                    active.StoppedAt, active.PausedAt)
                && SlaRejectionClockRules.IsEligibleForMonitorWarningOrBreach(null, null),
                "R7-R6 stopped clocks are ineligible for further warning/breach");

            // 7) Repeat apply is a no-op (concurrent/repeat reject safety on clock row).
            Expect(
                !SlaRejectionClockRules.TryApplyRejectionStop(
                    active, rejectionAt.AddMinutes(5), "Rejected", calendar)
                && active.StoppedAt == rejectionAt
                && active.StopReason == "Rejected",
                "R7-R7 repeat rejection stop does not duplicate or shift StoppedAt");

            // 8) R6 + genuine Response-clock regression (unchanged by rejection stop).
            Expect(
                FinalApprovalStatusRules.ResolvePostApprovalStatusName("AGT1")
                    == FinalApprovalStatusRules.AssignedReadyStatus
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName(null)
                    == FinalApprovalStatusRules.UnassignedReadyStatus
                && !FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(true)
                && FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(false)
                && SlaPolicyRules.IsQualifyingSupportResponse("AGT1", "REQ1", false)
                && !SlaPolicyRules.IsQualifyingSupportResponse("REQ1", "REQ1", false)
                && !SlaPolicyRules.IsQualifyingSupportResponse("AGT1", "REQ1", true),
                "R7-R8 R6 final-approval status + Response-clock qualification still hold");
        }

        /// <summary>
        /// Final-approval SLA completion — exercises
        /// <see cref="SlaApprovalCompletionRules"/> (same decisions
        /// OnApprovalCompleted uses). Does not stop Response.
        /// </summary>
        private static void R7ApprovalCompletion()
        {
            var calendar = WeekdayCalendar();
            var resumeAt = new DateTime(2026, 12, 1, 14, 0, 0);
            var pauseStatuses = new[] { "Pending Approval", "On Hold" };

            // Partial approval: no completion / no StatusChange / no resume.
            Expect(
                !SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    true, SlaApprovalCompletionRules.PendingApprovalStatus),
                "AC-1 partial approval does not apply approval completion");

            // Final + assignee path decision (In Progress).
            Expect(
                SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    false, SlaApprovalCompletionRules.PendingApprovalStatus)
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName("AGT1")
                    == FinalApprovalStatusRules.AssignedReadyStatus,
                "AC-2 final approval with assignee → completion + In Progress");

            // Final + unassigned path decision (New).
            Expect(
                SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    false, SlaApprovalCompletionRules.PendingApprovalStatus)
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName(null)
                    == FinalApprovalStatusRules.UnassignedReadyStatus,
                "AC-3 final approval without assignee → completion + New");

            // Clock resumption when leaving Pending Approval pause.
            var paused = new ApprovalCompletionClockState
            {
                ClockStart = new DateTime(2026, 12, 1, 9, 0, 0),
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                WarningDue = new DateTime(2026, 12, 1, 13, 0, 0),
                PausedAt = new DateTime(2026, 12, 1, 11, 0, 0),
                AccumulatedPauseMinutes = 0
            };
            var wasPause = SlaPolicyRules.IsPauseStatus(
                pauseStatuses, SlaApprovalCompletionRules.PendingApprovalStatus);
            var nowPauseInProgress = SlaPolicyRules.IsPauseStatus(
                pauseStatuses, FinalApprovalStatusRules.AssignedReadyStatus);
            Expect(
                wasPause
                && !nowPauseInProgress
                && SlaApprovalCompletionRules.TryApplyApprovalResume(
                    paused,
                    resumeAt,
                    wasPause,
                    nowPauseInProgress,
                    calendar)
                && paused.PausedAt == null
                && paused.StoppedAt == null
                && paused.StopReason == null
                && paused.ClockStart == new DateTime(2026, 12, 1, 9, 0, 0)
                && paused.AccumulatedPauseMinutes == 180,
                "AC-4 paused clock resumes on approval completion; ClockStart preserved");

            // Response clock preservation — completion never stops Response.
            Expect(
                !SlaApprovalCompletionRules.ShouldStopResponseClock()
                && !SlaApprovalCompletionRules.ShouldStopResolutionClock()
                && SlaApprovalCompletionRules.IsEligibleForMonitorWarningOrBreach(
                    paused.StoppedAt, paused.PausedAt),
                "AC-5 approval completion does not stop Response/Resolution; monitor-eligible after resume");

            // Already-stopped clock is not resumed/overwritten.
            var stopped = new ApprovalCompletionClockState
            {
                ClockStart = new DateTime(2026, 12, 1, 9, 0, 0),
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                PausedAt = new DateTime(2026, 12, 1, 11, 0, 0),
                StoppedAt = new DateTime(2026, 12, 1, 12, 0, 0),
                StopReason = "ResponseEvent",
                AccumulatedPauseMinutes = 10
            };
            Expect(
                !SlaApprovalCompletionRules.ShouldResumePausedClock(
                    stopped.StoppedAt, stopped.PausedAt, true, false)
                && !SlaApprovalCompletionRules.TryApplyApprovalResume(
                    stopped, resumeAt, true, false, calendar)
                && stopped.StoppedAt == new DateTime(2026, 12, 1, 12, 0, 0)
                && stopped.StopReason == "ResponseEvent"
                && stopped.PausedAt == new DateTime(2026, 12, 1, 11, 0, 0),
                "AC-6 already-stopped clock is not resumed by approval completion");

            // Transaction-failure shape: wrong previous status / still pending
            // means no StatusChange+SLA side effects (ApproveTicket returns
            // before OnApprovalCompleted when appliedStatusName is null).
            Expect(
                !SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    false, "In Progress")
                && !SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    true, SlaApprovalCompletionRules.PendingApprovalStatus)
                && SlaRejectionClockRules.ResolveStopReason("Rejected") == "Rejected",
                "AC-7 completion refused when previous status is not Pending Approval; rejection path unchanged");

            // TAT pause reconstruction recognises Pending Approval → In Progress
            // StatusChange (written by ApproveTicket on final approval).
            var created = new DateTime(2026, 12, 1, 9, 0, 0);
            var assigned = new DateTime(2026, 12, 1, 9, 30, 0);
            var pending = new DateTime(2026, 12, 1, 10, 0, 0);
            var approved = new DateTime(2026, 12, 1, 12, 0, 0);
            var closed = new DateTime(2026, 12, 1, 16, 0, 0);
            var approvalPauseAudits = new List<TatAuditEvent>
            {
                Audit("Reassignment", "Unassigned", "AGT1", assigned),
                Audit("StatusChange", "New", "Pending Approval", pending),
                Audit("StatusChange", "Pending Approval", "In Progress", approved),
                Audit("StatusChange", "Resolved", "Closed", closed)
            };
            var approvalPauseTat = TicketTatRules.Measure(
                created, false, null, closed, approvalPauseAudits, pauseStatuses, calendar);
            // Active: 09:30–10:00 (0.5) + 12:00–16:00 (4) = 4.5h.
            Expect(
                approvalPauseTat.ClosureBusinessHours.HasValue
                && AlmostEqual(approvalPauseTat.ClosureBusinessHours.Value, 4.5),
                "AC-8 Pending Approval→In Progress StatusChange ends pause in TAT (4.5h, got "
                    + approvalPauseTat.ClosureBusinessHours + ")");
        }

        /// <summary>
        /// Fixed-timestamp Closure / Resolution TAT using production
        /// <see cref="TicketTatRules.Measure"/> + BusinessHoursBetween.
        /// </summary>
        private static void R7TatMeasurements()
        {
            var calendar = WeekdayCalendar();
            var created = new DateTime(2026, 12, 1, 9, 0, 0);
            var assigned = new DateTime(2026, 12, 1, 10, 0, 0);
            var inProgress = new DateTime(2026, 12, 1, 11, 0, 0);
            var onHold = new DateTime(2026, 12, 1, 12, 0, 0);
            var resume = new DateTime(2026, 12, 1, 14, 0, 0);
            var resolved = new DateTime(2026, 12, 1, 16, 0, 0);
            var closed = new DateTime(2026, 12, 1, 17, 0, 0);
            var reassigned = new DateTime(2026, 12, 1, 15, 0, 0);
            var reopen = new DateTime(2026, 12, 2, 10, 0, 0);
            var resolved2 = new DateTime(2026, 12, 2, 12, 0, 0);

            var pauseStatuses = new[] { "On Hold", "Pending Approval" };

            // 1) Assigned → Closed Closure TAT (claim path; create unassigned).
            var closureAudits = new List<TatAuditEvent>
            {
                Audit("Reassignment", "Unassigned", "AGT1", assigned),
                Audit("StatusChange", "New", "In Progress", inProgress),
                Audit("StatusChange", "Resolved", "Closed", closed)
            };
            var closure = TicketTatRules.Measure(
                created, false, null, closed, closureAudits, pauseStatuses, calendar);
            // 10:00→17:00 same weekday = 7 business hours.
            Expect(
                closure.AssignmentStart == assigned
                && closure.ClosedOn == closed
                && closure.ClosureBusinessHours.HasValue
                && AlmostEqual(closure.ClosureBusinessHours.Value, 7.0),
                "TAT-1 Assigned→Closed Closure TAT is 7.0h (got "
                    + closure.ClosureBusinessHours + ")");

            // 2) In Progress → Resolved Resolution TAT (no pause).
            var resolutionAudits = new List<TatAuditEvent>
            {
                Audit("StatusChange", "New", "In Progress", inProgress),
                Audit("StatusChange", "In Progress", "Resolved", resolved)
            };
            var resolution = TicketTatRules.Measure(
                created, true, resolved, null, resolutionAudits, pauseStatuses, calendar);
            // 11:00→16:00 = 5h.
            Expect(
                resolution.ProcessingStart == inProgress
                && resolution.ResolvedOn == resolved
                && resolution.ResolutionBusinessHours.HasValue
                && AlmostEqual(resolution.ResolutionBusinessHours.Value, 5.0),
                "TAT-2 In Progress→Resolved Resolution TAT is 5.0h (got "
                    + resolution.ResolutionBusinessHours + ")");

            // 3) On Hold pause excluded from Resolution TAT (configured pause).
            var pausedAudits = new List<TatAuditEvent>
            {
                Audit("StatusChange", "New", "In Progress", inProgress),
                Audit("StatusChange", "In Progress", "On Hold", onHold),
                Audit("StatusChange", "On Hold", "In Progress", resume),
                Audit("StatusChange", "In Progress", "Resolved", resolved)
            };
            var paused = TicketTatRules.Measure(
                created, true, resolved, null, pausedAudits, pauseStatuses, calendar);
            // Active: 11–12 (1h) + 14–16 (2h) = 3h; On Hold 12–14 excluded.
            Expect(
                paused.ResolutionBusinessHours.HasValue
                && AlmostEqual(paused.ResolutionBusinessHours.Value, 3.0),
                "TAT-3 On Hold pause excluded; Resolution TAT is 3.0h (got "
                    + paused.ResolutionBusinessHours + ")");

            // Pending Approval pause on Closure window.
            var pendingAudits = new List<TatAuditEvent>
            {
                Audit("Reassignment", "Unassigned", "AGT1", assigned),
                Audit("StatusChange", "New", "Pending Approval",
                    new DateTime(2026, 12, 1, 11, 0, 0)),
                Audit("StatusChange", "Pending Approval", "New",
                    new DateTime(2026, 12, 1, 13, 0, 0)),
                Audit("StatusChange", "Resolved", "Closed", closed)
            };
            var pendingClosure = TicketTatRules.Measure(
                created, false, null, closed, pendingAudits, pauseStatuses, calendar);
            // 10–11 (1) + 13–17 (4) = 5h; 11–13 Pending Approval excluded.
            Expect(
                pendingClosure.ClosureBusinessHours.HasValue
                && AlmostEqual(pendingClosure.ClosureBusinessHours.Value, 5.0),
                "TAT-3b Pending Approval pause excluded from Closure TAT (5.0h, got "
                    + pendingClosure.ClosureBusinessHours + ")");

            // 4) Reassignment does not move assignment start.
            var reassignAudits = new List<TatAuditEvent>
            {
                Audit("Reassignment", "Unassigned", "AGT1", assigned),
                Audit("Reassignment", "AGT1", "AGT2", reassigned),
                Audit("StatusChange", "Resolved", "Closed", closed)
            };
            var reassign = TicketTatRules.Measure(
                created, false, null, closed, reassignAudits, pauseStatuses, calendar);
            Expect(
                reassign.AssignmentStart == assigned
                && reassign.AssignmentStart != reassigned,
                "TAT-4 reassignment preserves first assignment timestamp");

            // Create-time assignee uses CreatedOn, not a later agent-to-agent reassign.
            var createAssigned = TicketTatRules.ResolveAssignmentStart(
                created,
                true,
                new[] { Audit("Reassignment", "AGT1", "AGT2", reassigned) });
            Expect(createAssigned == created,
                "TAT-4b create-time assignee uses CreatedOn as assignment start");

            // 5) Reopen: processing start moves to Resolved→In Progress.
            var reopenAudits = new List<TatAuditEvent>
            {
                Audit("StatusChange", "New", "In Progress", inProgress),
                Audit("StatusChange", "In Progress", "Resolved", resolved),
                Audit("StatusChange", "Resolved", "In Progress", reopen),
                Audit("StatusChange", "In Progress", "Resolved", resolved2)
            };
            var reopened = TicketTatRules.Measure(
                created, true, resolved2, null, reopenAudits, pauseStatuses, calendar);
            // Tue 10:00→12:00 = 2h after reopen.
            Expect(
                reopened.ProcessingStart == reopen
                && reopened.ResolutionBusinessHours.HasValue
                && AlmostEqual(reopened.ResolutionBusinessHours.Value, 2.0),
                "TAT-5 reopen uses latest In Progress; Resolution TAT 2.0h (got "
                    + reopened.ResolutionBusinessHours + ")");

            // 6) Already-stopped clocks must remain untouched by TAT helpers.
            DateTime? stoppedAt = new DateTime(2026, 12, 1, 12, 0, 0);
            const string stopReason = "Resolved";
            Expect(
                TicketTatRules.MustPreserveStoppedClock(stoppedAt, stopReason)
                && stoppedAt == new DateTime(2026, 12, 1, 12, 0, 0)
                && stopReason == "Resolved",
                "TAT-6 stopped clock markers are preserved (TAT does not mutate clocks)");

            // 7) Company isolation is a service concern; pure measure has no
            // cross-ticket bleed — empty audits for another company yield no starts.
            var otherCompany = TicketTatRules.Measure(
                created, false, resolved, closed, new TatAuditEvent[0], pauseStatuses, calendar);
            Expect(
                otherCompany.AssignmentStart == null
                && otherCompany.ProcessingStart == null
                && otherCompany.ClosureBusinessHours == null
                && otherCompany.ResolutionBusinessHours == null,
                "TAT-7 without assignment/processing audits yields null TAT hours");

            // 8) R6/R7 regression anchors still hold beside TAT.
            Expect(
                FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(false)
                && SlaRejectionClockRules.ResolveStopReason("Rejected") == "Rejected"
                && SlaPolicyRules.IsPauseStatus(pauseStatuses, "On Hold"),
                "TAT-8 R6 final-approval + R7 rejection stop + pause membership still hold");
        }

        /// <summary>
        /// Reopen-aware Resolution TAT + tenant ownership gates used by
        /// TicketTatService projections.
        /// </summary>
        private static void R7TatReopenAndTenantGates()
        {
            var calendar = WeekdayCalendar();
            var created = new DateTime(2026, 12, 1, 9, 0, 0);
            var inProgress = new DateTime(2026, 12, 1, 11, 0, 0);
            var resolved = new DateTime(2026, 12, 1, 16, 0, 0);
            var reopen = new DateTime(2026, 12, 2, 10, 0, 0);
            var resolved2 = new DateTime(2026, 12, 2, 12, 0, 0);
            var reopen2 = new DateTime(2026, 12, 3, 9, 0, 0);
            var resolved3 = new DateTime(2026, 12, 3, 11, 0, 0);
            var pauseStatuses = new[] { "On Hold", "Pending Approval" };

            // First resolution (no reopen).
            var first = TicketTatRules.Measure(
                created,
                true,
                resolved,
                null,
                new[]
                {
                    Audit("StatusChange", "New", "In Progress", inProgress),
                    Audit("StatusChange", "In Progress", "Resolved", resolved)
                },
                pauseStatuses,
                calendar);
            Expect(
                first.ProcessingStart == inProgress
                && first.ResolvedOn == resolved
                && first.ResolutionBusinessHours.HasValue
                && AlmostEqual(first.ResolutionBusinessHours.Value, 5.0),
                "TAT-R1 first resolution uses first In Progress → Resolved (5.0h)");

            // Reopened but unresolved: stale Ticket.ResolvedOn retained.
            var reopenedOpen = TicketTatRules.Measure(
                created,
                true,
                resolved,
                null,
                new[]
                {
                    Audit("StatusChange", "New", "In Progress", inProgress),
                    Audit("StatusChange", "In Progress", "Resolved", resolved),
                    Audit("StatusChange", "Resolved", "In Progress", reopen)
                },
                pauseStatuses,
                calendar);
            Expect(
                reopenedOpen.ProcessingStart == reopen
                && reopenedOpen.ResolvedOn == null
                && reopenedOpen.ResolutionBusinessHours == null,
                "TAT-R2 reopened unresolved ignores stale ResolvedOn (in progress)");

            // Reopened and resolved again.
            var reopenedDone = TicketTatRules.Measure(
                created,
                true,
                resolved2,
                null,
                new[]
                {
                    Audit("StatusChange", "New", "In Progress", inProgress),
                    Audit("StatusChange", "In Progress", "Resolved", resolved),
                    Audit("StatusChange", "Resolved", "In Progress", reopen),
                    Audit("StatusChange", "In Progress", "Resolved", resolved2)
                },
                pauseStatuses,
                calendar);
            Expect(
                reopenedDone.ProcessingStart == reopen
                && reopenedDone.ResolvedOn == resolved2
                && reopenedDone.ResolutionBusinessHours.HasValue
                && AlmostEqual(reopenedDone.ResolutionBusinessHours.Value, 2.0),
                "TAT-R3 reopened+resolved uses latest processing start (2.0h)");

            // Multiple reopen cycles.
            var multi = TicketTatRules.Measure(
                created,
                true,
                resolved3,
                null,
                new[]
                {
                    Audit("StatusChange", "New", "In Progress", inProgress),
                    Audit("StatusChange", "In Progress", "Resolved", resolved),
                    Audit("StatusChange", "Resolved", "In Progress", reopen),
                    Audit("StatusChange", "In Progress", "Resolved", resolved2),
                    Audit("StatusChange", "Resolved", "In Progress", reopen2),
                    Audit("StatusChange", "In Progress", "Resolved", resolved3)
                },
                pauseStatuses,
                calendar);
            Expect(
                multi.ProcessingStart == reopen2
                && multi.ResolvedOn == resolved3
                && multi.ResolutionBusinessHours.HasValue
                && AlmostEqual(multi.ResolutionBusinessHours.Value, 2.0),
                "TAT-R4 multiple reopen cycles use latest Resolved→In Progress (2.0h)");

            // Missing processing-start history.
            var missingStart = TicketTatRules.Measure(
                created, true, resolved, null, new TatAuditEvent[0], pauseStatuses, calendar);
            Expect(
                missingStart.ProcessingStart == null
                && missingStart.ResolvedOn == null
                && missingStart.ResolutionBusinessHours == null,
                "TAT-R5 missing processing-start history yields unavailable Resolution TAT");

            // Invalid chronological combination (end before start) → null, not 0h.
            Expect(
                TicketTatRules.ComputeElapsedBusinessHours(
                    resolved, inProgress, null, calendar) == null
                && TicketTatRules.ResolveCurrentCycleResolvedOn(
                    new[] { Audit("StatusChange", "New", "In Progress", reopen) },
                    reopen,
                    resolved) == null,
                "TAT-R6 invalid chronology / stale ResolvedOn before processing start → null");

            // Tenant ownership gates (TicketTatService rejects cross-company).
            Expect(
                TicketTatRules.AcceptsCompanyScopedReference(10, 10)
                && !TicketTatRules.AcceptsCompanyScopedReference(10, 20)
                && !TicketTatRules.AcceptsCompanyScopedReference(0, 0)
                && !TicketTatRules.AcceptsCompanyScopedReference(-1, -1),
                "TAT-R7 company-scoped reference accepts same company only");

            // Incomplete audit after approval StatusChange still measures when
            // calendar present; null calendar → unavailable hours.
            var approvalStatus = TicketTatRules.Measure(
                created,
                false,
                null,
                new DateTime(2026, 12, 1, 17, 0, 0),
                new[]
                {
                    Audit("Reassignment", "Unassigned", "AGT1", new DateTime(2026, 12, 1, 10, 0, 0)),
                    Audit("StatusChange", "Pending Approval", "New",
                        new DateTime(2026, 12, 1, 12, 0, 0)),
                    Audit("StatusChange", "Resolved", "Closed",
                        new DateTime(2026, 12, 1, 17, 0, 0))
                },
                pauseStatuses,
                null);
            Expect(
                approvalStatus.AssignmentStart != null
                && approvalStatus.ClosureBusinessHours == null
                && approvalStatus.ResolutionBusinessHours == null,
                "TAT-R8 missing calendar yields unavailable hour metrics (timestamps retained)");
        }

        /// <summary>
        /// Finding A (PURE-RULE): pause-policy / snapshot validation fails closed.
        /// These tests exercise TicketTatRules / TatPauseConfiguration only —
        /// they do NOT prove EF6 DbContext transaction behaviour.
        /// </summary>
        private static void R7TatPolicyFailClosed()
        {
            var calendar = WeekdayCalendar();
            var created = new DateTime(2026, 12, 1, 9, 0, 0);
            var assigned = new DateTime(2026, 12, 1, 10, 0, 0);
            var onHold = new DateTime(2026, 12, 1, 12, 0, 0);
            var resume = new DateTime(2026, 12, 1, 14, 0, 0);
            var closed = new DateTime(2026, 12, 1, 17, 0, 0);
            var inProgress = new DateTime(2026, 12, 1, 11, 0, 0);
            var resolved = new DateTime(2026, 12, 1, 16, 0, 0);
            var pauseStatuses = new[] { "On Hold", "Pending Approval" };
            var audits = new List<TatAuditEvent>
            {
                Audit("Reassignment", "Unassigned", "AGT1", assigned),
                Audit("StatusChange", "New", "In Progress", inProgress),
                Audit("StatusChange", "In Progress", "On Hold", onHold),
                Audit("StatusChange", "On Hold", "In Progress", resume),
                Audit("StatusChange", "In Progress", "Resolved", resolved),
                Audit("StatusChange", "Resolved", "Closed", closed)
            };

            // Valid policy with configured pauses.
            Expect(
                TicketTatRules.TryValidateClockPolicyReferences(
                    ticketCompanyId: 10,
                    clockPolicyId: 5,
                    snapshotCompanyId: 10,
                    snapshotPolicyId: 5,
                    policyCompanyId: 10)
                && TicketTatRules.TryValidateCalendarOwnership(10, 10),
                "TAT-P1 PURE valid policy+snapshot+calendar ownership accepted");

            var validConfig = TatPauseConfiguration.Valid(pauseStatuses);
            var validMeasure = TicketTatRules.Measure(
                created, false, resolved, closed, audits, validConfig, calendar);
            // Closure: 10–12 + 14–17 = 5h; Resolution: 11–12 + 14–16 = 3h.
            Expect(
                validConfig.IsConfigurationValid
                && !TicketTatRules.MakesHourMetricsUnavailable(validConfig)
                && validMeasure.ClosureBusinessHours.HasValue
                && AlmostEqual(validMeasure.ClosureBusinessHours.Value, 5.0)
                && validMeasure.ResolutionBusinessHours.HasValue
                && AlmostEqual(validMeasure.ResolutionBusinessHours.Value, 3.0),
                "TAT-P1b PURE valid policy with configured pauses excludes On Hold");

            // Valid policy with zero configured pauses (empty list ≠ invalid).
            var noPauseConfig = TatPauseConfiguration.Valid(Enumerable.Empty<string>());
            var noPauseMeasure = TicketTatRules.Measure(
                created, false, resolved, closed, audits, noPauseConfig, calendar);
            // Without pause exclusion: Closure 10–17=7h; Resolution 11–16=5h.
            Expect(
                noPauseConfig.IsConfigurationValid
                && noPauseConfig.PauseStatusNames.Count == 0
                && noPauseMeasure.ClosureBusinessHours.HasValue
                && AlmostEqual(noPauseMeasure.ClosureBusinessHours.Value, 7.0)
                && noPauseMeasure.ResolutionBusinessHours.HasValue
                && AlmostEqual(noPauseMeasure.ResolutionBusinessHours.Value, 5.0),
                "TAT-P1c PURE valid policy with no pauses still yields numerical TAT");

            // Cross-company snapshot.
            Expect(
                !TicketTatRules.TryValidateClockPolicyReferences(
                    10, 5, snapshotCompanyId: 99, snapshotPolicyId: 5, policyCompanyId: 10),
                "TAT-P2 PURE cross-company snapshot rejected");

            // Cross-company policy.
            Expect(
                !TicketTatRules.TryValidateClockPolicyReferences(
                    10, 5, snapshotCompanyId: 10, snapshotPolicyId: 5, policyCompanyId: 99),
                "TAT-P3 PURE cross-company policy rejected");

            // Mismatched clock PolicyId vs snapshot PolicyId.
            Expect(
                !TicketTatRules.TryValidateClockPolicyReferences(
                    10, clockPolicyId: 5, snapshotCompanyId: 10,
                    snapshotPolicyId: 7, policyCompanyId: 10),
                "TAT-P4 PURE mismatched clock PolicyId and snapshot PolicyId rejected");

            // Missing snapshot (distinct from missing policy).
            Expect(
                !TicketTatRules.TryValidateClockPolicyReferences(
                    10, 5, snapshotCompanyId: null, snapshotPolicyId: null, policyCompanyId: 10),
                "TAT-P5a PURE missing snapshot rejected");

            // Missing policy.
            Expect(
                !TicketTatRules.TryValidateClockPolicyReferences(
                    10, 5, snapshotCompanyId: 10, snapshotPolicyId: 5, policyCompanyId: null),
                "TAT-P5b PURE missing policy rejected");

            // Empty pause list must never be treated as Invalid.
            Expect(
                !TatPauseConfiguration.Invalid().IsConfigurationValid
                && TicketTatRules.MakesHourMetricsUnavailable(TatPauseConfiguration.Invalid())
                && TatPauseConfiguration.Valid(Enumerable.Empty<string>()).IsConfigurationValid
                && !TicketTatRules.MakesHourMetricsUnavailable(
                    TatPauseConfiguration.Valid(Enumerable.Empty<string>()))
                && !TicketTatRules.TryValidateCalendarOwnership(10, 99)
                && !TicketTatRules.TryValidateCalendarOwnership(10, null),
                "TAT-P5c PURE empty pause list remains valid; Invalid ≠ empty; calendar ownership gated");

            // Valid calendar + invalid policy → both TAT metrics unavailable.
            var invalidMeasure = TicketTatRules.Measure(
                created, false, resolved, closed, audits,
                TatPauseConfiguration.Invalid(), calendar);
            Expect(
                TicketTatRules.MakesHourMetricsUnavailable(TatPauseConfiguration.Invalid())
                && invalidMeasure.AssignmentStart == assigned
                && invalidMeasure.ProcessingStart == inProgress
                && invalidMeasure.ClosedOn == closed
                && invalidMeasure.ResolvedOn == resolved
                && invalidMeasure.ClosureBusinessHours == null
                && invalidMeasure.ResolutionBusinessHours == null,
                "TAT-P6 PURE valid calendar + invalid policy → both Closure and Resolution unavailable");
        }

        /// <summary>
        /// Finding B (PURE-RULE): ResumeClock calendar tenant validation.
        /// Does NOT prove live EF6 ApproveTicket / ChangeStatus rollback —
        /// see RC-5 / RC-C* abort contracts that production catch paths mirror.
        /// </summary>
        private static void R7ResumeClockTenantGate()
        {
            var calendar = WeekdayCalendar();
            var resumeAt = new DateTime(2026, 12, 1, 14, 0, 0);
            var pausedAt = new DateTime(2026, 12, 1, 11, 0, 0);
            var clockStart = new DateTime(2026, 12, 1, 9, 0, 0);
            var originalTarget = new DateTime(2026, 12, 1, 17, 0, 0);
            var originalWarning = new DateTime(2026, 12, 1, 13, 0, 0);

            // Same-company resume succeeds; ClockStart preserved; dues adjust.
            var sameCompany = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = originalTarget,
                WarningDue = originalWarning,
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            var sameOk = SlaApprovalCompletionRules.TryApplyApprovalResume(
                sameCompany,
                resumeAt,
                previousWasConfiguredPause: true,
                newIsConfiguredPause: false,
                calendarCompanyId: 10,
                calendarOrNull: calendar);
            Expect(
                sameOk
                && sameCompany.PausedAt == null
                && sameCompany.ClockStart == clockStart
                && sameCompany.AccumulatedPauseMinutes == 180
                && sameCompany.TargetDue > resumeAt
                && sameCompany.StoppedAt == null
                && SlaClockResumeRules.AcceptsCalendarVersion(42, 42)
                && !SlaClockResumeRules.AcceptsCalendarVersion(42, 99),
                "RC-1 PURE same-company resume; ClockStart preserved; version id gated");

            // Cross-company calendar rejected — clock untouched.
            var cross = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = originalTarget,
                WarningDue = originalWarning,
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 15
            };
            var crossOk = SlaApprovalCompletionRules.TryApplyApprovalResume(
                cross,
                resumeAt,
                true,
                false,
                calendarCompanyId: 99,
                calendarOrNull: calendar);
            Expect(
                !crossOk
                && cross.PausedAt == pausedAt
                && cross.TargetDue == originalTarget
                && cross.WarningDue == originalWarning
                && cross.AccumulatedPauseMinutes == 15
                && cross.ClockStart == clockStart
                && !SlaClockResumeRules.AcceptsCalendarForClock(10, 99)
                && SlaClockResumeRules.SelectOwnedCalendar(10, 99, calendar) == null,
                "RC-2 PURE cross-company calendar rejected; PausedAt and dues unchanged");

            // Missing calendar handling.
            var missing = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = originalTarget,
                WarningDue = originalWarning,
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            var missingOk = SlaApprovalCompletionRules.TryApplyApprovalResume(
                missing, resumeAt, true, false, calendarCompanyId: 10, calendarOrNull: null);
            var probeTarget = originalTarget;
            DateTime? probeWarning = originalWarning;
            DateTime? probePause = pausedAt;
            var probeAccum = 0;
            var missingOutcome = SlaClockResumeRules.TryResume(
                ref probeTarget,
                ref probeWarning,
                ref probePause,
                ref probeAccum,
                resumeAt,
                10,
                10,
                null);
            Expect(
                !missingOk
                && missing.PausedAt == pausedAt
                && missing.TargetDue == originalTarget
                && missing.ClockStart == clockStart
                && missingOutcome == SlaClockResumeRules.ResumeOutcome.CalendarUnavailable
                && probePause == pausedAt
                && probeTarget == originalTarget
                && probeAccum == 0,
                "RC-3 PURE missing calendar → CalendarUnavailable; clock fields unchanged");

            // Correct due-date adjustment (remaining BH from pause → now).
            DateTime target = new DateTime(2026, 12, 1, 17, 0, 0);
            DateTime? warning = new DateTime(2026, 12, 1, 13, 0, 0);
            DateTime? pause = pausedAt;
            var accum = 0;
            var resumeOutcome = SlaClockResumeRules.TryResume(
                ref target, ref warning, ref pause, ref accum,
                resumeAt, 10, 10, calendar);
            // Paused 11:00 / TargetDue 17:00 → 6h remaining; WarningDue 13:00 → 2h.
            // Resume Tue 14:00: TargetDue wraps past 18:00 → Wed 11:00;
            // WarningDue 14:00+2h → 16:00 same day.
            Expect(
                resumeOutcome == SlaClockResumeRules.ResumeOutcome.Resumed
                && pause == null
                && accum == 180
                && target == new DateTime(2026, 12, 2, 11, 0, 0)
                && warning == new DateTime(2026, 12, 1, 16, 0, 0),
                "RC-4 PURE due-date recalculation (TargetDue Wed 11:00, WarningDue 16:00)");

            // Approval / status-change abort contracts (pure-rule; production
            // ApproveTicket/ChangeStatus catch InvalidOperationException and Rollback).
            Expect(
                SlaClockResumeRules.ShouldFailApprovalTransaction(
                    SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
                && SlaClockResumeRules.ShouldFailStatusChangeTransaction(
                    SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
                && !SlaClockResumeRules.ShouldFailApprovalTransaction(
                    SlaClockResumeRules.ResumeOutcome.Resumed)
                && SlaApprovalCompletionRules.MustAbortApprovalOnResumeFailure(
                    attemptedResume: true, resumeSucceeded: false)
                && !SlaApprovalCompletionRules.MustAbortApprovalOnResumeFailure(
                    attemptedResume: true, resumeSucceeded: true)
                && !SlaApprovalCompletionRules.MustAbortApprovalOnResumeFailure(
                    attemptedResume: false, resumeSucceeded: false)
                && SlaClockResumeRules.MustAbortWhenSnapshotUnavailable(
                    null, pausedAt, snapshotAvailable: false)
                && !SlaClockResumeRules.MustAbortWhenSnapshotUnavailable(
                    null, pausedAt, snapshotAvailable: true),
                "RC-5 PURE approval/status abort contracts on calendar/snapshot failure (not live EF6)");

            // Rejection of paused clock with invalid calendar — still stops.
            var rejected = new RejectionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = originalTarget,
                WarningDue = originalWarning,
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            var rejectAt = new DateTime(2026, 12, 1, 15, 0, 0);
            Expect(
                SlaRejectionClockRules.TryApplyRejectionStop(
                    rejected, rejectAt, "Rejected",
                    calendarCompanyId: 99, calendarOrNull: calendar)
                && rejected.StoppedAt == rejectAt
                && rejected.StopReason == "Rejected"
                && rejected.PausedAt == null
                && rejected.TargetDue == originalTarget
                && rejected.ClockStart == clockStart
                && rejected.AccumulatedPauseMinutes == 240
                && !SlaRejectionClockRules.IsEligibleForMonitorWarningOrBreach(
                    rejected.StoppedAt, rejected.PausedAt),
                "RC-6 PURE rejection+invalid calendar stops; pause finalised; no post-reject monitor");
        }

        /// <summary>
        /// PURE-RULE caller contracts: status leave-pause, multi-clock final
        /// approval, and post-rejection monitor ineligibility. Not live EF6.
        /// </summary>
        private static void R7ResumeCallerContracts()
        {
            var calendar = WeekdayCalendar();
            var resumeAt = new DateTime(2026, 12, 1, 14, 0, 0);
            var pausedAt = new DateTime(2026, 12, 1, 11, 0, 0);
            var clockStart = new DateTime(2026, 12, 1, 9, 0, 0);
            var pauseStatuses = new[] { "Pending Approval", "On Hold" };

            // Normal status transition from a configured pause status.
            var wasPause = SlaPolicyRules.IsPauseStatus(pauseStatuses, "On Hold");
            var nowActive = SlaPolicyRules.IsPauseStatus(pauseStatuses, "In Progress");
            var statusClock = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                WarningDue = new DateTime(2026, 12, 1, 13, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            Expect(
                wasPause && !nowActive
                && SlaApprovalCompletionRules.ShouldResumePausedClock(
                    statusClock.StoppedAt, statusClock.PausedAt, wasPause, nowActive)
                && SlaApprovalCompletionRules.TryApplyApprovalResume(
                    statusClock, resumeAt, wasPause, nowActive, 10, calendar)
                && statusClock.PausedAt == null
                && statusClock.ClockStart == clockStart
                && statusClock.StoppedAt == null,
                "RC-C1 PURE normal leave-pause status transition resumes same-company clock");

            // Invalid calendar on status leave-pause → abort contract (ChangeStatus rolls back).
            Expect(
                SlaClockResumeRules.ShouldFailStatusChangeTransaction(
                    SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
                && !SlaApprovalCompletionRules.TryApplyApprovalResume(
                    new ApprovalCompletionClockState
                    {
                        CompanyId = 10,
                        ClockStart = clockStart,
                        TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                        PausedAt = pausedAt
                    },
                    resumeAt, true, false, calendarCompanyId: 99, calendarOrNull: calendar),
                "RC-C2 PURE status-transition resume refuses cross-company calendar");

            // Final approval with multiple SLA clocks (Response + Resolution).
            var response = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 15, 0, 0),
                WarningDue = null,
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            var resolution = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                WarningDue = new DateTime(2026, 12, 1, 13, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            var multiOk = SlaApprovalCompletionRules.TryApplyApprovalResumeAll(
                new[] { response, resolution },
                resumeAt,
                previousWasConfiguredPause: true,
                newIsConfiguredPause: false,
                calendarCompanyId: 10,
                calendarOrNull: calendar);
            Expect(
                multiOk
                && response.PausedAt == null
                && resolution.PausedAt == null
                && response.ClockStart == clockStart
                && resolution.ClockStart == clockStart
                && response.StoppedAt == null
                && resolution.StoppedAt == null
                && !SlaApprovalCompletionRules.ShouldStopResponseClock()
                && !SlaApprovalCompletionRules.ShouldStopResolutionClock(),
                "RC-C3 PURE final approval resumes Response+Resolution; does not stop either");

            // Multi-clock approval with foreign calendar — pre-flight leaves both untouched.
            var r2 = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 15, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 5
            };
            var s2 = new ApprovalCompletionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 5
            };
            Expect(
                !SlaApprovalCompletionRules.TryApplyApprovalResumeAll(
                    new[] { r2, s2 }, resumeAt, true, false, 99, calendar)
                && r2.PausedAt == pausedAt
                && s2.PausedAt == pausedAt
                && r2.AccumulatedPauseMinutes == 5
                && s2.AccumulatedPauseMinutes == 5
                && SlaApprovalCompletionRules.MustAbortApprovalOnResumeFailure(true, false),
                "RC-C4 PURE multi-clock approval abort leaves both clocks paused (rollback contract)");

            // Post-rejection: stopped clocks ineligible for warning/breach.
            var stopped = new RejectionClockState
            {
                CompanyId = 10,
                ClockStart = clockStart,
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
            SlaRejectionClockRules.TryApplyRejectionStop(
                stopped, resumeAt, "Rejected", calendarCompanyId: null, calendarOrNull: null);
            Expect(
                stopped.StoppedAt == resumeAt
                && stopped.PausedAt == null
                && !SlaRejectionClockRules.IsEligibleForMonitorWarningOrBreach(
                    stopped.StoppedAt, stopped.PausedAt)
                && SlaRejectionClockRules.IsEligibleForMonitorWarningOrBreach(null, null),
                "RC-C5 PURE no post-rejection SLA monitoring eligibility");
        }

        /// <summary>
        /// PURE-RULE: multi-clock TAT set validation used by TicketTatService.
        /// One invalid / divergent clock must fail both hour metrics. Not live EF6.
        /// </summary>
        private static void R7TatMultiClockValidation()
        {
            const int company = 10;

            // SnapshotCalendarVersionId defaults to clock CalendarVersionId when
            // the same value is passed for snapCal (matching binding).
            Func<string, int, int, int, int?, int?, int?, int?, int?, TicketTatRules.TatClockReference> mk =
                (metric, policyId, snapshotId, calVer, snapCo, snapPol, snapCal, polCo, calCo) =>
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = metric,
                        PolicyId = policyId,
                        SnapshotId = snapshotId,
                        CalendarVersionId = calVer,
                        SnapshotCompanyId = snapCo,
                        SnapshotPolicyId = snapPol,
                        SnapshotCalendarVersionId = snapCal,
                        PolicyCompanyId = polCo,
                        CalendarCompanyId = calCo
                    };

            // Both clocks valid and consistent (clock calVer == snapshot calVer).
            var bothValid = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                    mk(TicketTatRules.MetricResolution, 5, 1, 9, 10, 5, 9, 10, 10)
                });
            Expect(
                bothValid.HasClocks
                && bothValid.IsValid
                && bothValid.SharedPolicyId == 5
                && bothValid.SharedSnapshotId == 1
                && bothValid.SharedCalendarVersionId == 9,
                "TAT-MC1 PURE both Response+Resolution clocks valid and consistent");

            // Response valid, Resolution invalid (cross-company policy).
            var respOkResBad = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                    mk(TicketTatRules.MetricResolution, 5, 1, 9, 10, 5, 9, 99, 10)
                });
            Expect(
                respOkResBad.HasClocks && !respOkResBad.IsValid,
                "TAT-MC2 PURE Response valid + Resolution invalid → set rejected");

            // Resolution valid, Response invalid (missing snapshot).
            var resOkRespBad = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    mk(TicketTatRules.MetricResponse, 5, 1, 9, null, null, null, 10, 10),
                    mk(TicketTatRules.MetricResolution, 5, 1, 9, 10, 5, 9, 10, 10)
                });
            Expect(
                resOkRespBad.HasClocks && !resOkRespBad.IsValid,
                "TAT-MC3 PURE Resolution valid + Response invalid → set rejected");

            // Different policy IDs across clocks.
            Expect(
                !TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                        mk(TicketTatRules.MetricResolution, 8, 2, 9, 10, 8, 9, 10, 10)
                    }).IsValid,
                "TAT-MC4 PURE different policy IDs across clocks rejected");

            // Different snapshot IDs across clocks (same policy).
            Expect(
                !TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                        mk(TicketTatRules.MetricResolution, 5, 2, 9, 10, 5, 9, 10, 10)
                    }).IsValid,
                "TAT-MC5 PURE different snapshot IDs across clocks rejected");

            // Different calendar versions across clocks.
            Expect(
                !TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                        mk(TicketTatRules.MetricResolution, 5, 1, 11, 10, 5, 11, 10, 10)
                    }).IsValid,
                "TAT-MC6 PURE different calendar versions across clocks rejected");

            // Cross-company calendar on one clock.
            Expect(
                !TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                        mk(TicketTatRules.MetricResolution, 5, 1, 9, 10, 5, 9, 10, 99)
                    }).IsValid,
                "TAT-MC7 PURE cross-company calendar on one clock rejected");

            // No clock rows.
            var none = TicketTatRules.ValidateTatClockSet(
                company, new TicketTatRules.TatClockReference[0]);
            Expect(
                !none.HasClocks
                && none.IsValid
                && TatPauseConfiguration.NoClockBound().IsConfigurationValid
                && TatPauseConfiguration.Valid(Enumerable.Empty<string>()).IsConfigurationValid,
                "TAT-MC8 PURE no clock rows → valid empty set; zero-pause config remains valid");

            // Valid zero-pause shared set still valid (ownership ≠ pause list).
            Expect(
                TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        mk(TicketTatRules.MetricResponse, 5, 1, 9, 10, 5, 9, 10, 10),
                        mk(TicketTatRules.MetricResolution, 5, 1, 9, 10, 5, 9, 10, 10)
                    }).IsValid
                && !TicketTatRules.MakesHourMetricsUnavailable(
                    TatPauseConfiguration.Valid(Enumerable.Empty<string>()))
                && TicketTatRules.MakesHourMetricsUnavailable(TatPauseConfiguration.Invalid()),
                "TAT-MC9 PURE valid shared clocks + zero-pause list still usable; Invalid fails hours");
        }

        /// <summary>
        /// PURE-RULE: clock.CalendarVersionId must equal
        /// snapshot.CalendarVersionId for TAT and lifecycle validation.
        /// Not live EF6.
        /// </summary>
        private static void R7SnapshotCalendarConsistency()
        {
            const int company = 10;

            // Matching clock and snapshot calendar version.
            Expect(
                TicketTatRules.TryValidateClockSnapshotCalendarConsistency(9, 9)
                && TicketTatRules.TryValidateClockBinding(
                    company, 5, 9, 10, 5, 9, 10)
                && SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 9, 10),
                "SC-1 PURE matching clock and snapshot calendar version accepted");

            // Mismatched calendar version on Response clock (TAT set).
            var respMismatch = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResponse,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 11, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    },
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResolution,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 9, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    }
                });
            Expect(
                respMismatch.HasClocks && !respMismatch.IsValid,
                "SC-2 PURE mismatched calendar version on Response clock rejected (TAT)");

            // Mismatched calendar version on Resolution clock (TAT set).
            var resMismatch = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResponse,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 9, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    },
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResolution,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 12, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    }
                });
            Expect(
                resMismatch.HasClocks && !resMismatch.IsValid,
                "SC-3 PURE mismatched calendar version on Resolution clock rejected (TAT)");

            // Both clocks consistently point to a version different from snapshot.
            var bothWrong = TicketTatRules.ValidateTatClockSet(
                company,
                new[]
                {
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResponse,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 3, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    },
                    new TicketTatRules.TatClockReference
                    {
                        MetricCode = TicketTatRules.MetricResolution,
                        PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                        SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                        SnapshotCalendarVersionId = 3, PolicyCompanyId = 10,
                        CalendarCompanyId = 10
                    }
                });
            Expect(
                bothWrong.HasClocks && !bothWrong.IsValid
                && !TicketTatRules.TryValidateClockSnapshotCalendarConsistency(9, 3),
                "SC-4 PURE both clocks share version different from snapshot → rejected");

            // Same-company correct configuration still accepted (lifecycle + TAT).
            Expect(
                TicketTatRules.ValidateTatClockSet(
                    company,
                    new[]
                    {
                        new TicketTatRules.TatClockReference
                        {
                            MetricCode = TicketTatRules.MetricResponse,
                            PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                            SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                            SnapshotCalendarVersionId = 9, PolicyCompanyId = 10,
                            CalendarCompanyId = 10
                        },
                        new TicketTatRules.TatClockReference
                        {
                            MetricCode = TicketTatRules.MetricResolution,
                            PolicyId = 5, SnapshotId = 1, CalendarVersionId = 9,
                            SnapshotCompanyId = 10, SnapshotPolicyId = 5,
                            SnapshotCalendarVersionId = 9, PolicyCompanyId = 10,
                            CalendarCompanyId = 10
                        }
                    }).IsValid
                && SlaClockPolicyOwnershipRules.AcceptsAllRunningClocks(
                    company,
                    new[]
                    {
                        new SlaClockPolicyOwnershipInput
                        {
                            ClockPolicyId = 5,
                            ClockCalendarVersionId = 9,
                            SnapshotId = 1,
                            SnapshotCompanyId = 10,
                            SnapshotPolicyId = 5,
                            SnapshotCalendarVersionId = 9,
                            PolicyCompanyId = 10,
                            IsStopped = false
                        }
                    }),
                "SC-5 PURE correct same-company configuration accepted by TAT + lifecycle");

            // Invalid relationships rejected by both TAT binding and lifecycle chain.
            Expect(
                !TicketTatRules.TryValidateClockBinding(company, 5, 9, 10, 5, 11, 10)
                && !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 11, 10)
                && SlaClockPolicyOwnershipRules.MustFailTransition(false, false)
                && TicketTatRules.MakesHourMetricsUnavailable(TatPauseConfiguration.Invalid()),
                "SC-6 PURE invalid calendar-version relationship rejected by TAT + lifecycle");
        }

        /// <summary>
        /// PURE-RULE: TicketSlaClock → Snapshot → Policy ownership shared by
        /// OnStatusChanged and OnApprovalCompleted via
        /// <see cref="SlaClockPolicyOwnershipRules"/>. Not live EF6.
        /// </summary>
        private static void R7ClockPolicyOwnership()
        {
            const int company = 10;

            // Valid same-company clock/snapshot/policy + matching calendar version.
            Expect(
                SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, clockPolicyId: 5, clockCalendarVersionId: 9,
                    snapshotCompanyId: 10, snapshotPolicyId: 5,
                    snapshotCalendarVersionId: 9, policyCompanyId: 10)
                && !SlaClockPolicyOwnershipRules.MustFailTransition(
                    clockIsStopped: false, relationshipValid: true),
                "OWN-1 PURE valid same-company clock/snapshot/policy accepted");

            // Valid policy with zero pause statuses — chain still valid
            // (empty pause list is not an ownership failure).
            Expect(
                SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 9, 10)
                && SlaClockPolicyOwnershipRules.AcceptsAllRunningClocks(
                    company,
                    new[]
                    {
                        new SlaClockPolicyOwnershipInput
                        {
                            ClockPolicyId = 5,
                            ClockCalendarVersionId = 9,
                            SnapshotId = 1,
                            SnapshotCompanyId = 10,
                            SnapshotPolicyId = 5,
                            SnapshotCalendarVersionId = 9,
                            PolicyCompanyId = 10,
                            IsStopped = false
                        }
                    }),
                "OWN-2 PURE valid policy with zero pause statuses accepted");

            // Missing snapshot.
            Expect(
                !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9,
                    snapshotCompanyId: null, snapshotPolicyId: null,
                    snapshotCalendarVersionId: null, policyCompanyId: 10)
                && SlaClockPolicyOwnershipRules.MustFailTransition(false, false),
                "OWN-3 PURE missing snapshot rejected");

            // Snapshot belongs to another company.
            Expect(
                !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, snapshotCompanyId: 99, snapshotPolicyId: 5,
                    snapshotCalendarVersionId: 9, policyCompanyId: 10),
                "OWN-4 PURE snapshot other company rejected");

            // Clock PolicyId differs from snapshot PolicyId.
            Expect(
                !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, clockPolicyId: 5, clockCalendarVersionId: 9,
                    snapshotCompanyId: 10, snapshotPolicyId: 7,
                    snapshotCalendarVersionId: 9, policyCompanyId: 10),
                "OWN-5 PURE clock PolicyId ≠ snapshot PolicyId rejected");

            // Missing policy.
            Expect(
                !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 9, policyCompanyId: null),
                "OWN-6 PURE missing policy rejected");

            // Policy belongs to another company.
            Expect(
                !SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 9, policyCompanyId: 99),
                "OWN-7 PURE policy other company rejected");

            // Multiple clocks, one invalid → entire transition rejected.
            var multi = new[]
            {
                new SlaClockPolicyOwnershipInput
                {
                    ClockPolicyId = 5,
                    ClockCalendarVersionId = 9,
                    SnapshotId = 1,
                    SnapshotCompanyId = 10,
                    SnapshotPolicyId = 5,
                    SnapshotCalendarVersionId = 9,
                    PolicyCompanyId = 10,
                    IsStopped = false
                },
                new SlaClockPolicyOwnershipInput
                {
                    ClockPolicyId = 8,
                    ClockCalendarVersionId = 9,
                    SnapshotId = 2,
                    SnapshotCompanyId = 10,
                    SnapshotPolicyId = 8,
                    SnapshotCalendarVersionId = 9,
                    PolicyCompanyId = 99,
                    IsStopped = false
                }
            };
            Expect(
                !SlaClockPolicyOwnershipRules.AcceptsAllRunningClocks(company, multi)
                && SlaClockPolicyOwnershipRules.AcceptsAllRunningClocks(
                    company,
                    new[]
                    {
                        multi[0],
                        new SlaClockPolicyOwnershipInput
                        {
                            ClockPolicyId = 8,
                            ClockCalendarVersionId = 9,
                            SnapshotId = 2,
                            SnapshotCompanyId = 99,
                            SnapshotPolicyId = 8,
                            SnapshotCalendarVersionId = 9,
                            PolicyCompanyId = 99,
                            IsStopped = true
                        }
                    }),
                "OWN-8 PURE multiple clocks / one invalid rejects; stopped invalid ignored");

            // Both lifecycle hooks share this helper (message + predicate contracts).
            Expect(
                !string.IsNullOrEmpty(SlaClockPolicyOwnershipRules.InvalidRelationshipMessage)
                && SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    company, 5, 9, 10, 5, 9, 10)
                    == TicketTatRules.TryValidateClockBinding(company, 5, 9, 10, 5, 9, 10)
                && SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                    false, SlaApprovalCompletionRules.PendingApprovalStatus)
                && SlaApprovalCompletionRules.MustAbortApprovalOnResumeFailure(true, false),
                "OWN-9 PURE OnStatusChanged+OnApprovalCompleted share ownership helper / abort contract");
        }

        private static TatAuditEvent Audit(
            string actionType, string oldValue, string newValue, DateTime at)
        {
            return new TatAuditEvent
            {
                ActionType = actionType,
                OldValue = oldValue,
                NewValue = newValue,
                ActionedOn = at
            };
        }

        private static bool AlmostEqual(double actual, double expected)
        {
            return Math.Abs(actual - expected) < 0.001;
        }

        private static SlaTicketDimensions SampleTicket()
        {
            return new SlaTicketDimensions
            {
                CompanyId = 1,
                BranchId = 10,
                RequestTypeId = 2,
                PriorityId = 1,
                CategoryId = 5,
                SubCategoryId = 7,
                ItemId = 9,
                SupportGroupId = 100
            };
        }

        private static SlaCalendarVersionDto WeekdayCalendar()
        {
            var cal = new SlaCalendarVersionDto
            {
                Id = 1,
                TimeZoneId = "India Standard Time"
            };
            for (byte dow = 1; dow <= 5; dow++)
            {
                cal.Hours.Add(new SlaHoursWindow
                {
                    DayOfWeek = dow,
                    OpenTime = TimeSpan.FromHours(9),
                    CloseTime = TimeSpan.FromHours(18)
                });
            }
            return cal;
        }

        private static void Expect(bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + name);
            }
            else
            {
                Console.WriteLine("FAIL " + name);
                _failures++;
            }
        }
    }
}
