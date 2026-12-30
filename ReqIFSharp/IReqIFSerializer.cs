// -------------------------------------------------------------------------------------------------
// <copyright file="IReqIFSerializer.cs" company="Starion Group S.A.">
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
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The interface for the a <see cref="ReqIF"/> serializer
    /// </summary>
    public interface IReqIFSerializer
    {
        /// <summary>
        /// Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content in an XML-file in the corresponding path
        /// </summary>
        /// <param name="reqifs">The <see cref="ReqIF"/> object to serialize</param>
        /// <param name="fileUri">The path of the output file</param>
        void Serialize(IEnumerable<ReqIF> reqifs, string fileUri);

        /// <summary>
        /// Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="ReqIF"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="fileExtensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that specifies whether the resulting <see cref="Stream"/>
        /// contains the reqif file or a zip-archive of reqif files
        /// </param>
        void Serialize(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind);

        /// <summary>
        /// Async Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content in an XML-file in the corresponding path
        /// </summary>
        /// <param name="reqifs">The <see cref="ReqIF"/> object to serialize</param>
        /// <param name="fileUri">The path of the output file</param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        Task SerializeAsync(IEnumerable<ReqIF> reqifs, string fileUri, CancellationToken token);

        /// <summary>
        /// Async Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="ReqIF"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="fileExtensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that specifies whether the resulting <see cref="Stream"/>
        /// contains the reqif file or a zip-archive of reqif files
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        Task SerializeAsync(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, CancellationToken token);

        /// <summary>
        /// Serializes the <see cref="ReqIF"/> documents and their attachments to the file at the provided path
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="fileUri">
        /// The path of the output file, which must be a reqifz archive when there are attachments
        /// </param>
        /// <param name="attachments">
        /// The files to include in the archive next to the documents, for example those of the original archive:
        /// <see cref="ReqIFAttachment.FromArchive(Stream)"/>
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when there are attachments and the target is not an archive, or when two attachments have the same name
        /// </exception>
        void Serialize(IEnumerable<ReqIF> reqifs, string fileUri, IEnumerable<ReqIFAttachment> attachments);

        /// <summary>
        /// Serializes the <see cref="ReqIF"/> documents and their attachments to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="fileExtensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that specifies whether the resulting <see cref="Stream"/>
        /// contains the reqif file or a zip-archive of reqif files. It must be an archive when there are attachments
        /// </param>
        /// <param name="attachments">
        /// The files to include in the archive next to the documents, for example those of the original archive:
        /// <see cref="ReqIFAttachment.FromArchive(Stream)"/>
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when there are attachments and the target is not an archive, or when two attachments have the same name
        /// </exception>
        void Serialize(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, IEnumerable<ReqIFAttachment> attachments);

        /// <summary>
        /// Asynchronously serializes the <see cref="ReqIF"/> documents and their attachments to the file at the provided path
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="fileUri">
        /// The path of the output file, which must be a reqifz archive when there are attachments
        /// </param>
        /// <param name="attachments">
        /// The files to include in the archive next to the documents, for example those of the original archive:
        /// <see cref="ReqIFAttachment.FromArchive(Stream)"/>
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when there are attachments and the target is not an archive, or when two attachments have the same name
        /// </exception>
        Task SerializeAsync(IEnumerable<ReqIF> reqifs, string fileUri, IEnumerable<ReqIFAttachment> attachments, CancellationToken token);

        /// <summary>
        /// Asynchronously serializes the <see cref="ReqIF"/> documents and their attachments to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="fileExtensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that specifies whether the resulting <see cref="Stream"/>
        /// contains the reqif file or a zip-archive of reqif files. It must be an archive when there are attachments
        /// </param>
        /// <param name="attachments">
        /// The files to include in the archive next to the documents, for example those of the original archive:
        /// <see cref="ReqIFAttachment.FromArchive(Stream)"/>
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Thrown when there are attachments and the target is not an archive, or when two attachments have the same name
        /// </exception>
        Task SerializeAsync(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, IEnumerable<ReqIFAttachment> attachments, CancellationToken token);
    }
}
