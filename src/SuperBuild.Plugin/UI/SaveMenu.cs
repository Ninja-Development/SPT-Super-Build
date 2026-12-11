using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT.UI;
using SuperBuild.Core;
using UnityEngine;

namespace SuperBuild.Plugin.UI
{
    /// <summary>
    /// Save Build's menu: which range to save the weapon's parts for. A range that already has a saved build is
    /// marked, and has a sub-menu (on hover) to forget it.
    /// </summary>
    internal sealed class SaveMenu : ContextInteractions<BuildRange>
    {
        private static readonly BuildRange[] Ranges = { BuildRange.Close, BuildRange.Mid, BuildRange.Long };

        private readonly ItemUiContext _ui;
        private readonly HashSet<BuildRange> _saved;
        private readonly Action<BuildRange> _onSave;
        private readonly Action<BuildRange> _onForget;

        public SaveMenu(ItemUiContext ui, IEnumerable<BuildRange> saved, Action<BuildRange> onSave,
            Action<BuildRange> onForget) : base(ui)
        {
            _ui = ui;
            _saved = new HashSet<BuildRange>(saved);
            _onSave = onSave;
            _onForget = onForget;
        }

        public override IEnumerable<BuildRange> AllInteractions => Ranges;
        public override IEnumerable<BuildRange> SubInteractions => Ranges.Where(_saved.Contains);
        public override Dictionary<BuildRange, string> CustomNames =>
            Ranges.ToDictionary(r => r, r => _saved.Contains(r) ? $"{r} Range (saved)" : $"{r} Range");
        public override bool HasIcons => false;
        public override bool ExaminationRequired => false;

        public override bool IsActive(BuildRange button) => true;
        public override IResult IsInteractive(BuildRange button) => SuccessfulResult.New;

        public override bool TryGetCustomIcon(BuildRange key, out Sprite icon)
        {
            icon = null!;
            return true;
        }

        /// <summary>Clicking a range saves, replacing what was saved for it before.</summary>
        public override void ExecuteInteractionInternal(BuildRange range) => Pick(() => _onSave(range));

        public override void CreateSubInteractions(BuildRange range, ISubInteractionsWrapper wrapper) =>
            wrapper.SetSubInteractions(new ForgetMenu(_ui, () => Pick(() => _onForget(range))));

        private void Pick(Action action)
        {
            try
            {
                _ui.ContextMenu.Close();
                action();
            }
            catch (Exception e)
            {
                SuperBuildPlugin.Log.LogError($"SuperBuild Save Build failed: {e}");
                Actions.Warn("Save Build failed. See BepInEx\\LogOutput.log for details.");
            }
        }

        /// <summary>Call no earlier than the frame after a click, or the same mouse release closes it.</summary>
        public void Show(Vector2 position) => _ui.ContextMenu.Show(position, this);

        private enum SavedAction
        {
            Forget
        }

        /// <summary>The sub-menu of a range with a saved build.</summary>
        private sealed class ForgetMenu : ContextInteractions<SavedAction>
        {
            private static readonly SavedAction[] Choices = { SavedAction.Forget };

            private static readonly Dictionary<SavedAction, string> ChoiceNames = new Dictionary<SavedAction, string>
            {
                [SavedAction.Forget] = "Forget Saved Build"
            };

            private readonly Action _onForget;

            public ForgetMenu(ItemUiContext ui, Action onForget) : base(ui)
            {
                _onForget = onForget;
            }

            public override IEnumerable<SavedAction> AllInteractions => Choices;
            public override IEnumerable<SavedAction> SubInteractions => Array.Empty<SavedAction>();
            public override Dictionary<SavedAction, string> CustomNames => ChoiceNames;
            public override bool HasIcons => false;
            public override bool ExaminationRequired => false;

            public override bool IsActive(SavedAction button) => true;
            public override IResult IsInteractive(SavedAction button) => SuccessfulResult.New;

            public override bool TryGetCustomIcon(SavedAction key, out Sprite icon)
            {
                icon = null!;
                return true;
            }

            public override void ExecuteInteractionInternal(SavedAction choice) => _onForget();
        }
    }
}
