using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action of a companion costs a Focus Point of its master, as a spell both of them share. Runs at the Spell Cast moment.
    public sealed class SpellSpendsMasterFocusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spends Master Focus";

        public SpellSpendsMasterFocusEffect()
            : base(Name, false)
        {
        }

        public SpellSpendsMasterFocusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.ListFollowUp.Add(new SpellMasterFocusFollowUp());
            return "Costs a Focus Point";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSpendsMasterFocusEffect NewEffect = new SpellSpendsMasterFocusEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
