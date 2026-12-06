using System;
using EFT.UI;
using UnityEngine;

namespace SuperCraft.Plugin.UI
{
    /// <summary>The game's right-click style menu, holding only our own entries.</summary>
    internal sealed class PopupMenu : BaseEmptyContextInteractions
    {
        private readonly ItemUiContext _ui;
        private int _count;

        public PopupMenu(ItemUiContext ui) : base(ui)
        {
            _ui = ui;
        }

        /// <summary>The label is also the entry's key, so labels must differ.</summary>
        public void Add(string label, Action onClick)
        {
            _dynamicInteractions[label] = new DynamicContextInteraction("supercraft_" + _count++, label, () =>
            {
                try
                {
                    onClick();
                }
                catch (Exception e)
                {
                    SuperCraftPlugin.Log.LogError($"SuperCraft '{label}' failed: {e}");
                }
            });
        }

        /// <summary>Call no earlier than the frame after a click, or the same mouse release closes it.</summary>
        public void Show(Vector2 position) => _ui.ContextMenu.Show(position, this);
    }
}
