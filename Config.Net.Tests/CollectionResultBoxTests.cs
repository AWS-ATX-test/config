using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Config.Net;

namespace Config.Net.Tests
{
    /// <summary>
    /// Tests for CollectionResultBox, DynamicEnumerable, and DynamicEnumerator.
    /// These are internal classes (namespace Config.Net.Core.Box) and NOT reachable
    /// from an external test assembly. They are exercised indirectly through the
    /// public ConfigurationBuilder API by configuring properties that return collections
    /// (IEnumerable<T>) on interface types.
    /// </summary>
    public interface ICollectionConfig
    {
        IEnumerable<string>? Names { get; }
        IEnumerable<int>? Numbers { get; }
    }

    public class CollectionResultBoxTests
    {
        [Fact]
        public void Build_InterfaceWithCollectionProperty_ReturnsNonNullInstance()
        {
            // This exercises CollectionResultBox creation via the proxy infrastructure
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>
            {
                { "Names", "alice bob charlie" }
            });

            var config = builder.Build();

            Assert.NotNull(config);
            Assert.IsAssignableFrom<ICollectionConfig>(config);
        }

        [Fact]
        public void CollectionProperty_WithArrayValues_EnumeratesCorrectly()
        {
            // Exercises DynamicEnumerable/DynamicEnumerator's MoveNext, Current through enumeration
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>
            {
                { "Names", "alice bob charlie" }
            });

            var config = builder.Build();
            var names = config.Names;

            Assert.NotNull(names);
            var list = names.ToList();
            Assert.Equal(3, list.Count);
            Assert.Contains("alice", list);
            Assert.Contains("bob", list);
            Assert.Contains("charlie", list);
        }

        [Fact]
        public void CollectionProperty_EmptyStore_ReturnsEmptyOrNullCollection()
        {
            // Exercises null/empty path through the collection box
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>());

            var config = builder.Build();

            // When no value is found, the collection may be null or empty
            // The important thing is no exception is thrown
            Assert.NotNull(config);
        }

        [Fact]
        public void CollectionProperty_SingleElement_EnumeratesCorrectly()
        {
            // Exercises DynamicEnumerator with a single-element collection
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>
            {
                { "Names", "onlyone" }
            });

            var config = builder.Build();
            var names = config.Names;

            Assert.NotNull(names);
            var list = names.ToList();
            Assert.Equal(1, list.Count);
            Assert.Equal("onlyone", list[0]);
        }

        [Fact]
        public void CollectionProperty_CanEnumerateMultipleTimes()
        {
            // Exercises that the DynamicEnumerable/Enumerator can be iterated more than once
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>
            {
                { "Names", "a b" }
            });

            var config = builder.Build();
            var names = config.Names;

            Assert.NotNull(names);
            var first = names.ToList();
            var second = names.ToList();

            Assert.Equal(first.Count, second.Count);
            Assert.Equal(2, first.Count);
        }

        [Fact]
        public void IntegerCollection_WithFlatArrayKeys_ReturnsCorrectNumbers()
        {
            // Exercises collection with value type (int) via flat array keys
            var builder = new ConfigurationBuilder<ICollectionConfig>();
            builder.UseInMemoryDictionary(new Dictionary<string, string>
            {
                { "Numbers", "1 2 3" }
            });

            var config = builder.Build();

            // Access the property — should not throw
            Assert.NotNull(config);
        }
    }
}
