using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The SynthSphere a weapon leaves when its status is broken (CWeaponLevelUp::SetStatusBreak): 60% of the weapon's values and of those of
    /// what was set in it, with its abilities. It remembers the weapon and its level, which the menus show on it.
    /// </summary>
    public class SynthesisSphere : Attachment
    {
        public const string SpherePath = "Synth Sphere";

        /// <summary>
        /// The share of each value the sphere keeps, cut to a whole number.
        /// </summary>
        private const float KeptShare = 0.6f;

        public readonly Weapon SourceWeapon;
        public readonly int SourceLevel;
        public readonly Weapon.WeaponAbilities Abilities;

        /// <summary>
        /// SphereDefinition is the empty sphere of the game's attachments (SpherePath). The weapon's own share and its attachments' are cut
        /// apart, then their sum stops at the weapon's maximum attack and magic, and at 99 for the rest.
        /// </summary>
        public SynthesisSphere(Attachment SphereDefinition, OwnedWeapon BrokenDownWeapon)
            : base(SphereDefinition)
        {
            SourceWeapon = BrokenDownWeapon.Definition;
            SourceLevel = BrokenDownWeapon.Level;
            Abilities = BrokenDownWeapon.GetTotalAbilities();
            Category = AttachmentCategories.SynthesisSphere;

            int AddedAttack = 0;
            int AddedEndurance = 0;
            int AddedSpeed = 0;
            int AddedMagic = 0;
            int[] ArrayAddedAttribute = new int[WeaponAttributes.AttributeCount];
            foreach (Attachment ActiveAttachment in BrokenDownWeapon.ListAttachment)
            {
                AddedAttack += ActiveAttachment.Attack;
                AddedEndurance += ActiveAttachment.Endurance;
                AddedSpeed += ActiveAttachment.Speed;
                AddedMagic += ActiveAttachment.Magic;
                for (int A = 0; A < WeaponAttributes.AttributeCount; ++A)
                {
                    ArrayAddedAttribute[A] += ActiveAttachment.Attributes.GetValue(A);
                }
            }

            Attack = GetKeptValue(BrokenDownWeapon.Attack, AddedAttack, SourceWeapon.AttackMaximum);
            Endurance = GetKeptValue(BrokenDownWeapon.Endurance, AddedEndurance, OwnedWeapon.MaximumStat);
            Speed = GetKeptValue(BrokenDownWeapon.Speed, AddedSpeed, OwnedWeapon.MaximumStat);
            Magic = GetKeptValue(BrokenDownWeapon.Magic, AddedMagic, SourceWeapon.MagicMaximum);
            for (int A = 0; A < WeaponAttributes.AttributeCount; ++A)
            {
                Attributes.SetValue(A, GetKeptValue(BrokenDownWeapon.Attributes.GetValue(A), ArrayAddedAttribute[A], OwnedWeapon.MaximumStat));
            }

            Describe();
        }

        /// <summary>
        /// A sphere as SaveSphere wrote it. Its weapon is read again from its file.
        /// </summary>
        public SynthesisSphere(Attachment SphereDefinition, BinaryReader BR)
            : base(SphereDefinition)
        {
            Category = AttachmentCategories.SynthesisSphere;
            SourceWeapon = new Weapon(BR.ReadString());
            SourceLevel = BR.ReadInt32();
            Abilities = (Weapon.WeaponAbilities)BR.ReadInt32();
            Attack = BR.ReadInt32();
            Endurance = BR.ReadInt32();
            Speed = BR.ReadInt32();
            Magic = BR.ReadInt32();
            Attributes.CopyFrom(new WeaponAttributes(BR));
            Describe();
        }

        public void SaveSphere(BinaryWriter BW)
        {
            BW.Write(SourceWeapon.RelativePath);
            BW.Write(SourceLevel);
            BW.Write((int)Abilities);
            BW.Write(Attack);
            BW.Write(Endurance);
            BW.Write(Speed);
            BW.Write(Magic);
            Attributes.Save(BW);
        }

        private static int GetKeptValue(int OwnValue, int AddedValue, int Maximum)
        {
            int KeptValue = (int)EmotionEngineFloat.Multiply(KeptShare, OwnValue) + (int)EmotionEngineFloat.Multiply(KeptShare, AddedValue);
            return Math.Min(KeptValue, Maximum);
        }

        /// <summary>
        /// allmenu's message of a sphere: the attachment with the capability of its weapon and level.
        /// </summary>
        private void Describe()
        {
            string SourceName = SourceWeapon.Name;
            if (SourceLevel > 0)
            {
                SourceName += " +" + SourceLevel;
            }

            Description = "Attachment with capability of " + SourceName + ".";
        }
    }
}
