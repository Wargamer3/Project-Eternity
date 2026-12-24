using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The raised shield of the character prevents up to its Hardness of the damage a creature would take. Runs at the Would Take Damage moment.
    public sealed class ShieldBlockEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shield Block";

        private int _AlliesWithinFeet = 0;

        public ShieldBlockEffect()
            : base(Name, false)
        {
        }

        public ShieldBlockEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AlliesWithinFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AlliesWithinFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Blocker = BattleContext.Self;
            DamageReactions Reactions = Params.DamageContext.Reactions;
            Reactions.AddShieldCover(Blocker, BattleContext.ThreatenedCreature);
            if (_AlliesWithinFeet > 0)
            {
                foreach (PlayerCharacter ThreatenedCreature in Params.SpellCastContext.Trigger.ListThreatenedCreature)
                {
                    if (ThreatenedCreature == Blocker || IsAllyBeside(Blocker, ThreatenedCreature))
                    {
                        Reactions.AddShieldCover(Blocker, ThreatenedCreature);
                    }
                }
            }

            return "Shield Block";
        }

        private bool IsAllyBeside(PlayerCharacter Blocker, PlayerCharacter ThreatenedCreature)
        {
            return Params.BattleContext.Fight.Relations.IsAllied(Blocker, ThreatenedCreature)
                && CombatFrame.Distance(Blocker, ThreatenedCreature) <= OverworldEncounter.GetReachUnits(Blocker, ThreatenedCreature, _AlliesWithinFeet);
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            ShieldBlockEffect NewEffect = new ShieldBlockEffect(Params);
            NewEffect._AlliesWithinFeet = _AlliesWithinFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShieldBlockEffect CopyEffect = (ShieldBlockEffect)Copy;
            _AlliesWithinFeet = CopyEffect._AlliesWithinFeet;
        }

        #region Properties

        [Category("Shield")]
        [Description("How close to the character its allies must stand for the shield to cover them from the same effect too, along with the character. 0 to cover only the creature that would take the damage.")]
        [DefaultValue(0)]
        public int AlliesWithinFeet
        {
            get
            {
                return _AlliesWithinFeet;
            }
            set
            {
                _AlliesWithinFeet = value;
            }
        }

        #endregion
    }
}
