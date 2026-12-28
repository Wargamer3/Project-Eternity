using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The images of the spell appear once it is cast.
    public sealed class SpellImageFollowUp : SpellFollowUp
    {
        // How far behind the target an image that draws its eyes stands.
        private const float BehindTargetFeet = 20f;
        private const int AIStrikeCount = 2;

        private readonly SpellImageRules Rules;

        public SpellImageFollowUp(SpellImageRules Rules)
        {
            this.Rules = Rules;
        }

        // What the image would deal in two turns, for one that strikes. The others draw a blow each, which its user is spared. Nothing more for one who has images already.
        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            // The other creatures near the image add nothing: it only strikes one, or draws one blow.
            if (Rules.SharesLife || Creature != SpellCastContext.Target || SpellImages.GetImagesOf(SpellUser).Count > 0)
            {
                return 0;
            }

            if (Rules.CanStrike())
            {
                return Rules.GetAverageStrikeDamage(SpellCastContext.CastRank, SpellCastContext.LastingSpell.CastSpell) * AIStrikeCount;
            }

            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Creature);
            if (StrikeWeapon == null)
            {
                return 0;
            }

            return WeaponStrikeEstimate.GetAverageHitDamage(Creature, StrikeWeapon, 0) * Math.Max(1, SpellCastContext.AreaCount) / 2;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell CallingSpell = SpellCastContext.LastingSpell;
            OverworldEncounter Encounter = CallingSpell.SpellUser.Combat.CombatEncounter;
            CallingSpell.ImageShatterDifficulty = Rules.ShatterDifficulty;
            // One that resisted sees nothing, so there is nothing to show.
            bool HasWitness = !Rules.SeenOnlyByAffected || CallingSpell.ListAffected.Count > 0;
            if (HasWitness)
            {
                foreach (Vector3 ImagePoint in GetPoints(CallingSpell, SpellCastContext))
                {
                    PlayerCharacter Image = Encounter.BringImage(CallingSpell, Rules.CreateEntry(CallingSpell), ImagePoint, Rules.CanStrike());
                    if (Rules.LikenessPath.Length == 0)
                    {
                        SpellImages.ShowEquipment(Image, CallingSpell.SpellUser);
                    }

                    if (Rules.SharesLife)
                    {
                        Image.ShareVitality(CallingSpell.SpellUser);
                    }

                    if (Rules.BodyCount > 1)
                    {
                        Image.Animation.Troop = new BodyTroop(Rules.BodyCount, Rules.BodySize, CharacterSize.GetSpaceRadiusUnits(Rules.Size));
                        Image.Animation.RefreshBodySize();
                    }
                }

                if (Rules.SeenOnlyByAffected)
                {
                    HideFromOthers(Fight, CallingSpell);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // In the frame of the spell user's chunk.
        private List<Vector3> GetPoints(ActiveSpell CallingSpell, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter SpellUser = CallingSpell.SpellUser;
            List<Vector3> ListPoint = new List<Vector3>();
            if (Rules.Place == SpellImageRules.Places.BesideSpellUser)
            {
                ListPoint.Add(SpellUser.Position);
                return ListPoint;
            }

            if (Rules.Place == SpellImageRules.Places.BehindTarget)
            {
                Vector3 TargetPosition = CombatFrame.PositionSeenBy(SpellUser, SpellCastContext.Target);
                Vector3 Away = TargetPosition - SpellUser.Position;
                Away.Z = 0f;
                ListPoint.Add(TargetPosition + Vector3.Normalize(Away) * PracticeMath.ToUnits(BehindTargetFeet));
                return ListPoint;
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(SpellCastContext.Target);
            foreach (SpellDamageArea PlacedArea in CallingSpell.SourceCastableSpell.GetCastArea(ListTarget, SpellCastContext).GetPieces())
            {
                ListPoint.Add(ChunkOrigin.Rebase(PlacedArea.Origin, PlacedArea.Frame, CombatFrame.FrameOf(SpellUser)));
            }

            return ListPoint;
        }

        // The others see nothing there from the start.
        private static void HideFromOthers(Skirmish Fight, ActiveSpell CallingSpell)
        {
            if (CallingSpell.Disbelief == null)
            {
                return;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != CallingSpell.SpellUser && !CallingSpell.ListAffected.Contains(Combatant))
                {
                    CallingSpell.Disbelief.NoteDisbeliever(Combatant);
                }
            }
        }
    }
}
