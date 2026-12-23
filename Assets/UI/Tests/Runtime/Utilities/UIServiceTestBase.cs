using System.Collections;
using System.Collections.Generic;
using AngryKoala.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    public abstract class UIServiceTestBase
    {
        private readonly List<Object> _objects = new();
        private readonly List<ScreenRegistration> _registrations = new();

        private Transform _templates;
        private ScreenRegistry _registry;

        protected IUIService Service { get; private set; }

        protected UIService ServiceComponent { get; private set; }

        protected Transform ScreenRoot { get; private set; }

        protected Transform InactiveRoot { get; private set; }

        protected ScreenRegistry Registry => _registry;

        internal TestScreenLoader Loader { get; private set; }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var canvasObject = Track(new GameObject("Canvas", typeof(Canvas)));

            ScreenRoot = CreateRoot(canvasObject.transform, "ScreenRoot");
            InactiveRoot = CreateRoot(canvasObject.transform, "InactiveRoot");

            var templatesObject = Track(new GameObject("Templates"));
            templatesObject.SetActive(false);
            _templates = templatesObject.transform;

            _registry = Track(ScriptableObject.CreateInstance<ScreenRegistry>());
            Loader = new TestScreenLoader();

            var serviceObject = Track(new GameObject("UIService"));
            serviceObject.SetActive(false);

            ServiceComponent = serviceObject.AddComponent<UIService>();
            ServiceComponent.Configure(canvasObject.GetComponent<Canvas>(), ScreenRoot, InactiveRoot, _registry);
            ServiceComponent.SetScreenLoader(Loader);
            Service = ServiceComponent;

            serviceObject.SetActive(true);

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (ServiceComponent != null)
            {
                Object.Destroy(ServiceComponent.gameObject);
            }

            yield return null;

            ServiceLocator.Deregister(Service);

            foreach (var unityObject in _objects)
            {
                if (unityObject == null)
                {
                    continue;
                }

                if (unityObject is ScriptableObject)
                {
                    Object.DestroyImmediate(unityObject);
                }
                else
                {
                    Object.Destroy(unityObject);
                }
            }

            _objects.Clear();
            _registrations.Clear();

            yield return null;
        }

        protected static string AddressOf(string key)
        {
            return "address/" + key;
        }

        protected static GameObject GameObjectOf(IUIScreen screen) => ((UIScreen)screen).gameObject;

        protected TestScreen AddScreen(string key)
        {
            return AddScreen<TestScreen>(key);
        }

        protected T AddScreen<T>(string key) where T : UIScreen
        {
            var template = CreateTemplate(key);

            return template.AddComponent<T>();
        }

        protected TestScreen AddParent(string key)
        {
            var template = AddScreen(key);

            var subscreenRoot = new GameObject("SubscreenRoot", typeof(RectTransform));
            subscreenRoot.transform.SetParent(template.transform, false);

            template.SetSubscreenRoot((RectTransform)subscreenRoot.transform);

            return template;
        }

        protected GameObject AddTemplateWithoutScreen(string key)
        {
            return CreateTemplate(key);
        }

        private GameObject CreateTemplate(string key)
        {
            var template = Track(new GameObject("Template_" + key, typeof(RectTransform)));
            template.transform.SetParent(_templates, false);

            var address = AddressOf(key);
            Loader.AddTemplate(address, template);

            _registrations.Add(new ScreenRegistration { Key = key, Address = address });
            _registry.SetRegistrations(_registrations);

            return template;
        }

        private Transform CreateRoot(Transform parent, string rootName)
        {
            var root = Track(new GameObject(rootName, typeof(RectTransform)));
            root.transform.SetParent(parent, false);

            return root.transform;
        }

        protected T Track<T>(T unityObject) where T : Object
        {
            _objects.Add(unityObject);

            return unityObject;
        }
    }
}
