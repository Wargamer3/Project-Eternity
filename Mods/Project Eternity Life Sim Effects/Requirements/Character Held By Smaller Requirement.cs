using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Everything that holds the character is smaller than what can hold it: it grew too big for their grasp.
    public sealed class CharacterHeldBySmallerRequirement : LifeSimRequirement
    {
        private int _LargestDifference = 1;

        public CharacterHeldBySmallerRequirement()
            : this(null)
        {
        }

        public CharacterHeldBySmallerRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Held By Smaller", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LargestDifference = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_LargestDifference);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter HeldCreature = Params.BattleContext.Self;
            bool IsHeld = false;
            foreach (PlayerCharacter Holder in Params.BattleContext.Fight.Bodies)
            {
                if (HeldCreature.Combat.IsHeldBy(Holder))
                {
                    IsHeld = true;
                    if (Convert.ToInt32(HeldCreature.CreatureSize.GetSize()) - Convert.ToInt32(Holder.CreatureSize.GetSize()) <= _LargestDifference)
                    {
                        return false;
                    }
                }
            }

            return IsHeld;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHeldBySmallerRequirement NewRequirement = new CharacterHeldBySmallerRequirement(Params);
            NewRequirement._LargestDifference = _LargestDifference;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHeldBySmallerRequirement CopyRequirement = (CharacterHeldBySmallerRequirement)Copy;
            _LargestDifference = CopyRequirement._LargestDifference;
        }

        #region Properties

        [Category("Size")]
        [Description("How many sizes smaller a creature can be and still hold the character.")]
        [DefaultValue(1)]
        public int LargestDifference
        {
            get
            {
                return _LargestDifference;
            }

            set
            {
                _LargestDifference = value;
            }
        }

        #endregion
    }
}
