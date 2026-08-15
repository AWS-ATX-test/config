using System;
using System.IO;
using System.Text.Json;
using Xunit;
using Config.Net.Stores;

namespace Config.Net.Tests
{
    /// <summary>
    /// Tests for JsonConfigStore.
    /// OptionPath is an internal concrete class (no mocking). All behaviors driven via real inputs.
    /// OptionPath.LengthFunction = ".$l"
    /// Array index syntax: "arrayKey[N]"
    /// Path separator: "."
    /// </summary>
    public class JsonConfigStoreTests : IDisposable
    {
        private readonly string _tempDir;

        public JsonConfigStoreTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "json_store_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }

        private string GetTempFilePath(string name = "config.json")
            => Path.Combine(_tempDir, name);

        // ---------- Read tests ----------

        // ScenarioId: SCN-5aab83de
        [Fact]
        public void Read_HappyPath_ReturnsValueFromJson()
        {
            var store = new JsonConfigStore("{\"greeting\":\"hello\"}", false);

            string? result = store.Read("greeting");

            Assert.NotNull(result);
            Assert.Equal("hello", result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenRawKeyIsEmpty()
        {
            var store = new JsonConfigStore("{\"key\":\"value\"}", false);

            string? result = store.Read("");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenJsonIsNull_FileNotExist()
        {
            string nonExistentFile = GetTempFilePath("nonexistent.json");
            var store = new JsonConfigStore(nonExistentFile, true);

            string? result = store.Read("someKey");

            // _j is null → guard fires → returns null
            Assert.Null(result);
        }

        [Fact]
        public void Read_Proceeds_WhenRawKeyAndJsonAreValid()
        {
            var store = new JsonConfigStore("{\"myKey\":\"myValue\"}", false);

            string? result = store.Read("myKey");

            // Guard did NOT prevent execution
            Assert.NotNull(result);
            Assert.Equal("myValue", result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenKeyIsNullAfterStripLength()
        {
            // ".$l" alone strips to "" (empty string via TryStripLength) → parts=[""] → node=_j[""] → null
            var store = new JsonConfigStore("{\"a\":\"b\"}", false);

            string? result = store.Read(".$l");

            // The key after strip is empty (""), _j[""] returns null → returns null
            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenPartIsNullAfterStripIndex()
        {
            // "[0]" → TryStripIndex → noIndexPath="" → node=_j[""] → null → returns null
            var store = new JsonConfigStore("{\"a\":{\"b\":\"v\"}}", false);

            string? result = store.Read("[0]");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenNodeIsNullForMissingKey()
        {
            var store = new JsonConfigStore("{\"existing\":\"value\"}", false);

            string? result = store.Read("missing");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsValue_WhenAllNodesExist()
        {
            var store = new JsonConfigStore("{\"a\":{\"b\":\"hello\"}}", false);

            string? result = store.Read("a.b");

            Assert.Equal("hello", result);
        }

        [Fact]
        public void Read_NavigatesArrayIndex_WhenIsIndexTrue()
        {
            var store = new JsonConfigStore("{\"arr\":[\"first\",\"second\"]}", false);

            string? result = store.Read("arr[0]");

            Assert.Equal("first", result);
        }

        [Fact]
        public void Read_NavigatesObjectProperty_WhenIsIndexFalse()
        {
            var store = new JsonConfigStore("{\"simple\":\"val\"}", false);

            string? result = store.Read("simple");

            // Array-index branch NOT executed
            Assert.Equal("val", result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenNodeIsNotJsonArray_ButIndexRequested()
        {
            var store = new JsonConfigStore("{\"notArray\":\"scalar\"}", false);

            string? result = store.Read("notArray[0]");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsArrayElement_WhenNodeIsJsonArray()
        {
            var store = new JsonConfigStore("{\"arr\":[\"x\",\"y\"]}", false);

            string? result = store.Read("arr[1]");

            // Non-array guard did NOT fire
            Assert.Equal("y", result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenArrayIndexEqualsCount()
        {
            // Count=1 (only "only"), index=1 → equals Count → out of bounds
            var store = new JsonConfigStore("{\"arr\":[\"only\"]}", false);

            string? result = store.Read("arr[1]");

            Assert.Null(result);
        }

        [Fact]
        public void Read_ReturnsElement_WhenArrayIndexWithinBounds()
        {
            var store = new JsonConfigStore("{\"arr\":[\"alpha\",\"beta\"]}", false);

            string? result = store.Read("arr[0]");

            Assert.Equal("alpha", result);
        }

        [Fact]
        public void Read_ReturnsArrayCount_WhenIsLengthTrueAndNodeIsArray()
        {
            // "arr.$l" → TryStripLength → isLength=true, key="arr"
            var store = new JsonConfigStore("{\"arr\":[1,2,3]}", false);

            string? result = store.Read("arr.$l");

            Assert.Equal("3", result);
        }

        [Fact]
        public void Read_ReturnsNodeStringValue_WhenIsLengthFalse()
        {
            var store = new JsonConfigStore("{\"k\":\"v\"}", false);

            string? result = store.Read("k");

            // isLength branch NOT executed
            Assert.Equal("v", result);
        }

        [Fact]
        public void Read_ReturnsNull_WhenIsLengthTrueButNodeIsNotArray()
        {
            // "scalar.$l" → isLength=true, but node at "scalar" is a string, not array
            var store = new JsonConfigStore("{\"scalar\":\"hello\"}", false);

            string? result = store.Read("scalar.$l");

            Assert.Null(result);
        }

        [Fact]
        public void Read_NestedPath_ReturnsDeepValue()
        {
            var store = new JsonConfigStore("{\"section\":{\"sub\":{\"key\":\"deep\"}}}", false);

            string? result = store.Read("section.sub.key");

            Assert.NotNull(result);
            Assert.Equal("deep", result);
        }

        // ---------- Write tests ----------

        // ScenarioId: SCN-c53a1dfa
        [Fact]
        public void Write_HappyPath_WritesKeyValueToFile()
        {
            string filePath = GetTempFilePath("write_happy.json");
            File.WriteAllText(filePath, "{\"existingKey\":\"existingValue\"}");
            var store = new JsonConfigStore(filePath, true);

            store.Write("newKey", "newValue");

            string written = File.ReadAllText(filePath);
            Assert.Contains("newKey", written);
            Assert.Contains("newValue", written);
        }

        [Fact]
        public void Write_ThrowsInvalidOperationException_WhenPathNameIsEmpty()
        {
            var store = new JsonConfigStore("{\"k\":\"v\"}", false);

            var ex = Assert.Throws<InvalidOperationException>(() => store.Write("key", "value"));

            Assert.NotNull(ex);
            Assert.Contains("please specify file name for writeable config", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Write_DoesNotThrow_WhenPathNameIsSet()
        {
            string filePath = GetTempFilePath("write_no_throw.json");
            File.WriteAllText(filePath, "{\"k\":\"v\"}");
            var store = new JsonConfigStore(filePath, true);

            // Should NOT throw InvalidOperationException
            store.Write("k", "newVal");

            string content = File.ReadAllText(filePath);
            Assert.Contains("newVal", content);
            Assert.Contains("k", content);
        }

        [Fact]
        public void Write_Throws_InvalidOperationException_ForStringBackedStore()
        {
            var store = new JsonConfigStore("{\"k\":\"v\"}", false);

            var ex = Assert.Throws<InvalidOperationException>(() => store.Write("anyKey", "anyValue"));

            Assert.Equal("please specify file name for writeable config", ex.Message);
        }

        [Fact]
        public void Write_InitializesEmptyJsonObject_WhenJIsNull()
        {
            // File doesn't exist → _j starts null
            string filePath = GetTempFilePath("write_init.json");
            var store = new JsonConfigStore(filePath, true);

            store.Write("newKey", "newValue");

            Assert.True(File.Exists(filePath));
            string content = File.ReadAllText(filePath);
            Assert.Contains("newKey", content);
            Assert.Contains("newValue", content);
        }

        [Fact]
        public void Write_UsesExistingJsonObject_WhenJIsNotNull()
        {
            string filePath = GetTempFilePath("write_existing.json");
            File.WriteAllText(filePath, "{\"existing\":\"val\"}");
            var store = new JsonConfigStore(filePath, true);

            store.Write("newKey", "newVal");

            string content = File.ReadAllText(filePath);
            // Both old and new keys should be present
            Assert.Contains("existing", content);
            Assert.Contains("val", content);
            Assert.Contains("newKey", content);
            Assert.Contains("newVal", content);
        }

        [Fact]
        public void Write_SimpleKey_DoesNotThrow()
        {
            // Exercises the path where part is non-null and isIndex=false (normal write)
            string filePath = GetTempFilePath("write_simple.json");
            var store = new JsonConfigStore(filePath, true);

            store.Write("simpleKey", "simpleVal");

            Assert.True(File.Exists(filePath));
            string content = File.ReadAllText(filePath);
            Assert.Contains("simpleKey", content);
            Assert.Contains("simpleVal", content);
        }

        [Fact]
        public void Write_ThrowsNotImplementedException_ForArrayIndexPath()
        {
            string filePath = GetTempFilePath("write_not_impl.json");
            File.WriteAllText(filePath, "{\"arr\":[]}");
            var store = new JsonConfigStore(filePath, true);

            Assert.Throws<NotImplementedException>(() => store.Write("arr[0]", "val"));
        }

        [Fact]
        public void Write_ThrowsNotImplementedException_ForIndexWrite()
        {
            string filePath = GetTempFilePath("write_not_impl2.json");
            File.WriteAllText(filePath, "{}");
            var store = new JsonConfigStore(filePath, true);

            // Throws NotImplementedException for bracket-index notation
            Assert.Throws<NotImplementedException>(() => store.Write("items[2]", "value"));

            // File content should still be "{}" since exception was thrown before WriteAllText
            string content = File.ReadAllText(filePath);
            Assert.Equal("{}", content.Trim());
        }

        [Fact]
        public void Write_CreatesIntermediateNode_WhenNextNodeIsNull()
        {
            string filePath = GetTempFilePath("write_create_node.json");
            File.WriteAllText(filePath, "{}");
            var store = new JsonConfigStore(filePath, true);

            store.Write("section.newKey", "newValue");

            string content = File.ReadAllText(filePath);
            Assert.Contains("section", content);
            Assert.Contains("newKey", content);
            Assert.Contains("newValue", content);
        }

        [Fact]
        public void Write_UsesExistingIntermediateNode_WhenNextNodeExists()
        {
            string filePath = GetTempFilePath("write_existing_node.json");
            File.WriteAllText(filePath, "{\"section\":{\"existingKey\":\"existingValue\"}}");
            var store = new JsonConfigStore(filePath, true);

            store.Write("section.newKey", "newValue");

            string content = File.ReadAllText(filePath);
            Assert.Contains("existingKey", content);
            Assert.Contains("existingValue", content);
            Assert.Contains("newKey", content);
            Assert.Contains("newValue", content);
        }

        [Fact]
        public void Write_CreatesDirectory_WhenDirectoryDoesNotExist()
        {
            string subDir = Path.Combine(_tempDir, "newsubdir_" + Guid.NewGuid().ToString("N"));
            string filePath = Path.Combine(subDir, "config.json");
            var store = new JsonConfigStore(filePath, true);

            store.Write("k", "v");

            Assert.True(Directory.Exists(subDir));
            Assert.True(File.Exists(filePath));
            string content = File.ReadAllText(filePath);
            Assert.Contains("\"k\"", content);
            Assert.Contains("\"v\"", content);
        }

        [Fact]
        public void Write_PropagatesIOException_OnFileSystemFailure()
        {
            // Create a subdirectory at the exact path we'll use as a "file"
            // Writing to a path that is an existing directory raises an exception
            string dirAsFilePath = Path.Combine(_tempDir, "dir_as_file_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dirAsFilePath); // Create directory at this path

            var store = new JsonConfigStore(dirAsFilePath, true);

            // Writing to a directory path should raise IOException or UnauthorizedAccessException
            Exception? thrown = null;
            try
            {
                store.Write("k", "v");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                thrown = ex;
            }

            // An exception must have been thrown — the store does not swallow I/O errors
            Assert.NotNull(thrown);
            Assert.True(thrown is IOException || thrown is UnauthorizedAccessException,
                $"Expected IOException or UnauthorizedAccessException but got {thrown?.GetType().Name}");
        }

        // ---------- Dispose tests ----------

        // ScenarioId: SCN-ce446be9
        [Fact]
        public void Dispose_HappyPath_DoesNotThrow()
        {
            var store = new JsonConfigStore("{\"k\":\"v\"}", false);

            store.Dispose(); // Should not throw

            // Verify store properties still accessible after dispose
            Assert.True(store.CanRead);
            Assert.False(store.CanWrite);
        }

        // ---------- Properties ----------

        [Fact]
        public void CanRead_IsAlwaysTrue()
        {
            var store = new JsonConfigStore("{}", false);

            Assert.True(store.CanRead);
        }

        [Fact]
        public void CanWrite_IsFalse_WhenStringBacked()
        {
            var store = new JsonConfigStore("{}", false);

            Assert.False(store.CanWrite);
        }

        [Fact]
        public void CanWrite_IsTrue_WhenFileBacked()
        {
            string filePath = GetTempFilePath("can_write.json");
            var store = new JsonConfigStore(filePath, true);

            Assert.True(store.CanWrite);
        }

        [Fact]
        public void Name_ReturnsJson()
        {
            var store = new JsonConfigStore("{}", false);

            Assert.Equal("json", store.Name);
        }

        [Fact]
        public void Constructor_NullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new JsonConfigStore(null!, false));
        }

        [Fact]
        public void Read_ArrayLengthViaLengthSuffix_TwoElements()
        {
            var store = new JsonConfigStore("{\"data\":[\"x\",\"y\"]}", false);

            string? result = store.Read("data.$l");

            Assert.NotNull(result);
            Assert.Equal("2", result);
        }

        [Fact]
        public void Read_ArraySecondElement_ByIndex()
        {
            var store = new JsonConfigStore("{\"items\":[\"a\",\"b\",\"c\"]}", false);

            string? result = store.Read("items[2]");

            Assert.NotNull(result);
            Assert.Equal("c", result);
        }
    }
}
