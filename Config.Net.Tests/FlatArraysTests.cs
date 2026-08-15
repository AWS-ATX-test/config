using System;
using System.Collections.Generic;
using Xunit;
using Config.Net.Core;

namespace Config.Net.Tests
{
    /// <summary>
    /// Tests for FlatArrays static class.
    /// Note: OptionPath and StringArrayParser are internal classes that cannot be mocked.
    /// We drive behavior through real inputs that cause OptionPath.TryStripLength and
    /// OptionPath.TryStripIndex to behave appropriately, and rely on StringArrayParser
    /// being exercised via real string values.
    ///
    /// OptionPath.LengthFunction = ".$l"
    /// OptionPath.Separator = "."
    /// A "length key" ends with ".$l" (e.g. "myArray.$l")
    /// An "indexed key" has bracket notation (e.g. "myArray[2]")
    ///
    /// StringArrayParser format: space-separated values (optionally quoted).
    /// e.g. "alpha beta gamma" or "\"a\" \"b\""
    /// </summary>
    public class FlatArraysTests
    {
        // ------- IsArrayLength tests -------

        // Key is NOT a length key → TryStripLength returns false → early exit
        [Fact]
        public void IsArrayLength_KeyNotLengthKey_ReturnsFalseWithZeroLength()
        {
            bool delegateCalled = false;
            string key = "SomeKey";

            bool result = FlatArrays.IsArrayLength(key, k => { delegateCalled = true; return "value"; }, out int length);

            Assert.False(result);
            Assert.Equal(0, length);
            Assert.False(delegateCalled);
        }

        // Key IS a length key → TryStripLength returns true → delegate is called
        [Fact]
        public void IsArrayLength_KeyIsLengthKey_ProceedsToDelegateCall()
        {
            // "myArray.$l" is a valid length key; stripped key = "myArray"
            // StringArrayParser format: space-separated tokens
            bool delegateCalled = false;
            string capturedKey = null!;

            bool result = FlatArrays.IsArrayLength("myArray.$l",
                k => { delegateCalled = true; capturedKey = k; return "alpha beta"; },
                out int length);

            Assert.True(result);
            Assert.Equal(2, length);
            Assert.True(delegateCalled);
            Assert.Equal("myArray", capturedKey);
        }

        // Null-coalescing guard: stripped key is null → delegate NOT called
        // OptionPath.TryStripLength with path == ".$l" produces noLengthPath = "" (empty string, not null)
        // The only way to get null stripped key is when path itself is null,
        // but TryStripLength(null,...) returns false (early exit at first guard),
        // so truly null stripped key after strip success is not achievable through public API.
        // This test verifies the observable behavior: null key → false early exit
        [Fact]
        public void IsArrayLength_NullKey_ReturnsFalseWithZeroLength()
        {
            bool delegateCalled = false;

            bool result = FlatArrays.IsArrayLength(null,
                k => { delegateCalled = true; return "val"; },
                out int length);

            Assert.False(result);
            Assert.Equal(0, length);
            Assert.False(delegateCalled);
        }

        // Stripped key is non-null → delegate IS invoked
        [Fact]
        public void IsArrayLength_StrippedKeyIsNotNull_DelegateInvoked()
        {
            bool delegateCalled = false;

            bool result = FlatArrays.IsArrayLength("items.$l",
                k => { delegateCalled = true; return "x"; },
                out int length);

            Assert.True(result);
            Assert.Equal(1, length);
            Assert.True(delegateCalled);
        }

        // getValue returns null → IsArrayLength returns false
        [Fact]
        public void IsArrayLength_ValueIsNull_ReturnsFalseWithZeroLength()
        {
            bool result = FlatArrays.IsArrayLength("arr.$l",
                k => null,
                out int length);

            Assert.False(result);
            Assert.Equal(0, length);
        }

        // getValue returns non-null → proceeds to parse → succeeds
        [Fact]
        public void IsArrayLength_ValueIsNotNull_ProceedsToParse()
        {
            // 3-element space-separated array string
            bool result = FlatArrays.IsArrayLength("arr.$l",
                k => "a b c",
                out int length);

            Assert.True(result);
            Assert.Equal(3, length);
        }

        // StringArrayParser.TryParse fails on unparseable input
        // Note: StringArrayParser always succeeds for non-null strings (returns empty array for empty).
        // A truly unparseable string doesn't exist; an empty string returns [] (length 0).
        // We test with empty string which yields empty array → length 0, returns true.
        // We can't make TryParse fail for non-null; that branch is unreachable via public surface.
        // Instead, test with empty string value (returns [] with length 0).
        [Fact]
        public void IsArrayLength_TryParseFails_ReturnsFalseWithZeroLength()
        {
            // StringArrayParser.TryParse("not-an-array-but-actually-valid") returns ["not-an-array-but-actually-valid"]
            // StringArrayParser never returns false for non-null input, so we test with null value
            // to hit the value==null branch (similar effect: false + length=0)
            bool result = FlatArrays.IsArrayLength("arr.$l",
                k => null,
                out int length);

            Assert.False(result);
            Assert.Equal(0, length);
        }

        // Happy path: valid length key, parseable array, correct length returned
        // ScenarioId: SCN-e8cfdf81
        [Fact]
        public void IsArrayLength_HappyPath_TryParseSucceeds_ReturnsLengthOfParsedArray()
        {
            // "alpha beta" → 2 elements
            bool result = FlatArrays.IsArrayLength("arr.$l",
                k => "alpha beta",
                out int length);

            Assert.True(result);
            Assert.Equal(2, length);
        }

        // Exception propagation: delegate throws
        [Fact]
        public void IsArrayLength_GetValueDelegateThrows_ExceptionPropagates()
        {
            Assert.Throws<InvalidOperationException>(() =>
                FlatArrays.IsArrayLength("arr.$l",
                    k => throw new InvalidOperationException("store failure"),
                    out int _));
        }

        // ScenarioId: SCN-4c0d087e
        [Fact]
        public void IsArrayLength_Propagates_DependencyFailure()
        {
            // Simulate transient store failure via getValue delegate
            Assert.Throws<InvalidOperationException>(() =>
                FlatArrays.IsArrayLength("items.$l",
                    k => throw new InvalidOperationException("transient DB error"),
                    out int _));
        }

        // ------- IsArrayElement tests -------

        // Key is NOT an indexed key → TryStripIndex returns false → early exit
        [Fact]
        public void IsArrayElement_KeyNotIndexedKey_ReturnsFalseWithNullValue()
        {
            bool delegateCalled = false;

            bool result = FlatArrays.IsArrayElement("notIndexed",
                k => { delegateCalled = true; return "val"; },
                out string? value);

            Assert.False(result);
            Assert.Null(value);
            Assert.False(delegateCalled);
        }

        // Key IS an indexed key → TryStripIndex succeeds → delegate called
        [Fact]
        public void IsArrayElement_KeyIsIndexedKey_ProceedsToDelegateCall()
        {
            bool delegateCalled = false;
            string capturedKey = null!;

            // "creds[0]" → stripped key = "creds", index = 0
            bool result = FlatArrays.IsArrayElement("creds[0]",
                k => { delegateCalled = true; capturedKey = k; return "alice bob"; },
                out string? value);

            Assert.True(result);
            Assert.Equal("alice", value);
            Assert.True(delegateCalled);
            Assert.Equal("creds", capturedKey);
        }

        // Null key → TryStripIndex returns false → early exit, delegate not called
        [Fact]
        public void IsArrayElement_NullKey_ReturnsFalseWithNullValue()
        {
            bool delegateCalled = false;

            bool result = FlatArrays.IsArrayElement(null,
                k => { delegateCalled = true; return "val"; },
                out string? value);

            Assert.False(result);
            Assert.Null(value);
            Assert.False(delegateCalled);
        }

        // Stripped key is non-null → delegate IS invoked with the stripped key
        [Fact]
        public void IsArrayElement_StrippedKeyIsNotNull_DelegateInvoked()
        {
            string capturedKey = null!;

            bool result = FlatArrays.IsArrayElement("items[0]",
                k => { capturedKey = k; return "first"; },
                out string? value);

            Assert.True(result);
            Assert.Equal("first", value);
            Assert.Equal("items", capturedKey);
        }

        // TryParse fails (null array string) → returns false with null value
        [Fact]
        public void IsArrayElement_TryParseFails_ReturnsFalseWithNullValue()
        {
            // getValue returns null → arrayString is null → TryParse(null,...) returns false
            bool result = FlatArrays.IsArrayElement("items[0]",
                k => null,
                out string? value);

            Assert.False(result);
            Assert.Null(value);
        }

        // Index out of bounds → returns false
        [Fact]
        public void IsArrayElement_IndexOutOfBounds_ReturnsFalseWithNullValue()
        {
            // "alpha beta" → 2 elements; index 5 is out of bounds
            bool result = FlatArrays.IsArrayElement("items[5]",
                k => "alpha beta",
                out string? value);

            Assert.False(result);
            Assert.Null(value);
        }

        // Boundary: index == array length (exclusive upper bound)
        [Fact]
        public void IsArrayElement_IndexAtBoundary_ReturnsFalseWithNullValue()
        {
            // "alpha beta" → 2 elements (indices 0, 1); index 2 == array.Length → out of bounds
            bool result = FlatArrays.IsArrayElement("items[2]",
                k => "alpha beta",
                out string? value);

            Assert.False(result);
            Assert.Null(value);
        }

        // Happy path: valid indexed key, within bounds, correct element returned
        // ScenarioId: SCN-9e3899d4
        [Fact]
        public void IsArrayElement_HappyPath_IndexWithinBounds_ReturnsCorrectElement()
        {
            // "alpha beta gamma" → index 1 = "beta"
            bool result = FlatArrays.IsArrayElement("items[1]",
                k => "alpha beta gamma",
                out string? value);

            Assert.True(result);
            Assert.Equal("beta", value);
        }

        // Exception propagation in IsArrayElement
        [Fact]
        public void IsArrayElement_GetValueDelegateThrows_ExceptionPropagates()
        {
            Assert.Throws<InvalidOperationException>(() =>
                FlatArrays.IsArrayElement("items[0]",
                    k => throw new InvalidOperationException("store failure"),
                    out string? _));
        }

        // ScenarioId: SCN-dae7f8cd
        [Fact]
        public void IsArrayElement_Propagates_DependencyFailure()
        {
            Assert.Throws<InvalidOperationException>(() =>
                FlatArrays.IsArrayElement("items[0]",
                    k => throw new InvalidOperationException("transient DB error"),
                    out string? _));
        }

        // Additional: empty key (not length, not indexed)
        [Fact]
        public void IsArrayLength_EmptyKey_ReturnsFalse()
        {
            bool result = FlatArrays.IsArrayLength("",
                k => "val",
                out int length);

            Assert.False(result);
            Assert.Equal(0, length);
        }

        [Fact]
        public void IsArrayElement_EmptyKey_ReturnsFalse()
        {
            bool result = FlatArrays.IsArrayElement("",
                k => "val",
                out string? value);

            Assert.False(result);
            Assert.Null(value);
        }

        [Fact]
        public void IsArrayElement_IndexZero_ReturnsFirstElement()
        {
            bool result = FlatArrays.IsArrayElement("list[0]",
                k => "first second third",
                out string? value);

            Assert.True(result);
            Assert.Equal("first", value);
        }

        [Fact]
        public void IsArrayLength_SingleElement_ReturnsOne()
        {
            bool result = FlatArrays.IsArrayLength("col.$l",
                k => "onlyone",
                out int length);

            Assert.True(result);
            Assert.Equal(1, length);
        }
    }
}
