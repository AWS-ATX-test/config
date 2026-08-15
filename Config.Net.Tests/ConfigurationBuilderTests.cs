using System;
using System.Collections.Generic;
using Moq;
using Xunit;
using Config.Net;

namespace Config.Net.Tests
{
    // Test interface for ConfigurationBuilder
    public interface ITestConfig
    {
        string? SomeValue { get; }
        int? SomeInt { get; }
    }

    public class ConfigurationBuilderTests
    {
        // ScenarioId: SCN-8e95087f
        [Fact]
        public void UseTypeParser_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockParser = new Mock<ITypeParser>();
            mockParser.Setup(p => p.SupportedTypes).Returns(new[] { typeof(string) });

            var result = builder.UseTypeParser(mockParser.Object);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-edbd1c08
        [Fact]
        public void UseTypeParser_ParserIsNull_ThrowsArgumentNullException()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();

            // When parser == null, the exception is thrown
            var ex = Assert.Throws<ArgumentNullException>(() => builder.UseTypeParser(null!));
            Assert.Equal("parser", ex.ParamName);
        }

        // ScenarioId: SCN-680a7e5c
        [Fact]
        public void UseTypeParser_ParserIsNotNull_DoesNotThrow()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockParser = new Mock<ITypeParser>();
            mockParser.Setup(p => p.SupportedTypes).Returns(new[] { typeof(string) });

            // When parser != null, the false-branch executes: parser is added, builder returned
            var result = builder.UseTypeParser(mockParser.Object);

            // If it had thrown, the test would fail — proves false-branch was taken
            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-67f3517a
        [Fact]
        public void UseTypeParser_NullParser_ThrowsArgumentNullExceptionWithParserName()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();

            var ex = Assert.Throws<ArgumentNullException>(() => builder.UseTypeParser(null!));
            Assert.Equal("parser", ex.ParamName);
            // Proves true-branch (null check) was taken and exception propagated
        }

        // ScenarioId: SCN-92e1557e
        [Fact]
        public void Build_HappyPath_ReturnsNonNullInstanceOfInterface()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockStore = new Mock<IConfigStore>();
            mockStore.Setup(s => s.CanRead).Returns(true);
            mockStore.Setup(s => s.Read(It.IsAny<string>())).Returns((string?)null);
            builder.UseConfigStore(mockStore.Object);

            var result = builder.Build();

            Assert.NotNull(result);
            Assert.IsAssignableFrom<ITestConfig>(result);
        }

        // ScenarioId: SCN-f009567a
        [Fact]
        public void CacheFor_HappyPath_ReturnsSameBuilderInstance()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var timeSpan = TimeSpan.FromMinutes(5);

            var result = builder.CacheFor(timeSpan);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        [Fact]
        public void CacheFor_ZeroTimeSpan_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();

            var result = builder.CacheFor(TimeSpan.Zero);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-e79b4d5a
        [Fact]
        public void UseConfigStore_HappyPath_ReturnsSameBuilderInstance()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockStore = new Mock<IConfigStore>();

            var result = builder.UseConfigStore(mockStore.Object);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        [Fact]
        public void Constructor_NonInterfaceType_ThrowsArgumentException()
        {
            // ConfigurationBuilder<T> requires T to be an interface
            Assert.Throws<ArgumentException>(() => new ConfigurationBuilder<string>());
        }

        [Fact]
        public void Build_WithMultipleStores_ReturnsValidInstance()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockStore1 = new Mock<IConfigStore>();
            var mockStore2 = new Mock<IConfigStore>();
            mockStore1.Setup(s => s.CanRead).Returns(true);
            mockStore2.Setup(s => s.CanRead).Returns(true);
            mockStore1.Setup(s => s.Read(It.IsAny<string>())).Returns((string?)null);
            mockStore2.Setup(s => s.Read(It.IsAny<string>())).Returns((string?)null);

            builder.UseConfigStore(mockStore1.Object);
            builder.UseConfigStore(mockStore2.Object);

            var result = builder.Build();

            Assert.NotNull(result);
            Assert.IsAssignableFrom<ITestConfig>(result);
        }

        [Fact]
        public void UseConfigStore_MultipleCalls_ReturnsSameBuilderEachTime()
        {
            var builder = new ConfigurationBuilder<ITestConfig>();
            var mockStore1 = new Mock<IConfigStore>();
            var mockStore2 = new Mock<IConfigStore>();

            var result1 = builder.UseConfigStore(mockStore1.Object);
            var result2 = builder.UseConfigStore(mockStore2.Object);

            Assert.Same(builder, result1);
            Assert.Same(builder, result2);
        }
    }
}
