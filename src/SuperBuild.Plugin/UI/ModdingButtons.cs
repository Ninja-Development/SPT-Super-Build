using System;
using System.Collections;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBuild.Plugin.UI
{
    /// <summary>
    /// Adds Build Best and Save Build next to a modding screen's Back button. The buttons are copies of Back,
    /// so they match the game's style. Screens are reused between visits, so this sits on the screen as a
    /// component and creates the buttons only once.
    /// </summary>
    internal class ModdingButtons : MonoBehaviour
    {
        private const float Gap = 10f;
        private const float FallbackWidth = 200f;

        private Component _screen = null!;
        private FieldInfo? _itemField;

        public static void Attach(Component screen, DefaultUIButton? backButton, Item? item)
        {
            try
            {
                if (screen.GetComponent<ModdingButtons>() != null)
                {
                    return;
                }
                if (backButton == null)
                {
                    SuperBuildPlugin.Log.LogWarning($"{screen.GetType().Name} has no Back button to copy; buttons not added.");
                    return;
                }
                var buttons = screen.gameObject.AddComponent<ModdingButtons>();
                buttons._screen = screen;
                // ItemObserveScreen.Item is protected; read it on each click so it is the weapon shown right now.
                buttons._itemField = AccessTools.Field(screen.GetType(), "Item");
                buttons.Create(backButton);
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild could not add buttons to {screen.GetType().Name}: {e}");
            }
        }

        private Item? CurrentItem => _itemField?.GetValue(_screen) as Item;

        private void Create(DefaultUIButton back)
        {
            var parent = back.transform.parent;
            bool laidOut = parent.GetComponent<LayoutGroup>() != null;
            var backRect = (RectTransform)back.transform;
            SuperBuildPlugin.Log.LogInfo(
                $"Adding buttons to {_screen.GetType().Name}: Back is under '{parent.name}' " +
                $"(layout group: {laidOut}, position {backRect.anchoredPosition}, size {backRect.rect.size}).");

            DefaultUIButton? buildBest = null;
            buildBest = Make(back, "Build Best", 1, laidOut, () => StartCoroutine(NextFrame(() =>
                Actions.ChooseRange(_screen, CurrentItem, buildBest != null ? (RectTransform)buildBest.transform : null))));
            DefaultUIButton? save = null;
            save = Make(back, "Save Build", 2, laidOut, () => StartCoroutine(NextFrame(() =>
                Actions.SaveBuild(CurrentItem, save != null ? (RectTransform)save.transform : null))));
        }

        /// <summary>
        /// The pop-up menu closes on any mouse release. Opened in the same frame as the click, it would close
        /// straight away, so wait one frame.
        /// </summary>
        private static IEnumerator NextFrame(Action action)
        {
            yield return null;
            try
            {
                action();
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild: {e}");
            }
        }

        private static DefaultUIButton Make(DefaultUIButton back, string text, int index, bool laidOut, Action onClick)
        {
            var button = Instantiate(back, back.transform.parent);
            button.name = "SuperBuild " + text;
            button.transform.SetSiblingIndex(back.transform.GetSiblingIndex() + index);

            // Without a layout group the copy would sit exactly on top of Back, so move it along, away from the
            // screen edge Back is anchored to (on the modding screen that is the bottom right).
            if (!laidOut)
            {
                var backRect = (RectTransform)back.transform;
                float width = backRect.rect.width > 1f ? backRect.rect.width : FallbackWidth;
                float anchorX = (backRect.anchorMin.x + backRect.anchorMax.x) / 2f;
                float direction = anchorX > 0.5f ? -1f : 1f;
                ((RectTransform)button.transform).anchoredPosition =
                    backRect.anchoredPosition + new Vector2(direction * (width + Gap) * index, 0f);
            }

            button.SetRawText(text, back.HeaderSize);
            button.SetIcon(null);
            button.Interactable = true;
            // OnClick is created fresh on each copy, so Back's "close screen" listener is not carried over.
            button.OnClick.AddListener(() =>
            {
                try
                {
                    onClick();
                }
                catch (Exception e)
                {
                    SuperBuildPlugin.Log.LogError($"SuperBuild '{text}' failed: {e}");
                }
            });
            button.gameObject.SetActive(true);
            return button;
        }
    }
}
