using Talabat.Domain.Entities;
using Talabat.Domain.Specifications;

namespace Talabat.Tests.Domain;

public class SpecificationTests
{
    private static readonly Product[] Products =
    {
        new() { Id = 1, Name = "Pepsi", Price = 10m, ProductBrandId = 1, ProductTypeId = 1 },
        new() { Id = 2, Name = "Chips", Price = 25m, ProductBrandId = 2, ProductTypeId = 1 },
        new() { Id = 3, Name = "Cola", Price = 10m, ProductBrandId = 1, ProductTypeId = 2 }
    };

    [Fact]
    public void ProductsByIdsSpec_KeepsOnlyRequestedIds()
    {
        var spec = new ProductsByIdsSpec(new List<int> { 1, 3 });

        var matched = Products.AsQueryable().Where(spec.Criteria).ToList();

        Assert.Equal(new[] { 1, 3 }, matched.Select(p => p.Id));
    }

    [Fact]
    public void ProductWithFiltersForCountSpecification_WithNoFilters_MatchesEverything()
    {
        var spec = new ProductWithFiltersForCountSpecification(new ProductSpecParams());

        Assert.Equal(3, Products.AsQueryable().Count(spec.Criteria));
    }

    [Fact]
    public void ProductWithFiltersForCountSpecification_FiltersByBrandAndType()
    {
        var spec = new ProductWithFiltersForCountSpecification(new ProductSpecParams { BrandId = 1, TypeId = 2 });

        var matched = Products.AsQueryable().Where(spec.Criteria).ToList();

        Assert.Single(matched);
        Assert.Equal(3, matched[0].Id);
    }

    [Fact]
    public void ProductWithFiltersForCountSpecification_SearchMatchesProductName()
    {
        var spec = new ProductWithFiltersForCountSpecification(new ProductSpecParams { search = "cola" });

        var matched = Products.AsQueryable().Where(spec.Criteria).ToList();

        Assert.Single(matched);
        Assert.Equal("Cola", matched[0].Name);
    }

    [Fact]
    public void ProductSpecParams_PageSizeAboveMaximum_IsClampedToTen()
    {
        var parameters = new ProductSpecParams { PageSize = 50 };

        Assert.Equal(10, parameters.PageSize);
    }

    [Fact]
    public void ProductSpecParams_PageSizeWithinMaximum_IsKept()
    {
        var parameters = new ProductSpecParams { PageSize = 4 };

        Assert.Equal(4, parameters.PageSize);
    }

    [Fact]
    public void Specification_ApplyPagination_EnablesPagingWithSkipAndTake()
    {
        var spec = new ProductsByIdsSpec(new List<int> { 1 });
        spec.ApplyPagination(10, 5);

        Assert.True(spec.IsPagingEnabled);
        Assert.Equal(10, spec.Skip);
        Assert.Equal(5, spec.Take);
    }
}
