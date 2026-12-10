using Ami.BroAudio;
using Ami.Extension;
using UnityEngine;

namespace PFE.Core.Audio
{
    public class SFXManager
    {
        public void PlaySfx(SoundID clip)
        {
            BroAudio.Play(clip);
        }
        
        public void PlaySfxOnOwner(SoundID clip, Transform owner)
        {
            BroAudio.Play(clip, owner);
        }
        
        public void PlaySfxOnPosition(SoundID clip, Vector3 position)
        {
            BroAudio.Play(clip, position);
        }
    }
}