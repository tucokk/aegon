using System.Globalization;
using Aegon.Modules.Bacen.Infrastructure.Messaging;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class MessageCostTests
{
    private readonly Iso20022MessageCost _cost = new();

    [Theory]
    [InlineData("pacs.008_CONTA_1_msg.xml", "1")]
    [InlineData("pacs.008_CONTA_10_msg.xml", "10")]
    [InlineData("pacs.002_PSP_1_msg.xml", "0.2")]
    [InlineData("pacs.002_PSP_10_msg.xml", "2")]
    [InlineData("admi.002_SPI_R_msg.xml", "1")]
    public void Of_Should_ChargeByOperation(string example, string expected)
    {
        // Act & Assert
        _cost.Of(Examples.Read(example)).ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Of_Should_ChargeOne_WhenTheContentIsNotXml()
    {
        // Act & Assert
        _cost.Of("not xml"u8.ToArray()).ShouldBe(1m);
    }
}
