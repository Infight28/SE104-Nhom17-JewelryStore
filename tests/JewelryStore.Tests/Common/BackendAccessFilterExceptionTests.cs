using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Common;

public sealed class BackendAccessFilterExceptionTests
{
    [Theory]
    [InlineData(1205, 0)]
    [InlineData(1205, 1)]
    [InlineData(1205, 2)]
    [InlineData(1222, 2)]
    [InlineData(2601, 2)]
    [InlineData(2627, 2)]
    public async Task Sql_write_conflict_returns_http_409(int number, int wrapperDepth)
    {
        Exception exception = SqlExceptionTestData.Create(number);
        if (wrapperDepth >= 1) exception = new DbUpdateException("The write failed.", exception);
        if (wrapperDepth >= 2) exception = new InvalidOperationException("A transient database failure was reported.", exception);

        var context = await ApplyFilterAsync(exception);

        Assert.True(context.ExceptionHandled);
        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ConflictObjectResult>(context.Result).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Optimistic_concurrency_failure_returns_http_409(bool wrapped)
    {
        Exception exception = new DbUpdateConcurrencyException("The row changed.");
        if (wrapped) exception = new InvalidOperationException("The write failed.", exception);

        var context = await ApplyFilterAsync(exception);

        Assert.True(context.ExceptionHandled);
        Assert.IsType<ConflictObjectResult>(context.Result);
    }

    [Theory]
    [InlineData(547)]
    [InlineData(-2)]
    public async Task Wrapped_other_sql_failures_remain_unhandled(int number)
    {
        var exception = SqlExceptionTestData.Wrapped(number);

        var context = await ApplyFilterAsync(exception);

        Assert.False(context.ExceptionHandled);
        Assert.Null(context.Result);
        Assert.Same(exception, context.Exception);
    }

    [Fact]
    public async Task Unrelated_invalid_operation_remains_unhandled()
    {
        var exception = new InvalidOperationException("The application state is invalid.",
            new DbUpdateException("A write failed without a SQL conflict."));

        var context = await ApplyFilterAsync(exception);

        Assert.False(context.ExceptionHandled);
        Assert.Null(context.Result);
        Assert.Same(exception, context.Exception);
    }

    private static async Task<ExceptionContext> ApplyFilterAsync(Exception exception)
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var filter = new BackendAccessFilter(db, new FakeCurrentUserAccessor(new ActorContext()));
        var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var context = new ExceptionContext(action, []) { Exception = exception };
        await filter.OnExceptionAsync(context);
        return context;
    }
}
