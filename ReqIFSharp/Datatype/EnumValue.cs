// -------------------------------------------------------------------------------------------------
// <copyright file="EnumValue.cs" company="Starion Group S.A.">
//
//   SPDX-FileCopyrightText: 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ReqIFSharp
{
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// The class <see cref="EnumValue"/> represents enumeration literals.
    /// </summary>
    [ReqIfClass(name: "ENUM-VALUE", isAbstract: false)]
    public class EnumValue : Identifiable
    {
        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EnumValue> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EnumValue"/> class.
        /// </summary>
        public EnumValue()
        {
            this.logger = NullLogger<EnumValue>.Instance;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EnumValue"/> class.
        /// </summary>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EnumValue(ILoggerFactory loggerFactory)
            : base(loggerFactory)
        {
            this.logger = this.loggerFactory == null ? NullLogger<EnumValue>.Instance : this.loggerFactory.CreateLogger<EnumValue>();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EnumValue"/> class.
        /// </summary>
        /// <param name="datatypeDefinitionEnumeration">
        /// The owning <see cref="DatatypeDefinitionEnumeration"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        internal EnumValue(DatatypeDefinitionEnumeration datatypeDefinitionEnumeration, ILoggerFactory loggerFactory)
            : base(loggerFactory)
        {
            this.logger = this.loggerFactory == null ? NullLogger<EnumValue>.Instance : this.loggerFactory.CreateLogger<EnumValue>();

            this.DataTpeDefEnum = datatypeDefinitionEnumeration;
            this.DataTpeDefEnum.SpecifiedValues.Add(this);
        }

        /// <summary>
        /// Gets or sets the owned <see cref="EmbeddedValue"/>
        /// </summary>
        [ReqIfProperty(aggregation: AggregationKind.Composite, lowerValue: 1, upperValue: 1, isOrdered: false, isReadOnly: false, isDerived: false, isDerivedUnion: false, isUnique: true, defaultValue: null)]
        public EmbeddedValue Properties { get; set; }

        /// <summary>
        /// Gets or sets the owning <see cref="DatatypeDefinitionEnumeration"/> class.
        /// </summary>
        public DatatypeDefinitionEnumeration DataTpeDefEnum { get; set; }

        /// <summary>
        /// Generates a <see cref="EnumValue"/> object from its XML representation.
        /// </summary>
        /// <param name="reader">
        /// an instance of <see cref="XmlReader"/>
        /// </param>
        internal override void ReadXml(XmlReader reader)
        {
            base.ReadXml(reader);

            using (var subtree = reader.ReadSubtree())
            {
                while (subtree.Read())
                {
                    if (subtree.SkipForeignElement(this.logger))
                    {
                        continue;
                    }

                    if (subtree.MoveToContent() == XmlNodeType.Element)
                    {
                        switch (subtree.LocalName)
                        {
                            case "ALTERNATIVE-ID":
                                this.ReadAlternativeId(subtree);
                                break;
                            case "EMBEDDED-VALUE":
                                var embeddedValue = new EmbeddedValue(this, this.loggerFactory);
                                embeddedValue.ReadXml(subtree);
                                break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Asynchronously generates a <see cref="EnumValue"/> object from its XML representation.
        /// </summary>
        /// <param name="reader">
        /// an instance of <see cref="XmlReader"/>
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        internal async Task ReadXmlAsync(XmlReader reader, CancellationToken token)
        {
            base.ReadXml(reader);
            
            using (var subtree = reader.ReadSubtree())
            {
                while (await subtree.ReadAsync())
                {
                    token.ThrowIfCancellationRequested();

                    if (await subtree.SkipForeignElementAsync(this.logger, token))
                    {
                        continue;
                    }

                    if (await subtree.MoveToContentAsync() == XmlNodeType.Element)
                    {
                        switch (subtree.LocalName)
                        {
                            case "ALTERNATIVE-ID":
                                await this.ReadAlternativeIdAsync(subtree, token);
                                break;
                            case "EMBEDDED-VALUE":
                                var embeddedValue = new EmbeddedValue(this, this.loggerFactory);
                                embeddedValue.ReadXml(subtree);
                                break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Converts a <see cref="AttributeDefinition"/> object into its XML representation.
        /// </summary>
        /// <param name="writer">
        /// an instance of <see cref="XmlWriter"/>
        /// </param>
        internal override void WriteXml(XmlWriter writer)
        {
            base.WriteXml(writer);

            if (this.Properties == null)
            {
                return;
            }

            writer.WriteStartElement("PROPERTIES");
            writer.WriteStartElement("EMBEDDED-VALUE");
            this.Properties.WriteXml(writer);
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        /// <summary>
        /// Asynchronously converts a <see cref="AttributeDefinition"/> object into its XML representation.
        /// </summary>
        /// <param name="writer">
        /// an instance of <see cref="XmlWriter"/>
        /// </param>
        /// <param name="token">
        /// A cancellation token that can be used by other objects or threads to receive notice of cancellation.
        /// </param>
        internal override async Task WriteXmlAsync(XmlWriter writer, CancellationToken token)
        {
            await base.WriteXmlAsync(writer, token);

            if (this.Properties == null)
            {
                return;
            }

            await writer.WriteStartElementAsync(null, "PROPERTIES", null);
            await writer.WriteStartElementAsync(null, "EMBEDDED-VALUE", null);
            await this.Properties.WriteXmlAsync(writer, token);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
        }
    }
}
