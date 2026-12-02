using System.Reflection;
using TuneSpace.Application.BackgroundServices;
using TuneSpace.Infrastructure.Data;
using Xunit;

namespace TuneSpace.Tests.Unit.Architecture;

public class LayeringTests
{
    /// <summary>
    /// Application code reaches the database through repositories (and <c>IUnitOfWork</c>), never the DbContext.
    /// Application references Infrastructure for its option types, so the compiler alone doesn't prevent this.
    /// </summary>
    [Fact]
    public void ApplicationTypes_ShouldNotDependOnTheDbContext()
    {
        const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        var offenders = typeof(EmbeddingIndexBackgroundService).Assembly.GetTypes()
            .Where(type => type.GetConstructors(members).SelectMany(c => c.GetParameters()).Any(p => IsDbContext(p.ParameterType))
                || type.GetFields(members).Any(f => IsDbContext(f.FieldType)))
            .Select(type => type.FullName)
            .ToList();

        Assert.Empty(offenders);
    }

    private static bool IsDbContext(Type type)
    {
        return typeof(TuneSpaceDbContext).IsAssignableFrom(type);
    }
}
