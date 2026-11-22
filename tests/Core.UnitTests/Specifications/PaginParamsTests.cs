using Core.Specifications;

namespace Core.UnitTests.Specifications;

public class PaginParamsTests
{
    [Fact]
    public void Defaults_AreFirstPageOfSix()
    {
        // Arrange & Act
        var pagination = new PaginParams();

        // Assert
        Assert.Equal(1, pagination.PageIndex);
        Assert.Equal(6, pagination.PageSize);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(50, 50)]
    [InlineData(51, 50)]
    [InlineData(500, 50)]
    public void PageSize_AboveMaximum_IsCappedAtFifty(int requested, int expected)
    {
        // Arrange
        var pagination = new PaginParams();

        // Act
        pagination.PageSize = requested;

        // Assert
        Assert.Equal(expected, pagination.PageSize);
    }
}
