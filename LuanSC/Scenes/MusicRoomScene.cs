using LuanSC.Data.Audio;
using LuanSC.Scenes.Transitions;
using SadConsole.Input;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Scenes;

/// <summary>
/// Every track in MusicRegistry. Picking one plays it with all its layers on and types out its title and description.
/// A track with more than one layer also gets a switch for each of them.
/// The list fills itself from MusicRegistry, in the order the tracks are written there.
/// </summary>
public class MusicRoomScene : Scene
{
    // whatever was playing carries on until a track is picked. The scene below puts its own music back on the way out
    public override string Music => null;

    /// <summary>
    /// Left half, the track list.
    /// </summary>
    private ControlsConsole Controls { get; }

    /// <summary>
    /// Right half, the details of the track that's picked.
    /// </summary>
    private ScreenSurface InfoPanel { get; }

    // types the info panel out, every line at once
    private readonly TypedText text;

    // the layer switches of the track that's picked, on top of the info panel. Null if it only has one layer
    private ControlsConsole switches;

    public MusicRoomScene(SceneManager manager) : base(manager)
    {
        Controls = new(GameSettings.GAME_WIDTH / 2, GameSettings.GAME_HEIGHT)
        {
            Position = new(0, 0),
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        // one tab, so it looks the same as the item index
        TabControl tabControl = new(
            [new TabItem("Tracks", ListPanel(Controls.Width - 2, Controls.Height - 2))],
            Controls.Width, Controls.Height);

        Controls.Controls.Add(tabControl);
        Children.Add(Controls);

        InfoPanel = new((GameSettings.GAME_WIDTH / 2) - 2, GameSettings.GAME_HEIGHT - 4)
        {
            Position = new((GameSettings.GAME_WIDTH / 2) + 1, 3),
            UseMouse = true, // a click on the panel skips the typing
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.AddTitle("Track Info", Color.Black, Color.White, HorizontalAlignment.Center);
        Border b = new(InfoPanel, bp);

        text = new TypedText(InfoPanel);
        InfoPanel.MouseButtonClicked += (s, e) => text.Finish();

        Children.Add(InfoPanel);

        Show(null);
        IsFocused = true;
    }

    /// <summary>
    /// One row of the list.
    /// </summary>
    private sealed record Entry(string Id, MusicTrack Track)
    {
        // a track without a title goes by its ID
        public string Title => string.IsNullOrWhiteSpace(Track.Title) ? Id : Track.Title;

        public override string ToString() => Title; // what the ListBox draws
    }

    private Panel ListPanel(int width, int height)
    {
        Panel panel = new(width, height);

        ListBox list = new(width, height - 2) { Position = new(0, 0) }; // make that two
        foreach (string id in MusicRegistry.Ids)
            list.Items.Add(new Entry(id, MusicRegistry.Find(id)));

        list.SelectedItemChanged += (s, e) => Pick(e.Item as Entry);

        panel.Add(list);
        return panel;
    }

    private void Pick(Entry entry)
    {
        if (entry is not null)
            MusicPlayer.Play(entry.Id, entry.Track.Layers.Length);

        Show(entry);
    }

    /// <summary>
    /// Types out the track's details in the info panel. Null asks to pick something.
    /// </summary>
    private void Show(Entry entry)
    {
        text.Clear();
        RemoveSwitches();

        if (entry is null)
        {
            text.Add("Pick a track on the left.", Color.Gray, 1);
        }
        else
        {
            string description = entry.Track.Description;

            int y = text.Add(entry.Title, Color.Yellow, 1) + 1;
            y = text.Add(string.IsNullOrWhiteSpace(description) ? "No description." : description, Color.White, y) + 1;

            if (entry.Track.Layers.Length > 1)
            {
                y = text.Add("Layers:", Color.Gray, y);
                AddSwitches(entry.Track, y);
            }
        }

        text.Start();
    }

    /// <summary>
    /// One checkbox per layer from row y of the info panel, all on, same as Pick starts the track.
    /// </summary>
    private void AddSwitches(MusicTrack track, int y)
    {
        switches = new(text.Width, track.Layers.Length)
        {
            Position = new(text.Left, y),
            // same as the list, Esc has to keep working after a click
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        for (int i = 0; i < track.Layers.Length; i++)
        {
            int layer = i; // the handler needs its own copy

            CheckBox box = new(switches.Width, 1)
            {
                Text = track.LayerName(i),
                Position = new(0, i),
                IsSelected = true,
            };
            box.IsSelectedChanged += (s, e) => MusicPlayer.SetLayer(layer, box.IsSelected);

            switches.Controls.Add(box);
        }

        InfoPanel.Children.Add(switches);
    }

    private void RemoveSwitches()
    {
        if (switches is null) return;

        InfoPanel.Children.Remove(switches);
        DisposeTree(switches);
        switches = null;
    }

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

    // Esc wipes back to the menu
    protected override void Exit() => manager.PopScene(new WipeTransition());
}
