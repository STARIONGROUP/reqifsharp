// -------------------------------------------------------------------------------------------------
// <copyright file="ReqIFAttachmentTestFixture.cs" company="Starion Group S.A.">
//
//   SPDX-FileCopyrightText: 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ReqIFSharp.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Runtime.Serialization;
    using System.Threading;
    using System.Threading.Tasks;

    using NUnit.Framework;

    using ReqIFSharp;

    /// <summary>
    /// Suite of tests for reading and writing reqifz archives with attachments
    /// </summary>
    [TestFixture]
    public class ReqIFAttachmentTestFixture
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            this.directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "attachments-" + Guid.NewGuid());
            Directory.CreateDirectory(this.directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(this.directory, true);
        }

        [Test]
        public async Task Verify_that_an_archive_is_written_with_the_same_documents_and_attachments(
            [Values("requirements-and-objects.reqifz", "Spielwiese.reqifz", "test-multiple-reqif.reqifz")] string fileName, [Values] bool isAsync)
        {
            using var source = OpenTestFile(fileName);

            // the stream stays open after the documents are read, so the attachments can be read from it
            var reqifs = await DeserializeAsync(source, isAsync);
            var attachments = await FromArchiveAsync(source, isAsync);

            using var target = new MemoryStream();
            await SerializeAsync(reqifs, target, attachments, isAsync);

            var expected = ReadEntries(source);
            var actual = ReadEntries(target);

            Assert.That(actual.Keys, Is.EquivalentTo(expected.Keys));

            foreach (var name in expected.Keys.Where(x => !x.EndsWith(".reqif", StringComparison.Ordinal)))
            {
                Assert.That(actual[name].AsSpan().SequenceEqual(expected[name]), Is.True, name);
            }

            var copy = await DeserializeAsync(target, isAsync);

            Assert.That(copy.Select(x => x.ArchiveEntryName), Is.EqualTo(reqifs.Select(x => x.ArchiveEntryName)));

            for (var i = 0; i < reqifs.Count; i++)
            {
                TestDocuments.AssertSameGraph(new[] { reqifs[i] }, new[] { copy[i] });
            }
        }

        [Test]
        public void Verify_that_every_external_object_resolves_in_the_written_archive()
        {
            using var source = OpenTestFile("requirements-and-objects.reqifz");

            var reqifs = new ReqIFDeserializer().Deserialize(source, SupportedFileExtensionKind.Reqifz).ToList();
            var attachments = ReqIFAttachment.FromArchive(source);

            using var target = new MemoryStream();
            new ReqIFSerializer().Serialize(reqifs, target, SupportedFileExtensionKind.Reqifz, attachments);

            var externalObjects = new ReqIFDeserializer().Deserialize(target, SupportedFileExtensionKind.Reqifz)
                .SelectMany(x => x.CoreContent.SpecObjects)
                .SelectMany(x => x.Values)
                .OfType<AttributeValueXHTML>()
                .SelectMany(x => x.ExternalObjects)
                .ToList();

            var contents = attachments.ToDictionary(x => x.EntryName, x => x.Content);

            // the document refers 419 times to the 294 images
            Assert.That(externalObjects, Has.Count.EqualTo(419));
            Assert.That(externalObjects.Select(x => x.Uri).Distinct().Count(), Is.EqualTo(294));

            foreach (var externalObject in externalObjects)
            {
                using var data = new MemoryStream();
                externalObject.QueryLocalData(target, data);

                Assert.That(data.ToArray().AsSpan().SequenceEqual(contents[externalObject.Uri]), Is.True, externalObject.Uri);
            }
        }

        [Test]
        public async Task Verify_that_an_archive_can_be_written_over_the_original_with_changed_attachments([Values] bool isAsync)
        {
            var path = Path.Combine(this.directory, "archive.reqifz");
            await WriteAsync(new[] { CreateDocument("a") }, path, new[] { Attachment("media/keep.png", 1), Attachment("media/remove.png", 2) }, isAsync);

            List<ReqIF> reqifs;
            List<ReqIFAttachment> attachments;

            using (var source = File.OpenRead(path))
            {
                reqifs = await DeserializeAsync(source, isAsync);
                attachments = (await FromArchiveAsync(source, isAsync)).ToList();
            }

            attachments.RemoveAll(x => x.EntryName == "media/remove.png");
            attachments.Add(Attachment("media/new.png", 3));

            await WriteAsync(reqifs, path, attachments, isAsync);

            using var result = File.OpenRead(path);
            var entries = ReadEntries(result);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entries.Keys, Is.EqualTo(new[] { "0_a.reqif", "media/keep.png", "media/new.png" }));
                Assert.That(entries["media/keep.png"], Is.EqualTo(new byte[] { 1 }));
                Assert.That(entries["media/new.png"], Is.EqualTo(new byte[] { 3 }));
            }
        }

        [Test]
        public async Task Verify_that_invalid_arguments_leave_an_existing_file_as_it_is([Values] bool isAsync)
        {
            var path = Path.Combine(this.directory, "archive.reqifz");
            await WriteAsync(new[] { CreateDocument("a") }, path, new[] { Attachment("media/a.png", 1) }, isAsync);
            var original = await File.ReadAllBytesAsync(path);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => WriteAsync(new[] { CreateDocument("a") }, path, new[] { Attachment("a.png", 1), Attachment("a.png", 2) }, isAsync),
                    Throws.ArgumentException.With.Message.Contains("more than one attachment with the name a.png"));
                Assert.That(() => WriteAsync(new[] { CreateDocument("a") }, path, new ReqIFAttachment[] { null }, isAsync), Throws.ArgumentException);
                Assert.That(() => WriteAsync(new[] { CreateDocument("a") }, path, null, isAsync), Throws.ArgumentNullException);
                Assert.That(() => WriteAsync(Array.Empty<ReqIF>(), path, Array.Empty<ReqIFAttachment>(), isAsync), Throws.ArgumentException);
                Assert.That(() => WriteAsync(null, path, Array.Empty<ReqIFAttachment>(), isAsync), Throws.ArgumentNullException);
                Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(original));
            }
        }

        [Test]
        public async Task Verify_that_a_write_that_fails_leaves_an_existing_file_as_it_is([Values] bool isAsync, [Values("archive.reqifz", "document.reqif")] string fileName)
        {
            var path = Path.Combine(this.directory, fileName);
            await WriteAsync(new[] { CreateDocument("a") }, path, Array.Empty<ReqIFAttachment>(), isAsync);
            var original = await File.ReadAllBytesAsync(path);

            // fails after a part of the document is written
            var invalid = CreateDocument("b");
            invalid.CoreContent.SpecObjects.Add(new SpecObject { Identifier = "spec-object", Type = new SpecObjectType { Identifier = "type" }, Values = { new AttributeValueString() } });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => WriteAsync(new[] { invalid }, path, Array.Empty<ReqIFAttachment>(), isAsync), Throws.InstanceOf<SerializationException>());
                Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(original));
                Assert.That(Directory.GetFiles(this.directory), Is.EqualTo(new[] { path }), "the temporary file must be removed");
            }
        }

        [Test]
        public async Task Verify_that_a_cancelled_write_leaves_an_existing_file_as_it_is()
        {
            var path = Path.Combine(this.directory, "archive.reqifz");
            await WriteAsync(new[] { CreateDocument("a") }, path, new[] { Attachment("a.png", 1) }, true);
            var original = await File.ReadAllBytesAsync(path);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new ReqIFSerializer().SerializeAsync(new[] { CreateDocument("b") }, path, new CancellationToken(true)), Throws.InstanceOf<OperationCanceledException>());
                Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(original));
                Assert.That(Directory.GetFiles(this.directory), Is.EqualTo(new[] { path }), "the temporary file must be removed");
            }
        }

        [Test]
        public void Verify_that_invalid_attachments_are_not_written_to_a_stream([Values] bool isAsync)
        {
            var reqifs = new[] { CreateDocument("a") };
            using var stream = new MemoryStream();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => SerializeAsync(reqifs, stream, new[] { Attachment("a.png", 1) }, isAsync, SupportedFileExtensionKind.Reqif),
                    Throws.ArgumentException.With.Message.Contains("Attachments cannot be serialized to a reqif file"));
                Assert.That(() => SerializeAsync(reqifs, stream, new[] { Attachment("a.png", 1), Attachment("a.png", 2) }, isAsync),
                    Throws.ArgumentException.With.Message.Contains("more than one attachment with the name a.png"));
                Assert.That(() => SerializeAsync(reqifs, stream, new ReqIFAttachment[] { null }, isAsync), Throws.ArgumentException);
                Assert.That(() => SerializeAsync(reqifs, stream, null, isAsync), Throws.ArgumentNullException);
                Assert.That(stream.Length, Is.Zero);
            }
        }

        [Test]
        public async Task Verify_that_the_attachments_are_read_only_once([Values] bool isAsync)
        {
            var path = Path.Combine(this.directory, "archive.reqifz");
            var count = 0;

            IEnumerable<ReqIFAttachment> Attachments()
            {
                count++;
                yield return Attachment("a.png", 1);
            }

            await WriteAsync(new[] { CreateDocument("a") }, path, Attachments(), isAsync);

            using var result = File.OpenRead(path);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(count, Is.EqualTo(1));
                Assert.That(ReadEntries(result).Keys, Is.EqualTo(new[] { "0_a.reqif", "a.png" }));
            }
        }

        [Test]
        public void Verify_that_reading_attachments_from_a_stream_that_is_not_an_archive_fails([Values] bool isAsync)
        {
            using var stream = OpenTestFile("Datatype-Demo.reqif");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => FromArchiveAsync(stream, isAsync), Throws.InstanceOf<InvalidDataException>());
                Assert.That(stream.CanRead, Is.True, "the stream is owned by the caller");
            }
        }

        [Test]
        public async Task Verify_that_attachments_with_the_same_name_are_all_read_and_the_first_is_used([Values] bool isAsync)
        {
            using var stream = new MemoryStream();

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (var content in new byte[] { 1, 2 })
                {
                    using var entryStream = archive.CreateEntry("a.png").Open();
                    entryStream.WriteByte(content);
                }
            }

            var attachments = await FromArchiveAsync(stream, isAsync);

            using var data = new MemoryStream();
            new ExternalObject(new AttributeValueXHTML()) { Uri = "a.png" }.QueryLocalData(stream, data);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attachments.Select(x => x.Content.Single()), Is.EqualTo(new byte[] { 1, 2 }));
                Assert.That(data.ToArray(), Is.EqualTo(new byte[] { 1 }));
            }
        }

        [Test]
        public async Task Verify_that_attachments_cannot_be_written_to_a_reqif_file([Values] bool isAsync)
        {
            var path = Path.Combine(this.directory, "document.reqif");
            var reqifs = new[] { CreateDocument("a") };

            Assert.That(() => WriteAsync(reqifs, path, new[] { Attachment("a.png", 1) }, isAsync),
                Throws.ArgumentException.With.Message.Contains("Attachments cannot be serialized to a reqif file"));
            Assert.That(File.Exists(path), Is.False);

            // without attachments nothing is lost
            await WriteAsync(reqifs, path, Array.Empty<ReqIFAttachment>(), isAsync);

            Assert.That(new ReqIFDeserializer().Deserialize(path).Single().TheHeader.Identifier, Is.EqualTo("a"));
        }

        [Test]
        public async Task Verify_that_documents_keep_their_name_and_other_documents_get_a_free_one([Values] bool isAsync)
        {
            var documents = new[]
            {
                CreateDocument("a"),
                CreateDocument("a", "docs/original.reqif"),
                CreateDocument("b", "docs/original.reqif"),
                CreateDocument("a", "0_a.reqif"),
                CreateDocument("c")
            };

            using var stream = new MemoryStream();
            await SerializeAsync(documents, stream, Array.Empty<ReqIFAttachment>(), isAsync);

            Assert.That(ReadEntries(stream).Keys, Is.EqualTo(new[] { "1_a.reqif", "docs/original.reqif", "2_b.reqif", "0_a.reqif", "4_c.reqif" }));
        }

        [Test]
        public async Task Verify_that_the_methods_without_attachments_keep_the_entry_names([Values] bool isAsync)
        {
            using var source = OpenTestFile("test-multiple-reqif.reqifz");
            var reqifs = await DeserializeAsync(source, isAsync);

            using var target = new MemoryStream();

            if (isAsync)
            {
                await new ReqIFSerializer().SerializeAsync(reqifs, target, SupportedFileExtensionKind.Reqifz, CancellationToken.None);
            }
            else
            {
                new ReqIFSerializer().Serialize(reqifs, target, SupportedFileExtensionKind.Reqifz);
            }

            Assert.That(ReadEntries(target).Keys, Is.EqualTo(new[] { "output.reqif", "output2.reqif" }));
        }

        [Test]
        public void Verify_that_the_entry_name_of_a_document_is_validated()
        {
            var reqif = CreateDocument("a", "Folder/A.REQIF");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => reqif.ArchiveEntryName = "a.xml", Throws.ArgumentException);
                Assert.That(() => reqif.ArchiveEntryName = string.Empty, Throws.ArgumentException);
                Assert.That(reqif.ArchiveEntryName, Is.EqualTo("Folder/A.REQIF"));
                Assert.That(() => reqif.ArchiveEntryName = null, Throws.Nothing);
                Assert.That(reqif.ArchiveEntryName, Is.Null);
            }
        }

        [Test]
        public void Verify_that_the_arguments_of_an_attachment_are_validated()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new ReqIFAttachment(null, Array.Empty<byte>()), Throws.ArgumentException);
                Assert.That(() => new ReqIFAttachment(string.Empty, Array.Empty<byte>()), Throws.ArgumentException);
                Assert.That(() => new ReqIFAttachment("media/", Array.Empty<byte>()), Throws.ArgumentException);
                Assert.That(() => new ReqIFAttachment("other.ReqIF", Array.Empty<byte>()), Throws.ArgumentException);
                Assert.That(() => new ReqIFAttachment("a.png", null), Throws.ArgumentNullException);
                Assert.That(() => ReqIFAttachment.FromArchive(null), Throws.ArgumentNullException);
                Assert.That(() => ReqIFAttachment.FromArchiveAsync(null, CancellationToken.None), Throws.ArgumentNullException);
            }
        }

        [Test]
        public void Verify_that_reading_and_writing_attachments_can_be_cancelled()
        {
            using var source = OpenTestFile("Spielwiese.reqifz");
            using var target = new MemoryStream();
            var cancelled = new CancellationToken(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => ReqIFAttachment.FromArchiveAsync(source, cancelled), Throws.InstanceOf<OperationCanceledException>());
                Assert.That(() => new ReqIFSerializer().SerializeAsync(new[] { CreateDocument("a") }, target, SupportedFileExtensionKind.Reqifz, new[] { Attachment("a.png", 1) }, cancelled),
                    Throws.InstanceOf<OperationCanceledException>());
            }
        }

        private static ReqIF CreateDocument(string identifier, string archiveEntryName = null)
        {
            var reqif = ReqIF.Create("title");
            reqif.TheHeader.Identifier = identifier;
            reqif.ArchiveEntryName = archiveEntryName;

            return reqif;
        }

        private static ReqIFAttachment Attachment(string entryName, byte content) => new ReqIFAttachment(entryName, new[] { content });

        private static FileStream OpenTestFile(string fileName) => File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "TestData", fileName));

        private static Dictionary<string, byte[]> ReadEntries(Stream stream)
        {
            var entries = new Dictionary<string, byte[]>();

            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, true);

            foreach (var entry in archive.Entries.Where(x => x.Name.Length != 0))
            {
                using var entryStream = entry.Open();
                using var content = new MemoryStream();
                entryStream.CopyTo(content);
                entries.Add(entry.FullName, content.ToArray());
            }

            return entries;
        }

        private static async Task<List<ReqIF>> DeserializeAsync(Stream stream, bool isAsync)
        {
            var reqifs = isAsync
                ? await new ReqIFDeserializer().DeserializeAsync(stream, SupportedFileExtensionKind.Reqifz, CancellationToken.None)
                : new ReqIFDeserializer().Deserialize(stream, SupportedFileExtensionKind.Reqifz);

            return reqifs.ToList();
        }

        private static async Task<IReadOnlyList<ReqIFAttachment>> FromArchiveAsync(Stream stream, bool isAsync)
        {
            return isAsync
                ? await ReqIFAttachment.FromArchiveAsync(stream, CancellationToken.None)
                : ReqIFAttachment.FromArchive(stream);
        }

        private static async Task SerializeAsync(IEnumerable<ReqIF> reqifs, Stream stream, IEnumerable<ReqIFAttachment> attachments, bool isAsync, SupportedFileExtensionKind kind = SupportedFileExtensionKind.Reqifz)
        {
            IReqIFSerializer serializer = new ReqIFSerializer();

            if (isAsync)
            {
                await serializer.SerializeAsync(reqifs, stream, kind, attachments, CancellationToken.None);
            }
            else
            {
                serializer.Serialize(reqifs, stream, kind, attachments);
            }
        }

        private static async Task WriteAsync(IEnumerable<ReqIF> reqifs, string path, IEnumerable<ReqIFAttachment> attachments, bool isAsync)
        {
            IReqIFSerializer serializer = new ReqIFSerializer();

            if (isAsync)
            {
                await serializer.SerializeAsync(reqifs, path, attachments, CancellationToken.None);
            }
            else
            {
                serializer.Serialize(reqifs, path, attachments);
            }
        }
    }
}
