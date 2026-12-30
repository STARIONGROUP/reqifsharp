// -------------------------------------------------------------------------------------------------
// <copyright file="AlternativeIdTestFixture.cs" company="Starion Group S.A.">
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
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml;
    using System.Xml.Linq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="AlternativeId"/> class
    /// </summary>
    [TestFixture]
    public class AlternativeIdTestFixture
    {
        [Test]
        public void Verify_that_constructor_works_as_expected()
        {
            var specObject = new SpecObject();

            var alternativeId = new AlternativeId(specObject);

            Assert.That(specObject.AlternativeId, Is.EqualTo(alternativeId));

            Assert.That(alternativeId.Ident, Is.EqualTo(specObject));
        }

        [Test]
        public async Task Verify_that_an_empty_ALTERNATIVE_ID_is_read_as_no_alternative_identifier([Values] bool isAsync, [Values("self-closing", "whitespace", "empty IDENTIFIER")] string form)
        {
            // every kind of element in this document has an alternative identifier
            var original = TestDocuments.Read("reqifsharpgenerated.reqif");
            var name = TestDocuments.ReqIFNamespace + "ALTERNATIVE-ID";

            var empty = XDocument.Parse(original, LoadOptions.PreserveWhitespace);
            var wrappers = empty.Descendants(name).Where(x => x.Parent!.Name != name).ToList();
            Assert.That(wrappers, Is.Not.Empty);

            foreach (var wrapper in wrappers)
            {
                switch (form)
                {
                    case "self-closing":
                        wrapper.RemoveNodes();
                        break;
                    case "whitespace":
                        wrapper.Elements(name).Remove();
                        break;
                    default:
                        // earlier versions of the library wrote this for a datatype without an alternative identifier
                        wrapper.Element(name)!.SetAttributeValue("IDENTIFIER", string.Empty);
                        break;
                }
            }

            var without = XDocument.Parse(original, LoadOptions.PreserveWhitespace);
            without.Descendants(name).Where(x => x.Parent!.Name != name).Remove();

            var actual = await ReadAsync(empty.ToString(SaveOptions.DisableFormatting), isAsync);
            var expected = await ReadAsync(without.ToString(SaveOptions.DisableFormatting), isAsync);

            TestDocuments.AssertSameGraph(expected, actual);

            using var stream = new MemoryStream();
            new ReqIFSerializer().Serialize(actual, stream, SupportedFileExtensionKind.Reqif);

            Assert.That(Encoding.UTF8.GetString(stream.ToArray()), Does.Not.Contain("ALTERNATIVE-ID"));
        }

        [Test]
        public void Verify_that_an_alternative_identifier_that_is_read_refers_to_its_owner()
        {
            var reqif = new ReqIFDeserializer()
                .Deserialize(Path.Combine(TestContext.CurrentContext.TestDirectory, "TestData", "reqifsharpgenerated.reqif"))
                .Single();

            foreach (var datatype in reqif.CoreContent.DataTypes)
            {
                Assert.That(datatype.AlternativeId.Ident, Is.SameAs(datatype));
            }
        }

        [Test]
        public void Verify_That_WriteXmlAsync_throws_exception_when_cancelled()
        {
            using var memoryStream = new MemoryStream();
            using var writer = XmlWriter.Create(memoryStream, new XmlWriterSettings { Indent = true });

            var alternativeId = new AlternativeId();

            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.That(
                async () => await alternativeId.WriteXmlAsync(writer, cts.Token),
                Throws.Exception.TypeOf<OperationCanceledException>());
        }

        private static async Task<List<ReqIF>> ReadAsync(string xml, bool isAsync)
        {
            using var stream = TestDocuments.ToStream(xml, SupportedFileExtensionKind.Reqif);

            var reqifs = isAsync
                ? await new ReqIFDeserializer().DeserializeAsync(stream, SupportedFileExtensionKind.Reqif, CancellationToken.None)
                : new ReqIFDeserializer().Deserialize(stream, SupportedFileExtensionKind.Reqif);

            return reqifs.ToList();
        }
    }
}
