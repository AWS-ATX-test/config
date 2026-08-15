using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using Xunit;
using Config.Net;
using Config.Net.Stores;

namespace Config.Net.Tests
{
    public interface IExtTestConfig
    {
        string? Value { get; }
    }

    public class ConfigurationExtensionsTests
    {
        // ScenarioId: SCN-1b74d306
        [Fact]
        public void UseInMemoryDictionary_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            var dict = new Dictionary<string, string> { { "Value", "hello" } };

            var result = builder.UseInMemoryDictionary(dict);

            Assert.NotNull(result);
            Assert.Same(builder, result);
            // Verify the store is accessible by building and reading
            var config = result.Build();
            Assert.NotNull(config);
            Assert.Equal("hello", config.Value);
        }

        [Fact]
        public void UseInMemoryDictionary_NullContainer_ReturnsSameBuilderWithEmptyStore()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();

            var result = builder.UseInMemoryDictionary(null);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-40fdbaf1
        [Fact]
        public void UseAppConfig_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();

            var result = builder.UseAppConfig();

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-22ac201c
        [Fact]
        public void UseAssemblyConfig_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            var assembly = Assembly.GetExecutingAssembly();

            var result = builder.UseAssemblyConfig(assembly);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-bba24980
        [Fact]
        public void UseEnvironmentVariables_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();

            var result = builder.UseEnvironmentVariables();

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-7465886e
        [Fact]
        public void UseDotEnvFile_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            // Use a path that won't exist on disk — constructor handles null file gracefully
            string nonExistentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

            var result = builder.UseDotEnvFile(nonExistentPath);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        [Fact]
        public void UseDotEnvFile_NullFilePath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();

            var result = builder.UseDotEnvFile(null);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-363db8d3
        [Fact]
        public void UseIniFile_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            string tmpFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini");

            try
            {
                var result = builder.UseIniFile(tmpFile);

                Assert.NotNull(result);
                Assert.Same(builder, result);
            }
            finally
            {
                if (File.Exists(tmpFile)) File.Delete(tmpFile);
            }
        }

        // ScenarioId: SCN-ccbcb4e6
        [Fact]
        public void UseIniString_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            string iniContent = "Value=hello";

            var result = builder.UseIniString(iniContent);

            Assert.NotNull(result);
            Assert.Same(builder, result);
            var config = result.Build();
            Assert.NotNull(config);
            Assert.Equal("hello", config.Value);
        }

        // ScenarioId: SCN-2f51687f
        [Fact]
        public void UseCommandLineArgs_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();

            var result = builder.UseCommandLineArgs(false);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        [Fact]
        public void UseCommandLineArgs_WithArgsArray_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            var args = new[] { "--Value=test" };

            var result = builder.UseCommandLineArgs(false, args);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        [Fact]
        public void UseCommandLineArgs_WithPositionParams_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            var param = new KeyValuePair<string, int>("Value", 0);

            var result = builder.UseCommandLineArgs(param);

            Assert.NotNull(result);
            Assert.Same(builder, result);
        }

        // ScenarioId: SCN-07f31e46
        [Fact]
        public void UseJsonFile_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            string tmpFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");

            try
            {
                var result = builder.UseJsonFile(tmpFile);

                Assert.NotNull(result);
                Assert.Same(builder, result);
            }
            finally
            {
                if (File.Exists(tmpFile)) File.Delete(tmpFile);
            }
        }

        // ScenarioId: SCN-3d6f9e9e
        [Fact]
        public void UseJsonString_HappyPath_ReturnsSameBuilder()
        {
            var builder = new ConfigurationBuilder<IExtTestConfig>();
            string json = "{\"Value\":\"fromJson\"}";

            var result = builder.UseJsonString(json);

            Assert.NotNull(result);
            Assert.Same(builder, result);
            var config = result.Build();
            Assert.NotNull(config);
            Assert.Equal("fromJson", config.Value);
        }
    }
}
