using System;
using System.Collections.Generic;
using System.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.SlaTests
{
    /// <summary>
    /// R7 pure-rule tests including Stage-2 pause/resume and calendar gates.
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
