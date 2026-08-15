using System;
using System.IO;
using Xunit;
using Config.Net.Stores;

namespace Config.Net.Tests
{
    /// <summary>
    /// Tests for DotEnvConfigStore.
    /// Since _iniFile is built by scanning for .env files starting from a given directory,
    /// tests that need _iniFile to be non-null must create a real .env file on disk.
    /// FlatArrays cannot be mocked (concrete static class), so we drive branches via real keys.
    /// </summary>
    public class DotEnvConfigStoreTests : IDisposable
    {
        private readonly string _tempDir;

        public DotEnvConfigStoreTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "dotenv_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }

        private string CreateDotEnvFile(string content)
        {
            string filePath = Path.Combine(_tempDir, ".env");
            File.WriteAllText(filePath, content);
            return _tempDir;
        }

        // ScenarioId: SCN-097a082a
        [Fact]
        public void Read_HappyPath_ReturnsValueFromEnvFile()
        {
            string dir = CreateDotEnvFile("MyKey=hello_world");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("MyKey");

            Assert.NotNull(result);
            Assert.Equal("hello_world", result);
        }

        // ScenarioId: SCN-5d7e76f6
        // _iniFile is null when no .env file is found anywhere in the directory tree
        [Fact]
        public void Read_IniFileIsNull_ReturnsNull()
        {
            // Point to a temp directory with no .env file
            // We need to use a path deep enough that no parent has .env
            string isolatedDir = Path.Combine(_tempDir, "deep_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(isolatedDir);
            // No .env file → _iniFile == null
            // Note: if any parent directory of _tempDir happens to have a .env file, this could fail.
            // We mitigate by pointing directly to the temp directory sub-path.
            var store = new DotEnvConfigStore(isolatedDir);

            string? result = store.Read("AnyKey");

            // When _iniFile is null, Read returns null
            Assert.Null(result);
            // Also verify CanRead is true (store property check)
            Assert.True(store.CanRead);
        }

        // ScenarioId: SCN-03567d3d
        // _iniFile is NOT null when .env file exists
        [Fact]
        public void Read_IniFileIsNotNull_ReturnsDictValue()
        {
            string dir = CreateDotEnvFile("ExistingKey=found_value");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("ExistingKey");

            // False branch: _iniFile != null, so we proceed past the null check
            Assert.NotNull(result);
            Assert.Equal("found_value", result);
        }

        // ScenarioId: SCN-6b0115b1
        // IsArrayLength branch TRUE: key ending in ".$l" with an array value stored
        [Fact]
        public void Read_IsArrayLength_True_ReturnsCountString()
        {
            // "myArr" holds a space-separated array of 3 elements
            string dir = CreateDotEnvFile("myArr=a b c");
            var store = new DotEnvConfigStore(dir);

            // "myArr.$l" is the length key
            string? result = store.Read("myArr.$l");

            Assert.NotNull(result);
            Assert.Equal("3", result);
        }

        // ScenarioId: SCN-ec6a434c
        // IsArrayLength branch FALSE: key is a plain key, not length-decorated
        [Fact]
        public void Read_IsArrayLength_False_ReturnsPlainValue()
        {
            string dir = CreateDotEnvFile("plainKey=plainValue");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("plainKey");

            // IsArrayLength is false because key doesn't end with ".$l"
            Assert.NotNull(result);
            Assert.Equal("plainValue", result);
        }

        // ScenarioId: SCN-f1c9e303
        // IsArrayElement branch TRUE: key with index notation "[N]"
        [Fact]
        public void Read_IsArrayElement_True_ReturnsElementAtIndex()
        {
            // "items" holds space-separated "first second third"
            string dir = CreateDotEnvFile("items=first second third");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("items[1]");

            Assert.NotNull(result);
            Assert.Equal("second", result);
        }

        // ScenarioId: SCN-d6a82ee1
        // IsArrayElement branch FALSE: key has no index notation
        [Fact]
        public void Read_IsArrayElement_False_ReturnsDictValue()
        {
            string dir = CreateDotEnvFile("normalKey=normalValue");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("normalKey");

            // Both IsArrayLength and IsArrayElement are false → falls through to _iniFile[key]
            Assert.NotNull(result);
            Assert.Equal("normalValue", result);
        }

        // ScenarioId: SCN-c7f9457b
        [Fact]
        public void Dispose_HappyPath_DoesNotThrow()
        {
            var store = new DotEnvConfigStore(_tempDir);

            // Dispose should not throw
            store.Dispose();

            // Verify the store is still queryable (Dispose is a no-op)
            Assert.True(store.CanRead);
            Assert.False(store.CanWrite);
        }

        // ScenarioId: SCN-d09e1365
        [Fact]
        public void Write_HappyPath_ThrowsNotSupportedException()
        {
            var store = new DotEnvConfigStore(_tempDir);

            var ex = Assert.Throws<NotSupportedException>(() => store.Write("key", "value"));

            Assert.NotNull(ex);
        }

        [Fact]
        public void CanRead_IsAlwaysTrue()
        {
            var store = new DotEnvConfigStore(_tempDir);

            Assert.True(store.CanRead);
        }

        [Fact]
        public void CanWrite_IsAlwaysFalse()
        {
            var store = new DotEnvConfigStore(_tempDir);

            Assert.False(store.CanWrite);
        }

        [Fact]
        public void Read_MissingKey_ReturnsNull()
        {
            string dir = CreateDotEnvFile("ExistingKey=val");
            var store = new DotEnvConfigStore(dir);

            string? result = store.Read("NonExistentKey");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ArrayLengthForMissingKey_ReturnsNull()
        {
            string dir = CreateDotEnvFile("SomeKey=val");
            var store = new DotEnvConfigStore(dir);

            // Length key for a missing array → getValue returns null → IsArrayLength false
            string? result = store.Read("NonExistent.$l");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ArrayElementOutOfBounds_ReturnsNull()
        {
            string dir = CreateDotEnvFile("arr=a b");
            var store = new DotEnvConfigStore(dir);

            // Only 2 elements (indices 0,1); index 5 is out of bounds
            string? result = store.Read("arr[5]");

            Assert.Null(result);
        }
    }
}
