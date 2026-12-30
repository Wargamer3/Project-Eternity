using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user looks like a thing while the spell lasts: outside a fight, the foes whose Perception DC its Deception check doesn't miss leave it alone. Its level counts
    // even when it is untrained. Added at the Spell Cast moment.
    public sealed class SpellDisguisesAsThingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Disguises As Thing";

        private int _StatusBonus = 4;

        public SpellDisguisesAsThingEffect()
            : base(Name, false)
        {
        }

        public SpellDisguisesAsThingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StatusBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StatusBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.DisguiseResult = ThingDisguise.RollCheck(LastingSpell.SpellUser, _StatusBonus);
            return "Looks like a thing";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDisguisesAsThingEffect NewEffect = new SpellDisguisesAsThingEffect(Params);
            NewEffect._StatusBonus = _StatusBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDisguisesAsThingEffect CopyEffect = (SpellDisguisesAsThingEffect)Copy;
            _StatusBonus = CopyEffect._StatusBonus;
        }

        #region Properties

        [Category("Disguise")]
        [Description("The status bonus to the check.")]
        [DefaultValue(4)]
        public int StatusBonus
        {
            get
            {
                return _StatusBonus;
            }

            set
            {
                _StatusBonus = value;
            }
        }

        #endregion
    }
}
