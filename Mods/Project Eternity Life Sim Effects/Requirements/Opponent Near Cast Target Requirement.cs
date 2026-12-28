using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands within a distance of the creature the spell was cast at, as one a gem that breaks can reach.
    public sealed class OpponentNearCastTargetRequirement : LifeSimRequirement
    {
        private int _Feet = 10;

        public OpponentNearCastTargetRequirement()
            : this(null)
        {
        }

        public OpponentNearCastTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Near Cast Target", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            List<PlayerCharacter> ListCastTarget = Params.SpellCastContext.LastingSpell.ListCastTarget;
            return ListCastTarget.Count > 0 && OverworldEncounter.IsWithinRange(ListCastTarget[0], Params.BattleContext.Opponent, _Feet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentNearCastTargetRequirement NewRequirement = new OpponentNearCastTargetRequirement(Params);
            NewRequirement._Feet = _Feet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentNearCastTargetRequirement CopyRequirement = (OpponentNearCastTargetRequirement)Copy;
            _Feet = CopyRequirement._Feet;
        }

        #region Properties

        [Category("Effects")]
        [Description("The distance, in feet.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
