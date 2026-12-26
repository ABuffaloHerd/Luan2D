using Microsoft.Xna.Framework.Audio;
using System;

namespace LuanSC.Data.Audio
{
    /// <summary>
    /// The volume for the whole game. Multiplies with MusicPlayer.Volume and Sfx.Volume, so their balance stays the same.
    /// </summary>
    public static class AudioSettings
    {
        /// <summary>
        /// From 0 (silent) to 1 (full). Heard right away, by the music and by sounds that are already playing.
        /// </summary>
        /// <remarks>
        /// MonoGame keeps the value and multiplies it into every sound by itself. It throws outside 0 to 1, so it's clamped here.
        /// Don't multiply it in anywhere else, it would count twice.
        /// </remarks>
        public static float MasterVolume
        {
            get => SoundEffect.MasterVolume;
            set => SoundEffect.MasterVolume = Math.Clamp(value, 0f, 1f);
        }
    }
}
