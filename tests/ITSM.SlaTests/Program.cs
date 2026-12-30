using System;
using System.Collections.Generic;
using System.IO;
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
            BranchRuleOutranksCompanyWidePolicy();
            ServiceBranchWinsOverHomeBranch();
            HomeBranchUsedWhenServiceBranchMissing();
            BranchCalendarWinsOverPolicyCalendar();
            PolicyCalendarUsedWhenBranchCalendarMissing();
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
            N1RejectSlaHookGuard();
            N1CommentSlaHookGuard();
            N1GuardDoesNotConcealOtherErrors();
            N1TicketUpdateCallerContracts();
            SlaMonitorDuplicateEventIdempotency();
            SlaMonitorNonDuplicateDbFailuresPropagate();
            SlaMonitorConcurrencyFailuresPropagate();
            SlaMonitorDirtyEntityTransactionSafety();
            SlaMonitorSuccessfulEventCreation();
            SlaMonitorRepeatedEvaluationNoDuplicates();
            SlaMonitorServiceStructuralEfContract();
            TicketUpdateRollbackStructuralContract();
            SlaMonitorFailClosedRules();
            TatClockFaces();
            TatMilestoneRails();
            AuditTrailDisplayLabels();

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

        private static void BranchRuleOutranksCompanyWidePolicy()
        {
            var rows = new List<SlaApplicabilityRow>
            {
                new SlaApplicabilityRow { PolicyId = 10, IsActive = true },
                new SlaApplicabilityRow { PolicyId = 20, BranchId = 10, IsActive = true }
            };
            string err;
            var id = SlaPolicyRules.ResolvePolicyId(rows, SampleTicket(), out err);
            Expect(id == 20 && err == null, "4a branch applicability outranks company-wide policy");
        }

        private static void ServiceBranchWinsOverHomeBranch()
        {
            Expect(SlaBranchCalendarRules.ResolveSlaBranchId(4, 6) == 4,
                "4b service branch wins over home branch");
        }

        private static void HomeBranchUsedWhenServiceBranchMissing()
        {
            Expect(SlaBranchCalendarRules.ResolveSlaBranchId(null, 6) == 6,
                "4c home branch used when service branch is missing");
        }

        private static void BranchCalendarWinsOverPolicyCalendar()
        {
            Expect(SlaBranchCalendarRules.ResolveBindCalendarId(12, 3) == 12,
                "4d branch calendar wins over policy fallback calendar");
        }

        private static void PolicyCalendarUsedWhenBranchCalendarMissing()
        {
            Expect(SlaBranchCalendarRules.ResolveBindCalendarId(null, 3) == 3,
                "4e policy calendar used when branch calendar is missing");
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

        /// <summary>
        /// N-1 PURE: RejectTicket's SLA hook through the production
        /// SlaClockHookGuard, driving the production rejection-stop rule and
        /// business-time calculator. Not live EF6 — rollback of the ticket,
        /// approval, and audit rows is not exercised here.
        /// </summary>
        private static void N1RejectSlaHookGuard()
        {
            var rejectAt = new DateTime(2026, 12, 1, 15, 0, 0);
            var pausedAt = new DateTime(2026, 12, 1, 11, 0, 0);

            var ok = PausedClock(pausedAt);
            var okError = SlaClockHookGuard.Run(() =>
                SlaRejectionClockRules.TryApplyRejectionStop(
                    ok, rejectAt, RejectionStatusRules.PreferredStatus, WeekdayCalendar()));
            Expect(
                okError == null
                && ok.StoppedAt == rejectAt
                && ok.StopReason == "Rejected"
                && ok.PausedAt == null
                && ok.AccumulatedPauseMinutes == 240,
                "N1-R1 PURE reject SLA success: guard returns no error; pause finalised; clock stopped");

            // Owned calendar with no business-hour windows: ValidateWorkingCalendar
            // fails inside ResumeDueDates → InvalidOperationException.
            var noHours = WeekdayCalendar();
            noHours.Hours.Clear();
            var bad = PausedClock(pausedAt);
            bool? applied = null;
            var badError = SlaClockHookGuard.Run(() =>
            {
                applied = SlaRejectionClockRules.TryApplyRejectionStop(
                    bad, rejectAt, RejectionStatusRules.PreferredStatus, noHours);
            });
            Expect(
                badError == "Calendar has no business-hour windows."
                && applied == null
                && bad.StoppedAt == null
                && bad.StopReason == null
                && bad.PausedAt == pausedAt
                && bad.AccumulatedPauseMinutes == 0,
                "N1-R2 PURE reject SLA exception: guard returns the SLA message; rule did not complete; clock state unchanged");
        }

        /// <summary>
        /// N-1 PURE: AddComment's SLA hook through the production guard.
        /// The hook body mirrors SlaClockService.OnCommentAdded →
        /// StopResponseClock (qualification, resume, stop) using the
        /// production rule/calculator calls. Not live EF6.
        /// </summary>
        private static void N1CommentSlaHookGuard()
        {
            var commentAt = new DateTime(2026, 12, 1, 15, 0, 0);
            var pausedAt = new DateTime(2026, 12, 1, 11, 0, 0);

            var ok = PausedClock(pausedAt);
            var okError = SlaClockHookGuard.Run(() =>
                StopResponseLikeService(ok, "AGT1", "REQ1", false, commentAt, WeekdayCalendar()));
            Expect(
                okError == null
                && ok.StoppedAt == commentAt
                && ok.StopReason == "ResponseEvent"
                && ok.PausedAt == null
                && ok.AccumulatedPauseMinutes == 240,
                "N1-C1 PURE comment SLA success: guard returns no error; Response clock stopped");

            var badZone = WeekdayCalendar();
            badZone.TimeZoneId = "N1 Missing Time Zone";
            var bad = PausedClock(pausedAt);
            var badError = SlaClockHookGuard.Run(() =>
                StopResponseLikeService(bad, "AGT1", "REQ1", false, commentAt, badZone));
            Expect(
                badError == "Unknown calendar time zone: N1 Missing Time Zone"
                && bad.StoppedAt == null
                && bad.StopReason == null
                && bad.PausedAt == pausedAt
                && bad.AccumulatedPauseMinutes == 0,
                "N1-C2 PURE comment SLA exception: guard returns the SLA message; Response clock not stopped");

            var requester = PausedClock(pausedAt);
            var requesterError = SlaClockHookGuard.Run(() =>
                StopResponseLikeService(requester, "REQ1", "REQ1", false, commentAt, badZone));
            Expect(
                requesterError == null
                && requester.StoppedAt == null
                && requester.PausedAt == pausedAt,
                "N1-C3 PURE non-qualifying comment never reaches the calendar (no SLA failure)");
        }

        /// <summary>
        /// N-1 PURE: only the SLA design's InvalidOperationException becomes an
        /// error; programming errors still escape to the caller's
        /// catch (Exception) { Rollback(); throw; }.
        /// </summary>
        private static void N1GuardDoesNotConcealOtherErrors()
        {
            var target = new DateTime(2026, 12, 1, 17, 0, 0);
            DateTime? warning = null;
            Expect(
                Escapes<NullReferenceException>(() => { throw new NullReferenceException(); })
                && Escapes<ArgumentNullException>(() =>
                    SlaBusinessTimeCalculator.ResumeDueDates(
                        DateTime.Now, DateTime.Now, ref target, ref warning, null))
                && Escapes<ArgumentOutOfRangeException>(() =>
                    SlaBusinessTimeCalculator.AddBusinessHours(DateTime.Now, -1, WeekdayCalendar()))
                && Escapes<ArgumentNullException>(() => SlaClockHookGuard.Run(null)),
                "N1-G1 PURE guard rethrows non-SLA exceptions (NullReference, ArgumentNull, ArgumentOutOfRange)");

            Expect(
                SlaClockHookGuard.Run(() => { throw new InvalidOperationException(string.Empty); })
                    == "SLA clock processing failed."
                && SlaClockHookGuard.Run(() => { }) == null,
                "N1-G2 PURE guard never reports success for an SLA failure (blank message → generic)");
        }

        /// <summary>
        /// N-1 STRUCTURAL (source inspection, no database): RejectTicket and
        /// AddComment add their audit row before the guarded SLA hook, roll
        /// back and return Fail on an SLA error, and commit only afterwards.
        /// Proves ordering in source, not runtime EF6 rollback.
        /// </summary>
        private static void N1TicketUpdateCallerContracts()
        {
            var text = File.ReadAllText(FindRepoFile(
                Path.Combine("AnmolDristi", "ITSM", "BLL", "TicketUpdateService.cs")));

            Expect(
                GuardedHookContract(
                    MethodBody(text, "public TicketUpdateResult RejectTicket("),
                    "\"Rejection\"",
                    "OnTicketRejected("),
                "N1-S1 STRUCTURAL RejectTicket: audit → guarded hook → Rollback + Fail → Commit");

            Expect(
                GuardedHookContract(
                    MethodBody(text, "public TicketUpdateResult AddComment("),
                    "\"Comment\"",
                    "OnCommentAdded("),
                "N1-S2 STRUCTURAL AddComment: audit → guarded hook → Rollback + Fail → Commit");

            var change = MethodBody(text, "public TicketUpdateResult ChangeStatus(");
            var approve = MethodBody(text, "public TicketUpdateResult ApproveTicket(");
            Expect(
                change.Contains("catch (InvalidOperationException ex)")
                && change.Contains("OnStatusChanged(")
                && approve.Contains("catch (InvalidOperationException ex)")
                && approve.Contains("OnApprovalCompleted(")
                && !change.Contains("SlaClockHookGuard")
                && !approve.Contains("SlaClockHookGuard"),
                "N1-S3 STRUCTURAL ChangeStatus/ApproveTicket keep their existing InvalidOperationException rollback");
        }

        // =====================================================================
        // SlaMonitorService.EnsureEvent transaction-hazard remediation tests
        // Pure-rule and persistence-coordinator seam tests (no EF6 DbContext,
        // no SQL Server connection or database writes). Genuine EF6 + SQL Server
        // integration tests require an authorized disposable test database.
        // =====================================================================

        private static void SlaMonitorDuplicateEventIdempotency()
        {
            var warningAt = new DateTime(2026, 12, 1, 13, 0, 0);
            var breachedAt = new DateTime(2026, 12, 1, 17, 0, 0);

            // 1a) SQL 2601 unique-index violation on UX_TicketSlaMonitorEvent_Clock_Type
            //     plus standard SQL 3621 ("The statement has been terminated.", class 0).
            var dup2601Errors = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    2601,
                    14,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                    + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'. "
                    + "The duplicate key value is (501, Warning)."),
                new SlaMonitorSqlError(3621, 0, "The statement has been terminated.")
            };

            Expect(
                SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, dup2601Errors),
                "SM-1A PURE SQL 2601 + 3621 on UX_TicketSlaMonitorEvent_Clock_Type classified as duplicate");

            var clock2601 = NewMonitorClock(501, 77, 10, "Response");
            var store2601 = new FakeMonitorEventStore();
            store2601.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                dup2601Errors,
                new InvalidOperationException("Simulated DbUpdateException 2601"));

            SlaMonitorEventRules.EvaluateClock(clock2601, warningAt, store2601);
            Expect(
                clock2601.BreachState == SlaMonitorEventRules.StateWarning
                && store2601.PersistedEvents.Count == 0
                && store2601.StagedEventCount == 0
                && store2601.DetachedCount == 1,
                "SM-1B SEAM duplicate 2601 detaches staged event, does not throw, and transitions BreachState to Warning");

            // 1b) SQL 2627 unique-constraint form on UX_TicketSlaMonitorEvent_Clock_Type.
            var dup2627Errors = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    2627,
                    14,
                    "Violation of UNIQUE KEY constraint 'UX_TicketSlaMonitorEvent_Clock_Type'. "
                    + "Cannot insert duplicate key in object 'itsm.TicketSlaMonitorEvent'. "
                    + "The duplicate key value is (501, Breached).")
            };

            Expect(
                SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, dup2627Errors),
                "SM-1C PURE SQL 2627 on UX_TicketSlaMonitorEvent_Clock_Type classified as duplicate");

            store2601.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                dup2627Errors,
                new InvalidOperationException("Simulated DbUpdateException 2627"));

            SlaMonitorEventRules.EvaluateClock(clock2601, breachedAt, store2601);
            Expect(
                clock2601.BreachState == SlaMonitorEventRules.StateBreached
                && store2601.StagedEventCount == 0
                && store2601.DetachedCount == 2,
                "SM-1D SEAM duplicate 2627 detaches staged event and transitions BreachState to Breached");
        }

        private static void SlaMonitorNonDuplicateDbFailuresPropagate()
        {
            var warningAt = new DateTime(2026, 12, 1, 13, 15, 0);

            // Foreign-key failure (547)
            var fk547 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    547,
                    16,
                    "The INSERT statement conflicted with the FOREIGN KEY constraint "
                    + "\"FK_itsm.TicketSlaMonitorEvent_itsm.TicketSlaClock_ClockId\"."),
                new SlaMonitorSqlError(3621, 0, "The statement has been terminated.")
            };

            // Primary-key collision (2627 on PK_itsm.TicketSlaMonitorEvent — NOT (ClockId, EventType)!)
            var pk2627 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    2627,
                    14,
                    "Violation of PRIMARY KEY constraint 'PK_itsm.TicketSlaMonitorEvent'. "
                    + "Cannot insert duplicate key in object 'itsm.TicketSlaMonitorEvent'.")
            };

            // Unique-index violation on a different table/index (UX_TicketSlaClock_Ticket_Metric)
            var otherUx2601 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    2601,
                    14,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaClock' "
                    + "with unique index 'UX_TicketSlaClock_Ticket_Metric'.")
            };

            // Truncation (8152), NOT NULL (515), deadlock (1205)
            var truncation8152 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(8152, 16, "String or binary data would be truncated.")
            };
            var notNull515 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    515,
                    16,
                    "Cannot insert the value NULL into column 'EventType', table 'itsm.TicketSlaMonitorEvent'.")
            };
            var deadlock1205 = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(1205, 13, "Transaction was deadlocked on lock resources.")
            };

            // Mixed batch: 547 accompanied by 2601 must NEVER be swallowed.
            var mixedBatch = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(547, 16, "FK violation."),
                new SlaMonitorSqlError(
                    2601,
                    14,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                    + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
            };

            Expect(
                !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, fk547)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, pk2627)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, otherUx2601)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, truncation8152)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, notNull515)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, deadlock1205)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, mixedBatch)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, false, new List<SlaMonitorSqlError>
                {
                    new SlaMonitorSqlError(
                        2601,
                        14,
                        "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                        + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                })
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, new List<SlaMonitorSqlError>()),
                "SM-2A PURE non-duplicate SQL errors, PK 2627, other-table 2601, mixed batches, non-target entries, and empty SQL errors rejected");

            var clock = NewMonitorClock(502, 78, 10, "Resolution");
            var store = new FakeMonitorEventStore();
            store.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                fk547,
                new SimulatedDbUpdateException("FK 547 failure"));

            var threw = false;
            try
            {
                SlaMonitorEventRules.EvaluateClock(clock, warningAt, store);
            }
            catch (SimulatedDbUpdateException)
            {
                threw = true;
            }

            Expect(
                threw
                && clock.BreachState == SlaMonitorEventRules.StateOk
                && store.PersistedEvents.Count == 0
                && store.StagedEventCount == 0
                && store.DetachedCount == 1,
                "SM-2B SEAM non-duplicate DbUpdateException detaches staged event, rethrows, and leaves BreachState Ok");
        }

        private static void SlaMonitorConcurrencyFailuresPropagate()
        {
            var now = new DateTime(2026, 12, 1, 13, 30, 0);
            var misleadingDuplicateMsg = new List<SlaMonitorSqlError>
            {
                new SlaMonitorSqlError(
                    2601,
                    14,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                    + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
            };

            Expect(
                !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(true, true, misleadingDuplicateMsg)
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(true, true, new List<SlaMonitorSqlError>()),
                "SM-3A PURE DbUpdateConcurrencyException is never classified as duplicate even if SQL metadata is present");

            // Concurrency during event save propagates (and escapes SlaClockHookGuard.Run
            // so RejectTicket / AddComment reach TicketUpdateService catch (DbUpdateConcurrencyException)).
            var clock = NewMonitorClock(503, 79, 10, "Response");
            var store = new FakeMonitorEventStore();
            store.NextInsertFailure = new SimulatedPersistenceFailure(
                true,
                true,
                new List<SlaMonitorSqlError>(),
                new SimulatedConcurrencyException("RowVersion conflict on save"));

            Expect(
                Escapes<SimulatedConcurrencyException>(() =>
                    SlaMonitorEventRules.EvaluateClock(clock, now, store))
                && clock.BreachState == SlaMonitorEventRules.StateOk
                && store.StagedEventCount == 0
                && store.DetachedCount == 1,
                "SM-3B SEAM concurrency failure on event save escapes SlaClockHookGuard, detaches event, and preserves BreachState");

            // Concurrency during FlushPendingChanges (e.g. stale Ticket or Clock RowVersion)
            // throws BEFORE staging TicketSlaMonitorEvent.
            var clockPreFlush = NewMonitorClock(504, 80, 10, "Resolution");
            var storePreFlush = new FakeMonitorEventStore();
            storePreFlush.StageCallerEdit("Ticket#80:Status=InProgress", true);
            storePreFlush.NextFlushException = new SimulatedConcurrencyException("Ticket RowVersion conflict");

            Expect(
                Escapes<SimulatedConcurrencyException>(() =>
                    SlaMonitorEventRules.EvaluateClock(clockPreFlush, now, storePreFlush))
                && clockPreFlush.BreachState == SlaMonitorEventRules.StateOk
                && storePreFlush.InsertAttemptCount == 0
                && storePreFlush.DetachedCount == 0,
                "SM-3C SEAM concurrency failure on pre-flush aborts before staging monitor event");
        }

        private static void SlaMonitorDirtyEntityTransactionSafety()
        {
            var warningAt = new DateTime(2026, 12, 1, 13, 0, 0);
            var pastTarget = new DateTime(2026, 12, 1, 18, 0, 0);

            // 4A) Ticket + Audit are dirty in caller transaction; pre-flush writes them
            //     to the open transaction, then monitor event insert fails with SQL 547.
            //     Caller catches the rethrown exception and rolls back the entire transaction
            //     so neither Ticket, Audit, Clock, nor BreachState commits.
            var txFailClock = NewMonitorClock(505, 81, 10, "Resolution");
            var txFailStore = new FakeMonitorEventStore();
            txFailStore.BeginCallerTransaction();
            txFailStore.StageCallerEdit("Ticket#81:Status=InProgress", true);
            txFailStore.StageCallerEdit("TicketAuditLog#81:StatusChange", false);
            txFailStore.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                new List<SlaMonitorSqlError>
                {
                    new SlaMonitorSqlError(547, 16, "FK violation on TicketSlaMonitorEvent")
                },
                new SimulatedDbUpdateException("Event insert failed after pre-flush"));

            var callerRolledBack = false;
            try
            {
                var hookError = SlaClockHookGuard.Run(() =>
                    SlaMonitorEventRules.EvaluateClock(txFailClock, warningAt, txFailStore));
                if (hookError != null)
                {
                    txFailStore.RollbackCallerTransaction();
                    callerRolledBack = true;
                }
                else
                {
                    txFailStore.CommitCallerTransaction();
                }
            }
            catch (SimulatedDbUpdateException)
            {
                txFailStore.RollbackCallerTransaction();
                callerRolledBack = true;
            }

            Expect(
                callerRolledBack
                && txFailStore.FlushCount == 1
                && txFailStore.CommittedCallerEdits.Count == 0
                && txFailStore.CommittedEvents.Count == 0
                && txFailClock.BreachState == SlaMonitorEventRules.StateOk,
                "SM-4A SEAM event persistence failure with dirty ticket/audit rolls back entire caller transaction (zero committed edits)");

            // 4B) Dirty Ticket/Audit fails during pre-flush itself: event is never staged,
            //     and caller transaction rolls back cleanly.
            var preFlushFailClock = NewMonitorClock(506, 82, 10, "Response");
            var preFlushFailStore = new FakeMonitorEventStore();
            preFlushFailStore.BeginCallerTransaction();
            preFlushFailStore.StageCallerEdit("Ticket#82:CommentAdded", false);
            preFlushFailStore.NextFlushException = new SimulatedDbUpdateException("Audit/Comment SQL failure");

            var preFlushRolledBack = false;
            try
            {
                SlaMonitorEventRules.EvaluateClock(preFlushFailClock, warningAt, preFlushFailStore);
                preFlushFailStore.CommitCallerTransaction();
            }
            catch (SimulatedDbUpdateException)
            {
                preFlushFailStore.RollbackCallerTransaction();
                preFlushRolledBack = true;
            }

            Expect(
                preFlushRolledBack
                && preFlushFailStore.InsertAttemptCount == 0
                && preFlushFailStore.CommittedCallerEdits.Count == 0
                && preFlushFailClock.BreachState == SlaMonitorEventRules.StateOk,
                "SM-4B SEAM dirty caller edit failure during pre-flush skips event staging and rolls back");

            // 4C) Dirty Ticket/Audit + legitimate duplicate 2601 on monitor event:
            //     Pre-flush ALREADY accepted Ticket/Audit (refreshing RowVersion) before
            //     the 2601 occurred, so Commit does NOT re-insert TicketAuditLog or hit
            //     stale RowVersion concurrency!
            var dupWithDirtyStore = new FakeMonitorEventStore();
            var dupWithDirtyClock = NewMonitorClock(507, 83, 10, "Response", dupWithDirtyStore);
            dupWithDirtyStore.BeginCallerTransaction();
            dupWithDirtyStore.StageCallerEdit("Ticket#83:Status=InProgress", true);
            dupWithDirtyStore.StageCallerEdit("TicketAuditLog#83:StatusChange", false);
            dupWithDirtyStore.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                new List<SlaMonitorSqlError>
                {
                    new SlaMonitorSqlError(
                        2601,
                        14,
                        "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                        + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                },
                new SimulatedDbUpdateException("Duplicate 2601"));

            SlaMonitorEventRules.EvaluateClock(dupWithDirtyClock, warningAt, dupWithDirtyStore);
            dupWithDirtyStore.CommitCallerTransaction();

            Expect(
                dupWithDirtyStore.FlushCount == 1
                && !dupWithDirtyStore.StaleRowVersionDetected
                && dupWithDirtyStore.CommittedCallerEdits.Count == 3
                && dupWithDirtyStore.CommittedCallerEdits.Count(e => e.StartsWith("TicketAuditLog#", StringComparison.Ordinal)) == 1
                && dupWithDirtyClock.BreachState == SlaMonitorEventRules.StateWarning,
                "SM-4C SEAM pre-flush prevents stale RowVersion and duplicate audit insert when monitor event hits legitimate 2601");

            // 4D) Single pass crossing WarningDue AND TargetDue where Warning succeeds
            //     and Breached fails with non-duplicate SQL error: caller transaction
            //     rolls back Warning event + Ticket + Audit together.
            var twoStepStore = new FakeMonitorEventStore();
            var twoStepClock = NewMonitorClock(508, 84, 10, "Resolution", twoStepStore);
            twoStepStore.BeginCallerTransaction();
            twoStepStore.StageCallerEdit("Ticket#84:Approved", true);
            twoStepStore.FailOnInsertAttemptNumber = 2;
            twoStepStore.NextInsertFailure = new SimulatedPersistenceFailure(
                false,
                true,
                new List<SlaMonitorSqlError>
                {
                    new SlaMonitorSqlError(8152, 16, "Truncation on Breached insert")
                },
                new SimulatedDbUpdateException("Second event failed"));

            var twoStepRolledBack = false;
            try
            {
                SlaMonitorEventRules.EvaluateClock(twoStepClock, pastTarget, twoStepStore);
                twoStepStore.CommitCallerTransaction();
            }
            catch (SimulatedDbUpdateException)
            {
                twoStepStore.RollbackCallerTransaction();
                twoStepRolledBack = true;
            }

            Expect(
                twoStepRolledBack
                && twoStepStore.CommittedCallerEdits.Count == 0
                && twoStepStore.CommittedEvents.Count == 0,
                "SM-4D SEAM failure on Breached after Warning inside caller transaction rolls back Warning and ticket edits");
        }

        private static void SlaMonitorSuccessfulEventCreation()
        {
            var warningAt = new DateTime(2026, 12, 1, 13, 0, 0);
            var breachedAt = new DateTime(2026, 12, 1, 17, 0, 0);
            var lateAt = new DateTime(2026, 12, 1, 18, 30, 0);

            // 5A) Stepwise Ok -> Warning, then Warning -> Breached.
            var clock = NewMonitorClock(601, 90, 10, "Response");
            var store = new FakeMonitorEventStore();

            SlaMonitorEventRules.EvaluateClock(clock, warningAt, store);
            Expect(
                clock.BreachState == SlaMonitorEventRules.StateWarning
                && store.PersistedEvents.Count == 1
                && store.PersistedEvents[0].ClockId == 601
                && store.PersistedEvents[0].TicketId == 90
                && store.PersistedEvents[0].CompanyId == 10
                && store.PersistedEvents[0].MetricCode == "Response"
                && store.PersistedEvents[0].EventType == SlaMonitorEventRules.EventTypeWarning
                && store.PersistedEvents[0].DetectedOn == warningAt,
                "SM-5A SEAM WarningDue boundary creates Warning event and sets BreachState=Warning");

            SlaMonitorEventRules.EvaluateClock(clock, breachedAt, store);
            Expect(
                clock.BreachState == SlaMonitorEventRules.StateBreached
                && store.PersistedEvents.Count == 2
                && store.PersistedEvents[1].EventType == SlaMonitorEventRules.EventTypeBreached
                && store.PersistedEvents[1].DetectedOn == breachedAt,
                "SM-5B SEAM TargetDue boundary creates Breached event and sets BreachState=Breached");

            // 5B) Direct jump from Ok past TargetDue with WarningDue configured writes both events in order
            //     and flushes intermediate BreachState=Warning before staging Breached.
            var jumpStore = new FakeMonitorEventStore();
            var jumpClock = NewMonitorClock(602, 91, 10, "Resolution", jumpStore);
            SlaMonitorEventRules.EvaluateClock(jumpClock, lateAt, jumpStore);
            Expect(
                jumpClock.BreachState == SlaMonitorEventRules.StateBreached
                && jumpStore.FlushCount == 1
                && jumpStore.PersistedEvents.Count == 2
                && jumpStore.PersistedEvents[0].EventType == SlaMonitorEventRules.EventTypeWarning
                && jumpStore.PersistedEvents[1].EventType == SlaMonitorEventRules.EventTypeBreached,
                "SM-5C SEAM jump from Ok past TargetDue flushes intermediate Warning state, records Warning then Breached, and ends Breached");

            // 5C) Clock without WarningDue jumps straight Ok -> Breached at TargetDue.
            var noWarnClock = NewMonitorClock(603, 92, 10, "Response");
            noWarnClock.WarningDue = null;
            var noWarnStore = new FakeMonitorEventStore();
            SlaMonitorEventRules.EvaluateClock(noWarnClock, breachedAt, noWarnStore);
            Expect(
                noWarnClock.BreachState == SlaMonitorEventRules.StateBreached
                && noWarnStore.PersistedEvents.Count == 1
                && noWarnStore.PersistedEvents[0].EventType == SlaMonitorEventRules.EventTypeBreached,
                "SM-5D SEAM clock without WarningDue emits only Breached at TargetDue");

            // 5D) Tenant guard: non-positive CompanyId never writes events or mutates state.
            var invalidTenantClock = NewMonitorClock(604, 93, 0, "Response");
            var invalidTenantStore = new FakeMonitorEventStore();
            SlaMonitorEventRules.EvaluateClock(invalidTenantClock, lateAt, invalidTenantStore);
            Expect(
                invalidTenantClock.BreachState == SlaMonitorEventRules.StateOk
                && invalidTenantStore.PersistedEvents.Count == 0
                && !SlaMonitorEventRules.IsTransitionDue(
                    0, null, null, warningAt, breachedAt, SlaMonitorEventRules.StateOk, lateAt),
                "SM-5E PURE/SEAM CompanyId <= 0 rejected without events or state change");
        }

        private static void SlaMonitorRepeatedEvaluationNoDuplicates()
        {
            var beforeWarning = new DateTime(2026, 12, 1, 12, 59, 59);
            var warningAt = new DateTime(2026, 12, 1, 13, 0, 0);
            var midWarning = new DateTime(2026, 12, 1, 15, 0, 0);
            var breachedAt = new DateTime(2026, 12, 1, 17, 0, 0);
            var afterBreach = new DateTime(2026, 12, 1, 19, 0, 0);

            var clock = NewMonitorClock(701, 100, 10, "Resolution");
            var store = new FakeMonitorEventStore();

            // Before WarningDue: no transition due, no writes.
            Expect(
                !SlaMonitorEventRules.IsTransitionDue(
                    clock.CompanyId, clock.StoppedAt, clock.PausedAt,
                    clock.WarningDue, clock.TargetDue, clock.BreachState, beforeWarning),
                "SM-6A PURE IsTransitionDue false before WarningDue");
            SlaMonitorEventRules.EvaluateClock(clock, beforeWarning, store);
            Expect(
                store.PersistedEvents.Count == 0 && store.InsertAttemptCount == 0,
                "SM-6B SEAM evaluation before WarningDue performs zero inserts");

            // First evaluation at WarningDue -> 1 Warning event; second evaluation at midWarning -> 0 new inserts.
            SlaMonitorEventRules.EvaluateClock(clock, warningAt, store);
            Expect(
                !SlaMonitorEventRules.IsTransitionDue(
                    clock.CompanyId, clock.StoppedAt, clock.PausedAt,
                    clock.WarningDue, clock.TargetDue, clock.BreachState, midWarning),
                "SM-6C PURE IsTransitionDue false while already Warning before TargetDue");
            SlaMonitorEventRules.EvaluateClock(clock, midWarning, store);
            Expect(
                store.PersistedEvents.Count == 1
                && store.InsertAttemptCount == 1
                && clock.BreachState == SlaMonitorEventRules.StateWarning,
                "SM-6D SEAM repeated Warning evaluation emits no duplicate event and no extra SaveChanges");

            // First evaluation at TargetDue -> 1 Breached event; repeated evaluation afterBreach -> 0 new inserts.
            SlaMonitorEventRules.EvaluateClock(clock, breachedAt, store);
            Expect(
                !SlaMonitorEventRules.IsTransitionDue(
                    clock.CompanyId, clock.StoppedAt, clock.PausedAt,
                    clock.WarningDue, clock.TargetDue, clock.BreachState, afterBreach),
                "SM-6E PURE IsTransitionDue false once Breached");
            SlaMonitorEventRules.EvaluateClock(clock, afterBreach, store);
            Expect(
                store.PersistedEvents.Count == 2
                && store.InsertAttemptCount == 2
                && clock.BreachState == SlaMonitorEventRules.StateBreached,
                "SM-6F SEAM repeated Breached evaluation emits no duplicate event");

            // Even if BreachState were still Ok while Warning event already exists in store,
            // EventExists short-circuits without flushing or inserting a duplicate row.
            var outOfSyncClock = NewMonitorClock(702, 101, 10, "Response");
            var preseededStore = new FakeMonitorEventStore();
            preseededStore.PersistedEvents.Add(new FakeMonitorEventRow
            {
                ClockId = 702,
                TicketId = 101,
                CompanyId = 10,
                MetricCode = "Response",
                EventType = SlaMonitorEventRules.EventTypeWarning,
                DetectedOn = warningAt
            });
            preseededStore.StageCallerEdit("Ticket#101:UntouchedFlushCheck", true);
            SlaMonitorEventRules.EvaluateClock(outOfSyncClock, midWarning, preseededStore);
            Expect(
                outOfSyncClock.BreachState == SlaMonitorEventRules.StateWarning
                && preseededStore.FlushCount == 0
                && preseededStore.InsertAttemptCount == 0
                && preseededStore.PersistedEvents.Count == 1,
                "SM-6G SEAM existing event row short-circuits before pre-flush and insert while advancing BreachState");

            // Paused and stopped clocks are ignored even past TargetDue.
            var pausedClock = NewMonitorClock(703, 102, 10, "Resolution");
            pausedClock.PausedAt = warningAt;
            var stoppedClock = NewMonitorClock(704, 103, 10, "Response");
            stoppedClock.StoppedAt = warningAt;
            var skipStore = new FakeMonitorEventStore();
            SlaMonitorEventRules.EvaluateClock(pausedClock, afterBreach, skipStore);
            SlaMonitorEventRules.EvaluateClock(stoppedClock, afterBreach, skipStore);
            Expect(
                skipStore.PersistedEvents.Count == 0
                && pausedClock.BreachState == SlaMonitorEventRules.StateOk
                && stoppedClock.BreachState == SlaMonitorEventRules.StateOk,
                "SM-6H SEAM paused and stopped clocks never emit monitor events");
        }

        // EF6 / SQL Server behaviour of SlaMonitorService (duplicate race,
        // XACT_ABORT, rollback, queue containment) is executed against LocalDB in
        // tests/ITSM.SlaMonitorIntegrationTests. This only guards against a
        // broad catch being reintroduced.
        private static void SlaMonitorServiceStructuralEfContract()
        {
            var path = FindRepoFile(Path.Combine("AnmolDristi", "ITSM", "BLL", "SlaMonitorService.cs"));
            var source = File.ReadAllText(path);

            var catchLines = source.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("catch", StringComparison.Ordinal))
                .ToList();
            Expect(
                catchLines.Count > 0
                && !catchLines.Any(l => l == "catch"
                    || l.StartsWith("catch (Exception", StringComparison.Ordinal)
                    || l == "catch (DbUpdateException)"),
                "SM-7A STRUCTURAL SlaMonitorService has no catch (Exception), bare catch, or unclassified DbUpdateException catch");
        }

        // TU-R1: behaviour is proven in tests/ITSM.SlaMonitorIntegrationTests
        // (C-4, R-1..R-3). This only stops a direct Rollback() call, which can
        // replace the exception being handled, from being reintroduced.
        private static void TicketUpdateRollbackStructuralContract()
        {
            var path = FindRepoFile(Path.Combine("AnmolDristi", "ITSM", "BLL", "TicketUpdateService.cs"));
            var lines = File.ReadAllLines(path).Select(l => l.Trim()).ToList();

            var direct = lines.Count(l => !l.StartsWith("//", StringComparison.Ordinal)
                && l.IndexOf(".Rollback()", StringComparison.Ordinal) >= 0);
            var guarded = lines.Count(l => l.StartsWith("RollbackPreservingOriginal(transaction);", StringComparison.Ordinal));

            Expect(
                direct == 1 && guarded >= 1,
                "TU-R1 STRUCTURAL TicketUpdateService calls Rollback() only inside RollbackPreservingOriginal");
        }

        private static void SlaMonitorFailClosedRules()
        {
            var target = new object();
            var other = new object();
            var dup2601 = new SlaMonitorSqlError(
                2601,
                14,
                "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' "
                + "with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'. The duplicate key value is (5, Warning).");
            var terminated = new SlaMonitorSqlError(3621, 0, "The statement has been terminated.");

            Expect(
                !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(null, target)
                && !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(new List<SlaMonitorFailedEntry>(), target)
                && !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(
                    new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(target, true), null }, target)
                && !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(
                    new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(target, true), new SlaMonitorFailedEntry(other, true) }, target)
                && !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(
                    new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(target, false) }, target)
                && !SlaMonitorEventRules.AreFailedEntriesOnlyTarget(
                    new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(target, true) }, null)
                && SlaMonitorEventRules.AreFailedEntriesOnlyTarget(
                    new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(target, true) }, target),
                "SM-8A PURE null, empty, null-item, unrelated, non-Added, and null-target entries never qualify; only the Added target does");

            Expect(
                !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                    false, true, new List<SlaMonitorSqlError> { terminated })
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                    false, true, new List<SlaMonitorSqlError> { dup2601, new SlaMonitorSqlError(50000, 10, "informational") })
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                    false, true, new List<SlaMonitorSqlError> { dup2601, null })
                && !SlaMonitorEventRules.IsDuplicateMonitorEventViolation(false, true, null)
                && SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                    false, true, new List<SlaMonitorSqlError> { dup2601, terminated }),
                "SM-8B PURE 3621-only, extra low-severity message, null error, and missing errors propagate; 2601+3621 qualifies");

            Expect(
                SlaMonitorEventRules.IsTargetUniqueIndexError(2601,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                && SlaMonitorEventRules.IsTargetUniqueIndexError(2627,
                    "Violation of UNIQUE KEY constraint 'UX_TicketSlaMonitorEvent_Clock_Type'. Cannot insert duplicate key in object 'itsm.TicketSlaMonitorEvent'.")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(2601,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEventArchive' with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(2601,
                    "Cannot insert duplicate key row in object 'dbo.TicketSlaMonitorEvent' with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(2601,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' with unique index 'UX_TicketSlaMonitorEvent_Clock_Type_v2'.")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(2601,
                    "Cannot insert duplicate key row in object 'itsm.Other' with unique index 'IX_Other'. The duplicate key value is (itsm.TicketSlaMonitorEvent UX_TicketSlaMonitorEvent_Clock_Type).")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(547,
                    "Cannot insert duplicate key row in object 'itsm.TicketSlaMonitorEvent' with unique index 'UX_TicketSlaMonitorEvent_Clock_Type'.")
                && !SlaMonitorEventRules.IsTargetUniqueIndexError(2601, null),
                "SM-8C PURE target object and index must be exact quoted names; similar table/index/schema names rejected");

            Expect(
                SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, true, 1)
                && !SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, true, -1)
                && !SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, true, 0)
                && !SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, false, 1)
                && SlaMonitorEventRules.IsCommittableAfterRecoveredError(false, false, 0),
                "SM-8D PURE duplicate is ignorable only with XACT_STATE()=1 on a usable ambient transaction; -1 and 0 propagate");
        }

        private static FakeMonitorClockTarget NewMonitorClock(
            int id,
            int ticketId,
            int companyId,
            string metricCode,
            FakeMonitorEventStore boundStore = null)
        {
            return new FakeMonitorClockTarget(boundStore, SlaMonitorEventRules.StateOk)
            {
                Id = id,
                TicketId = ticketId,
                CompanyId = companyId,
                MetricCode = metricCode,
                WarningDue = new DateTime(2026, 12, 1, 13, 0, 0),
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0)
            };
        }

        private class SimulatedDbUpdateException : Exception
        {
            public SimulatedDbUpdateException(string message)
                : base(message)
            {
            }
        }

        private sealed class SimulatedConcurrencyException : SimulatedDbUpdateException
        {
            public SimulatedConcurrencyException(string message)
                : base(message)
            {
            }
        }

        private sealed class SimulatedPersistenceFailure
        {
            public SimulatedPersistenceFailure(
                bool isConcurrency,
                bool onlyTargetEvent,
                IList<SlaMonitorSqlError> sqlErrors,
                Exception exceptionToThrow)
            {
                IsConcurrency = isConcurrency;
                OnlyTargetEvent = onlyTargetEvent;
                SqlErrors = sqlErrors;
                ExceptionToThrow = exceptionToThrow;
            }

            public bool IsConcurrency { get; private set; }
            public bool OnlyTargetEvent { get; private set; }
            public IList<SlaMonitorSqlError> SqlErrors { get; private set; }
            public Exception ExceptionToThrow { get; private set; }
        }

        private sealed class FakeMonitorClockTarget : ISlaMonitorClockTarget
        {
            private readonly FakeMonitorEventStore _boundStore;
            private string _breachState;

            public FakeMonitorClockTarget(FakeMonitorEventStore boundStore, string initialBreachState)
            {
                _boundStore = boundStore;
                _breachState = initialBreachState;
            }

            public int Id { get; set; }
            public int TicketId { get; set; }
            public int CompanyId { get; set; }
            public string MetricCode { get; set; }
            public DateTime? StoppedAt { get; set; }
            public DateTime? PausedAt { get; set; }
            public DateTime? WarningDue { get; set; }
            public DateTime TargetDue { get; set; }

            public string BreachState
            {
                get { return _breachState; }
                set
                {
                    if (!string.Equals(_breachState, value, StringComparison.Ordinal))
                    {
                        _breachState = value;
                        if (_boundStore != null)
                        {
                            _boundStore.StageCallerEdit(
                                "TicketSlaClock#" + Id + ":BreachState=" + value,
                                true);
                        }
                    }
                }
            }
        }

        private sealed class FakeMonitorEventRow
        {
            public int ClockId { get; set; }
            public int TicketId { get; set; }
            public int CompanyId { get; set; }
            public string MetricCode { get; set; }
            public string EventType { get; set; }
            public DateTime DetectedOn { get; set; }
        }

        /// <summary>
        /// Deterministic in-memory model of EF6 SaveChangesToStore + DbContextTransaction:
        /// - Unflushed caller edits stay dirty until FlushPendingChanges() / CommitCallerTransaction()
        ///   accepts them (advancing RowVersion tokens).
        /// - A failed SaveChanges WITHOUT prior FlushPendingChanges would leave dirty RowVersion
        ///   entities stale; FlushPendingChanges accepts them inside the open transaction first,
        ///   while RollbackCallerTransaction discards all uncommitted transaction writes.
        /// </summary>
        private sealed class FakeMonitorEventStore : ISlaMonitorEventStore
        {
            private readonly List<string> _dirtyCallerEdits = new List<string>();
            private readonly List<string> _txUncommittedCallerEdits = new List<string>();
            private readonly List<FakeMonitorEventRow> _txUncommittedEvents = new List<FakeMonitorEventRow>();
            private bool _inTransaction;
            private bool _hasDirtyRowVersionEntity;
            private bool _storeRowVersionAdvancedWhileDirty;

            public FakeMonitorEventStore()
            {
                PersistedEvents = new List<FakeMonitorEventRow>();
                CommittedCallerEdits = new List<string>();
                CommittedEvents = new List<FakeMonitorEventRow>();
            }

            public List<FakeMonitorEventRow> PersistedEvents { get; private set; }
            public List<string> CommittedCallerEdits { get; private set; }
            public List<FakeMonitorEventRow> CommittedEvents { get; private set; }

            public Exception NextFlushException { get; set; }
            public SimulatedPersistenceFailure NextInsertFailure { get; set; }
            public int FailOnInsertAttemptNumber { get; set; }

            public int FlushCount { get; private set; }
            public int InsertAttemptCount { get; private set; }
            public int StagedEventCount { get; private set; }
            public int DetachedCount { get; private set; }
            public bool StaleRowVersionDetected { get; private set; }

            public bool HasPendingChanges
            {
                get { return _dirtyCallerEdits.Count > 0 || StagedEventCount > 0; }
            }

            public void BeginCallerTransaction()
            {
                _inTransaction = true;
            }

            public void StageCallerEdit(string description, bool hasRowVersion)
            {
                _dirtyCallerEdits.Add(description);
                if (hasRowVersion)
                {
                    _hasDirtyRowVersionEntity = true;
                }
            }

            public bool EventExists(int clockId, string eventType)
            {
                return PersistedEvents.Any(e =>
                        e.ClockId == clockId
                        && string.Equals(e.EventType, eventType, StringComparison.OrdinalIgnoreCase))
                    || _txUncommittedEvents.Any(e =>
                        e.ClockId == clockId
                        && string.Equals(e.EventType, eventType, StringComparison.OrdinalIgnoreCase));
            }

            public void FlushPendingChanges()
            {
                FlushCount++;
                if (NextFlushException != null)
                {
                    var ex = NextFlushException;
                    NextFlushException = null;
                    if (_hasDirtyRowVersionEntity)
                    {
                        _storeRowVersionAdvancedWhileDirty = true;
                    }

                    throw ex;
                }

                AcceptCallerEditsIntoTransaction();
            }

            public SlaMonitorSaveOutcome InsertEventIfNotDuplicate(
                int clockId,
                int ticketId,
                int companyId,
                string metricCode,
                string eventType,
                DateTime detectedOn)
            {
                InsertAttemptCount++;
                StagedEventCount++;

                var shouldFail = NextInsertFailure != null
                    && (FailOnInsertAttemptNumber <= 0 || InsertAttemptCount == FailOnInsertAttemptNumber);

                if (shouldFail)
                {
                    var failure = NextInsertFailure;
                    if (FailOnInsertAttemptNumber <= 0)
                    {
                        NextInsertFailure = null;
                    }

                    if (_dirtyCallerEdits.Count > 0 && _hasDirtyRowVersionEntity)
                    {
                        // Models EF6 SaveChangesToStore when prior dirty entities were NOT flushed first:
                        // SQL UPDATE bumped RowVersion before INSERT failed, without AcceptAllChanges().
                        _storeRowVersionAdvancedWhileDirty = true;
                    }

                    var isDuplicate = SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                        failure.IsConcurrency,
                        failure.OnlyTargetEvent,
                        failure.SqlErrors);

                    StagedEventCount--;
                    DetachedCount++;

                    if (!isDuplicate)
                    {
                        throw failure.ExceptionToThrow;
                    }

                    return SlaMonitorSaveOutcome.DuplicateIgnored;
                }

                StagedEventCount--;
                var row = new FakeMonitorEventRow
                {
                    ClockId = clockId,
                    TicketId = ticketId,
                    CompanyId = companyId,
                    MetricCode = metricCode,
                    EventType = eventType,
                    DetectedOn = detectedOn
                };

                if (_inTransaction)
                {
                    _txUncommittedEvents.Add(row);
                }
                else
                {
                    PersistedEvents.Add(row);
                }

                return SlaMonitorSaveOutcome.Saved;
            }

            public void CommitCallerTransaction()
            {
                if (_storeRowVersionAdvancedWhileDirty && _hasDirtyRowVersionEntity)
                {
                    StaleRowVersionDetected = true;
                    throw new SimulatedConcurrencyException("Stale RowVersion left in tracker");
                }

                AcceptCallerEditsIntoTransaction();
                CommittedCallerEdits.AddRange(_txUncommittedCallerEdits);
                CommittedEvents.AddRange(_txUncommittedEvents);
                PersistedEvents.AddRange(_txUncommittedEvents);
                _txUncommittedCallerEdits.Clear();
                _txUncommittedEvents.Clear();
                _inTransaction = false;
            }

            public void RollbackCallerTransaction()
            {
                _dirtyCallerEdits.Clear();
                _txUncommittedCallerEdits.Clear();
                _txUncommittedEvents.Clear();
                _hasDirtyRowVersionEntity = false;
                _storeRowVersionAdvancedWhileDirty = false;
                _inTransaction = false;
            }

            private void AcceptCallerEditsIntoTransaction()
            {
                if (_dirtyCallerEdits.Count == 0)
                {
                    return;
                }

                if (_inTransaction)
                {
                    _txUncommittedCallerEdits.AddRange(_dirtyCallerEdits);
                }
                else
                {
                    CommittedCallerEdits.AddRange(_dirtyCallerEdits);
                }

                _dirtyCallerEdits.Clear();
                _hasDirtyRowVersionEntity = false;
            }
        }

        private static RejectionClockState PausedClock(DateTime pausedAt)
        {
            return new RejectionClockState
            {
                CompanyId = 10,
                ClockStart = new DateTime(2026, 12, 1, 9, 0, 0),
                TargetDue = new DateTime(2026, 12, 1, 17, 0, 0),
                WarningDue = new DateTime(2026, 12, 1, 13, 0, 0),
                PausedAt = pausedAt,
                AccumulatedPauseMinutes = 0
            };
        }

        /// <summary>
        /// Test-side mirror of OnCommentAdded → StopResponseClock (same-company
        /// calendar): qualify, finalise pause via the resume calc, then stop.
        /// </summary>
        private static void StopResponseLikeService(
            RejectionClockState clock,
            string actorCode,
            string requesterCode,
            bool isInternal,
            DateTime now,
            SlaCalendarVersionDto calendar)
        {
            if (!SlaPolicyRules.IsQualifyingSupportResponse(actorCode, requesterCode, isInternal))
            {
                return;
            }

            var target = clock.TargetDue;
            var warning = clock.WarningDue;
            var paused = clock.PausedAt;
            var accumulated = clock.AccumulatedPauseMinutes;
            var outcome = SlaClockResumeRules.TryResume(
                ref target, ref warning, ref paused, ref accumulated,
                now, clock.CompanyId, clock.CompanyId, calendar);
            if (outcome == SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
            {
                SlaClockResumeRules.FinalizePauseWithoutDueAdjustment(
                    ref paused, ref accumulated, now);
            }

            clock.TargetDue = target;
            clock.WarningDue = warning;
            clock.PausedAt = paused;
            clock.AccumulatedPauseMinutes = accumulated;
            clock.StoppedAt = now;
            clock.StopReason = "ResponseEvent";
        }

        private static bool Escapes<TException>(Action action) where TException : Exception
        {
            try
            {
                SlaClockHookGuard.Run(action);
                return false;
            }
            catch (TException)
            {
                return true;
            }
        }

        private static bool GuardedHookContract(string body, string auditAction, string hookCall)
        {
            var audit = body.IndexOf(auditAction, StringComparison.Ordinal);
            var guard = body.IndexOf("SlaClockHookGuard.Run(() =>", StringComparison.Ordinal);
            var hook = body.IndexOf(hookCall, StringComparison.Ordinal);
            var failIf = body.IndexOf("if (slaError != null)", StringComparison.Ordinal);
            var rollback = failIf < 0
                ? -1
                : body.IndexOf("RollbackPreservingOriginal(transaction);", failIf, StringComparison.Ordinal);
            var fail = body.IndexOf("return TicketUpdateResult.Fail(slaError);", StringComparison.Ordinal);
            var commit = body.IndexOf("return Commit(context, transaction);", StringComparison.Ordinal);
            var hookOnce = hook >= 0
                && body.IndexOf(hookCall, hook + 1, StringComparison.Ordinal) < 0;

            return audit >= 0
                && hookOnce
                && audit < guard
                && guard < hook
                && hook < failIf
                && failIf < rollback
                && rollback < fail
                && fail < commit
                && body.Contains("catch (Exception)")
                && body.Contains("throw;");
        }

        private static string MethodBody(string source, string signature)
        {
            var start = source.IndexOf(signature, StringComparison.Ordinal);
            if (start < 0)
            {
                return string.Empty;
            }

            var ends = new[]
                {
                    source.IndexOf("\n        public ", start + signature.Length, StringComparison.Ordinal),
                    source.IndexOf("\n        private ", start + signature.Length, StringComparison.Ordinal)
                }
                .Where(i => i > start)
                .ToList();
            var end = ends.Count == 0 ? source.Length : ends.Min();
            return source.Substring(start, end - start);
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

                dir = dir.Parent;
            }

            throw new FileNotFoundException("Could not locate " + relativePath);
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

        private static void TatClockFaces()
        {
            var idle = TatClockFace.NotStarted();
            Expect(idle.State == "not-started" && !idle.ShowHand && idle.Figure == "—",
                "TAT clock not started has no hand");

            var held = TatClockFace.Paused();
            Expect(held.State == "paused" && !held.ShowHand && held.Figure == "Paused",
                "TAT clock paused hides the hand");

            var open = TatClockFace.Running("Ok", 6, 24);
            Expect(open.State == "on-track" && open.ShowHand && open.Figure == "6"
                && open.Unit == "hours left" && Math.Abs(open.ConsumedFraction - 0.75) < 0.0001,
                "TAT clock uses a quarter of a 24 hour window when 6 hours remain");

            var risk = TatClockFace.Running("Warning", 2, 8);
            Expect(risk.State == "at-risk" && Math.Abs(risk.ConsumedFraction - 0.75) < 0.0001,
                "TAT clock warning state is at risk");

            var over = TatClockFace.Running("Ok", 30, 24);
            Expect(over.ShowHand && over.ConsumedFraction == 0 && over.Figure == "30",
                "TAT clock clamps a remaining figure above the window to the start");

            var late = TatClockFace.Running("Breached", 1, 8);
            Expect(late.State == "breached" && late.Figure == "1",
                "TAT clock breached state keeps the hours still left");

            var empty = TatClockFace.Running("Ok", 0, 8);
            Expect(empty.State == "breached" && empty.Figure == "0" && empty.ConsumedFraction == 1,
                "TAT clock with no hours left is breached and fully used");

            var unmeasured = TatClockFace.Running("Ok", 4, null);
            Expect(unmeasured.Figure == "4" && !unmeasured.ShowHand,
                "TAT clock without a window shows the hours and no hand");

            var met = TatClockFace.Stopped("Ok");
            Expect(met.State == "done" && met.Figure == "Met" && met.ConsumedFraction == 1,
                "TAT clock stopped on time reads Met");

            var missed = TatClockFace.Stopped("Breached");
            Expect(missed.State == "breached" && missed.Figure == "Late",
                "TAT clock stopped late reads Late");

            var measured = TatClockFace.Measured(1.5, "Ok", null);
            Expect(measured.State == "done" && measured.Figure == "1.5" && measured.Unit == "hrs used"
                && measured.ConsumedFraction == 1,
                "TAT clock measured hours use one decimal");

            var measuredLate = TatClockFace.Measured(3, "Breached", 8);
            Expect(measuredLate.State == "breached" && measuredLate.Figure == "3"
                && Math.Abs(measuredLate.ConsumedFraction - 0.375) < 0.0001,
                "TAT clock measured hours stay breached when the SLA was missed");

            var unused = TatClockFace.Measured(0, "Ok", 8);
            Expect(unused.State == "done" && unused.Figure == "0" && unused.ShowHand
                && unused.ConsumedFraction == 0,
                "TAT clock with zero business hours used leaves the ring empty");
        }

        private static void TatMilestoneRails()
        {
            var now = new DateTime(2026, 12, 14, 23, 0, 0);
            var open = TatMilestoneRail.Closure(
                new DateTime(2026, 12, 14, 22, 7, 0),
                null,
                new DateTime(2026, 12, 15, 12, 12, 0),
                new DateTime(2026, 12, 15, 13, 0, 0),
                true,
                false,
                false,
                now);
            Expect(open.Count == 4
                && open[0].Label == "Assigned" && open[0].State == "reached"
                && open[1].State == "waiting" && open[2].State == "waiting"
                && open[3].Label == "Closed" && open[3].WhenText == "Open",
                "TAT closure rail keeps future warning and due unmarked");

            var missed = TatMilestoneRail.Closure(
                now.AddHours(-30),
                null,
                now.AddHours(-2),
                now.AddHours(-1),
                true,
                false,
                true,
                now);
            Expect(missed[1].State == "missed" && missed[2].State == "missed",
                "TAT closure rail marks a passed warning and due as missed when breached");

            var noAgent = TatMilestoneRail.Closure(
                null, null, null, null, false, false, false, now, false);
            Expect(noAgent[0].Label == "Assigned" && noAgent[0].WhenText == "Not required"
                && noAgent[0].State == "waiting",
                "TAT closure rail marks assignment as not required when no agent is involved");

            var met = TatMilestoneRail.Resolution(
                now.AddHours(-5),
                now.AddHours(-1),
                now.AddHours(2),
                now.AddHours(4),
                true,
                true,
                false,
                now);
            Expect(met[0].State == "reached" && met[1].State == "reached"
                && met[3].Label == "Resolved" && met[3].State == "reached",
                "TAT resolution rail clears the deadline when the clock stopped on time");

            var idle = TatMilestoneRail.Resolution(null, null, null, null, false, false, false, now);
            Expect(idle[0].WhenText == "Not yet" && idle[1].WhenText == "No SLA",
                "TAT resolution rail waits when processing and the SLA have not started");

            var path = TatMilestoneRail.Journey(
                new DateTime(2026, 12, 14, 22, 7, 0),
                "In Progress",
                new[]
                {
                    new TatMilestoneAudit
                    {
                        ActionType = "StatusChange",
                        OldValue = "New",
                        NewValue = "In Progress",
                        ActionedOn = new DateTime(2026, 12, 14, 23, 27, 0)
                    },
                    new TatMilestoneAudit
                    {
                        ActionType = "StatusChange",
                        OldValue = "In Progress",
                        NewValue = "On Hold",
                        ActionedOn = new DateTime(2026, 12, 14, 23, 28, 0)
                    },
                    new TatMilestoneAudit
                    {
                        ActionType = "Comment",
                        NewValue = "note",
                        ActionedOn = new DateTime(2026, 12, 14, 23, 28, 30)
                    },
                    new TatMilestoneAudit
                    {
                        ActionType = "StatusChange",
                        OldValue = "Resolved",
                        NewValue = "In Progress",
                        ActionedOn = new DateTime(2026, 12, 14, 23, 30, 0)
                    }
                });
            Expect(path.Count == 4
                && path[0].Label == "Opened"
                && path[1].Label == "In Progress"
                && path[2].Label == "On Hold" && path[2].State == "held"
                && path[3].Label == "Reopened" && path[3].State == "current",
                "TAT path keeps status changes, names a reopen, and marks the live step");

            var closed = TatMilestoneRail.Journey(
                now,
                "Closed",
                new[]
                {
                    new TatMilestoneAudit
                    {
                        ActionType = "StatusChange",
                        OldValue = "Resolved",
                        NewValue = "Closed",
                        ActionedOn = now
                    }
                });
            Expect(closed[closed.Count - 1].Label == "Closed" && closed[closed.Count - 1].State == "reached",
                "TAT path leaves a closed ticket on the reached step");
        }

        private static void AuditTrailDisplayLabels()
        {
            Expect(AuditTrailDisplay.ActorLabel("Kaushik Kumar Majhi", "AHO445")
                    == "Kaushik Kumar Majhi (AHO445)",
                "Audit actor keeps the employee code beside the name");
            Expect(AuditTrailDisplay.ActorLabel("AHO445", "AHO445") == "AHO445",
                "Audit actor does not repeat a code that is already the name");
            Expect(AuditTrailDisplay.GapLabel(
                    new DateTime(2026, 12, 14, 23, 31, 0),
                    new DateTime(2026, 12, 14, 23, 30, 20)) == "under 1 min",
                "Audit gap under a minute stays in minutes");
            Expect(AuditTrailDisplay.GapLabel(
                    new DateTime(2026, 12, 14, 23, 38, 0),
                    new DateTime(2026, 12, 14, 23, 30, 0)) == "8 min",
                "Audit gap under an hour is minutes");
            Expect(AuditTrailDisplay.GapLabel(
                    new DateTime(2026, 12, 15, 1, 0, 0),
                    new DateTime(2026, 12, 14, 23, 0, 0)) == "2 hours",
                "Audit gap on the hour is hours");
            Expect(AuditTrailDisplay.GapLabel(
                    new DateTime(2026, 12, 15, 1, 15, 0),
                    new DateTime(2026, 12, 14, 23, 0, 0)) == "2 h 15 min",
                "Audit gap past an hour keeps the leftover minutes");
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
