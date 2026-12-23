using UnityEditor;
using UnityEditor.EventSystems;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AngryKoala.UI
{
    internal static class UIElementContextMenu
    {
        private const string _buttonPrefabGuid = "f12d0335ccf583b4cac24255c5b3265a";
        private const string _sliderPrefabGuid = "6cadfb56bb3b37b4dafbf3dd50c7f4e2";
        private const string _buttonName = "Button";
        private const string _sliderName = "Slider";
        private const string _uiLayerName = "UI";

        [MenuItem("GameObject/Angry Koala/UI/Button", false, 10)]
        private static void CreateButton(MenuCommand menuCommand)
        {
            CreateButton(menuCommand.context as GameObject);
        }

        [MenuItem("GameObject/Angry Koala/UI/Slider", false, 11)]
        private static void CreateSlider(MenuCommand menuCommand)
        {
            CreateSlider(menuCommand.context as GameObject);
        }

        internal static GameObject CreateButton(GameObject parent)
        {
            return CreateElement(_buttonPrefabGuid, _buttonName, parent);
        }

        internal static GameObject CreateSlider(GameObject parent)
        {
            return CreateElement(_sliderPrefabGuid, _sliderName, parent);
        }

        private static GameObject CreateElement(string prefabGuid, string elementName, GameObject parent)
        {
            var undoName = $"Create {elementName}";

            var prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
            var prefab = string.IsNullOrEmpty(prefabPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"{elementName} prefab with GUID {prefabGuid} was not found.");
                return null;
            }

            if (parent == null)
            {
                parent = GetOrCreateCanvasGameObject();

                var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
                if (prefabStage != null && !prefabStage.IsPartOfPrefabContents(parent))
                {
                    parent = prefabStage.prefabContentsRoot;
                }
            }

            if (parent.GetComponentsInParent<Canvas>(true).Length == 0)
            {
                var canvasGameObject = CreateCanvas();
                Undo.SetTransformParent(canvasGameObject.transform, parent.transform, "Create Canvas");
                parent = canvasGameObject;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.scene);
            instance.name = elementName;
            Undo.RegisterCreatedObjectUndo(instance, undoName);

            Undo.SetTransformParent(instance.transform, parent.transform, undoName);
            GameObjectUtility.EnsureUniqueNameForSibling(instance);

            if (instance.transform is RectTransform rectTransform)
            {
                rectTransform.anchoredPosition = Vector2.zero;
                var localPosition = rectTransform.localPosition;
                localPosition.z = 0f;
                rectTransform.localPosition = localPosition;
            }

            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            SetLayerRecursively(instance, parent.layer);

            // Makes the placement above part of the same undo step as the creation.
            Undo.RegisterFullObjectHierarchyUndo(parent, undoName);
            Undo.SetCurrentGroupName(undoName);
            Selection.activeGameObject = instance;

            return instance;
        }

        private static GameObject GetOrCreateCanvasGameObject()
        {
            var selectedGameObject = Selection.activeGameObject;

            var selectedCanvas = selectedGameObject != null ? selectedGameObject.GetComponentInParent<Canvas>() : null;
            if (IsValidCanvas(selectedCanvas))
            {
                return selectedCanvas.gameObject;
            }

            var canvases = StageUtility.GetCurrentStageHandle().FindComponentsOfType<Canvas>();
            for (int i = 0; i < canvases.Length; i++)
            {
                if (IsValidCanvas(canvases[i]))
                {
                    return canvases[i].gameObject;
                }
            }

            return CreateCanvas();
        }

        private static bool IsValidCanvas(Canvas canvas)
        {
            if (canvas == null || !canvas.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (EditorUtility.IsPersistent(canvas) || (canvas.hideFlags & HideFlags.HideInHierarchy) != 0)
            {
                return false;
            }

            return StageUtility.GetStageHandle(canvas.gameObject) == StageUtility.GetCurrentStageHandle();
        }

        private static GameObject CreateCanvas()
        {
            var canvasGameObject = ObjectFactory.CreateGameObject("Canvas", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGameObject.layer = LayerMask.NameToLayer(_uiLayerName);
            canvasGameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            StageUtility.PlaceGameObjectInCurrentStage(canvasGameObject);

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                Undo.SetTransformParent(canvasGameObject.transform, prefabStage.prefabContentsRoot.transform,
                    "Create Canvas");
            }
            else
            {
                CreateEventSystemIfMissing();
            }

            return canvasGameObject;
        }

        private static void CreateEventSystemIfMissing()
        {
            if (StageUtility.GetCurrentStageHandle().FindComponentOfType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemGameObject = ObjectFactory.CreateGameObject("EventSystem");
            StageUtility.PlaceGameObjectInCurrentStage(eventSystemGameObject);
            ObjectFactory.AddComponent<EventSystem>(eventSystemGameObject);
            InputModuleComponentFactory.AddInputModule(eventSystemGameObject);

            Undo.RegisterCreatedObjectUndo(eventSystemGameObject, "Create EventSystem");
        }

        private static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            gameObject.layer = layer;

            var transform = gameObject.transform;
            for (int i = 0; i < transform.childCount; i++)
            {
                SetLayerRecursively(transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
