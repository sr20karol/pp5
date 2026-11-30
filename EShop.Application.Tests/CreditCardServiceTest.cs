using EShop.Application.Services;
using Xunit;

namespace EShop.Application.Tests;

public class CreditCardServiceTests
{
    private readonly CreditCardService _service = new();

    [Theory]
    [InlineData("4532289052809181")]
    [InlineData("4532 2080 2150 4434")]
    [InlineData("4024-0071-6540-1778")]
    [InlineData("5530016454538418")]
    [InlineData("345-470-784-783-010")]
    public void ValidateCard_ValidCardNumbers_ReturnsTrue(string cardNumber)
    {
        // Arrange & Act
        var result = _service.ValidateCard(cardNumber);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("4532289052809182")]
    [InlineData("411111111111")]
    [InlineData("41111111111111111111")]
    [InlineData("4532-2080-ABCD-4434")]
    public void ValidateCard_InvalidCardNumbers_ReturnsFalse(string? cardNumber)
    {
        // Arrange & Act
        var result = _service.ValidateCard(cardNumber);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetCardType_VisaNumberWithSpaces_ReturnsVisa()
    {
        // Arrange
        var cardNumber = "4532 2080 2150 4434";

        // Act
        var issuer = _service.GetCardType(cardNumber);

        // Assert
        Assert.Equal("Visa", issuer);
    }

    [Theory]
    [InlineData("5530016454538418", "MasterCard")]
    [InlineData("3497 7965 8312 797", "American Express")]
    [InlineData("1234567890123456", "Unknown")]
    [InlineData("", "Unknown")]
    public void GetCardType_VariousCardNumbers_ReturnsExpectedIssuer(string cardNumber, string expectedIssuer)
    {
        // Arrange & Act
        var issuer = _service.GetCardType(cardNumber);

        // Assert
        Assert.Equal(expectedIssuer, issuer);
    }
}