using Core.Entities;
using Core.Specifications;

namespace Core.UnitTests.Specifications;

public class ProductSpecificationTests
{
    private static readonly List<Product> Products =
    [
        CreateProduct(1, "Angular Boots", "Angular", "Boots", 150m),
        CreateProduct(2, "React Gloves", "React", "Gloves", 20m),
        CreateProduct(3, "Redis Hat", "Redis", "Hats", 35m),
        CreateProduct(4, "Angular Hat", "Angular", "Hats", 10m),
    ];

    [Fact]
    public void Criteria_WithNoFilters_MatchesAllProducts()
    {
        // Arrange
        var spec = new ProductSpecification(new ProductSpecParams());

        // Act
        var result = Apply(spec);

        // Assert
        Assert.Equal(Products.Count, result.Count);
    }

    [Fact]
    public void Criteria_WithCommaSeparatedBrands_MatchesAnyListedBrand()
    {
        // Arrange
        var specParams = new ProductSpecParams { Brands = ["Angular,Redis"] };
        var spec = new ProductSpecification(specParams);

        // Act
        var result = Apply(spec);

        // Assert
        Assert.Equal([1, 3, 4], result.Select(p => p.Id).Order());
    }

    [Fact]
    public void Criteria_WithBrandAndType_MatchesBoth()
    {
        // Arrange
        var specParams = new ProductSpecParams { Brands = ["Angular"], Types = ["Hats"] };
        var spec = new ProductSpecification(specParams);

        // Act
        var result = Apply(spec);

        // Assert
        Assert.Equal(4, Assert.Single(result).Id);
    }

    [Fact]
    public void Criteria_WithMixedCaseSearch_MatchesNameCaseInsensitively()
    {
        // Arrange
        var specParams = new ProductSpecParams { Search = "HAT" };
        var spec = new ProductSpecification(specParams);

        // Act
        var result = Apply(spec);

        // Assert
        Assert.Equal([3, 4], result.Select(p => p.Id).Order());
    }

    [Theory]
    [InlineData("priceAsc", true, false)]
    [InlineData("priceDesc", false, true)]
    [InlineData(null, true, false)]
    public void Sort_SetsExpectedOrdering(string? sort, bool hasOrderBy, bool hasOrderByDescending)
    {
        // Arrange
        var specParams = new ProductSpecParams { Sort = sort };

        // Act
        var spec = new ProductSpecification(specParams);

        // Assert
        Assert.Equal(hasOrderBy, spec.OrderBy != null);
        Assert.Equal(hasOrderByDescending, spec.OrderByDescending != null);
    }

    [Fact]
    public void Paging_OnThirdPage_SkipsPreviousPages()
    {
        // Arrange
        var specParams = new ProductSpecParams { PageIndex = 3, PageSize = 10 };

        // Act
        var spec = new ProductSpecification(specParams);

        // Assert
        Assert.True(spec.IsPagingEnabled);
        Assert.Equal(20, spec.Skip);
        Assert.Equal(10, spec.Take);
    }

    private static List<Product> Apply(ProductSpecification spec) =>
        spec.ApplyCriteria(Products.AsQueryable()).ToList();

    private static Product CreateProduct(int id, string name, string brand, string type, decimal price) =>
        new()
        {
            Id = id,
            Name = name,
            Description = $"{name} description",
            Brand = brand,
            Type = type,
            Price = price,
            PictureUrl = $"/images/products/{id}.png",
            QuantityInStock = 10,
        };
}
