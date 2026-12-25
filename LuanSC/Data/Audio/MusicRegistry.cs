using System;
using System.Collections.Generic;

namespace LuanSC.Data.Audio
{
    /// <summary>
    /// A piece of music. Layers are .ogg files in Resources\Audio that play together, all the same length and sample rate.
    /// The track plays from the start once, then repeats from LoopStart to LoopEnd.
    /// LoopStart 0 loops from the start. LoopEnd 0 loops to the end of the file, anything after LoopEnd is never heard.
    /// A LoopEnd past the end of the file uses the end of the file.
    /// Both are in samples, at 44100 Hz one second is 44100. An audio editor shows it if you set the time format to samples.
    /// </summary>
    public sealed record MusicTrack(long LoopStart, long LoopEnd, params string[] Layers)
    {
        // for display only, e.g. in the music room. The player doesn't use them
        public string Title { get; init; } = "";
        public string Description { get; init; } = "";

        /// <summary>
        /// What each layer is called, in the same order as Layers. Layers without a name go by their number.
        /// </summary>
        public string[] LayerNames { get; init; } = [];

        public string LayerName(int index)
            => index < LayerNames.Length ? LayerNames[index] : $"Layer {index + 1}";
    }

    /// <summary>
    /// Maps the IDs scenes and levels use to tracks. IDs ignore case.
    /// A track only needs an entry here if it has an intro, more than one layer, or a title and description.
    /// Any other ID plays the file with that name, so "Battle1" plays Battle1.ogg and loops all of it.
    /// </summary>
    public static class MusicRegistry
    {
        private static readonly Dictionary<string, MusicTrack> tracks = new(StringComparer.OrdinalIgnoreCase)
        {
            // Layers are in the order they come on. Scene.MusicLayers says how many of them play.
            // ["Menu"] = new(LoopStart: 352800, LoopEnd: 0, "menu_pads.ogg", "menu_drums.ogg", "menu_lead.ogg"),
            ["menu"] = new(LoopStart: 1152000, LoopEnd: 2304000, "vmenu-Piano_vorbis.ogg", "vmenu-Bass_Guitar_vorbis.ogg", "vmenu-Drum_Kit_vorbis.ogg", "vmenu-Bass_Synthesizer_vorbis.ogg", "vmenu-Strings_vorbis.ogg", "vmenu-Viola_vorbis.ogg")
            {
                Title = "Menu",
                LayerNames = ["Piano", "Bass Guitar", "Drum Kit", "Bass Synthesizer", "Strings", "Viola"],
                Description = "",
            },
            ["min32_vorbis"] = new(LoopStart: 0, LoopEnd: 0, "min32_vorbis.ogg")
            {
                Title = "min32",
                Description = "Minako's theme.",   
            },
            ["06_3_vorbis"] = new(LoopStart: 0, LoopEnd: 0, "06_3_vorbis.ogg")
            {
                Title = "Bullet Rain",
                Description = "Composed in a simpler time.",
            },
            ["fffdsfdf_vorbis"] = new(LoopStart: 0, LoopEnd: 0, "fffdsfdf_vorbis.ogg")
            {
                Title = "FFFDSFDF",
                Description = "",
            },
            ["throne"] = new(LoopStart: 0, LoopEnd: 0, "wv f348_vorbis.ogg")
            {
                Title = "Before The Throne",
                Description = "This was inspired by the greatest rhythm game tunes of all time. A fitting final boss theme I reckon.",
            },
            ["prelude"] = new(LoopStart: 0, LoopEnd: 0, "asd4_vorbis.ogg")
            {
                Title = "Prelude",
                Description = "He's not the first one to have done it but I like how ZUN puts the final boss theme in the stage 6 music. It's good for building tension. Whether it will work in this game? I have no idea.",
            },
        };

        /// <summary>
        /// Every track with an entry here. Files that play by name only are not in it.
        /// </summary>
        public static IEnumerable<string> Ids => tracks.Keys;

        public static MusicTrack Find(string id)
            => tracks.TryGetValue(id, out MusicTrack track) ? track : new MusicTrack(0, 0, id + ".ogg");
    }
}
