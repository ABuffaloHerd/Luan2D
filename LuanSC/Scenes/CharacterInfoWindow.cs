using LuanSC.Characters;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System.Reflection;
using System.Text.RegularExpressions;

namespace LuanSC.Scenes;

/// <summary>
/// A character's CharacterStats as bars. Every int in the struct gets one, so a new stat shows up by itself.
/// </summary>
/// <remarks>
/// A bar is full at 100, but the values aren't limited to that. Over 100 the bar keeps going,
/// through the window's border and up to the edge of the screen. This is on purpose.
/// </remarks>
public class CharacterInfoWindow : Window
{
    private const int WIDTH = 50;
    private const int MARGIN = 2;
    private const int BAR_WIDTH = 20; // cells for 0 to 100
    private const int HEADER = 2;     // rows over the first bar

    // IBM font (code page 437)
    private const char FULL = (char)219, TRACK = (char)176;

    // declaration order
    private static readonly PropertyInfo[] stats = typeof(CharacterStats).GetProperties()
        .Where(p => p.PropertyType == typeof(int))
        .OrderBy(p => p.MetadataToken)
        .ToArray();

    public CharacterInfoWindow(Character character) : base(WIDTH, stats.Length + HEADER + 6)
    {
        Title = character.Name;
        CanDrag = false; // the bars that leave the window are only as long as the room next to it
        CloseOnEscKey = true;
        Position = new((GameSettings.GAME_WIDTH - Width) / 2, (GameSettings.GAME_HEIGHT - Height) / 2);

        // children aren't cut off at the window, so this one goes on to the edge of the screen
        ScreenSurface page = new(GameSettings.GAME_WIDTH - Position.X - MARGIN, stats.Length + HEADER)
        {
            Position = new(MARGIN, 2),
            UseMouse = false,
            UseKeyboard = false,
        };
        page.Surface.DefaultBackground = Color.Transparent;
        page.Surface.Clear();
        Children.Add(page);

        page.Surface.Print(0, 0, $"{character.Class} Lv {character.Level}", Color.Gray);

        // boxed, a struct's properties can't be read by reflection otherwise
        object boxed = character.Stats;
        List<(string Name, int Value)> rows = stats.Select(p => (Spaced(p.Name), (int)p.GetValue(boxed))).ToList();

        int nameWidth = rows.Max(row => row.Name.Length);
        int numberWidth = rows.Max(row => row.Value.ToString().Length);
        int barX = nameWidth + numberWidth + 2;

        for (int i = 0; i < rows.Count; i++)
        {
            (string name, int value) = rows[i];
            int y = HEADER + i;

            page.Surface.Print(0, y, name, Color.White);
            page.Surface.Print(nameWidth + 1, y, value.ToString().PadLeft(numberWidth), Color.Yellow);

            int filled = (int)Math.Clamp((long)value * BAR_WIDTH / 100, 0, page.Surface.Width - barX);
            for (int cell = 0; cell < Math.Max(filled, BAR_WIDTH); cell++)
            {
                (char glyph, Color colour) = cell >= filled ? (TRACK, Color.DimGray)
                    : cell < BAR_WIDTH ? (FULL, Color.Green)
                    : (FULL, Color.Red);
                page.Surface.SetGlyph(barX + cell, y, glyph, colour);
            }
        }

        Button close = new(12, 1) { Text = "Close", Position = new((Width - 12) / 2, Height - 2) };
        close.Click += (s, e) => Hide();
        Controls.Add(close);
    }

    // "BallKnowledge" to "Ball Knowledge"
    private static string Spaced(string name) => Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");
}
