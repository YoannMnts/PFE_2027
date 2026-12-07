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
        
        public void PlaySfxOnOwner(SoundID clip, Transform owner, float fadeIn)
        {
            BroAudio.Play(clip, owner, fadeIn);
        }
        
        public void PlaySfxOnPosition(SoundID clip, Vector3 position,  float fadeIn)
        {
            BroAudio.Play(clip, position, fadeIn);
        }
    }
}