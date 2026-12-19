using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Multiplies the volume and pitch of its children by values drawn each update, usually from parameters the game sets on the sound,
    /// as Unreal Engine 3's SoundNodeModulatorContinuous does.
    /// </summary>
    public class SoundCueContinuousModulatorNode : SoundCueNode
    {
        public readonly SoundCueValue Volume;
        public readonly SoundCueValue Pitch;

        public SoundCueContinuousModulatorNode(BinaryReader BR)
        {
            Volume = new SoundCueValue(BR);
            Pitch = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueContinuousModulatorPlayback(ActiveSound, this);
        }

    }
}
