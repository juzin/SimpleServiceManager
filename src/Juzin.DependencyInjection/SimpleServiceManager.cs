using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Threading.Tasks;

namespace Juzin.DependencyInjection
{
    /// <summary>
    /// Simple Microsoft.Extensions.DependencyInjection wrapper combining ServiceCollection, ServiceProvider, ConfigurationBuilder
    /// </summary>
    public class SimpleServiceManager : ISimpleServiceManager, IDisposable, IAsyncDisposable
    {
        #region Private fields

        private readonly IConfigurationBuilder _configurationBuilder;
        private readonly ServiceCollection _serviceCollection = new();
        private ServiceProvider? _serviceProvider;
        private IConfigurationRoot? _configuration;
        private bool _disposed;
        #endregion

        #region Properties

        /// <summary>
        /// Service collection with registered types. Becomes read-only once the service provider is built.
        /// </summary>
        public IServiceCollection ServiceCollection => _serviceCollection;

        #endregion

        #region Constructors
        /// <summary>
        /// Initializes new instance of <see cref="SimpleServiceManager"/> class.
        /// </summary>
        public SimpleServiceManager()
        {
            _serviceCollection.AddSingleton<ISimpleServiceManager>(this);
            _configurationBuilder = new ConfigurationBuilder();
        }
        #endregion

        #region ISimpleServiceManager members
        /// <inheritdoc/>
        public ISimpleServiceManager AddSingleton<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddSingleton<TService, TImplementation>();
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddSingleton<TService>()
            where TService : class
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddSingleton<TService>();
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddSingleton<TService>(TService implementationInstance)
            where TService : class
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddSingleton(implementationInstance);
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddTransient<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddTransient<TService, TImplementation>();
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddTransient<TService>()
            where TService : class
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddTransient<TService>();
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddScoped<TService, TImplementation>()
            where TService : class
            where TImplementation : class, TService
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddScoped<TService, TImplementation>();
            return this;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager AddScoped<TService>()
            where TService : class
        {
            EnsureServiceProviderNotBuilt();
            _serviceCollection.AddScoped<TService>();
            return this;
        }

        /// <inheritdoc/>
        public IConfigurationRoot Configure(Action<IConfigurationBuilder> configureBuilderAction)
        {
            ArgumentNullException.ThrowIfNull(configureBuilderAction);
            EnsureServiceProviderNotBuilt();

            configureBuilderAction.Invoke(_configurationBuilder);
            var configuration = _configurationBuilder.Build();

            // Replace configuration from a previous Configure call instead of registering a second one,
            // and release its resources (e.g. file watchers created by reloadOnChange).
            _serviceCollection.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));
            (_configuration as IDisposable)?.Dispose();
            _configuration = configuration;

            return configuration;
        }

        /// <inheritdoc/>
        public ISimpleServiceManager ConfigureServices(Action<IServiceCollection> serviceCollectionAction)
        {
            ArgumentNullException.ThrowIfNull(serviceCollectionAction);
            EnsureServiceProviderNotBuilt();
            serviceCollectionAction.Invoke(_serviceCollection);
            return this;
        }

        /// <inheritdoc/>
        public IServiceProvider BuildServiceProvider()
            => BuildServiceProvider(new ServiceProviderOptions());

        /// <inheritdoc/>
        public IServiceProvider BuildServiceProvider(bool validateScopes)
            => BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = validateScopes });

        /// <inheritdoc/>
        public IServiceProvider BuildServiceProvider(ServiceProviderOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            EnsureServiceProviderNotBuilt();

            _serviceProvider = _serviceCollection.BuildServiceProvider(options);
            _serviceCollection.MakeReadOnly();
            return _serviceProvider;
        }

        /// <inheritdoc/>
        public TService GetRequiredService<TService>()
            where TService : class
            => EnsureServiceProviderBuilt().GetRequiredService<TService>();

        /// <inheritdoc/>
        public TService? GetService<TService>()
            where TService : class
            => EnsureServiceProviderBuilt().GetService<TService>();

        /// <inheritdoc/>
        public IServiceScope CreateScope()
            => EnsureServiceProviderBuilt().CreateScope();

        /// <inheritdoc/>
        public AsyncServiceScope CreateAsyncScope()
            => EnsureServiceProviderBuilt().CreateAsyncScope();
        #endregion

        #region IDisposable members
        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await DisposeAsyncCore().ConfigureAwait(false);
            Dispose(false);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes underlying service provider and configuration.
        /// </summary>
        /// <param name="disposing">true when called from <see cref="Dispose()"/>.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }
            if (disposing)
            {
                _serviceProvider?.Dispose();
                (_configuration as IDisposable)?.Dispose();
            }
            _disposed = true;
        }

        /// <summary>
        /// Disposes underlying service provider and configuration asynchronously.
        /// </summary>
        protected virtual async ValueTask DisposeAsyncCore()
        {
            if (_disposed)
            {
                return;
            }
            if (_serviceProvider is not null)
            {
                await _serviceProvider.DisposeAsync().ConfigureAwait(false);
            }
            (_configuration as IDisposable)?.Dispose();
        }
        #endregion

        #region Private members
        private void EnsureServiceProviderNotBuilt()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_serviceProvider is not null)
            {
                throw new InvalidOperationException("Service provider is already built. You cannot add additional services or setup any configuration.");
            }
        }

        private ServiceProvider EnsureServiceProviderBuilt()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _serviceProvider
                ?? throw new InvalidOperationException("Service provider is not built. Call BuildServiceProvider() before getting services from the container.");
        }
        #endregion
    }
}
