using System;
using System.Collections.Generic;

namespace LuanSC.Data.Audio
{
    /// <summary>
    /// A piece of music. Layers are .ogg files in Resources\Audio that play together, all the same length and sample rate.
    /// The track plays from the start once, then repeats from LoopStart to the end. 0 loops the whole thing.
    /// LoopStart is in samples, at 44100 Hz one second is 44100. An audio editor shows it if you set the time format to samples.
    /// </summary>
    public sealed record MusicTrack(long LoopStart, params string[] Layers);

    /// <summary>
    /// Maps the IDs scenes and levels use to tracks. IDs ignore case.
    /// A track only needs a line here if it has an intro or more than one layer.
    /// Any other ID plays the file with that name, so "Battle1" plays Battle1.ogg and loops all of it.
    /// </summary>
    public static class MusicRegistry
    {
        private static readonly Dictionary<string, MusicTrack> tracks = new(StringComparer.OrdinalIgnoreCase)
        {
            // Layers are in the order they come on. Scene.MusicLayers says how many of them play.
            // ["Menu"] = new(LoopStart: 352800, "menu_pads.ogg", "menu_drums.ogg", "menu_lead.ogg"),
        };

        public static MusicTrack Find(string id)
            => tracks.TryGetValue(id, out MusicTrack track) ? track : new MusicTrack(0, id + ".ogg");
    }
}
