using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TuneSpace.Core.DTOs.Requests.MusicDiscovery;
using Xunit;

namespace TuneSpace.Tests.Unit.Requests;

/// <summary>
/// MVC refuses to validate a record whose primary-constructor parameters carry validation attributes aimed at the
/// property (<c>[property: Range(...)]</c>): it throws on every request instead of ignoring them.
/// </summary>
public class RequestValidationTests
{
    private static readonly IServiceProvider Services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();

    public static TheoryData<Type> RequestTypes()
    {
        var types = typeof(UserPreferencesRequest).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                && type.Namespace?.StartsWith("TuneSpace.Core.DTOs.Requests", StringComparison.Ordinal) == true
                && !type.IsDefined(typeof(CompilerGeneratedAttribute), false));

        return [.. types];
    }

    [Theory]
    [MemberData(nameof(RequestTypes))]
    public void Validate_ShouldNotThrowForAnyRequestType(Type requestType)
    {
        var model = RuntimeHelpers.GetUninitializedObject(requestType);

        var exception = Record.Exception(() => Validate(model));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(-0.1, false)]
    [InlineData(0.5, true)]
    [InlineData(1.5, false)]
    public void Validate_ShouldEnforceAdventurousnessRange(double adventurousness, bool expectedValid)
    {
        Assert.Equal(expectedValid, Validate(new AdventurousnessRequest(adventurousness)));
        Assert.Equal(expectedValid, Validate(new UserPreferencesRequest(["rock"], null, Adventurousness: adventurousness)));
    }

    private static bool Validate(object model)
    {
        var validator = Services.GetRequiredService<IObjectModelValidator>();
        var context = new ActionContext(new DefaultHttpContext { RequestServices = Services }, new RouteData(), new ActionDescriptor());
        validator.Validate(context, null, string.Empty, model);
        return context.ModelState.IsValid;
    }
}
