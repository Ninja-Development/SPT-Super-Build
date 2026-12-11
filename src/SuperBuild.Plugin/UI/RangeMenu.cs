using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT.UI;
using SuperBuild.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBuild.Plugin.UI
{
    /// <summary>
    /// Build Best's menu: Close, Mid and Long Range, each with a sub-menu (on hover) of Loud and Silenced.
    /// The game only gives sub-menus to entries from a fixed list (an enum), so this is a menu type of its own
    /// rather than added entries like Buy Ammo.
    /// </summary>
    internal sealed class RangeMenu : ContextInteractions<BuildRange>
    {
        private static readonly BuildRange[] Ranges = { BuildRange.Close, BuildRange.Mid, BuildRange.Long };

        private static readonly Dictionary<BuildRange, string> Names = new Dictionary<BuildRange, string>
        {
            [BuildRange.Close] = "Close Range",
            [BuildRange.Mid] = "Mid Range",
            [BuildRange.Long] = "Long Range"
        };

        private readonly ItemUiContext _ui;
        private readonly Action<BuildRange, MuzzleChoice> _onPick;

        public RangeMenu(ItemUiContext ui, Action<BuildRange, MuzzleChoice> onPick) : base(ui)
        {
            _ui = ui;
            _onPick = onPick;
        }

        public override IEnumerable<BuildRange> AllInteractions => Ranges;
        public override IEnumerable<BuildRange> SubInteractions => Ranges;
        public override Dictionary<BuildRange, string> CustomNames => Names;
        public override bool HasIcons => false;
        public override bool ExaminationRequired => false;

        public override bool IsActive(BuildRange button) => true;
        public override IResult IsInteractive(BuildRange button) => SuccessfulResult.New;

        /// <summary>No icon, and stops the game looking for one named after the entry.</summary>
        public override bool TryGetCustomIcon(BuildRange key, out Sprite icon)
        {
            icon = null!;
            return true;
        }

        /// <summary>Clicking the range itself, not a sub-menu entry: suppressor or not, whichever is better.</summary>
        public override void ExecuteInteractionInternal(BuildRange range) => Pick(range, MuzzleChoice.Any);

        public override void CreateSubInteractions(BuildRange range, ISubInteractionsWrapper wrapper) =>
            wrapper.SetSubInteractions(new MuzzleMenu(_ui, muzzle => Pick(range, muzzle)));

        private void Pick(BuildRange range, MuzzleChoice muzzle)
        {
            try
            {
                _ui.ContextMenu.Close();
                _onPick(range, muzzle);
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild Build Best ({range}, {muzzle}) failed: {e}");
            }
        }

        /// <summary>Call no earlier than the frame after a click, or the same mouse release closes it.</summary>
        public void Show(Vector2 position) => _ui.ContextMenu.Show(position, this);

        /// <summary>
        /// Moves the open menu so its bottom left corner sits on the top left corner of <paramref name="target"/>,
        /// then lets the game nudge it back on screen if it pokes out.
        /// </summary>
        public static void MoveAbove(ItemUiContext ui, RectTransform target)
        {
            var menu = (RectTransform)ui.ContextMenu.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(menu);
            var menuCorners = new Vector3[4];
            var targetCorners = new Vector3[4];
            menu.GetWorldCorners(menuCorners);     // 0 bottom left, 1 top left, 2 top right, 3 bottom right
            target.GetWorldCorners(targetCorners);
            menu.position += targetCorners[1] - menuCorners[0];
            ui.ContextMenu.CorrectPosition();
        }

        /// <summary>The sub-menu: Loud or Silenced.</summary>
        private sealed class MuzzleMenu : ContextInteractions<MuzzleChoice>
        {
            private static readonly MuzzleChoice[] Choices = { MuzzleChoice.Loud, MuzzleChoice.Silenced };

            private static readonly Dictionary<MuzzleChoice, string> ChoiceNames = new Dictionary<MuzzleChoice, string>
            {
                [MuzzleChoice.Loud] = "Loud",
                [MuzzleChoice.Silenced] = "Silenced"
            };

            private readonly Action<MuzzleChoice> _onPick;

            public MuzzleMenu(ItemUiContext ui, Action<MuzzleChoice> onPick) : base(ui)
            {
                _onPick = onPick;
            }

            public override IEnumerable<MuzzleChoice> AllInteractions => Choices;
            public override IEnumerable<MuzzleChoice> SubInteractions => Array.Empty<MuzzleChoice>();
            public override Dictionary<MuzzleChoice, string> CustomNames => ChoiceNames;
            public override bool HasIcons => false;
            public override bool ExaminationRequired => false;

            public override bool IsActive(MuzzleChoice button) => true;
            public override IResult IsInteractive(MuzzleChoice button) => SuccessfulResult.New;

            public override bool TryGetCustomIcon(MuzzleChoice key, out Sprite icon)
            {
                icon = null!;
                return true;
            }

            public override void ExecuteInteractionInternal(MuzzleChoice choice) => _onPick(choice);
        }
    }
}
