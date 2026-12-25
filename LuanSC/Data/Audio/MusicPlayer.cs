using Microsoft.Xna.Framework.Audio;
using NVorbis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace LuanSC.Data.Audio
{
    /// <summary>
    /// The one music player for the game. Mixes the layers of a track itself and feeds the result to the sound card
    /// in small blocks, so the loop has no gap and the layers can't drift apart.
    /// A track plays from the start once, then repeats from its loop start forever.
    /// SceneManager calls Play when a scene comes on screen, see Scene.Music.
    /// </summary>
    public static class MusicPlayer
    {
        // Audio is queued this far ahead. More survives longer frames, but layer changes are heard later.
        private const int BLOCKS_QUEUED = 3;
        private const float BLOCK_SECONDS = 0.1f;

        private const float LAYER_FADE_SECONDS = 0.75f;  // a layer going on or off
        private const float SWITCH_FADE_SECONDS = 0.3f;  // the old track going out before a new one starts

        /// <summary>
        /// How long a new track takes to come in when Play is told to fade it in.
        /// </summary>
        public const float FADE_IN_SECONDS = 1.0f;

        private sealed class Layer
        {
            public VorbisReader Reader;
            public float Gain;   // what it is at right now
            public float Target; // what it fades towards, 0 or 1
        }

        private static readonly List<Layer> layers = new();
        private static DynamicSoundEffectInstance output;

        // all in frames, one frame is one sample for every channel
        private static long position;
        private static long length;
        private static long loopStart;
        private static int blockFrames;
        private static float layerStep; // gain change per frame while a layer fades

        private static float[] decoded; // one layer's samples, as they come out of the file
        private static float[] mix;     // all layers added up, always stereo
        private static byte[] block;    // the mix as 16 bit, what the sound card gets

        private static string current;  // ID of the track that's loaded, null is silence
        private static string wanted;   // ID of the track that should be playing
        private static int wantedLayers = 1;
        private static readonly Dictionary<int, bool> wantedSwitches = new(); // layers set one by one with SetLayer, on top of wantedLayers
        private static bool wantedFadeIn;
        private static float switchGain = 1f;
        private static float riseSeconds = SWITCH_FADE_SECONDS; // how long switchGain takes to go from 0 to 1
        private static float volume = GameSettings.MUSIC_VOLUME;

        /// <summary>
        /// From 0 (silent) to 1 (full). Heard right away, unlike layer changes.
        /// </summary>
        public static float Volume
        {
            get => volume;
            set => volume = Math.Clamp(value, 0f, 1f);
        }

        /// <summary>
        /// Plays a track from MusicRegistry with its first few layers on. The old track fades out first.
        /// If it's already playing it carries on and only the layers change.
        /// Null does nothing, an empty string stops the music.
        /// </summary>
        /// <param name="fadeIn">True starts the new track silent and fades it in over FADE_IN_SECONDS.
        /// False starts it at full volume. Does nothing if the track is already playing.</param>
        public static void Play(string id, int activeLayers = 1, bool fadeIn = false)
        {
            if (id is null) return;

            if (id.Length == 0)
            {
                Stop();
                return;
            }

            wanted = id;
            wantedLayers = activeLayers;
            wantedSwitches.Clear();
            wantedFadeIn = fadeIn;

            if (IsCurrent(id)) SetLayers(activeLayers);
        }

        /// <summary>
        /// Fades the music out.
        /// </summary>
        public static void Stop() => wanted = null;

        public static void Pause() => output?.Pause();
        public static void Resume() => output?.Resume();

        /// <summary>
        /// Turns the first few layers of the playing track on and the rest off, with a fade.
        /// </summary>
        public static void SetLayers(int activeLayers)
        {
            wantedLayers = activeLayers;
            wantedSwitches.Clear();

            for (int i = 0; i < layers.Count; i++)
                layers[i].Target = i < activeLayers ? 1f : 0f;
        }

        /// <summary>
        /// Turns one layer of the track on or off, with a fade. The first layer is 0.
        /// If the track is still waiting for the old one to fade out, it starts with the layer set this way.
        /// Play and SetLayers forget it.
        /// </summary>
        public static void SetLayer(int index, bool on)
        {
            wantedSwitches[index] = on;

            // the loaded layers belong to the old track until the switch is done, Open sets the new ones
            if (!IsCurrent(wanted)) return;
            if (index < 0 || index >= layers.Count) return;

            layers[index].Target = on ? 1f : 0f;
        }

        /// <summary>
        /// Keeps the sound card fed. SceneManager calls this every frame.
        /// </summary>
        public static void Update(TimeSpan delta)
        {
            float seconds = (float)delta.TotalSeconds;

            if (IsCurrent(wanted))
            {
                // a new track fading in, or a switch that was called off halfway coming back
                switchGain = Math.Min(1f, switchGain + seconds / riseSeconds);
            }
            else
            {
                // if this switch is called off, the old track comes back as fast as it went
                riseSeconds = SWITCH_FADE_SECONDS;
                switchGain -= seconds / SWITCH_FADE_SECONDS;

                if (output is null || switchGain <= 0f)
                {
                    Close();

                    // set before Open, so the first block is already at the right volume
                    switchGain = wantedFadeIn ? 0f : 1f;
                    riseSeconds = wantedFadeIn ? FADE_IN_SECONDS : SWITCH_FADE_SECONDS;

                    if (wanted is not null) Open(wanted, wantedLayers);

                    // even if it didn't load, or it would try again every frame
                    current = wanted;
                }
            }

            if (output is null) return;

            output.Volume = volume * switchGain;
            Fill();
        }

        private static bool IsCurrent(string id)
            => string.Equals(id, current, StringComparison.OrdinalIgnoreCase);

        private static void Open(string id, int activeLayers)
        {
            MusicTrack track = MusicRegistry.Find(id);

            try
            {
                foreach (string file in track.Layers)
                {
                    VorbisReader reader = new(Path.Combine(GameSettings.AUDIO_FOLDER, file));
                    layers.Add(new Layer { Reader = reader });

                    if (reader.Channels > 2)
                        throw new InvalidDataException($"{file} has {reader.Channels} channels, only mono and stereo work.");
                    if (reader.SampleRate != layers[0].Reader.SampleRate)
                        throw new InvalidDataException($"{file} has a different sample rate than {track.Layers[0]}.");
                }

                if (layers.Count == 0) throw new InvalidDataException("It has no layers.");

                // layers should be the same length. If not, the shortest decides where the loop ends
                length = layers.Min(layer => layer.Reader.TotalSamples);
                if (length <= 0) throw new InvalidDataException("It's empty.");

                // a set loop end cuts it shorter, never longer. Comes before loopStart so that one stays inside it
                if (track.LoopEnd > 0) length = Math.Min(length, track.LoopEnd);

                loopStart = Math.Clamp(track.LoopStart, 0, length - 1);
                position = 0;

                int sampleRate = layers[0].Reader.SampleRate;
                blockFrames = (int)(sampleRate * BLOCK_SECONDS);
                layerStep = 1f / (sampleRate * LAYER_FADE_SECONDS);

                decoded = new float[blockFrames * 2];
                mix = new float[blockFrames * 2];
                block = new byte[blockFrames * 4];

                // no fade at the start, the track comes in with its layers already set
                for (int i = 0; i < layers.Count; i++)
                {
                    bool on = wantedSwitches.TryGetValue(i, out bool set) ? set : i < activeLayers;
                    layers[i].Gain = layers[i].Target = on ? 1f : 0f;
                }

                output = new DynamicSoundEffectInstance(sampleRate, AudioChannels.Stereo);
                output.Volume = volume * switchGain;
                Fill();
                output.Play();
            }
            catch (Exception e)
            {
                // a missing or broken file shouldn't take the game down, it just plays nothing
                Debug.WriteLine($"Music '{id}' didn't load: {e.Message}");
                Close();
            }
        }

        private static void Close()
        {
            if (output is not null)
            {
                output.Stop();
                output.Dispose();
                output = null;
            }

            foreach (Layer layer in layers)
                layer.Reader.Dispose();

            layers.Clear();
        }

        private static void Fill()
        {
            while (output.PendingBufferCount < BLOCKS_QUEUED)
            {
                MixBlock();
                output.SubmitBuffer(block);
            }
        }

        private static void MixBlock()
        {
            Array.Clear(mix);

            int done = 0;
            while (done < blockFrames)
            {
                // up to the end of the track, the rest of the block comes from the loop start
                int frames = (int)Math.Min(blockFrames - done, length - position);

                foreach (Layer layer in layers)
                    AddLayer(layer, done, frames);

                done += frames;
                position += frames;

                if (position >= length)
                {
                    foreach (Layer layer in layers)
                        layer.Reader.SeekTo(loopStart, SeekOrigin.Begin);

                    position = loopStart;
                }
            }

            ToPcm16(mix, mix.Length, block, 0);
        }

        /// <summary>
        /// Reads the next frames of a layer and adds them to the mix. Silent layers are read too, so they stay in step.
        /// </summary>
        private static void AddLayer(Layer layer, int offset, int frames)
        {
            int channels = layer.Reader.Channels;
            int count = frames * channels;

            // the decoder can hand back less than asked for
            int read = 0;
            while (read < count)
            {
                int got = layer.Reader.ReadSamples(decoded, read, count - read);
                if (got <= 0) break;
                read += got;
            }

            Array.Clear(decoded, read, count - read);

            for (int i = 0; i < frames; i++)
            {
                if (layer.Gain < layer.Target) layer.Gain = Math.Min(layer.Target, layer.Gain + layerStep);
                else if (layer.Gain > layer.Target) layer.Gain = Math.Max(layer.Target, layer.Gain - layerStep);

                if (layer.Gain == 0f) continue;

                // mono goes to both sides
                float left = decoded[i * channels];
                float right = channels == 2 ? decoded[i * 2 + 1] : left;

                mix[(offset + i) * 2] += left * layer.Gain;
                mix[(offset + i) * 2 + 1] += right * layer.Gain;
            }
        }

        /// <summary>
        /// Turns decoded samples (-1 to 1) into the 16 bit little endian samples MonoGame takes. Too loud is clipped.
        /// </summary>
        internal static void ToPcm16(float[] source, int count, byte[] target, int targetOffset)
        {
            for (int i = 0; i < count; i++)
            {
                short sample = (short)(Math.Clamp(source[i], -1f, 1f) * short.MaxValue);

                target[targetOffset + i * 2] = (byte)sample;
                target[targetOffset + i * 2 + 1] = (byte)(sample >> 8);
            }
        }
    }
}
