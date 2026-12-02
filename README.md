# SimpleServiceManager
Simple wrapper over Microsoft.Extensions.DependencyInjection combining ServiceCollection, ServiceProvider and ConfigurationBuilder. It's useful for application types which do not support DI out of the box (console applications, unit tests, ...). Supports projects targeting .NET 11 framework.

### When to use it
- You want dependency injection and configuration in a console app or test project with minimal setup.
- You don't need the full generic host. If you need hosted services, logging defaults, environment-based configuration and application lifetime, use `Host.CreateApplicationBuilder()` from `Microsoft.Extensions.Hosting` instead. SimpleServiceManager is the lightweight alternative without the hosting dependency.

## SDK
.NET 11 https://dotnet.microsoft.com/en-us/download/visual-studio-sdks

# Getting Started

## Usage
- Service provider can be built only once by calling `BuildServiceProvider()`. After that the service collection is read-only and no further services or configuration can be added.
- Services can be resolved only after the service provider is built.
- Implements `IDisposable` and `IAsyncDisposable`. Disposing releases the service provider (and all disposable services it created) and the configuration. Any call after disposal throws `ObjectDisposedException`.
- Nullable reference types are annotated: `GetService<T>()` returns `T?`.

```cs
using var serviceManager = new SimpleServiceManager();
serviceManager
    .AddTransient<IFooServiceOne, FooServiceOne>()
    .AddSingleton<IFooServiceTwo, FooServiceTwo>()
    .BuildServiceProvider(); //Builds service provider, after calling this method no other configuration is allowed

//Get service from container with injected dependencies
var serviceOne = serviceManager.GetRequiredService<IFooServiceOne>(); //Gets service, if service does not exist throws exception
var serviceTwo = serviceManager.GetService<IFooServiceTwo>(); //Gets service, if service does not exist returns null
```

### Validate the container on build
Pass `ServiceProviderOptions` to catch missing registrations and scoped services resolved from the root provider when the container is built, not on first use. Recommended for tests.

```cs
serviceManager.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true
});
```

### Scoped services
Scoped services should be resolved from a scope, e.g. one scope per test or per command. Without a scope they are resolved from the root provider and behave like singletons.

```cs
serviceManager
    .AddScoped<IUnitOfWork, UnitOfWork>()
    .BuildServiceProvider(validateScopes: true);

using (var scope = serviceManager.CreateScope())
{
    var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
}

await using (var scope = serviceManager.CreateAsyncScope())
{
    var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
}
```

### Configuration
`Configure` adds configuration sources, builds the configuration, registers it as `IConfiguration` and returns the `IConfigurationRoot`. It can be called multiple times: sources are accumulated, the registered `IConfiguration` is replaced with the newly built one and the previously returned configuration is disposed.

```cs
//Add appsettings.json to configuration, builds and returns IConfigurationRoot
var configuration = serviceManager
    .Configure(c =>
    {
        c.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
    });
```

### Configure services
```cs
//Convenient access to IServiceCollection, can be used with existing IServiceCollection extensions
serviceManager
    .ConfigureServices(s =>
    {
        s.AddHttpClient();
    });

//Directly exposed IServiceCollection (read-only after BuildServiceProvider())
serviceManager.ServiceCollection
```

### Usage in tests (MSTest)
```cs
[TestClass]
public class OrderServiceTests
{
    private static SimpleServiceManager _serviceManager = null!;
    private IServiceScope _scope = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _)
    {
        _serviceManager = new SimpleServiceManager();
        _serviceManager.Configure(c => c.AddJsonFile("appsettings.json"));
        _serviceManager
            .AddScoped<IOrderService, OrderService>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [ClassCleanup]
    public static void ClassCleanup() => _serviceManager.Dispose();

    [TestInitialize]
    public void TestInitialize() => _scope = _serviceManager.CreateScope();

    [TestCleanup]
    public void TestCleanup() => _scope.Dispose();

    [TestMethod]
    public void PlaceOrderTest()
    {
        var orderService = _scope.ServiceProvider.GetRequiredService<IOrderService>();
        // ...
    }
}
```

## Tests
```bash
dotnet test
```
