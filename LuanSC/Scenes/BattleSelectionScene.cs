using LuanSC.Characters;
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

    // the info panel types out, every line at once
    TypedText text;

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
        text = new TypedText(info);
        info.MouseButtonClicked += (s, e) => text.Finish();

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

        // a level that needs the player's party can't start without one
        Party party = GameSession.Party;
        bool nobodyToBring = selected is not null && selected.IsPartyCustomizable && !selected.Fighters(party).Any();
        launch.IsEnabled = selected is not null && !nobodyToBring;

        MusicPlayer.SetLayers(MusicLayers);

        text.Clear();

        if (battle is null || selected is null)
        {
            AddWrapped("Select a battle.", Color.Gray, 1);
        }
        else
        {
            int y = AddWrapped(battle.Title, Color.Yellow, 1) + 1;

            string description = string.IsNullOrWhiteSpace(selected.Description) ? "No description." : selected.Description;
            y = AddWrapped(description, Color.White, y) + 1;

            y = AddWrapped($"Arena: {selected.Width} x {selected.Height}", Color.Gray, y);
            y = selected.IsPartyCustomizable
                ? AddWrapped($"Party: customizable, max {selected.PartySpawns.Count}", Color.LightGreen, y) + 1
                : AddWrapped("Party: fixed", Color.Gray, y) + 1;

            if (nobodyToBring)
                y = AddWrapped("Nobody is in your party. Add someone in the inventory.", Color.Orange, y) + 1;

            // whoever would go in right now
            CombatSettings lineup = nobodyToBring ? selected : selected.WithParty(party);
            y = AddUnits("Party", UnitKind.PLAYER, lineup, y);
            AddUnits("Enemies", UnitKind.ENEMY, lineup, y);
        }

        text.Start();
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
    /// Word wraps a line into the info panel and returns the next free row. Start types them out.
    /// </summary>
    private int AddWrapped(string line, Color colour, int y) => text.Add(line, colour, y);

    public override bool ProcessKeyboard(Keyboard keyboard)
    {
        // Esc first, the typing skip below takes every key
        if (base.ProcessKeyboard(keyboard)) return true;

        // any other key skips the typing
        if (text.IsTyping && keyboard.KeysPressed.Count > 0)
        {
            text.Finish();
            return true;
        }

        return false;
    }
}
