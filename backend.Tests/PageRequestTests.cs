using backend.Application.Common.Exceptions;
using backend.Application.Common.Paging;
using Xunit;

namespace backend.Tests;

public class PageRequestTests
{
    [Fact]
    public void Defaults_are_page_one_and_twelve_items()
    {
        var request = new PageRequest();

        Assert.Equal(1, request.Page);
        Assert.Equal(12, request.PageSize);
        Assert.Equal(0, request.Skip);
    }

    [Fact]
    public void Skip_is_calculated_from_page_and_size()
    {
        var request = new PageRequest(page: 3, pageSize: 10);

        Assert.Equal(20, request.Skip);
    }

    [Fact]
    public void Page_below_one_is_rejected()
    {
        Assert.Throws<ValidationException>(() => new PageRequest(page: 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Page_size_outside_1_to_100_is_rejected(int pageSize)
    {
        Assert.Throws<ValidationException>(() => new PageRequest(pageSize: pageSize));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Page_size_at_the_limits_is_accepted(int pageSize)
    {
        var request = new PageRequest(pageSize: pageSize);

        Assert.Equal(pageSize, request.PageSize);
    }
}
