using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Writes validated bytes under the ITSM attachment root, then asks the
    /// caller to insert metadata. A metadata failure deletes that file only.
    /// </summary>
    public static class AttachmentUploadService
    {
        public delegate Exception MetadataInsert(string relativePath, string displayName);

        public static List<AttachmentFailure> SaveFiles(
            string attachmentRoot,
            int ticketId,
            IList<IncomingAttachment> files,
            MetadataInsert insertMetadata)
        {
            if (string.IsNullOrWhiteSpace(attachmentRoot))
            {
                throw new ArgumentException("Attachment root is required.", "attachmentRoot");
            }

            if (ticketId <= 0)
            {
                throw new ArgumentOutOfRangeException("ticketId");
            }

            return SaveFilesCore(
                attachmentRoot,
                ticketId.ToString(CultureInfo.InvariantCulture),
                files,
                insertMetadata);
        }

        /// <summary>
        /// Same write-then-record sequence for a Change Request draft. The
        /// files go under <c>drafts/{draftId}</c>, a folder name no ticket id
        /// can take, and move to the ticket folder when the draft is submitted.
        /// </summary>
        public static List<AttachmentFailure> SaveDraftFiles(
            string attachmentRoot,
            int draftId,
            IList<IncomingAttachment> files,
            MetadataInsert insertMetadata)
        {
            if (string.IsNullOrWhiteSpace(attachmentRoot))
            {
                throw new ArgumentException("Attachment root is required.", "attachmentRoot");
            }

            if (draftId <= 0)
            {
                throw new ArgumentOutOfRangeException("draftId");
            }

            return SaveFilesCore(
                attachmentRoot,
                DraftFolder(draftId),
                files,
                insertMetadata);
        }

        /// <summary>Relative folder that holds one draft's files.</summary>
        public static string DraftFolder(int draftId)
        {
            return "drafts/" + draftId.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Moves one stored file to another relative path under the same root,
        /// creating the target folder. Both paths must stay inside the root and
        /// the target must not exist. Returns false instead of throwing.
        /// </summary>
        public static bool MoveStoredFile(
            string attachmentRoot,
            string fromRelativePath,
            string toRelativePath)
        {
            string from;
            string to;
            if (!TryCombineUnderRoot(attachmentRoot, fromRelativePath, true, out from)
                || !TryCombineUnderRoot(attachmentRoot, toRelativePath, false, out to)
                || File.Exists(to))
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Move(from, to);
                return true;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment move failed: " + ex.GetType().Name);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment move failed: " + ex.GetType().Name);
                return false;
            }
        }

        /// <summary>
        /// Removes a folder under the root when nothing is left in it.
        /// A path outside the root, or a missing folder, is ignored.
        /// </summary>
        public static void RemoveFolderIfEmpty(string attachmentRoot, string relativeFolder)
        {
            RemoveDirectoryIfEmpty(attachmentRoot, relativeFolder);
        }

        private static List<AttachmentFailure> SaveFilesCore(
            string attachmentRoot,
            string folder,
            IList<IncomingAttachment> files,
            MetadataInsert insertMetadata)
        {
            if (insertMetadata == null)
            {
                throw new ArgumentNullException("insertMetadata");
            }

            var failures = new List<AttachmentFailure>();
            if (files == null || files.Count == 0)
            {
                return failures;
            }

            var keptFile = false;
            foreach (var file in files)
            {
                if (file == null
                    || (string.IsNullOrWhiteSpace(file.FileName) && file.DeclaredLength <= 0))
                {
                    continue;
                }

                var validation = AttachmentValidationService.Validate(
                    file.FileName,
                    file.DeclaredLength);
                if (!validation.IsValid)
                {
                    failures.Add(Failure(validation.DisplayName, validation.Reason));
                    continue;
                }

                if (file.Content == null)
                {
                    failures.Add(Failure(validation.DisplayName, AttachmentValidationService.ReasonEmpty));
                    continue;
                }

                string failureReason;
                var saved = WriteOne(
                    attachmentRoot,
                    folder,
                    validation,
                    file,
                    insertMetadata,
                    out failureReason);
                if (!saved)
                {
                    failures.Add(Failure(validation.DisplayName, failureReason));
                }
                else
                {
                    keptFile = true;
                }
            }

            if (!keptFile)
            {
                RemoveDirectoryIfEmpty(attachmentRoot, folder);
            }

            return failures;
        }

        public static string ResolveExistingFile(string attachmentRoot, string relativePath)
        {
            string fullPath;
            if (!TryCombineUnderRoot(attachmentRoot, relativePath, true, out fullPath))
            {
                return null;
            }

            return fullPath;
        }

        /// <summary>
        /// Deletes one stored file that is already under the attachment root.
        /// A path outside the root is refused. The path is not traced.
        /// </summary>
        public static bool DeleteStoredFile(string attachmentRoot, string relativePath)
        {
            string fullPath;
            if (!TryCombineUnderRoot(attachmentRoot, relativePath, false, out fullPath))
            {
                return false;
            }

            DeleteIfExists(fullPath);
            return !File.Exists(fullPath);
        }

        private static bool WriteOne(
            string attachmentRoot,
            string folder,
            AttachmentValidationResult validation,
            IncomingAttachment file,
            MetadataInsert insertMetadata,
            out string failureReason)
        {
            failureReason = AttachmentValidationService.ReasonSave;
            var relative = folder
                + "/"
                + Guid.NewGuid().ToString("N")
                + validation.Extension;

            string fullPath;
            if (!TryCombineUnderRoot(attachmentRoot, relative, false, out fullPath))
            {
                return false;
            }

            var exceeded = false;
            long total = 0;
            try
            {
                var directory = Path.GetDirectoryName(fullPath);
                Directory.CreateDirectory(directory);
                using (var output = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = file.Content.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        total += read;
                        if (total > AttachmentValidationService.MaxBytes
                            || total > file.DeclaredLength)
                        {
                            exceeded = true;
                            break;
                        }

                        output.Write(buffer, 0, read);
                    }
                }
            }
            catch (IOException ex)
            {
                DeleteIfExists(fullPath);
                TraceFailure(folder, validation.DisplayName, ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                DeleteIfExists(fullPath);
                TraceFailure(folder, validation.DisplayName, ex);
                return false;
            }

            if (exceeded || total <= 0)
            {
                DeleteIfExists(fullPath);
                if (exceeded && total > AttachmentValidationService.MaxBytes)
                {
                    failureReason = AttachmentValidationService.ReasonSize;
                }
                else if (total <= 0)
                {
                    failureReason = AttachmentValidationService.ReasonEmpty;
                }

                return false;
            }

            var metadataError = TryInsert(
                insertMetadata,
                relative,
                validation.DisplayName,
                folder);
            if (metadataError != null)
            {
                DeleteIfExists(fullPath);
                var rejected = metadataError as ResolutionAttachmentRejectedException;
                if (rejected != null && !string.IsNullOrEmpty(rejected.Message))
                {
                    failureReason = rejected.Message;
                }

                return false;
            }

            return true;
        }

        private static Exception TryInsert(
            MetadataInsert insertMetadata,
            string relativePath,
            string displayName,
            string folder)
        {
            try
            {
                var error = insertMetadata(relativePath, displayName);
                if (error == null)
                {
                    return null;
                }

                TraceFailure(folder, displayName, error);
                return error;
            }
            catch (IOException ex)
            {
                TraceFailure(folder, displayName, ex);
                return ex;
            }
            catch (UnauthorizedAccessException ex)
            {
                TraceFailure(folder, displayName, ex);
                return ex;
            }
            catch (DataException ex)
            {
                TraceFailure(folder, displayName, ex);
                return ex;
            }
            catch (InvalidOperationException ex)
            {
                TraceFailure(folder, displayName, ex);
                return ex;
            }
        }

        private static bool TryCombineUnderRoot(
            string attachmentRoot,
            string relativePath,
            bool requireExistingFile,
            out string fullPath)
        {
            fullPath = null;
            if (string.IsNullOrWhiteSpace(attachmentRoot)
                || string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            if (relativePath.IndexOf("..", StringComparison.Ordinal) >= 0
                || relativePath.IndexOf(':') >= 0
                || Path.IsPathRooted(relativePath))
            {
                return false;
            }

            var rootFull = Path.GetFullPath(attachmentRoot);
            var separator = Path.DirectorySeparatorChar;
            if (rootFull[rootFull.Length - 1] != separator)
            {
                rootFull = rootFull + separator;
            }

            var normalized = relativePath
                .Replace('/', separator)
                .Replace('\\', separator);
            var combined = Path.GetFullPath(Path.Combine(rootFull, normalized));
            if (!combined.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (requireExistingFile && !File.Exists(combined))
            {
                return false;
            }

            fullPath = combined;
            return true;
        }

        private static void RemoveDirectoryIfEmpty(string attachmentRoot, string folder)
        {
            try
            {
                string directory;
                var relative = folder;
                if (!TryCombineUnderRoot(attachmentRoot, relative, false, out directory))
                {
                    return;
                }

                if (!Directory.Exists(directory))
                {
                    return;
                }

                if (Directory.EnumerateFileSystemEntries(directory).Any())
                {
                    return;
                }

                Directory.Delete(directory);
            }
            catch (IOException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment directory cleanup failed: " + ex.GetType().Name);
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment directory cleanup failed: " + ex.GetType().Name);
            }
        }

        private static void DeleteIfExists(string fullPath)
        {
            try
            {
                if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (IOException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment cleanup failed: " + ex.GetType().Name);
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM attachment cleanup failed: " + ex.GetType().Name);
            }
        }

        private static void TraceFailure(string folder, string displayName, Exception ex)
        {
            System.Diagnostics.Trace.TraceError(
                "ITSM attachment failed in folder "
                + folder
                + " file "
                + displayName
                + ": "
                + ex.GetType().Name);
        }

        private static AttachmentFailure Failure(string fileName, string reason)
        {
            return new AttachmentFailure
            {
                FileName = fileName,
                Reason = reason
            };
        }
    }
}
