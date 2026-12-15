using LuanSC.Data;
using LuanSC.Data.Audio;
using LuanSC.Data.Definitions;
using LuanSC.Scenes.Transitions;
using SadConsole.Input;
using SadConsole.Instructions;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Levels;

namespace LuanSC.Scenes;

public class BattleSelectionScene : Scene
{
    ControlsConsole controls;
    ScreenSurface info;
    Button launch;
    CombatSettings? selected;
    bool launchHovered;

    // how long the info panel takes to type out. Every line types at the same time, so they all finish together
    static readonly TimeSpan TYPE_TIME = TimeSpan.FromMilliseconds(300);

    // what the info panel shows, kept so a skip can print it all at once
    readonly List<(int Y, string Text, Color Colour)> lines = new();
    ConcurrentInstructions? typing;

    public override string Music => "menu";
    // 2 while browsing, 4 when a battle is selected, 5 while the mouse is on SEND IT as well.
    // Select and the hover events change it live, and SceneManager reads it again when combat pops back to here
    public override int MusicLayers => selected is null ? 2 : launchHovered ? 6 : 4;

    public BattleSelectionScene(SceneManager manager) : base(manager)
    {
        int half = GameSettings.GAME_WIDTH / 2;

        controls = new ControlsConsole(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT);

        // a click would take the keyboard off the scene and Esc would stop working
        controls.UseKeyboard = false;
        controls.FocusOnMouseClick = false;

        // left half, the list of battles
        ListBox battles = new(half - 2, GameSettings.GAME_HEIGHT - 2)
        {
            Position = new(1, 1),
            DrawBorder = true,
        };

        // sorted by category, so a category's battles stay together
        foreach (BattleEntry battle in BattleCatalog.All)
            battles.Items.Add(battle);

        battles.SelectedItemChanged += (s, e) => Select(e.Item as BattleEntry);

        // right half, the launch button under the details of the selected battle
        launch = new(GameSettings.GAME_WIDTH - half - 3, 3)
        {
            Text = "SEND IT",
            Position = new(half + 1, GameSettings.GAME_HEIGHT - 5),
            IsEnabled = false,
        };
        launch.Click += (s, e) =>
        {
            if (selected is not CombatSettings settings) return;

            // the mouse may not be on the button when combat pops back, and MouseExit won't have told us.
            // No SetLayers here, the last layer stays in while the music fades out to the fight
            launchHovered = false;

            GameRoot.sceneManger.PushScene(manager => new CombatScene(manager, settings), new RandomGarbageTransition(TimeSpan.FromMilliseconds(500)));
        };

        // the last layer comes in while the mouse is on the button. With no battle selected, MusicLayers stays at 2
        launch.MouseEnter += (s, e) =>
        {
            launchHovered = true;
            MusicPlayer.SetLayers(MusicLayers);
        };
        launch.MouseExit += (s, e) =>
        {
            launchHovered = false;
            MusicPlayer.SetLayers(MusicLayers);
        };

        controls.Controls.Add(battles);
        controls.Controls.Add(launch);

        info = new(GameSettings.GAME_WIDTH - half - 3, GameSettings.GAME_HEIGHT - 8)
        {
            Position = new(half + 1, 2),
            UseMouse = true, // a click on the panel skips the typing
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };
        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.DrawBorder = true;

        Border b = new(info, bp);
        info.MouseButtonClicked += (s, e) => FinishTyping();

        Children.Add(controls);
        Children.Add(info);

        Select(null);
        IsFocused = true;
    }

    /// <summary>
    /// Shows a battle's details and arms the launch button. Null clears the panel and disarms it.
    /// </summary>
    private void Select(BattleEntry? battle)
    {
        selected = battle?.Create();
        launch.IsEnabled = selected is not null;
        MusicPlayer.SetLayers(MusicLayers);

        StopTyping();
        info.Surface.Clear();
        lines.Clear();

        if (battle is null || selected is null)
        {
            AddWrapped("Select a battle.", Color.Gray, 1);
        }
        else
        {
            int y = AddWrapped(battle.Title, Color.Yellow, 1) + 1;

            string description = string.IsNullOrWhiteSpace(selected.Description) ? "No description." : selected.Description;
            y = AddWrapped(description, Color.White, y) + 1;

            y = AddWrapped($"Arena: {selected.Width} x {selected.Height}", Color.Gray, y) + 1;

            y = AddUnits("Party", UnitKind.PLAYER, selected, y);
            AddUnits("Enemies", UnitKind.ENEMY, selected, y);
        }

        StartTyping();
    }

    /// <summary>
    /// Types every line in the panel at the same time, one DrawString per line. They all take TYPE_TIME, so long lines type faster.
    /// </summary>
    private void StartTyping()
    {
        ConcurrentInstructions set = new(lines
            .Select(line => new DrawString(new ColoredString(line.Text, line.Colour, info.Surface.DefaultBackground), TYPE_TIME)
            {
                Position = new(1, line.Y)
            })
            .ToList())
        {
            RemoveOnFinished = true
        };

        // only forget it if a newer one hasn't taken its place
        set.Finished += (s, e) => { if (typing == set) typing = null; };

        typing = set;
        info.SadComponents.Add(set);
    }

    /// <summary>
    /// Stops the typing where it is. DrawString doesn't know the panel was cleared, so it has to go before the panel changes.
    /// </summary>
    private void StopTyping()
    {
        if (typing is null) return;

        info.SadComponents.Remove(typing);
        typing = null;
    }

    /// <summary>
    /// Skip. Stops the typing and prints every line in full. Does nothing when the typing is done.
    /// </summary>
    private void FinishTyping()
    {
        if (typing is null) return;

        StopTyping();
        info.Surface.Clear();

        foreach ((int y, string text, Color colour) in lines)
            info.Surface.Print(1, y, text, colour);
    }

    /// <summary>
    /// Adds a heading and the names of every unit of that kind. Repeats are counted, e.g. "Zombie x3". Adds nothing if there are none.
    /// </summary>
    private int AddUnits(string heading, UnitKind kind, CombatSettings settings, int y)
    {
        List<IGrouping<string, UnitDefinition>> units = settings.Units
            .Where(unit => unit.Kind == kind)
            .GroupBy(unit => unit.Name ?? "Unnamed")
            .ToList();

        if (units.Count == 0) return y;

        y = AddWrapped(heading, Color.Gray, y);

        foreach (IGrouping<string, UnitDefinition> unit in units)
        {
            string name = unit.Count() > 1 ? $"{unit.Key} x{unit.Count()}" : unit.Key;
            y = AddWrapped($"  {name}", Color.White, y);
        }

        return y + 1;
    }

    /// <summary>
    /// Word wraps text into the info panel's lines and returns the next free row. StartTyping draws them.
    /// </summary>
    private int AddWrapped(string text, Color colour, int y)
    {
        foreach (string line in text.WordWrap(info.Width - 2))
            lines.Add((y++, line, colour));

        return y;
    }

    public override bool ProcessKeyboard(Keyboard keyboard)
    {
        if (keyboard.IsKeyPressed(SadConsole.Input.Keys.Escape))
        {
            GameRoot.sceneManger.PopScene();
            return true;
        }

        // any other key skips the typing
        if (typing is not null && keyboard.KeysPressed.Count > 0)
        {
            FinishTyping();
            return true;
        }

        return base.ProcessKeyboard(keyboard);
    }
}
