using Microsoft.Xna.Framework.Audio;
using NVorbis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace LuanSC.Data.Audio
{
    /// <summary>
    /// Loads and plays short sounds from Resources\Audio. Each file is loaded once and kept.
    ///     Sfx.Play("hit");
    /// </summary>
    public static class Sfx
    {
        private static readonly Dictionary<string, SoundEffect> sounds = new(StringComparer.OrdinalIgnoreCase);
        private static float volume = GameSettings.SFX_VOLUME;

        /// <summary>
        /// For every sound effect, from 0 (silent) to 1 (full). Sounds already playing keep the volume they started with.
        /// </summary>
        public static float Volume
        {
            get => volume;
            set => volume = Math.Clamp(value, 0f, 1f);
        }

        /// <summary>
        /// Plays a sound once. Does nothing if the file is missing.
        /// </summary>
        /// <param name="name">File name in Resources\Audio. Without an extension it looks for .ogg, then .wav.</param>
        /// <param name="volume">On top of Sfx.Volume, from 0 to 1.</param>
        /// <param name="pitch">From -1 (down an octave) to 1 (up an octave).</param>
        /// <param name="pan">From -1 (left) to 1 (right).</param>
        public static void Play(string name, float volume = 1f, float pitch = 0f, float pan = 0f)
            => Load(name)?.Play(Math.Clamp(volume, 0f, 1f) * Volume, pitch, pan);

        /// <summary>
        /// The sound itself, for when it has to loop or stop early (CreateInstance). Null if the file is missing.
        /// </summary>
        public static SoundEffect Load(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (sounds.TryGetValue(name, out SoundEffect sound)) return sound;

            try
            {
                string path = Path.Combine(GameSettings.AUDIO_FOLDER, name);
                if (!Path.HasExtension(path))
                    path += File.Exists(path + ".ogg") ? ".ogg" : ".wav";

                sound = path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                    ? DecodeOgg(path)
                    : SoundEffect.FromFile(path);
            }
            catch (Exception e)
            {
                Debug.WriteLine($"Sound '{name}' didn't load: {e.Message}");
            }

            // missing ones are remembered too, so it only tries once
            sounds[name] = sound;
            return sound;
        }

        // MonoGame only reads .wav by itself, so the whole .ogg is decoded into memory. Fine for short sounds
        private static SoundEffect DecodeOgg(string path)
        {
            using VorbisReader reader = new(path);

            if (reader.Channels > 2)
                throw new InvalidDataException($"It has {reader.Channels} channels, only mono and stereo work.");

            float[] decoded = new float[reader.SampleRate * reader.Channels]; // a second at a time
            byte[] chunk = new byte[decoded.Length * 2];
            using MemoryStream pcm = new();

            int read;
            while ((read = reader.ReadSamples(decoded, 0, decoded.Length)) > 0)
            {
                MusicPlayer.ToPcm16(decoded, read, chunk, 0);
                pcm.Write(chunk, 0, read * 2);
            }

            return new SoundEffect(pcm.ToArray(), reader.SampleRate, reader.Channels == 1 ? AudioChannels.Mono : AudioChannels.Stereo);
        }
    }
}
