using Juzin.DependencyInjection.Tests.ServiceMocks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Juzin.DependencyInjection.Tests
{
    [TestClass]
    public class SimpleServiceManagerTest
    {
        private ISimpleServiceManager _serviceManager;

        [TestInitialize]
        public void TestInitialize()
        {
            _serviceManager = new SimpleServiceManager();
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _serviceManager.Dispose();
        }
        
        [TestMethod]
        public void InitializeTransientServiceWithInterfaceTest()
        {
            //Arrange
            _serviceManager
                .AddTransient<IFooServiceOne, FooServiceOne>()
                .BuildServiceProvider();

            //Act
            var serviceOne = _serviceManager.GetRequiredService<IFooServiceOne>();
            
            //Assert
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeTransientServiceTest()
        {
            _serviceManager
                .AddTransient<FooServiceOne>()
                .BuildServiceProvider();

            var serviceOne = _serviceManager.GetRequiredService<FooServiceOne>();
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeScopedServiceWithInterfaceTest()
        {
            //Arrange
            _serviceManager
                .AddScoped<IFooServiceOne, FooServiceOne>()
                .BuildServiceProvider();

            //Act
            var serviceOne = _serviceManager.GetRequiredService<IFooServiceOne>();

            //Assert
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeScopedServiceTest()
        {
            _serviceManager
                .AddScoped<FooServiceOne>()
                .BuildServiceProvider();

            var serviceOne = _serviceManager.GetRequiredService<FooServiceOne>();
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeSingletonServiceWithInterfaceTest()
        {
            _serviceManager
                .AddSingleton<IFooServiceOne, FooServiceOne>()
                .BuildServiceProvider();

            var serviceOne = _serviceManager.GetRequiredService<IFooServiceOne>();
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeSingletonServiceWithSpecificInstanceTest()
        {
            _serviceManager
                .AddSingleton(new FooServiceOne())
                .BuildServiceProvider();

            var serviceOne = _serviceManager.GetRequiredService<FooServiceOne>();
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void InitializeSingletonServiceTest()
        {
            _serviceManager
                .AddSingleton<FooServiceOne>()
                .BuildServiceProvider();

            var serviceOne = _serviceManager.GetRequiredService<FooServiceOne>();
            Assert.IsNotNull(serviceOne);
            Assert.AreEqual(10, serviceOne.GetTen());
        }

        [TestMethod]
        public void ConfigurationAndServiceInitializationSuccessfulTest()
        {
            _serviceManager
                .Configure(c =>
                {
                    c.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
                });
            _serviceManager.AddTransient<IFooServiceOne, FooServiceOne>()
                .ConfigureServices(s => 
                {
                    s.AddTransient<IFooServiceTwo, FooServiceTwo>();
                })
                .BuildServiceProvider();

            var serviceTwo = _serviceManager.GetRequiredService<IFooServiceTwo>();
            Assert.IsNotNull(serviceTwo);
            Assert.AreEqual(15, serviceTwo.GetFifteen());
            Assert.AreEqual(25, serviceTwo.GetTwentyFive());
        }

        [TestMethod]
        public void GetServiceForNotConfiguredServiceReturnsNullTest()
        {
            _serviceManager.BuildServiceProvider();

            var serviceTwo = _serviceManager.GetService<IFooServiceTwo>();
            Assert.IsNull(serviceTwo);
        }

        [TestMethod]
        public void GetRequiredServiceForNotConfiguredServiceReturnsNullTest()
        {
            _serviceManager.BuildServiceProvider();

            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.GetRequiredService<IFooServiceTwo>());
        }

        [TestMethod]
        public void GetRequiredServiceBeforeContainerBuiltExpectedExceptionTest()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.GetRequiredService<IFooServiceOne>());
        }

        [TestMethod]
        public void GetServiceBeforeContainerBuiltExpectedExceptionTest()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.GetService<IFooServiceOne>());
        }

        [TestMethod]
        public void ConfigureAfterContainerBuiltExpectedExceptionTest()
        {
            _serviceManager.BuildServiceProvider();

            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.Configure(c =>
            {
                c.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
            }));
        }

        [TestMethod]
        public void ConfigureServicesAfterContainerBuiltExpectedExceptionTest()
        {
            _serviceManager.BuildServiceProvider();

            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.ConfigureServices(c =>
            {
                c.AddTransient<IFooServiceOne, FooServiceOne>();
            }));
        }

        [TestMethod]
        public void ServiceCollectionIsReadOnlyAfterContainerBuiltExpectedExceptionTest()
        {
            _serviceManager.BuildServiceProvider();

            Assert.IsTrue(_serviceManager.ServiceCollection.IsReadOnly);
            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.ServiceCollection.AddTransient<IFooServiceOne, FooServiceOne>());
        }

        [TestMethod]
        public void ConfigureCalledTwiceRegistersSingleConfigurationTest()
        {
            _serviceManager.Configure(c => c.AddInMemoryCollection(new Dictionary<string, string> { ["first"] = "1" }));
            var first = _serviceManager.Configure(c => c.AddInMemoryCollection(new Dictionary<string, string> { ["second"] = "2" }));

            Assert.AreEqual(1, _serviceManager.ServiceCollection.Count(d => d.ServiceType == typeof(IConfiguration)));

            _serviceManager.BuildServiceProvider();
            var configuration = _serviceManager.GetRequiredService<IConfiguration>();
            Assert.AreSame(first, configuration);
            Assert.AreEqual("1", configuration["first"]);
            Assert.AreEqual("2", configuration["second"]);
        }

        [TestMethod]
        public void CreateScopeResolvesScopedServicePerScopeTest()
        {
            _serviceManager
                .AddScoped<IFooServiceOne, FooServiceOne>()
                .BuildServiceProvider(validateScopes: true);

            using var scopeOne = _serviceManager.CreateScope();
            using var scopeTwo = _serviceManager.CreateScope();
            var a1 = scopeOne.ServiceProvider.GetRequiredService<IFooServiceOne>();
            var a2 = scopeOne.ServiceProvider.GetRequiredService<IFooServiceOne>();
            var b = scopeTwo.ServiceProvider.GetRequiredService<IFooServiceOne>();

            Assert.AreSame(a1, a2);
            Assert.AreNotSame(a1, b);
        }

        [TestMethod]
        public async Task CreateAsyncScopeResolvesScopedServiceTest()
        {
            _serviceManager
                .AddScoped<IFooServiceOne, FooServiceOne>()
                .BuildServiceProvider(validateScopes: true);

            await using var scope = _serviceManager.CreateAsyncScope();

            Assert.AreEqual(10, scope.ServiceProvider.GetRequiredService<IFooServiceOne>().GetTen());
        }

        [TestMethod]
        public void CreateScopeBeforeContainerBuiltExpectedExceptionTest()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => _serviceManager.CreateScope());
        }

        [TestMethod]
        public void GetServiceAfterDisposeExpectedExceptionTest()
        {
            _serviceManager.BuildServiceProvider();
            _serviceManager.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => _serviceManager.GetService<IFooServiceOne>());
        }

        [TestMethod]
        public async Task BuildServiceProviderAfterDisposeAsyncExpectedExceptionTest()
        {
            _serviceManager.BuildServiceProvider();
            await _serviceManager.DisposeAsync();

            Assert.ThrowsExactly<ObjectDisposedException>(() => _serviceManager.BuildServiceProvider());
            Assert.ThrowsExactly<ObjectDisposedException>(() => _serviceManager.GetService<IFooServiceOne>());
        }
    }
}
