using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TransformIntoHighestMHPCreatureEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Transform Into Highest MHP Creature";
        private const int LowEffectiveness = 4;
        private const int HighEffectiveness = 7;
        private const int LowMinimumMaxHP = 30;
        private const int MediumMinimumMaxHP = 40;
        private const int HighMinimumMaxHP = 50;

        private Targets _Target;
        private bool _IsTemporary;

        public TransformIntoHighestMHPCreatureEffect()
            : base(Name, false)
        {
        }

        public TransformIntoHighestMHPCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _IsTemporary = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write(_IsTemporary);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (ExpectedCreatureState == null || _IsTemporary)
            {
                return false;
            }

            List<CreatureCard> ListHighestMaxHPCreature = GetHighestMaxHPCreatures(Params.Map.ListSummonedCreature);
            if (ListHighestMaxHPCreature.Count == 0)
            {
                return false;
            }

            long TotalHP = 0;
            long TotalST = 0;
            foreach (CreatureCard HighestMaxHPCreature in ListHighestMaxHPCreature)
            {
                TotalHP += HighestMaxHPCreature.CurrentHP;
                TotalST += HighestMaxHPCreature.CurrentST;
            }

            int HighestMaxHP = ListHighestMaxHPCreature[0].MaxHP;
            ExpectedCreatureState.HP = Convert.ToInt32(TotalHP / ListHighestMaxHPCreature.Count);
            ExpectedCreatureState.MaxHP = HighestMaxHP;
            ExpectedCreatureState.ST = Convert.ToInt32(TotalST / ListHighestMaxHPCreature.Count);
            if (Preview.SpellContext != null && HighestMaxHP < GetMinimumMaxHPAI(Preview.SpellUserPreferences.SpellEffectiveness))
            {
                Preview.TargetExcludedByAI = true;
            }

            return true;
        }

        private static int GetMinimumMaxHPAI(int SpellEffectiveness)
        {
            if (SpellEffectiveness < LowEffectiveness)
            {
                return LowMinimumMaxHP;
            }

            if (SpellEffectiveness < HighEffectiveness)
            {
                return MediumMinimumMaxHP;
            }

            return HighMinimumMaxHP;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Target = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                Target = LocalContext.OpponentCreature;
            }

            List<CreatureCard> ListHighestMaxHPCreature = GetHighestMaxHPCreatures(LocalContext.ListSummonedCreature);
            if (ListHighestMaxHPCreature.Count == 0)
            {
                return null;
            }

            CreatureCard Template = ListHighestMaxHPCreature[RandomHelper.Next(ListHighestMaxHPCreature.Count)];
            bool RememberEffects = Params.RememberEffects;
            Params.RememberEffects = false;
            if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                CreatureCard OriginalCreature = Target.Creature;
                TerrainSorcererStreet ReplacedTerritory = Params.Map.GetTerrain(OriginalCreature.GamePiece.Position);
                if (ReplacedTerritory == null || ReplacedTerritory.DefendingCreature != OriginalCreature)
                {
                    Params.RememberEffects = RememberEffects;
                    return null;
                }

                CreatureCard ReplacementCreature = Template.CopyForHand(Params);
                TransformCreatureEffect.TransformSummonedCreature(Params.Map, ReplacedTerritory, ReplacementCreature);
                Target.Creature = ReplacementCreature;
                if (LocalContext.SelfCreature != null && LocalContext.SelfCreature.Creature == OriginalCreature)
                {
                    LocalContext.SelfCreature.Creature = ReplacementCreature;
                }

                if (LocalContext.OpponentCreature != null && LocalContext.OpponentCreature.Creature == OriginalCreature)
                {
                    LocalContext.OpponentCreature.Creature = ReplacementCreature;
                }
            }
            else if (_Target == Targets.Self)
            {
                Params.ReplaceSelfCreature(Template, _IsTemporary);
            }
            else
            {
                Params.ReplaceOtherCreature(Template, _IsTemporary);
            }

            Params.RememberEffects = RememberEffects;
            return "Transformed into " + Template.Name;
        }

        private static List<CreatureCard> GetHighestMaxHPCreatures(List<TerrainSorcererStreet> ListSummonedCreature)
        {
            int HighestMaxHP = int.MinValue;
            List<CreatureCard> ListHighestMaxHPCreature = new List<CreatureCard>();
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                CreatureCard SummonedCreature = Territory.DefendingCreature;
                if (SummonedCreature == null)
                {
                    continue;
                }

                if (SummonedCreature.MaxHP > HighestMaxHP)
                {
                    HighestMaxHP = SummonedCreature.MaxHP;
                    ListHighestMaxHPCreature.Clear();
                }

                if (SummonedCreature.MaxHP == HighestMaxHP)
                {
                    ListHighestMaxHPCreature.Add(SummonedCreature);
                }
            }

            return ListHighestMaxHPCreature;
        }

        protected override BaseEffect DoCopy()
        {
            TransformIntoHighestMHPCreatureEffect NewEffect = new TransformIntoHighestMHPCreatureEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._IsTemporary = _IsTemporary;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransformIntoHighestMHPCreatureEffect NewEffect = (TransformIntoHighestMHPCreatureEffect)Copy;

            _Target = NewEffect._Target;
            _IsTemporary = NewEffect._IsTemporary;
        }

        #region Properties

        [Category("Transformation")]
        [Description("The creature that transforms into the creature with the highest max HP in play.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Transformation")]
        [Description("Transform back after battle.")]
        [DefaultValue(false)]
        public bool IsTemporary
        {
            get
            {
                return _IsTemporary;
            }
            set
            {
                _IsTemporary = value;
            }
        }

        #endregion
    }
}
