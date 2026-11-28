namespace Ragnar.Tests;

public class EmbeddingSetupExtensionTests
{
    [Fact]
    public void EmbeddingSetupShouldRegisterOllamaEmbeddingGenerator()
    {
        var services = new ServiceCollection();

        services.EmbeddingSetup();

        var descriptor = Assert.Single(services.Where(d => d.ServiceType == typeof(IEmbeddingService)));
        Assert.Equal(typeof(OllamaEmbeddingGenerator), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterPointStructFactory()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<ILogger>());
        services.AddSingleton(Mock.Of<IVectorStoreBuilder>());
        services.AddSingleton(Mock.Of<IOutputWriter>());
        services.EmbeddingSetup();

        var sp = services.BuildServiceProvider();
        var instance = sp.GetService<IQdrantPointFactory>();
        Assert.NotNull(instance);
        Assert.IsType<PointStructFactory>(instance);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterVectorSetup()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<ILogger>());
        services.AddSingleton(Mock.Of<IVectorStoreBuilder>());
        services.AddSingleton(Mock.Of<IOutputWriter>());

        services.EmbeddingSetup();

        var sp = services.BuildServiceProvider();
        var instance = sp.GetService<IVectorSetup>();
        Assert.NotNull(instance);
        Assert.IsType<VectorSetup>(instance);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterVectorStoreWriter()
    {
        var services = new ServiceCollection();
        services.EmbeddingSetup();

        var descriptor = Assert.Single(services.Where(d => d.ServiceType == typeof(IVectorStoreWriter)));
        Assert.Equal(typeof(VectorStoreWriter), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void EmbeddingSetupShouldReturnSameServicesCollection()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<ILogger>());
        services.AddSingleton(Mock.Of<IVectorStoreBuilder>());
        services.AddSingleton(Mock.Of<IOutputWriter>());

        var result = services.EmbeddingSetup();

        Assert.Same(services, result);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterIEmbeddingService()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IEmbeddingService));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(OllamaEmbeddingGenerator), descriptor.ImplementationType);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterQuestionFilterSelector()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(QuestionFilterSelector));
        Assert.NotNull(descriptor);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterIQdrantPointFactory()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IQdrantPointFactory));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(PointStructFactory), descriptor.ImplementationType);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterIVectorSetup()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IVectorSetup));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(VectorSetup), descriptor.ImplementationType);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterIVectorStoreWriter()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IVectorStoreWriter));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(VectorStoreWriter), descriptor.ImplementationType);
    }

    [Fact]
    public void EmbeddingSetupShouldRegisterAllServicesAsSingletons()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.EmbeddingSetup();

        // Assert
        var serviceTypes = new[]
        {
            typeof(IEmbeddingService),
            typeof(QuestionFilterSelector),
            typeof(IQdrantPointFactory),
            typeof(IVectorSetup),
            typeof(IVectorStoreWriter)
        };

        foreach (var st in serviceTypes)
        {
            var descriptor = services.First(d => d.ServiceType == st);
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        }
    }

    [Fact]
    public void EmbeddingSetupShouldReturnSameServiceCollectionForChaining()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<ILogger>());
        services.AddSingleton(Mock.Of<IVectorStoreBuilder>());
        services.AddSingleton(Mock.Of<IOutputWriter>());

        // Act
        var result = services.EmbeddingSetup();

        // Assert
        Assert.Same(services, result);
    }

    [Fact]
    public void EmbeddingSetupRegistersDescriptorsWhenCalledRepeatedly()
    {
        var services = new ServiceCollection();

        services.EmbeddingSetup();
        services.EmbeddingSetup();

        Assert.Equal(2, services.Count(d => d.ServiceType == typeof(IEmbeddingService)));
        Assert.Equal(2, services.Count(d => d.ServiceType == typeof(IQdrantPointFactory)));
        Assert.All(services.Where(d => d.ServiceType == typeof(IEmbeddingService) || d.ServiceType == typeof(IQdrantPointFactory)),
            descriptor => Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime));
    }
}
