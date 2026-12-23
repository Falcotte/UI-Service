using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AngryKoala.UI.Tests
{
    public sealed class ScreenRegistryTests
    {
        private ScreenRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = ScriptableObject.CreateInstance<ScreenRegistry>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registry);
        }

        [Test]
        public void TryGetAddress_KnownKey_ReturnsTheAddress()
        {
            SetRegistrations(Register("Main", "address/Main"));

            var found = _registry.TryGetAddress("Main", out var address);

            Assert.IsTrue(found);
            Assert.AreEqual("address/Main", address);
        }

        [Test]
        public void TryGetAddress_UnknownKey_ReturnsFalse()
        {
            SetRegistrations(Register("Main", "address/Main"));

            var found = _registry.TryGetAddress("Missing", out var address);

            Assert.IsFalse(found);
            Assert.IsNull(address);
        }

        [Test]
        public void TryGetAddress_NullKey_ReturnsFalse()
        {
            SetRegistrations(Register("Main", "address/Main"));

            var found = _registry.TryGetAddress(null, out var address);

            Assert.IsFalse(found);
            Assert.IsNull(address);
        }

        [Test]
        public void TryGetAddress_DuplicateKey_ReturnsTheFirstAddress()
        {
            SetRegistrations(Register("Main", "address/First"), Register("Main", "address/Second"));

            var found = _registry.TryGetAddress("Main", out var address);

            Assert.IsTrue(found);
            Assert.AreEqual("address/First", address);
        }

        [Test]
        public void TryGetAddress_BlankKey_IsIgnored()
        {
            SetRegistrations(Register("", "address/Empty"), Register("   ", "address/Whitespace"));

            Assert.IsFalse(_registry.TryGetAddress("", out _));
            Assert.IsFalse(_registry.TryGetAddress("   ", out _));
        }

        [Test]
        public void TryGetAddress_KeysDifferingInCase_AreNotMatched()
        {
            SetRegistrations(Register("Main", "address/Main"));

            Assert.IsFalse(_registry.TryGetAddress("main", out _));
            Assert.IsTrue(_registry.TryGetAddress("Main", out _));
        }

        private void SetRegistrations(params ScreenRegistration[] registrations)
        {
            _registry.SetRegistrations(new List<ScreenRegistration>(registrations));
        }

        private static ScreenRegistration Register(string key, string address)
        {
            return new ScreenRegistration { Key = key, Address = address };
        }
    }
}
