// -------------------------------------------------------------------------------------------------
// <copyright file="ReqIFSerializer.cs" company="Starion Group S.A.">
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
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml;

    /// <summary>
    /// The <see cref="ReqIF"/> Serializer class
    /// </summary>
    public class ReqIFSerializer : IReqIFSerializer
    {
        /// <summary>
        /// Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content in an XML-file in the corresponding path
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="fileUri">
        /// The path of the output file
        /// </param>
        public void Serialize(IEnumerable<ReqIF> reqifs, string fileUri)
        {
            this.Serialize(reqifs, fileUri, Enumerable.Empty<ReqIFAttachment>());
        }

        /// <summary>
        /// Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="fileExtensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that specifies whether the resulting <see cref="Stream"/>
        /// contains the reqif file or a zip-archive of reqif files
        /// </param>
        public void Serialize(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind)
        {
            this.Serialize(reqifs, stream, fileExtensionKind, Enumerable.Empty<ReqIFAttachment>());
        }

        /// <summary>
        /// Async Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content in an XML-file in the corresponding path
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="fileUri">
        /// The path of the output file
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        public async Task SerializeAsync(IEnumerable<ReqIF> reqifs, string fileUri, CancellationToken token)
        {
            await this.SerializeAsync(reqifs, fileUri, Enumerable.Empty<ReqIFAttachment>(), token);
        }

        /// <summary>
        /// Async Serialize a <see cref="IEnumerable{ReqIF}"/> object and write its content to the provided <see cref="Stream"/>
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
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
        public async Task SerializeAsync(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, CancellationToken token)
        {
            await this.SerializeAsync(reqifs, stream, fileExtensionKind, Enumerable.Empty<ReqIFAttachment>(), token);
        }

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
        public void Serialize(IEnumerable<ReqIF> reqifs, string fileUri, IEnumerable<ReqIFAttachment> attachments)
        {
            FileBasedSerializerArgumentValidation(fileUri);

            var fileExtensionKind = fileUri.ConvertPathToSupportedFileExtensionKind();

            var temporaryPath = CreateTemporaryPath(fileUri);

            try
            {
                using (var fileStream = new FileStream(temporaryPath, FileMode.CreateNew))
                {
                    this.Serialize(reqifs, fileStream, fileExtensionKind, attachments);
                }

                MoveToTarget(temporaryPath, fileUri);
            }
            finally
            {
                // it is only still there when writing or moving it failed
                File.Delete(temporaryPath);
            }
        }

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
        public void Serialize(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, IEnumerable<ReqIFAttachment> attachments)
        {
            StreamBasedSerializerArgumentValidation(reqifs, stream, fileExtensionKind);
            var validAttachments = QueryValidAttachments(attachments, fileExtensionKind);

            if (fileExtensionKind == SupportedFileExtensionKind.Reqif)
            {
                WriteXmlToStream(reqifs.First(), stream);

                return;
            }

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (var document in QueryArchiveEntryNames(reqifs))
                {
                    using (var entryStream = archive.CreateEntry(document.Value, CompressionLevel.Optimal).Open())
                    {
                        WriteXmlToStream(document.Key, entryStream);
                    }
                }

                foreach (var attachment in validAttachments)
                {
                    using (var entryStream = archive.CreateEntry(attachment.EntryName, CompressionLevel.Optimal).Open())
                    {
                        entryStream.Write(attachment.Content, 0, attachment.Content.Length);
                    }
                }
            }
        }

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
        public async Task SerializeAsync(IEnumerable<ReqIF> reqifs, string fileUri, IEnumerable<ReqIFAttachment> attachments, CancellationToken token)
        {
            FileBasedSerializerArgumentValidation(fileUri);

            var fileExtensionKind = fileUri.ConvertPathToSupportedFileExtensionKind();

            var temporaryPath = CreateTemporaryPath(fileUri);

            try
            {
                using (var fileStream = new FileStream(temporaryPath, FileMode.CreateNew))
                {
                    await this.SerializeAsync(reqifs, fileStream, fileExtensionKind, attachments, token);
                }

                MoveToTarget(temporaryPath, fileUri);
            }
            finally
            {
                // it is only still there when writing or moving it failed
                File.Delete(temporaryPath);
            }
        }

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
        public async Task SerializeAsync(IEnumerable<ReqIF> reqifs, Stream stream, SupportedFileExtensionKind fileExtensionKind, IEnumerable<ReqIFAttachment> attachments, CancellationToken token)
        {
            StreamBasedSerializerArgumentValidation(reqifs, stream, fileExtensionKind);
            var validAttachments = QueryValidAttachments(attachments, fileExtensionKind);

            if (fileExtensionKind == SupportedFileExtensionKind.Reqif)
            {
                await WriteXmlToStreamAsync(reqifs.First(), stream, token);

                return;
            }

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (var document in QueryArchiveEntryNames(reqifs))
                {
                    using (var entryStream = archive.CreateEntry(document.Value, CompressionLevel.Optimal).Open())
                    {
                        await WriteXmlToStreamAsync(document.Key, entryStream, token);
                    }
                }

                foreach (var attachment in validAttachments)
                {
                    using (var entryStream = archive.CreateEntry(attachment.EntryName, CompressionLevel.Optimal).Open())
                    {
                        await entryStream.WriteAsync(attachment.Content, 0, attachment.Content.Length, token);
                    }
                }
            }
        }

        /// <summary>
        /// Queries the names of the files that hold the documents in an archive. A document keeps the <see cref="ReqIF.ArchiveEntryName"/>
        /// that it has, unless an earlier document has the same one. The other documents get a generated name that is not used yet.
        /// </summary>
        /// <param name="reqifs">
        /// The <see cref="ReqIF"/> documents
        /// </param>
        /// <returns>
        /// The documents with their names, in the order of <paramref name="reqifs"/>
        /// </returns>
        private static List<KeyValuePair<ReqIF, string>> QueryArchiveEntryNames(IEnumerable<ReqIF> reqifs)
        {
            var documents = reqifs.ToList();
            var usedNames = new HashSet<string>(StringComparer.Ordinal);

            // the names that are known go first, so that a generated name cannot take one of them
            var entryNames = documents
                .Select(x => x.ArchiveEntryName != null && usedNames.Add(x.ArchiveEntryName) ? x.ArchiveEntryName : null)
                .ToList();

            for (var i = 0; i < documents.Count; i++)
            {
                var number = i;

                while (entryNames[i] == null)
                {
                    var entryName = $"{number++}_{documents[i].TheHeader.Identifier}.reqif";

                    if (usedNames.Add(entryName))
                    {
                        entryNames[i] = entryName;
                    }
                }
            }

            return documents.Zip(entryNames, (document, entryName) => new KeyValuePair<ReqIF, string>(document, entryName)).ToList();
        }

        /// <summary>
        /// Creates the path of a temporary file in the folder of the output file. The output is written to it first, so that an
        /// existing file, which may be the original of the documents, is not lost when writing fails or is cancelled.
        /// </summary>
        /// <param name="fileUri">
        /// The path of the output file
        /// </param>
        /// <returns>
        /// The path of the temporary file
        /// </returns>
        private static string CreateTemporaryPath(string fileUri)
        {
            return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fileUri)), Path.GetRandomFileName());
        }

        /// <summary>
        /// Moves the temporary file to the output file, replacing it if it exists
        /// </summary>
        /// <param name="temporaryPath">
        /// The path of the temporary file
        /// </param>
        /// <param name="fileUri">
        /// The path of the output file
        /// </param>
        private static void MoveToTarget(string temporaryPath, string fileUri)
        {
            if (File.Exists(fileUri))
            {
                File.Replace(temporaryPath, fileUri, null);
            }
            else
            {
                File.Move(temporaryPath, fileUri);
            }
        }

        /// <summary>
        /// Validates the attachments, and copies them to a list so that the provided sequence is read only once
        /// </summary>
        /// <param name="attachments">
        /// The files to include in the archive
        /// </param>
        /// <param name="extensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that determines whether the data is serialized to
        /// an xml file or a (zip) archive
        /// </param>
        /// <returns>
        /// The attachments
        /// </returns>
        private static List<ReqIFAttachment> QueryValidAttachments(IEnumerable<ReqIFAttachment> attachments, SupportedFileExtensionKind extensionKind)
        {
            if (attachments == null)
            {
                throw new ArgumentNullException(nameof(attachments), "The attachments cannot be null.");
            }

            var validAttachments = new List<ReqIFAttachment>();
            var entryNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (var attachment in attachments)
            {
                if (attachment == null)
                {
                    throw new ArgumentException("An attachment cannot be null.", nameof(attachments));
                }

                if (extensionKind == SupportedFileExtensionKind.Reqif)
                {
                    throw new ArgumentException("Attachments cannot be serialized to a reqif file, please make use of the reqifz format.", nameof(attachments));
                }

                if (!entryNames.Add(attachment.EntryName))
                {
                    throw new ArgumentException($"There is more than one attachment with the name {attachment.EntryName}.", nameof(attachments));
                }

                validAttachments.Add(attachment);
            }

            return validAttachments;
        }

        /// <summary>
        /// Argument validation for file based operations
        /// </summary>
        /// <param name="fileUri">
        /// The path of the output ReqIF file
        /// </param>
        private static void FileBasedSerializerArgumentValidation(string fileUri)
        {
            if (fileUri == null)
            {
                throw new ArgumentNullException(nameof(fileUri), "The path of the ReqIF file cannot be null.");
            }

            if (fileUri == string.Empty)
            {
                throw new ArgumentOutOfRangeException(nameof(fileUri), "The path of the ReqIF file cannot be empty.");
            }
        }

        /// <summary>
        /// Argument validation for stream based operations
        /// </summary>
        /// <param name="reqIfs">
        /// The <see cref="IEnumerable{ReqIF}"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="extensionKind">
        /// The <see cref="SupportedFileExtensionKind"/> that determines whether the data is serialied to
        /// an xml file or a (zip) archive
        /// </param>
        private static void StreamBasedSerializerArgumentValidation(IEnumerable<ReqIF> reqIfs, Stream stream, SupportedFileExtensionKind extensionKind)
        {
            if (reqIfs == null)
            {
                throw new ArgumentNullException(nameof(reqIfs), "The reqIfs object cannot be null.");
            }
            
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream), "The stream cannot be null.");
            }

            switch (extensionKind)
            {
                case SupportedFileExtensionKind.Reqif:

                    if (reqIfs.Count() != 1)
                    {
                        throw new ArgumentException("One and only one ReqIF object can be serialized to a reqif file. If multiple ReqIF objects need to be serialized, please make use of the reqifz format.", nameof(extensionKind));
                    }

                    break;
                case SupportedFileExtensionKind.Reqifz:

                    if (!reqIfs.Any())
                    {
                        throw new ArgumentException("At least one ReqIF object must be serialized.", nameof(extensionKind));
                    }

                    break;
                default:
                    throw new ArgumentException("only .reqif, .reqifz and .zip are supported file extensions.", nameof(extensionKind));
            }
        }

        /// <summary>
        /// write the contents of the <see cref="ReqIF"/> to a file
        /// </summary>
        /// <param name="reqIf">
        /// The <see cref="ReqIF"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <returns>
        /// an awaitable task
        /// </returns>
        private static void WriteXmlToStream(ReqIF reqIf, Stream stream)
        {
            using (var writer = XmlWriter.Create(stream, CreateXmlWriterSettings(true)))
            {
                WriteXml(writer, reqIf);
                writer.Flush();
            }
        }

        /// <summary>
        /// write the contents of the <see cref="ReqIF"/> to a file
        /// </summary>
        /// <param name="reqIf">
        /// The <see cref="ReqIF"/> object to serialize
        /// </param>
        /// <param name="stream">
        /// The <see cref="Stream"/> to serialize to
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        /// <returns>
        /// an awaitable task
        /// </returns>
        private static async Task WriteXmlToStreamAsync(ReqIF reqIf, Stream stream, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            using (var writer = XmlWriter.Create(stream, CreateXmlWriterSettings(true)))
            {
                await WriteXmlAsync(writer, reqIf, token);
            }
        }

        /// <summary>
        /// Create <see cref="XmlWriterSettings"/>
        /// </summary>
        /// <returns>
        /// an instance of <see cref="XmlWriterSettings"/>
        /// </returns>
        private static XmlWriterSettings CreateXmlWriterSettings(bool asynchronous = false)
        {
            return new XmlWriterSettings
                {
                    Indent = true, 
                    Encoding = Encoding.UTF8,
                    ConformanceLevel = ConformanceLevel.Document,
                    Async = asynchronous
                };
        }

        /// <summary>
        /// Write root xml element and contained objects
        /// </summary>
        /// <param name="xmlWriter">
        /// The <see cref="XmlWriter"/> used to write the <see cref="ReqIF"/> object
        /// </param>
        /// <param name="reqIf">
        /// The <see cref="ReqIF"/> object that is to be serialized
        /// </param>
        private static void WriteXml(XmlWriter xmlWriter, ReqIF reqIf)
        {
            xmlWriter.WriteStartDocument();
            xmlWriter.WriteStartElement("REQ-IF", DefaultXmlAttributeFactory.ReqIFSchemaUri);
            reqIf.WriteXml(xmlWriter);
            xmlWriter.WriteEndElement();
            xmlWriter.WriteEndDocument();
        }

        /// <summary>
        /// Asynchronously write root xml element and contained objects
        /// </summary>
        /// <param name="xmlWriter">
        /// The <see cref="XmlWriter"/> used to write the <see cref="ReqIF"/> object
        /// </param>
        /// <param name="reqIf">
        /// The <see cref="ReqIF"/> object that is to be serialized
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        private static async Task WriteXmlAsync(XmlWriter xmlWriter, ReqIF reqIf, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            await xmlWriter.WriteStartDocumentAsync();
            await xmlWriter.WriteStartElementAsync(null,"REQ-IF", DefaultXmlAttributeFactory.ReqIFSchemaUri);
            await reqIf.WriteXmlAsync(xmlWriter, token);
            await xmlWriter.WriteEndElementAsync();
            await xmlWriter.WriteEndDocumentAsync();
        }
    }
}
