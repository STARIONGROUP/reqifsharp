// -------------------------------------------------------------------------------------------------
// <copyright file="DatatypeDefinitionAlternativeIdTestFixture.cs" company="Starion Group S.A.">
//
//   SPDX-FileCopyrightText: 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ReqIFSharp.Tests.Datatype
{
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml.Linq;

    using NUnit.Framework;

    using ReqIFSharp;

    /// <summary>
    /// Suite of tests that read and write the alternative identifier of every kind of <see cref="DatatypeDefinition"/>
    /// and of the <see cref="EnumValue"/>s of an enumeration
    /// </summary>
    [TestFixture]
    public class DatatypeDefinitionAlternativeIdTestFixture
    {
        [Test]
        public async Task Verify_that_a_datatype_without_ALTERNATIVE_ID_is_read_and_written_without_one([Values] bool isAsync)
        {
            var original = await WriteAsync(CreateDocument(), isAsync);

            var reqif = await ReadAsync(original, isAsync);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reqif.CoreContent.DataTypes, Has.Count.EqualTo(7));
                Assert.That(reqif.CoreContent.DataTypes.Select(x => x.AlternativeId), Is.All.Null);
                Assert.That(await WriteAsync(reqif, isAsync), Is.EqualTo(original).And.Not.Contain("ALTERNATIVE-ID"));
            }
        }

        [Test]
        public async Task Verify_that_a_datatype_with_ALTERNATIVE_ID_keeps_it([Values] bool isAsync, [Values(0, 1)] int remainder)
        {
            var document = CreateDocument();

            // every other datatype has an alternative identifier, so that it is not given to its neighbour
            for (var i = 0; i < document.CoreContent.DataTypes.Count; i++)
            {
                if (i % 2 == remainder)
                {
                    new AlternativeId(document.CoreContent.DataTypes[i]).Identifier = $"alternative-{i}";
                }
            }

            var expected = document.CoreContent.DataTypes.Select(x => x.AlternativeId?.Identifier).ToList();
            var original = await WriteAsync(document, isAsync);

            var reqif = await ReadAsync(original, isAsync);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reqif.CoreContent.DataTypes.Select(x => x.AlternativeId?.Identifier), Is.EqualTo(expected));
                Assert.That(await WriteAsync(reqif, isAsync), Is.EqualTo(original));
            }
        }

        [Test]
        public async Task Verify_that_an_enum_value_keeps_its_ALTERNATIVE_ID([Values] bool isAsync, [Values] bool afterProperties)
        {
            var document = ReqIF.Create("title");
            var enumeration = document.CoreContent.CreateDatatypeDefinitionEnumeration("Enumeration");
            new AlternativeId(enumeration.CreateEnumValue("One", 1, "first")).Identifier = "alternative-1";
            enumeration.CreateEnumValue("Two", 2, "second");
            new AlternativeId(enumeration.CreateEnumValue("Three", 3, "third")).Identifier = "alternative-3";

            var original = await WriteAsync(document, isAsync);
            var input = original;

            if (afterProperties)
            {
                // the schema allows the child elements of an ENUM-VALUE in any order
                var xml = XDocument.Parse(original);

                foreach (var alternativeId in xml.Descendants(TestDocuments.ReqIFNamespace + "ENUM-VALUE").Elements(TestDocuments.ReqIFNamespace + "ALTERNATIVE-ID").ToList())
                {
                    var enumValue = alternativeId.Parent!;
                    alternativeId.Remove();
                    enumValue.Add(alternativeId);
                }

                input = xml.ToString(SaveOptions.DisableFormatting);
            }

            var reqif = await ReadAsync(input, isAsync);
            var datatype = (DatatypeDefinitionEnumeration)reqif.CoreContent.DataTypes.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(datatype.AlternativeId, Is.Null);
                Assert.That(datatype.SpecifiedValues.Select(x => x.AlternativeId?.Identifier), Is.EqualTo(new[] { "alternative-1", null, "alternative-3" }));
                Assert.That(datatype.SpecifiedValues.Select(x => x.Properties.Key), Is.EqualTo(new[] { 1, 2, 3 }));
                Assert.That(await WriteAsync(reqif, isAsync), Is.EqualTo(original));
            }
        }

        private static ReqIF CreateDocument()
        {
            var document = ReqIF.Create("title");
            var content = document.CoreContent;

            content.CreateDatatypeDefinitionBoolean("Boolean");
            content.CreateDatatypeDefinitionDate("Date");
            content.CreateDatatypeDefinitionEnumeration("Enumeration");
            content.CreateDatatypeDefinitionInteger("Integer", 0, 10);
            content.CreateDatatypeDefinitionReal("Real", 2, 0, 10);
            content.CreateDatatypeDefinitionString("String", 100);
            content.CreateDatatypeDefinitionXHTML("XHTML");

            return document;
        }

        private static async Task<string> WriteAsync(ReqIF reqif, bool isAsync)
        {
            using var stream = new MemoryStream();

            if (isAsync)
            {
                await new ReqIFSerializer().SerializeAsync(new[] { reqif }, stream, SupportedFileExtensionKind.Reqif, CancellationToken.None);
            }
            else
            {
                new ReqIFSerializer().Serialize(new[] { reqif }, stream, SupportedFileExtensionKind.Reqif);
            }

            stream.Position = 0;

            // a StreamReader leaves out the byte order mark
            using var reader = new StreamReader(stream);

            return await reader.ReadToEndAsync();
        }

        private static async Task<ReqIF> ReadAsync(string xml, bool isAsync)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));

            var reqifs = isAsync
                ? await new ReqIFDeserializer().DeserializeAsync(stream, SupportedFileExtensionKind.Reqif, CancellationToken.None)
                : new ReqIFDeserializer().Deserialize(stream, SupportedFileExtensionKind.Reqif);

            return reqifs.Single();
        }
    }
}
