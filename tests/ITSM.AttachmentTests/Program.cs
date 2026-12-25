using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.AttachmentTests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            NoFileSelectionLeavesNoDirectory();
            MultipleValidFilesAreStoredUnderTicketGuidNames();
            MixedValidAndInvalidKeepsTheValidSample();
            ExactTwentyMebibyteBoundary();
            StreamLongerThanDeclaredLengthIsDeleted();
            TraversalNamesAndStoredPathsStayInsideRoot();
            MetadataFailureDeletesOnlyThatSample();
            ThrownMetadataFailureDeletesTheSample();
            DownloadAuthorizationRules();
            InlinePreviewAllowlist();
            MissingAndUnauthorizedDownloadsShare404();
            AllowlistUsesTheFinalExtension();
            ResolutionWithoutAFileStoresNothing();
            ResolutionLimitsMatchCreationLimits();
            ResolutionRulesCoverTenantActorAndReresolution();
            ResolutionSummaryIsMandatoryAndAttachmentStaysOptional();
            ResolutionAuditTextFitsAndDoesNotStoreThePath();
            ResolutionFileFailureLeavesTheCreationFile();
            MultipleResolutionFilesAreKept();
            ResolutionRuleFailureIsShownToTheUser();
            ResolutionNotesAreAssigneeOnlyWhileResolvedAndCapped();
            DraftFilesAreStoredUnderDraftsAndMoveToTheTicket();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM attachment tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM attachment test(s) failed.");
            return 1;
        }

        private static void ResolutionNotesAreAssigneeOnlyWhileResolvedAndCapped()
        {
            Expect(ResolutionAttachmentRules.ValidateNote(null) == ResolutionAttachmentRules.NoteRequired,
                "RN-1 null note is required");
            Expect(ResolutionAttachmentRules.ValidateNote("   \r\n ") == ResolutionAttachmentRules.NoteRequired,
                "RN-2 whitespace-only note is required");
            Expect(ResolutionAttachmentRules.ValidateNote(new string('a', 1000)) == null,
                "RN-3 exactly 1000 characters is accepted (audit copy stays complete)");
            Expect(ResolutionAttachmentRules.ValidateNote(new string('a', 1001)) == ResolutionAttachmentRules.NoteTooLong,
                "RN-4 1001 characters is rejected");
            Expect(ResolutionAttachmentRules.ValidateNote("  " + new string('a', 1000) + "  ") == null,
                "RN-5 surrounding whitespace does not count toward the cap");
            Expect(ResolutionAttachmentRules.AuthorizeNote("AHO530", " aho530 ", "Resolved") == null,
                "RN-6 assignee may add a note while Resolved (trimmed, case-insensitive)");
            Expect(ResolutionAttachmentRules.AuthorizeNote("AHO531", "AHO530", "Resolved") == ResolutionAttachmentRules.NoteNotAssignee,
                "RN-7 a non-assignee cannot add a note");
            Expect(ResolutionAttachmentRules.AuthorizeNote("AHO530", "AHO530", "Closed") == ResolutionAttachmentRules.NoteNotResolved,
                "RN-8 no note once Closed");
            Expect(ResolutionAttachmentRules.AuthorizeNote("AHO530", "AHO530", "In Progress") == ResolutionAttachmentRules.NoteNotResolved,
                "RN-9 no note outside Resolved");
            Expect(ResolutionAttachmentRules.ValidateNote(string.Join("\r\n", Enumerable.Repeat(new string('b', 99), 10))) == null,
                "RN-11 CRLF line breaks count once, so a 1000-character multi-line note is accepted");
            Expect(ResolutionAttachmentRules.NormalizeNote("a\r\nb\rc") == "a\nb\nc",
                "RN-12 line breaks are stored as LF");
            Expect(ResolutionAttachmentRules.NoteAuditActionType.Length <= 50,
                "RN-10 note audit action type fits the audit column");
        }

        private static void NoFileSelectionLeavesNoDirectory()
        {
            using (var root = new TempRoot())
            {
                var none = AttachmentUploadService.SaveFiles(root.Path, 41, null, InsertOk);
                var blank = AttachmentUploadService.SaveFiles(
                    root.Path,
                    41,
                    new List<IncomingAttachment>
                    {
                        new IncomingAttachment { FileName = "", DeclaredLength = 0, Content = StreamOf(0) }
                    },
                    InsertOk);
                Expect(none.Count == 0, "no-file selection reports no failures");
                Expect(blank.Count == 0, "blank posted file is treated as no selection");
                Expect(!Directory.Exists(Path.Combine(root.Path, "41")), "no-file selection creates no ticket directory");
            }
        }

        private static void MultipleValidFilesAreStoredUnderTicketGuidNames()
        {
            using (var root = new TempRoot())
            {
                var savedNames = new List<string>();
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    7,
                    new List<IncomingAttachment>
                    {
                        Sample("notes.pdf", 4),
                        Sample("photo.JPG", 6),
                        Sample("sheet.xlsx", 3)
                    },
                    (relative, display) =>
                    {
                        savedNames.Add(display + "|" + relative);
                        return null;
                    });

                Expect(failures.Count == 0, "three allowed files produce no failures");
                Expect(savedNames.Count == 3, "three allowed files are inserted");
                var files = Directory.GetFiles(Path.Combine(root.Path, "7"));
                Expect(files.Length == 3, "three files exist under the ticket directory");
                var ticketDir = Path.Combine(root.Path, "7") + Path.DirectorySeparatorChar;
                Expect(files.All(path => path.StartsWith(ticketDir, StringComparison.OrdinalIgnoreCase)),
                    "stored files stay under the ticket directory");
                foreach (var entry in savedNames)
                {
                    var parts = entry.Split('|');
                    var storedName = Path.GetFileName(parts[1].Replace('/', Path.DirectorySeparatorChar));
                    Expect(!storedName.Equals(parts[0], StringComparison.OrdinalIgnoreCase),
                        "stored name is not the client name " + parts[0]);
                }
            }
        }

        private static void MixedValidAndInvalidKeepsTheValidSample()
        {
            using (var root = new TempRoot())
            {
                var inserted = 0;
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    8,
                    new List<IncomingAttachment>
                    {
                        Sample("ok.pdf", 5),
                        Sample("run.exe", 5),
                        Sample("bundle.zip", 5),
                        Sample("script.aspx", 5),
                        Sample("also-ok.docx", 2)
                    },
                    (relative, display) =>
                    {
                        inserted++;
                        return null;
                    });

                Expect(inserted == 3, "mixed batch inserts only the allowed files");
                Expect(failures.Count == 2, "mixed batch reports each rejected file");
                Expect(failures.Any(f => f.FileName == "run.exe" && f.Reason == AttachmentValidationService.ReasonType),
                    "exe is rejected by the allowlist");
                Expect(failures.All(f => f.FileName != "bundle.zip"), "zip is allowed");
                Expect(Directory.GetFiles(Path.Combine(root.Path, "8")).Length == 3, "rejected files are not written");
            }
        }

        private static void ExactTwentyMebibyteBoundary()
        {
            using (var root = new TempRoot())
            {
                var exact = AttachmentUploadService.SaveFiles(
                    root.Path,
                    9,
                    new List<IncomingAttachment> { Sample("exact.pdf", AttachmentValidationService.MaxBytes) },
                    InsertOk);
                var stored = Directory.GetFiles(Path.Combine(root.Path, "9"));
                Expect(exact.Count == 0 && stored.Length == 1, "exactly 20 MiB is stored");
                Expect(new FileInfo(stored[0]).Length == AttachmentValidationService.MaxBytes, "stored length is 20971520 bytes");

                var over = AttachmentUploadService.SaveFiles(
                    root.Path,
                    9,
                    new List<IncomingAttachment> { Sample("over.pdf", AttachmentValidationService.MaxBytes + 1) },
                    InsertOk);
                Expect(over.Count == 1 && over[0].Reason == AttachmentValidationService.ReasonSize,
                    "20971521 declared bytes are rejected before write");
                Expect(Directory.GetFiles(Path.Combine(root.Path, "9")).Length == 1, "over-size file is not added");

                var lied = AttachmentUploadService.SaveFiles(
                    root.Path,
                    19,
                    new List<IncomingAttachment>
                    {
                        new IncomingAttachment
                        {
                            FileName = "lied.pdf",
                            DeclaredLength = AttachmentValidationService.MaxBytes,
                            Content = new RepeatStream(AttachmentValidationService.MaxBytes + 1)
                        }
                    },
                    InsertOk);
                Expect(lied.Count == 1 && lied[0].Reason == AttachmentValidationService.ReasonSize,
                    "a stream past 20 MiB is deleted even when the declared length is 20 MiB");
                Expect(!Directory.Exists(Path.Combine(root.Path, "19")),
                    "the over-long stream does not leave a file");
            }
        }

        private static void StreamLongerThanDeclaredLengthIsDeleted()
        {
            using (var root = new TempRoot())
            {
                var called = false;
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    10,
                    new List<IncomingAttachment>
                    {
                        new IncomingAttachment
                        {
                            FileName = "short.pdf",
                            DeclaredLength = 4,
                            Content = new RepeatStream(5)
                        }
                    },
                    (relative, display) =>
                    {
                        called = true;
                        return null;
                    });

                Expect(!called, "a stream longer than its declared length is not inserted");
                Expect(failures.Count == 1 && failures[0].Reason == AttachmentValidationService.ReasonSave,
                    "declared-length overrun is reported as a save failure");
                Expect(!Directory.Exists(Path.Combine(root.Path, "10")), "partial overrun file and empty directory are removed");
            }
        }

        private static void TraversalNamesAndStoredPathsStayInsideRoot()
        {
            using (var root = new TempRoot())
            {
                var outside = Path.Combine(Path.GetDirectoryName(root.Path), "sentinel.txt");
                File.WriteAllText(outside, "secret");
                try
                {
                    var failures = AttachmentUploadService.SaveFiles(
                        root.Path,
                        11,
                        new List<IncomingAttachment>
                        {
                            Sample("..\\..\\sentinel.txt", 4),
                            Sample("../notes.pdf", 4),
                            Sample("good.pdf", 4)
                        },
                        InsertOk);

                    Expect(failures.Count == 2, "path-like names are rejected");
                    Expect(failures.All(f => f.Reason == AttachmentValidationService.ReasonName), "traversal uses the file-name reason");
                    Expect(File.ReadAllText(outside) == "secret", "traversal does not overwrite a file outside the root");
                    Expect(Directory.GetFiles(Path.Combine(root.Path, "11")).Length == 1, "the safe file is still stored");
                    Expect(AttachmentUploadService.ResolveExistingFile(root.Path, "../sentinel.txt") == null,
                        "a stored relative path with .. does not resolve");
                    Expect(AttachmentUploadService.ResolveExistingFile(root.Path, "11/../../sentinel.txt") == null,
                        "a nested .. segment does not resolve");
                    var stored = Directory.GetFiles(Path.Combine(root.Path, "11"))[0];
                    var relative = "11/" + Path.GetFileName(stored);
                    var resolved = AttachmentUploadService.ResolveExistingFile(root.Path, relative);
                    Expect(string.Equals(resolved, stored, StringComparison.OrdinalIgnoreCase),
                        "a guid path inside the ticket directory resolves");
                }
                finally
                {
                    File.Delete(outside);
                }
            }
        }

        private static void MetadataFailureDeletesOnlyThatSample()
        {
            using (var root = new TempRoot())
            {
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    12,
                    new List<IncomingAttachment>
                    {
                        Sample("bad-meta.pdf", 4),
                        Sample("kept.pdf", 4)
                    },
                    (relative, display) => display == "bad-meta.pdf"
                        ? new InvalidOperationException("metadata")
                        : null);

                Expect(failures.Count == 1 && failures[0].FileName == "bad-meta.pdf",
                    "metadata failure is reported for that file");
                Expect(failures[0].Reason == AttachmentValidationService.ReasonSave,
                    "metadata failure uses the save reason");
                Expect(Directory.GetFiles(Path.Combine(root.Path, "12")).Length == 1,
                    "the successful file remains after the other metadata insert fails");
            }
        }

        private static void ThrownMetadataFailureDeletesTheSample()
        {
            using (var root = new TempRoot())
            {
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    13,
                    new List<IncomingAttachment> { Sample("throws.pdf", 3) },
                    (relative, display) => { throw new InvalidOperationException("metadata"); });

                Expect(failures.Count == 1, "a thrown metadata error is reported");
                Expect(!Directory.Exists(Path.Combine(root.Path, "13")), "a thrown metadata error deletes the file");
            }
        }

        private static void DownloadAuthorizationRules()
        {
            Expect(AttachmentAccessRules.AllowsTicketView("A", "A", "B", false, false, 1, 9),
                "requester can view even when the company differs");
            Expect(AttachmentAccessRules.AllowsTicketView("B", "A", "B", false, false, 1, 9),
                "assignee can view");
            Expect(AttachmentAccessRules.AllowsTicketView("C", "A", "B", true, false, 1, 9),
                "pending approver can view");
            Expect(AttachmentAccessRules.AllowsTicketView("C", "A", "B", false, true, 5, 5),
                "company viewer with ITSM.Ticket.View can view the matching company");
            Expect(!AttachmentAccessRules.AllowsTicketView("C", "A", "B", false, true, 5, 9),
                "company viewer cannot view another company");
            Expect(!AttachmentAccessRules.AllowsTicketView("C", "A", "B", false, false, 5, 5),
                "a user who is not requester, assignee, pending approver, or company viewer is denied");
            Expect(AttachmentAccessRules.AllowsTicketView("A", "A", "B", false, false, 5, null),
                "requester can view a ticket that has no company");
            Expect(!AttachmentAccessRules.AllowsTicketView("", "A", "B", false, false, 5, 5),
                "a blank actor is denied");
        }

        private static void InlinePreviewAllowlist()
        {
            Expect(AttachmentAccessRules.CanPreviewInline("shot.png"), "png is shown in the portal");
            Expect(AttachmentAccessRules.CanPreviewInline("shot.JPEG"), "jpeg check ignores case");
            Expect(AttachmentAccessRules.IsImageFile("diagram.webp"), "webp is an image preview");
            Expect(AttachmentAccessRules.CanPreviewInline("note.pdf"), "pdf is shown in the portal");
            Expect(!AttachmentAccessRules.IsImageFile("note.pdf"), "pdf is not treated as an image");
            Expect(!AttachmentAccessRules.CanPreviewInline("page.html"), "html stays a download");
            Expect(!AttachmentAccessRules.CanPreviewInline("icon.svg"), "svg stays a download");
            Expect(!AttachmentAccessRules.CanPreviewInline("files.zip"), "zip stays a download");
            Expect(!AttachmentAccessRules.CanPreviewInline(null), "a missing name is not previewed");
            Expect(AttachmentAccessRules.ContentDisposition(true) == "inline", "portal view uses inline");
            Expect(AttachmentAccessRules.ContentDisposition(false) == "attachment", "download uses attachment");
        }

        private static void MissingAndUnauthorizedDownloadsShare404()
        {
            var missing = AttachmentAccessRules.ConcealDownload(false, true);
            var unauthorized = AttachmentAccessRules.ConcealDownload(true, false);
            Expect(missing && unauthorized, "missing and unauthorized downloads are both concealed");
            Expect(
                AttachmentAccessRules.DownloadStatusCode(!missing)
                == AttachmentAccessRules.DownloadStatusCode(!unauthorized),
                "missing and unauthorized downloads use the same status");
            Expect(AttachmentAccessRules.DownloadStatusCode(false) == 404, "concealed download status is 404");
            Expect(AttachmentAccessRules.DownloadStatusCode(true) == 200, "authorized download status is 200");
            Expect(!AttachmentAccessRules.ConcealDownload(true, true), "an existing visible attachment is not concealed");
        }

        private static void AllowlistUsesTheFinalExtension()
        {
            var pdf = AttachmentValidationService.Validate("report.exe.pdf", 10);
            var blocked = AttachmentValidationService.Validate("report.pdf.exe", 10);
            var upper = AttachmentValidationService.Validate("scan.PDF", 10);
            var docx = AttachmentValidationService.Validate("notes.docx", 10);
            Expect(pdf.IsValid && pdf.Extension == ".pdf", "the final .pdf extension is allowed");
            Expect(!blocked.IsValid && blocked.Reason == AttachmentValidationService.ReasonType,
                "a final .exe extension is rejected");
            Expect(upper.IsValid && upper.Extension == ".pdf", "extension checks are case-insensitive");
            Expect(docx.IsValid && docx.Extension == ".docx", ".docx remains allowed");
        }

        private static Exception InsertOk(string relative, string display)
        {
            return null;
        }

        private static IncomingAttachment Sample(string name, long length)
        {
            return new IncomingAttachment
            {
                FileName = name,
                DeclaredLength = length,
                Content = new RepeatStream(length)
            };
        }

        private static Stream StreamOf(long length)
        {
            return new RepeatStream(length);
        }

        private static void ResolutionWithoutAFileStoresNothing()
        {
            using (var root = new TempRoot())
            {
                var failures = AttachmentUploadService.SaveFiles(root.Path, 80, null, InsertOk);
                Expect(failures.Count == 0, "resolution with no file reports no failures");
                Expect(!Directory.Exists(Path.Combine(root.Path, "80")), "resolution with no file creates no directory");
            }
        }

        private static void ResolutionLimitsMatchCreationLimits()
        {
            var longName = new string('n', 252) + ".pdf";
            Expect(longName.Length == 256, "the 256-character sample is 256 characters");
            var rejected = AttachmentValidationService.Validate(longName, 4);
            Expect(!rejected.IsValid && rejected.Reason == AttachmentValidationService.ReasonName,
                "a 256-character name is rejected");

            var zip = AttachmentValidationService.Validate("notes.zip", 4);
            Expect(zip.IsValid && zip.Extension == ".zip",
                "zip is allowed for a resolution file");

            var over = AttachmentValidationService.Validate("over.pdf", AttachmentValidationService.MaxBytes + 1);
            Expect(!over.IsValid && over.Reason == AttachmentValidationService.ReasonSize,
                "one byte over 20 MiB is rejected");

            var exactName = new string('n', 251) + ".pdf";
            var accepted = AttachmentValidationService.Validate(exactName, AttachmentValidationService.MaxBytes);
            Expect(accepted.IsValid && accepted.DisplayName.Length == 255,
                "a 255-character name at 20 MiB is accepted");
        }

        private static void ResolutionRulesCoverTenantActorAndReresolution()
        {
            Expect(ResolutionAttachmentRules.AuthorizeCompany(null) == ResolutionAttachmentRules.NotFound,
                "a missing actor company is not found");
            Expect(ResolutionAttachmentRules.AuthorizeCompany(0) == ResolutionAttachmentRules.NotFound,
                "a non-positive actor company is not found");
            Expect(ResolutionAttachmentRules.AuthorizeCompany(4) == null,
                "a positive actor company passes the company gate");

            Expect(
                ResolutionAttachmentRules.AuthorizeActor("agent", "other", "Resolved")
                == ResolutionAttachmentRules.NotAssignee,
                "a requester or other agent cannot store the resolution file");
            Expect(
                ResolutionAttachmentRules.AuthorizeActor("agent", "agent", "In Progress")
                == ResolutionAttachmentRules.NotResolved,
                "upload is refused while In Progress after reopen");
            Expect(
                ResolutionAttachmentRules.AuthorizeActor("agent", "agent", "Closed")
                == ResolutionAttachmentRules.NotResolved,
                "upload is refused after Closed");
            Expect(
                ResolutionAttachmentRules.AuthorizeActor("agent", "agent", "Resolved") == null,
                "the current assignee can store a file while Resolved");

            var resolvedOn = new DateTime(2026, 11, 27, 12, 0, 0);
            Expect(
                ResolutionAttachmentRules.IsCurrent(resolvedOn.AddHours(-2), resolvedOn) == false,
                "a file from an earlier resolve cycle is not current");
            Expect(
                ResolutionAttachmentRules.IsCurrent(resolvedOn, resolvedOn),
                "a file stored on the current ResolvedOn is current");
            Expect(
                !ResolutionAttachmentRules.CanShowUploadPanel("In Progress", true),
                "the upload panel is hidden after reopen");
            Expect(
                ResolutionAttachmentRules.CanShowUploadPanel("Resolved", true),
                "the panel stays available while Resolved for the assignee after files are stored");
            Expect(
                !ResolutionAttachmentRules.CanShowUploadPanel("Resolved", false),
                "the panel stays hidden for a user who is not the assignee");
            Expect(
                !ResolutionAttachmentRules.CanShowUploadPanel("Closed", true),
                "the panel is hidden after Closed");
        }

        private static void ResolutionSummaryIsMandatoryAndAttachmentStaysOptional()
        {
            Expect(
                ResolutionSummaryRules.Validate(null) == ResolutionSummaryRules.RequiredMessage,
                "resolution summary is required");
            Expect(
                ResolutionSummaryRules.Validate("   ") == ResolutionSummaryRules.RequiredMessage,
                "whitespace-only resolution summary is refused");
            Expect(
                ResolutionSummaryRules.Validate(new string('x', 1001))
                == ResolutionSummaryRules.TooLongMessage,
                "resolution summary above 1000 characters is refused");
            Expect(ResolutionSummaryRules.Validate("Fixed the printer.") == null,
                "a non-empty resolution summary is accepted");

            // Sequence (R8 option b): status becomes Resolved first; optional
            // file panel appears only afterward for the assignee.
            Expect(
                !ResolutionAttachmentRules.CanShowUploadPanel("In Progress", true),
                "attachment control is hidden before the ticket is Resolved");
            Expect(
                ResolutionAttachmentRules.CanShowUploadPanel("Resolved", true),
                "optional attachment appears after Resolved for the assignee");
            Expect(
                ResolutionAttachmentRules.AuthorizeActor("agent", "agent", "In Progress")
                == ResolutionAttachmentRules.NotResolved,
                "attachment storage is refused before Resolved");
        }

        private static void ResolutionAuditTextFitsAndDoesNotStoreThePath()
        {
            var name = new string('a', 251) + ".pdf";
            var detail = ResolutionAttachmentRules.AuditDetail(name);
            Expect(detail == name && detail.Length == 255, "a 255-character name is stored intact");
            Expect(detail.Length <= ResolutionAttachmentRules.AuditDetailMax, "the intact name fits Detail");
            Expect(!detail.Contains("UploadedFiles") && !detail.Contains("\\"),
                "the audit detail does not contain a storage path");

            var newValue = ResolutionAttachmentRules.AuditNewValue(42);
            Expect(newValue == "42", "audit NewValue is the attachment id");
            Expect(!newValue.Contains(".pdf"), "audit NewValue is not the file name");

            var tooLong = new string('b', 1500);
            var shortened = ResolutionAttachmentRules.AuditDetail(tooLong);
            Expect(shortened.Length == ResolutionAttachmentRules.AuditDetailMax,
                "a shortened detail is exactly 1000 characters");
            Expect(shortened.StartsWith(ResolutionAttachmentRules.ShortenedNamePrefix, StringComparison.Ordinal),
                "the shortened detail shows that the name was cut");
            Expect(shortened.EndsWith("...", StringComparison.Ordinal), "the shortened detail ends with an ellipsis");
            Expect(ResolutionAttachmentRules.ShortenedNamePrefix.Length == 16, "the shortening prefix is 16 characters");
        }

        private static void ResolutionFileFailureLeavesTheCreationFile()
        {
            using (var root = new TempRoot())
            {
                var created = AttachmentUploadService.SaveFiles(
                    root.Path,
                    81,
                    new List<IncomingAttachment> { Sample("create.pdf", 5) },
                    InsertOk);
                Expect(created.Count == 0, "the creation file is stored before the resolution attempt");

                var failed = AttachmentUploadService.SaveFiles(
                    root.Path,
                    81,
                    new List<IncomingAttachment> { Sample("resolution.pdf", 6) },
                    (relative, display) => new InvalidOperationException("audit rolled back"));
                Expect(failed.Count == 1 && failed[0].Reason == AttachmentValidationService.ReasonSave,
                    "a resolution metadata failure is reported and does not undo the ticket");
                var remaining = Directory.GetFiles(Path.Combine(root.Path, "81"));
                Expect(remaining.Length == 1, "the creation file remains after the resolution file is deleted");
                Expect(
                    Path.GetFileName(remaining[0]).EndsWith(".pdf", StringComparison.OrdinalIgnoreCase),
                    "the surviving file is the creation file under the ticket directory");
            }
        }

        private static void MultipleResolutionFilesAreKept()
        {
            using (var root = new TempRoot())
            {
                string firstRelative = null;
                AttachmentUploadService.SaveFiles(
                    root.Path,
                    82,
                    new List<IncomingAttachment> { Sample("first.pdf", 4) },
                    (relative, display) =>
                    {
                        firstRelative = relative;
                        return null;
                    });
                AttachmentUploadService.SaveFiles(
                    root.Path,
                    82,
                    new List<IncomingAttachment> { Sample("create.pdf", 3) },
                    InsertOk);

                string secondRelative = null;
                var saved = AttachmentUploadService.SaveFiles(
                    root.Path,
                    82,
                    new List<IncomingAttachment>
                    {
                        Sample("second.pdf", 5),
                        Sample("bundle.zip", 6)
                    },
                    (relative, display) =>
                    {
                        secondRelative = relative;
                        return null;
                    });
                Expect(saved.Count == 0 && firstRelative != null && secondRelative != null,
                    "additional resolution files are stored without deleting earlier ones");
                Expect(!AttachmentUploadService.DeleteStoredFile(root.Path, "../sentinel.pdf"),
                    "a traversal path is not deleted");

                var names = Directory.GetFiles(Path.Combine(root.Path, "82"))
                    .Select(Path.GetFileName)
                    .ToList();
                Expect(names.Count == 4, "create plus three resolution files remain");
                Expect(names.Contains(Path.GetFileName(firstRelative.Replace('/', Path.DirectorySeparatorChar))),
                    "the earlier resolution file remains on disk");
            }
        }

        private static void ResolutionRuleFailureIsShownToTheUser()
        {
            using (var root = new TempRoot())
            {
                var failures = AttachmentUploadService.SaveFiles(
                    root.Path,
                    83,
                    new List<IncomingAttachment> { Sample("second.pdf", 4) },
                    (relative, display) =>
                        new ResolutionAttachmentRejectedException(ResolutionAttachmentRules.AlreadyStored));
                Expect(failures.Count == 1 && failures[0].Reason == ResolutionAttachmentRules.AlreadyStored,
                    "a unique-rule refusal is shown as the friendly message");
                Expect(!Directory.Exists(Path.Combine(root.Path, "83")),
                    "a refused resolution file is deleted");
            }
        }

        private static void DraftFilesAreStoredUnderDraftsAndMoveToTheTicket()
        {
            // Change Request drafts keep files under drafts/{draftId} and move them
            // to the ticket folder on submit. Ticket ids are numeric, so the two
            // folder families cannot collide.
            using (var root = new TempRoot())
            {
                Expect(AttachmentUploadService.DraftFolder(12) == "drafts/12",
                    "a draft folder is drafts/{id}");

                var saved = new List<string>();
                var failures = AttachmentUploadService.SaveDraftFiles(
                    root.Path,
                    12,
                    new List<IncomingAttachment> { Sample("plan.pdf", 5), Sample("run.exe", 5) },
                    (relative, display) =>
                    {
                        saved.Add(relative);
                        return null;
                    });
                Expect(saved.Count == 1 && saved[0].StartsWith("drafts/12/", StringComparison.Ordinal)
                    && saved[0].EndsWith(".pdf", StringComparison.Ordinal),
                    "an allowed draft file is stored under drafts/{id} with a generated name");
                Expect(failures.Count == 1 && failures[0].FileName == "run.exe"
                    && failures[0].Reason == AttachmentValidationService.ReasonType,
                    "a draft file follows the same type rules as ticket files");
                Expect(!Directory.Exists(Path.Combine(root.Path, "12")),
                    "a draft never creates a numeric ticket folder");

                var none = AttachmentUploadService.SaveDraftFiles(root.Path, 13, null, InsertOk);
                Expect(none.Count == 0 && !Directory.Exists(Path.Combine(root.Path, "drafts", "13")),
                    "no draft file selection leaves no draft folder");

                var metaFailure = AttachmentUploadService.SaveDraftFiles(
                    root.Path,
                    14,
                    new List<IncomingAttachment> { Sample("a.pdf", 3) },
                    (relative, display) => new InvalidOperationException("db down"));
                Expect(metaFailure.Count == 1 && !Directory.Exists(Path.Combine(root.Path, "drafts", "14")),
                    "a draft metadata failure removes the file and the empty draft folder");

                var target = "301/" + Guid.NewGuid().ToString("N") + ".pdf";
                Expect(AttachmentUploadService.MoveStoredFile(root.Path, saved[0], target),
                    "a draft file moves to the ticket folder");
                Expect(AttachmentUploadService.ResolveExistingFile(root.Path, target) != null
                    && AttachmentUploadService.ResolveExistingFile(root.Path, saved[0]) == null,
                    "after the move the file exists only under the ticket folder");
                Expect(!AttachmentUploadService.MoveStoredFile(root.Path, saved[0], "301/other.pdf"),
                    "moving a file that is gone reports false");

                File.WriteAllText(Path.Combine(root.Path, "drafts", "12", "keep.txt"), "x");
                File.WriteAllText(Path.Combine(root.Path, "301", "taken.pdf"), "y");
                Expect(!AttachmentUploadService.MoveStoredFile(root.Path, "drafts/12/keep.txt", "301/taken.pdf"),
                    "a move never overwrites an existing file");
                Expect(!AttachmentUploadService.MoveStoredFile(root.Path, "drafts/12/keep.txt", "../escape.txt")
                    && !AttachmentUploadService.MoveStoredFile(root.Path, "../outside.txt", "301/x.txt"),
                    "a move cannot leave the attachment root");

                AttachmentUploadService.RemoveFolderIfEmpty(root.Path, "drafts/12");
                Expect(Directory.Exists(Path.Combine(root.Path, "drafts", "12")),
                    "a draft folder that still holds a file is kept");
                File.Delete(Path.Combine(root.Path, "drafts", "12", "keep.txt"));
                AttachmentUploadService.RemoveFolderIfEmpty(root.Path, "drafts/12");
                Expect(!Directory.Exists(Path.Combine(root.Path, "drafts", "12")),
                    "an empty draft folder is removed");
            }
        }

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + message);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL " + message);
        }

        private sealed class RepeatStream : Stream
        {
            private readonly long _length;
            private long _position;

            public RepeatStream(long length)
            {
                _length = length;
            }

            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { return _length; } }
            public override long Position
            {
                get { return _position; }
                set { throw new NotSupportedException(); }
            }

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var remaining = _length - _position;
                if (remaining <= 0)
                {
                    return 0;
                }

                var n = (int)Math.Min(count, remaining);
                _position += n;
                return n;
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }
        }

        private sealed class TempRoot : IDisposable
        {
            public TempRoot()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "itsm-r3-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public string Path { get; private set; }

            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }
        }
    }
}
