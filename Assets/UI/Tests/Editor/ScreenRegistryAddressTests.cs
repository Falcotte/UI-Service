using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    public sealed class ScreenRegistryAddressTests
    {
        private ScreenRegistry _registry;
        private ScreenAddressIndex _addresses;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _registry = ScriptableObject.CreateInstance<ScreenRegistry>();
            _registry.SetRegistrations(new[] { Register("Menu", "ui/menu") });
            _addresses = new ScreenAddressIndex();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registry);
            if (!string.IsNullOrEmpty(_folder))
            {
                AssetDatabase.DeleteAsset(_folder);
            }
        }

        [Test]
        public void Validate_NullRegistry_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ScreenRegistryValidator.Validate(null));
        }

        [Test]
        public void Validate_ReportsEachStructuralIssueWithItsRow()
        {
            _registry.SetRegistrations(new[] { Register(" ", "a"), Register(" Menu", ""), Register(" Menu", "b") });

            var issues = ScreenRegistryValidator.Validate(_registry, _addresses);

            Assert.That(issues.Count, Is.EqualTo(6));
            Assert.That(issues[0].Code, Is.EqualTo(ScreenRegistryIssueCode.BlankKey));
            Assert.That(issues[0].Row, Is.EqualTo(1));
            Assert.That(issues[1].Code, Is.EqualTo(ScreenRegistryIssueCode.PaddedKey));
            Assert.That(issues[2].Code, Is.EqualTo(ScreenRegistryIssueCode.BlankAddress));
            Assert.That(issues[2].Row, Is.EqualTo(2));
            Assert.That(issues[4].Code, Is.EqualTo(ScreenRegistryIssueCode.DuplicateKey));
            Assert.That(issues[4].Row, Is.EqualTo(3));
            Assert.That(issues[5].Code, Is.EqualTo(ScreenRegistryIssueCode.UnknownAddress));
        }

        [Test]
        public void Validate_NoSettings_ReportsUncheckedAddress()
        {
            var issues = ScreenRegistryValidator.Validate(_registry, null);

            Assert.That(issues.Count, Is.EqualTo(1));
            Assert.That(issues[0].Code, Is.EqualTo(ScreenRegistryIssueCode.MissingSettings));
        }

        [Test]
        public void Validate_UnknownAddress_IsCaseSensitive()
        {
            _addresses.Add("UI/Menu", "Assets/Menu.prefab");

            AssertIssue(ScreenRegistryIssueCode.UnknownAddress);
        }

        [Test]
        public void Validate_AmbiguousAddress_ListsBothTargets()
        {
            _addresses.Add("ui/menu", "Assets/First.prefab");
            _addresses.Add("ui/menu", "Assets/Second.prefab");

            var issue = AssertIssue(ScreenRegistryIssueCode.AmbiguousAddress);
            StringAssert.Contains("Assets/First.prefab", issue.Message);
            StringAssert.Contains("Assets/Second.prefab", issue.Message);
        }

        [Test]
        public void Validate_StaleEntry_ReportsMissingAssetAndCountsTowardAmbiguity()
        {
            var settings = AddressableAssetSettings.Create(string.Empty, "ScreenRegistryTests",
                createDefaultGroups: false, isPersisted: false);
            var group = settings.CreateGroup("Screens", setAsDefaultGroup: false, readOnly: false,
                postEvent: false, schemasToCopy: null);
            try
            {
                var stale = settings.CreateOrMoveEntry(Guid.NewGuid().ToString("N"), group, postEvent: false);
                stale.SetAddress("ui/menu", postEvent: false);
                _addresses = ScreenAddressIndex.Read(settings);
                AssertIssue(ScreenRegistryIssueCode.MissingAsset);

                string path = SavePrefab(new GameObject("Menu", typeof(OtherTestScreen)));
                var valid = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group, postEvent: false);
                valid.SetAddress(stale.address, postEvent: false);
                _addresses = ScreenAddressIndex.Read(settings);
                var issue = AssertIssue(ScreenRegistryIssueCode.AmbiguousAddress);
                StringAssert.Contains(path, issue.Message);
            }
            finally
            {
                Object.DestroyImmediate(group);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Validate_NonPrefab_ReportsItsPath()
        {
            string path = CreateFolder() + "/Wrong.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ScreenRegistry>(), path);
            _addresses.Add("ui/menu", path);

            var issue = AssertIssue(ScreenRegistryIssueCode.NotPrefab);
            Assert.That(issue.AssetPath, Is.EqualTo(path));
        }

        [Test]
        public void Validate_PrefabWithoutScreen_ReportsItsPath()
        {
            var root = new GameObject("No screen");
            string path = SavePrefab(root);
            _addresses.Add("ui/menu", path);

            var issue = AssertIssue(ScreenRegistryIssueCode.MissingScreen);
            Assert.That(issue.AssetPath, Is.EqualTo(path));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Validate_ScreenOnRootOrInactiveChild_AcceptsSharedPrefab(bool onRoot)
        {
            var root = new GameObject("Menu");
            GameObject target = root;
            if (!onRoot)
            {
                target = new GameObject("Child");
                target.transform.SetParent(root.transform, false);
                target.SetActive(false);
            }
            target.AddComponent<OtherTestScreen>();
            _addresses.Add("ui/menu", SavePrefab(root));
            _registry.SetRegistrations(new[] { Register("Menu", "ui/menu"), Register("Other", "ui/menu") });

            Assert.That(ScreenRegistryValidator.Validate(_registry, _addresses), Is.Empty);
        }

        private ScreenRegistryIssue AssertIssue(ScreenRegistryIssueCode expected)
        {
            var issues = ScreenRegistryValidator.Validate(_registry, _addresses);
            Assert.That(issues.Count, Is.EqualTo(1));
            var issue = issues[0];
            Assert.That(issue.Code, Is.EqualTo(expected));
            Assert.That(issue.Severity, Is.EqualTo(MessageType.Error));
            Assert.That(issue.Row, Is.EqualTo(1));
            Assert.That(issue.Key, Is.EqualTo("Menu"));
            Assert.That(issue.Address, Is.EqualTo("ui/menu"));
            return issue;
        }

        private string CreateFolder()
        {
            string guid = AssetDatabase.CreateFolder("Assets", "ScreenRegistryTests" + Guid.NewGuid().ToString("N"));
            _folder = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(_folder, Is.Not.Empty);
            return _folder;
        }

        private string SavePrefab(GameObject root)
        {
            try
            {
                string path = CreateFolder() + "/Menu.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                Assert.That(success, Is.True);
                return path;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static ScreenRegistration Register(string key, string address)
        {
            return new ScreenRegistration { Key = key, Address = address };
        }
    }
}
