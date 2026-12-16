using SadConsole.Instructions;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Scenes;

/// <summary>
/// Text that types out on a surface. Every line types at the same time and takes TypeTime, so long lines type faster
/// and they all finish together. Finish skips to the end.
/// Use: Clear, then Add or AddLine for each line, then Start.
/// </summary>
public class TypedText
{
    private readonly IScreenSurface surface;

    // what the surface shows, kept so a skip can print it all at once
    private readonly List<(int Y, ColoredString Text)> lines = new();
    private ConcurrentInstructions typing;

    /// <summary>
    /// How long every line takes to type out.
    /// </summary>
    public TimeSpan TypeTime { get; init; } = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// Column the lines start at. 1 leaves a gap at the left edge.
    /// </summary>
    public int Left { get; init; } = 1;

    /// <summary>
    /// Room for text on each line: the surface width less the gap on both sides.
    /// </summary>
    public int Width => surface.Surface.Width - Left * 2;

    /// <summary>
    /// True while the lines are still typing.
    /// </summary>
    public bool IsTyping => typing is not null;

    public TypedText(IScreenSurface surface)
    {
        this.surface = surface;
    }

    /// <summary>
    /// Stops the typing and empties the surface and the lines.
    /// </summary>
    public void Clear()
    {
        Stop();
        surface.Surface.Clear();
        lines.Clear();
    }

    /// <summary>
    /// Word wraps text into lines from row y and returns the next free row.
    /// </summary>
    public int Add(string text, Color colour, int y)
    {
        foreach (string line in text.WordWrap(Width))
            lines.Add((y++, new ColoredString(line, colour, surface.Surface.DefaultBackground)));

        return y;
    }

    /// <summary>
    /// One line at row y as it is, no wrapping, e.g. a row of a grid in several colours. Returns the next free row.
    /// </summary>
    public int AddLine(ColoredString text, int y)
    {
        lines.Add((y, text));
        return y + 1;
    }

    /// <summary>
    /// A piece of a line for AddLine, on the surface's background.
    /// </summary>
    public ColoredString Piece(string text, Color colour) => new(text, colour, surface.Surface.DefaultBackground);

    /// <summary>
    /// Types every line, one DrawString per line.
    /// </summary>
    public void Start()
    {
        Stop();

        ConcurrentInstructions set = new(lines
            .Select(line => new DrawString(line.Text, TypeTime) { Position = new(Left, line.Y) })
            .ToList())
        {
            RemoveOnFinished = true
        };

        // only forget it if a newer one hasn't taken its place
        set.Finished += (s, e) => { if (typing == set) typing = null; };

        typing = set;
        surface.SadComponents.Add(set);
    }

    /// <summary>
    /// Skip. Stops the typing and prints every line in full. Does nothing when the typing is done.
    /// </summary>
    public void Finish()
    {
        if (typing is null) return;

        Stop();
        surface.Surface.Clear();

        foreach ((int y, ColoredString text) in lines)
            surface.Surface.Print(Left, y, text);
    }

    /// <summary>
    /// Stops the typing where it is. DrawString doesn't know the surface was cleared, so it has to go before the surface changes.
    /// </summary>
    private void Stop()
    {
        if (typing is null) return;

        surface.SadComponents.Remove(typing);
        typing = null;
    }
}
