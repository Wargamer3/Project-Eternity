using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The other creature is under the effect of a spell, or wields or wears an item with one of the traits, such as magic or a rune.
    public sealed class OpponentBearsMagicRequirement : LifeSimRequirement
    {
        private string _ItemTraitPaths = "Pathfinder 2e/Traits/Magical [2674121a92]";

        public OpponentBearsMagicRequirement()
            : this(null)
        {
        }

        public OpponentBearsMagicRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Bears Magic", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ItemTraitPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ItemTraitPaths);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            foreach (ActiveSpell AffectingSpell in Opponent.ActiveSpells.GetAffectingSpells())
            {
                if (!AffectingSpell.CastSpell.IsAction())
                {
                    return true;
                }
            }

            foreach (string ItemTraitPath in _ItemTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (Weapon HeldWeapon in Opponent.Combat.GetHeldWeapons())
                {
                    if (HeldWeapon.HasTraitAsset(ItemTraitPath))
                    {
                        return true;
                    }
                }

                if (Opponent.Inventory.WearsItemWithTrait(ItemTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBearsMagicRequirement NewRequirement = new OpponentBearsMagicRequirement(Params);
            NewRequirement._ItemTraitPaths = _ItemTraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentBearsMagicRequirement CopyRequirement = (OpponentBearsMagicRequirement)Copy;
            _ItemTraitPaths = CopyRequirement._ItemTraitPaths;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Paths under Life Sim/Traits, separated by |. An item it wields or wears counts when it has one of them.")]
        [DefaultValue("Pathfinder 2e/Traits/Magical [2674121a92]")]
        public string ItemTraitPaths
        {
            get
            {
                return _ItemTraitPaths;
            }
            set
            {
                _ItemTraitPaths = value;
            }
        }

        #endregion
    }
}
