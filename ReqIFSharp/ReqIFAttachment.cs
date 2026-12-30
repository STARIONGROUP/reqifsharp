// -------------------------------------------------------------------------------------------------
// <copyright file="ReqIFAttachment.cs" company="Starion Group S.A.">
//
//   SPDX-FileCopyrightText: 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ReqIFSharp
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// A file in a reqifz archive that is not a ReqIF document, such as an image or an OLE object that is
    /// referred to by an <see cref="ExternalObject"/>
    /// </summary>
    public class ReqIFAttachment
    {
        /// <summary>
        /// The size of the buffer that is used to copy streams
        /// </summary>
        private const int BufferSize = 81920;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReqIFAttachment"/> class
        /// </summary>
        /// <param name="entryName">
        /// The name of the file in the archive, including its folder, for example <c>media/image.png</c>. This is the
        /// name that the <see cref="ExternalObject.Uri"/> of an <see cref="ExternalObject"/> refers to
        /// </param>
        /// <param name="content">
        /// The content of the file
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the <paramref name="content"/> is null
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when the <paramref name="entryName"/> is null or empty, or when it is the name of a folder or of a .reqif file
        /// </exception>
        public ReqIFAttachment(string entryName, byte[] content)
        {
            if (string.IsNullOrEmpty(entryName))
            {
                throw new ArgumentException($"The {nameof(entryName)} may not be null or empty", nameof(entryName));
            }

            if (entryName.EndsWith("/", StringComparison.Ordinal))
            {
                throw new ArgumentException($"The {nameof(entryName)} {entryName} is the name of a folder", nameof(entryName));
            }

            if (IsReqIFDocument(entryName))
            {
                throw new ArgumentException($"The {nameof(entryName)} {entryName} is the name of a ReqIF document, which cannot be an attachment", nameof(entryName));
            }

            this.EntryName = entryName;
            this.Content = content ?? throw new ArgumentNullException(nameof(content), $"The {nameof(content)} may not be null");
        }

        /// <summary>
        /// Gets the name of the file in the archive, including its folder
        /// </summary>
        public string EntryName { get; }

        /// <summary>
        /// Gets the content of the file
        /// </summary>
        public byte[] Content { get; }

        /// <summary>
        /// Reads all the files in a reqifz archive that are not ReqIF documents
        /// </summary>
        /// <param name="reqifz">
        /// The <see cref="Stream"/> that contains the reqifz archive. The stream is owned by the caller and is not disposed
        /// </param>
        /// <returns>
        /// The attachments, in the order of the archive. Their content is held in memory
        /// </returns>
        /// <remarks>
        /// A zip archive can hold several files with the same name, and all of them are returned. The <see cref="ReqIFSerializer"/>
        /// does not accept attachments with the same name, so keep one of them: <see cref="ExternalObject.QueryLocalData(Stream, Stream)"/> uses the first.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the <paramref name="reqifz"/> is null
        /// </exception>
        /// <exception cref="InvalidDataException">
        /// Thrown when the <paramref name="reqifz"/> is not a zip archive
        /// </exception>
        public static IReadOnlyList<ReqIFAttachment> FromArchive(Stream reqifz)
        {
            if (reqifz == null)
            {
                throw new ArgumentNullException(nameof(reqifz), $"The {nameof(reqifz)} may not be null");
            }

            var attachments = new List<ReqIFAttachment>();

            using (var archive = new ZipArchive(reqifz, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in archive.Entries.Where(IsAttachment))
                {
                    using (var entryStream = entry.Open())
                    using (var content = new MemoryStream())
                    {
                        entryStream.CopyTo(content, BufferSize);
                        attachments.Add(new ReqIFAttachment(entry.FullName, content.ToArray()));
                    }
                }
            }

            return attachments;
        }

        /// <summary>
        /// Asynchronously reads all the files in a reqifz archive that are not ReqIF documents
        /// </summary>
        /// <param name="reqifz">
        /// The <see cref="Stream"/> that contains the reqifz archive. The stream is owned by the caller and is not disposed
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        /// <returns>
        /// The attachments, in the order of the archive. Their content is held in memory
        /// </returns>
        /// <remarks>
        /// A zip archive can hold several files with the same name, and all of them are returned. The <see cref="ReqIFSerializer"/>
        /// does not accept attachments with the same name, so keep one of them: <see cref="ExternalObject.QueryLocalData(Stream, Stream)"/> uses the first.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the <paramref name="reqifz"/> is null
        /// </exception>
        /// <exception cref="InvalidDataException">
        /// Thrown when the <paramref name="reqifz"/> is not a zip archive
        /// </exception>
        public static Task<IReadOnlyList<ReqIFAttachment>> FromArchiveAsync(Stream reqifz, CancellationToken token)
        {
            if (reqifz == null)
            {
                throw new ArgumentNullException(nameof(reqifz), $"The {nameof(reqifz)} may not be null");
            }

            return FromArchiveInternalAsync(reqifz, token);
        }

        /// <summary>
        /// Queries whether a file in a reqifz archive is a ReqIF document
        /// </summary>
        /// <param name="entryName">
        /// The name of the file in the archive
        /// </param>
        /// <returns>
        /// true when the file has the .reqif extension
        /// </returns>
        internal static bool IsReqIFDocument(string entryName)
        {
            return entryName.EndsWith(".reqif", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Asynchronously reads all the files in a reqifz archive that are not ReqIF documents
        /// </summary>
        /// <param name="reqifz">
        /// The <see cref="Stream"/> that contains the reqifz archive
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        /// <returns>
        /// The attachments, in the order of the archive
        /// </returns>
        private static async Task<IReadOnlyList<ReqIFAttachment>> FromArchiveInternalAsync(Stream reqifz, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var attachments = new List<ReqIFAttachment>();

            using (var archive = new ZipArchive(reqifz, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in archive.Entries.Where(IsAttachment))
                {
                    using (var entryStream = entry.Open())
                    using (var content = new MemoryStream())
                    {
                        await entryStream.CopyToAsync(content, BufferSize, token);
                        attachments.Add(new ReqIFAttachment(entry.FullName, content.ToArray()));
                    }
                }
            }

            return attachments;
        }

        /// <summary>
        /// Queries whether an entry of a reqifz archive is an attachment: neither a folder nor a ReqIF document
        /// </summary>
        /// <param name="entry">
        /// The <see cref="ZipArchiveEntry"/>
        /// </param>
        /// <returns>
        /// true when the entry is an attachment
        /// </returns>
        private static bool IsAttachment(ZipArchiveEntry entry)
        {
            return !entry.FullName.EndsWith("/", StringComparison.Ordinal) && !IsReqIFDocument(entry.FullName);
        }
    }
}
