// -------------------------------------------------------------------------------------------------
// <copyright file="SupportedFileExtensionKindExtensionsTestFixture.cs" company="Starion Group S.A.">
//
//   SPDX-FileCopyrightText: 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ReqIFSharp.Tests
{
    using System.IO;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="SupportedFileExtensionKindExtensions"/>
    /// </summary>
    [TestFixture]
    public class SupportedFileExtensionKindExtensionsTestFixture
    {
        [TestCase("result.reqif", SupportedFileExtensionKind.Reqif)]
        [TestCase("result.REQIF", SupportedFileExtensionKind.Reqif)]
        [TestCase("result.ReqIF", SupportedFileExtensionKind.Reqif)]
        [TestCase("result.reqifz", SupportedFileExtensionKind.Reqifz)]
        [TestCase("result.REQIFZ", SupportedFileExtensionKind.Reqifz)]
        [TestCase("result.zip", SupportedFileExtensionKind.Reqifz)]
        [TestCase("result.ZIP", SupportedFileExtensionKind.Reqifz)]
        public void Verify_that_ConvertPathToSupportedFileExtensionKind_returns_the_expected_result(string fileName, SupportedFileExtensionKind expected)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, fileName);

            Assert.That(path.ConvertPathToSupportedFileExtensionKind(), Is.EqualTo(expected));
        }

        [TestCase("result.xml")]
        [TestCase("result.REQIFX")]
        [TestCase("result")]
        public void Verify_that_ConvertPathToSupportedFileExtensionKind_throws_for_an_unsupported_extension(string fileName)
        {
            Assert.That(() => fileName.ConvertPathToSupportedFileExtensionKind(), Throws.ArgumentException);
        }
    }
}
