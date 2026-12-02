using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using TuneSpace.AppHost;
using Xunit;

namespace TuneSpace.Tests.AppHost;

public sealed class AppHostTests
{
    [Fact]
    public async Task AppHost_ShouldRegisterExpectedResources_WhenInitialized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TuneSpace_AppHost>(ct);

        // Act
        await using var app = await appHost.BuildAsync(ct);
        var resourceNames = appHost.Resources.Select(r => r.Name).ToList();

        // Assert
        Assert.Contains(ResourceNames.Postgres, resourceNames);
        Assert.Contains(ResourceNames.Database, resourceNames);
        Assert.Contains(ResourceNames.Ollama, resourceNames);
        Assert.Contains(ResourceNames.OllamaModel, resourceNames);
        Assert.Contains(ResourceNames.OllamaEmbeddingModel, resourceNames);
        Assert.Contains(ResourceNames.Api, resourceNames);
        Assert.Contains(ResourceNames.Frontend, resourceNames);
    }

    [Fact]
    public async Task Postgres_ShouldUseThePinnedPgvectorImage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TuneSpace_AppHost>(ct);

        // Act
        var image = appHost.Resources.Single(r => r.Name == ResourceNames.Postgres)
            .Annotations.OfType<ContainerImageAnnotation>().Single();

        // Assert - the vector columns need the pgvector extension, which the stock postgres image lacks.
        Assert.Equal(PostgresConfig.Image, image.Image);
        Assert.Equal(PostgresConfig.Digest, image.SHA256);
    }

    [Fact]
    public async Task Ollama_ShouldUseThePinnedImage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TuneSpace_AppHost>(ct);

        // Act
        var image = appHost.Resources.Single(r => r.Name == ResourceNames.Ollama)
            .Annotations.OfType<ContainerImageAnnotation>().Single();

        // Assert - the integration's default image is too old to pull Gemma 4 and EmbeddingGemma 2.
        Assert.Equal(OllamaConfig.Image, image.Image);
        Assert.Equal(OllamaConfig.Digest, image.SHA256);
    }

    [Fact]
    public async Task Api_ShouldReceiveTheDatabaseAsItsDefaultConnection()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TuneSpace_AppHost>(ct);
        var api = appHost.Resources.OfType<IResourceWithEnvironment>().Single(r => r.Name == ResourceNames.Api);

        // Act
        var configuration = await ExecutionConfigurationBuilder.Create(api)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Publish), NullLogger.Instance, ct);
        var env = configuration.EnvironmentVariables.ToDictionary();

        // Assert - the API binds ConnectionStrings:DefaultConnection, so no API configuration changes are needed.
        Assert.Contains($"ConnectionStrings__{ResourceNames.ApiConnectionName}", env);
        Assert.Contains("Jwt__Secret", env);
    }

    [Fact]
    public async Task Api_ShouldBePointedAtTheOllamaContainer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TuneSpace_AppHost>(ct);
        var api = appHost.Resources.OfType<IResourceWithEnvironment>().Single(r => r.Name == ResourceNames.Api);

        // Act
        var configuration = await ExecutionConfigurationBuilder.Create(api)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Publish), NullLogger.Instance, ct);
        var env = configuration.EnvironmentVariables.ToDictionary();

        // Assert
        Assert.Contains("Ollama__Endpoint", env);
        Assert.Equal(OllamaConfig.Model, Assert.Contains("Ollama__Model", env));
        Assert.Equal(OllamaConfig.EmbeddingModel, Assert.Contains("Ollama__EmbeddingModel", env));
    }
}
