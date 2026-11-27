using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AngryKoala.UI.Tests
{
    public sealed class ScreenRegistryValidatorTests
    {
        [Test]
        public void GetBlankKeyRows_NothingWrong_ReturnsAnEmptyList()
        {
            var results = new List<int>();

            ScreenRegistryValidator.GetBlankKeyRows(Registrations(Register("Main", "a")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetBlankKeyRows_BlankKeys_ReportsTheirRows()
        {
            var results = new List<int>();

            ScreenRegistryValidator.GetBlankKeyRows(
                Registrations(Register("", "a"), Register("Main", "b"), Register("  ", "c"), Register(null, "d")),
                results);

            CollectionAssert.AreEqual(new[] { 0, 2, 3 }, results);
        }

        [Test]
        public void GetBlankKeyRows_RepeatedBlankKeys_ReportsEachRowOnce()
        {
            var results = new List<int>();

            ScreenRegistryValidator.GetBlankKeyRows(Registrations(Register("", "a"), Register("", "a")), results);

            CollectionAssert.AreEqual(new[] { 0, 1 }, results);
        }

        [Test]
        public void GetBlankKeyRows_ResultsListHasEntries_ClearsItFirst()
        {
            var results = new List<int> { 42 };

            ScreenRegistryValidator.GetBlankKeyRows(Registrations(Register("Main", "a")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetBlankKeyRows_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ScreenRegistryValidator.GetBlankKeyRows(null, new List<int>()));
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetBlankKeyRows(Registrations(), null));
        }

        [Test]
        public void GetPaddedKeys_NothingWrong_ReturnsAnEmptyList()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetPaddedKeys(Registrations(Register("Main", "a"), Register("", "b")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetPaddedKeys_KeysWithWhitespace_ReportsThem()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetPaddedKeys(
                Registrations(Register(" Main", "a"), Register("Pause ", "b"), Register("Ok", "c")), results);

            CollectionAssert.AreEqual(new[] { " Main", "Pause " }, results);
        }

        [Test]
        public void GetPaddedKeys_RepeatedPaddedKey_ReportsItOnce()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetPaddedKeys(Registrations(Register(" Main", "a"), Register(" Main", "b")),
                results);

            CollectionAssert.AreEqual(new[] { " Main" }, results);
        }

        [Test]
        public void GetPaddedKeys_ResultsListHasEntries_ClearsItFirst()
        {
            var results = new List<string> { "old" };

            ScreenRegistryValidator.GetPaddedKeys(Registrations(Register("Main", "a")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetPaddedKeys_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ScreenRegistryValidator.GetPaddedKeys(null, new List<string>()));
            Assert.Throws<ArgumentNullException>(() => ScreenRegistryValidator.GetPaddedKeys(Registrations(), null));
        }

        [Test]
        public void GetDuplicateKeys_NothingWrong_ReturnsAnEmptyList()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("Main", "a"), Register("Pause", "b")),
                results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetDuplicateKeys_RepeatedKey_ReportsIt()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("Main", "a"), Register("Main", "b")),
                results);

            CollectionAssert.AreEqual(new[] { "Main" }, results);
        }

        [Test]
        public void GetDuplicateKeys_KeyRepeatedThreeTimes_ReportsItOnce()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(
                Registrations(Register("Main", "a"), Register("Main", "b"), Register("Main", "c")), results);

            CollectionAssert.AreEqual(new[] { "Main" }, results);
        }

        [Test]
        public void GetDuplicateKeys_KeysDifferingOnlyByCase_AreNotDuplicates()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("Main", "a"), Register("main", "b")),
                results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetDuplicateKeys_ResultsListHasEntries_ClearsItFirst()
        {
            var results = new List<string> { "old" };

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("Main", "a")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetDuplicateKeys_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetDuplicateKeys(null, new List<string>()));
            Assert.Throws<ArgumentNullException>(() => ScreenRegistryValidator.GetDuplicateKeys(Registrations(), null));
        }

        [Test]
        public void GetKeysWithBlankAddress_NothingWrong_ReturnsAnEmptyList()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithBlankAddress(Registrations(Register("Main", "a"), Register("", "")),
                results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithBlankAddress_KeyWithBlankAddress_ReportsTheKey()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithBlankAddress(
                Registrations(Register("Main", ""), Register("Pause", "  "), Register("Shop", null)), results);

            CollectionAssert.AreEqual(new[] { "Main", "Pause", "Shop" }, results);
        }

        [Test]
        public void GetKeysWithBlankAddress_RepeatedKey_ReportsItOnce()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithBlankAddress(Registrations(Register("Main", ""), Register("Main", "")),
                results);

            CollectionAssert.AreEqual(new[] { "Main" }, results);
        }

        [Test]
        public void GetKeysWithBlankAddress_ResultsListHasEntries_ClearsItFirst()
        {
            var results = new List<string> { "old" };

            ScreenRegistryValidator.GetKeysWithBlankAddress(Registrations(Register("Main", "a")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithBlankAddress_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetKeysWithBlankAddress(null, new List<string>()));
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetKeysWithBlankAddress(Registrations(), null));
        }

        [Test]
        public void GetKeysWithUnknownAddress_NothingWrong_ReturnsAnEmptyList()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithUnknownAddress(Registrations(Register("Main", "a")),
                new HashSet<string> { "a" }, results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_AddressNotKnown_ReportsTheKey()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithUnknownAddress(
                Registrations(Register("Main", "a"), Register("Pause", "missing")), new HashSet<string> { "a" },
                results);

            CollectionAssert.AreEqual(new[] { "Pause" }, results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_RepeatedKey_ReportsItOnce()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithUnknownAddress(
                Registrations(Register("Main", "x"), Register("Main", "y")), new HashSet<string>(), results);

            CollectionAssert.AreEqual(new[] { "Main" }, results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_BlankAddress_IsNotReported()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithUnknownAddress(
                Registrations(Register("Main", ""), Register("Pause", null), Register("Shop", " ")),
                new HashSet<string>(), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_ResultsListHasEntries_ClearsItFirst()
        {
            var results = new List<string> { "old" };

            ScreenRegistryValidator.GetKeysWithUnknownAddress(Registrations(Register("Main", "a")),
                new HashSet<string> { "a" }, results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_NullArguments_Throw()
        {
            var knownAddresses = new HashSet<string>();

            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetKeysWithUnknownAddress(null, knownAddresses, new List<string>()));
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetKeysWithUnknownAddress(Registrations(), null, new List<string>()));
            Assert.Throws<ArgumentNullException>(() =>
                ScreenRegistryValidator.GetKeysWithUnknownAddress(Registrations(), knownAddresses, null));
        }

        [Test]
        public void GetDuplicateKeys_TwoBlankKeys_AreNotDuplicates()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("", "a"), Register("", "b")), results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetDuplicateKeys_KeyAndTheSameKeyWithATrailingSpace_AreNotDuplicates()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetDuplicateKeys(Registrations(Register("Main", "a"), Register("Main ", "b")),
                results);

            Assert.IsEmpty(results);
        }

        [Test]
        public void GetKeysWithUnknownAddress_BlankKey_IsNotReported()
        {
            var results = new List<string>();

            ScreenRegistryValidator.GetKeysWithUnknownAddress(Registrations(Register(" ", "missing")),
                new HashSet<string>(), results);

            Assert.IsEmpty(results);
        }

        private static List<ScreenRegistration> Registrations(params ScreenRegistration[] registrations)
        {
            return new List<ScreenRegistration>(registrations);
        }

        private static ScreenRegistration Register(string key, string address)
        {
            return new ScreenRegistration { Key = key, Address = address };
        }
    }
}
