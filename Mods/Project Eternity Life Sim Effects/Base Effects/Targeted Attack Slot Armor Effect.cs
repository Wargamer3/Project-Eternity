using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character throws raw magic in the way of an attack that would hit: it spends its lowest spell slot whose rank, added to its Armor Class, makes the
    // attack worse. Added at the Targeted Attack Would Hit moment.
    public sealed class TargetedAttackSlotArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Slot Armor";

        private bool _LastsUntilNextTurn = false;

        public TargetedAttackSlotArmorEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackSlotArmorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LastsUntilNextTurn = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LastsUntilNextTurn);
        }

        public override bool CanActivate()
        {
            return GetSlotRank() > 0 && (!_LastsUntilNextTurn || Params.BattleContext.Self.Combat.Focus.Points > 0);
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            int SlotRank = GetSlotRank();
            Combat.SpendSlotOfRank(SlotRank);
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.CircumstanceArmor = Math.Max(UsedReaction.CircumstanceArmor, SlotRank);
            UsedReaction.ListActiveSkill.AddRange(ListFollowingSkill);
            if (_LastsUntilNextTurn)
            {
                Combat.Focus.ChangePoints(-1);
                Combat.CircumstanceArmor = Math.Max(Combat.CircumstanceArmor, SlotRank);
            }

            return "+" + SlotRank + " circumstance Armor Class";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        // The lowest rank of a slot left that is enough. 0 for none.
        private int GetSlotRank()
        {
            int ArmorThatHelps = Params.TargetedAttackContext.ArmorThatHelps;
            if (ArmorThatHelps <= 0)
            {
                return 0;
            }

            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            for (int R = ArmorThatHelps; R < Combat.Slots.Length; R++)
            {
                if (Combat.HasSlotOfRank(R))
                {
                    return R;
                }
            }

            return 0;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackSlotArmorEffect NewEffect = new TargetedAttackSlotArmorEffect(Params);
            NewEffect._LastsUntilNextTurn = _LastsUntilNextTurn;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackSlotArmorEffect CopyEffect = (TargetedAttackSlotArmorEffect)Copy;
            _LastsUntilNextTurn = CopyEffect._LastsUntilNextTurn;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The higher Armor Class lasts until the start of its next turn, for a Focus Point besides.")]
        [DefaultValue(false)]
        public bool LastsUntilNextTurn
        {
            get
            {
                return _LastsUntilNextTurn;
            }

            set
            {
                _LastsUntilNextTurn = value;
            }
        }

        #endregion
    }
}
