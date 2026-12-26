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
/// Game settings. Only the master volume for now, heard right away.
/// Nothing is saved, everything is back to its default the next time the game starts.
/// </summary>
public class SettingsScene : Scene
{
    // the menu's music carries on, so there's something to hear while changing the volume
    public override string Music => null;

    private const int VOLUME_STEP = 5; // percent, for the arrow keys, the bar's arrows and the mouse wheel

    private readonly ScrollBar volumeBar;
    private readonly Label volumeLabel;

    public SettingsScene(SceneManager manager) : base(manager)
    {
        ControlsConsole controls = new(40, 9)
        {
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };
        controls.Position = new((GameSettings.GAME_WIDTH - controls.Width) / 2, (GameSettings.GAME_HEIGHT - controls.Height) / 2);

        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.AddTitle("Settings");
        new Border(controls, bp);

        const int margin = 2;
        int inner = controls.Width - margin * 2;

        volumeLabel = new(inner) { Position = new(margin, 1) };

        // percent. The value is set before the event is hooked up, opening the scene mustn't change the volume
        volumeBar = new(Orientation.Horizontal, inner)
        {
            Position = new(margin, 3),
            MaximumValue = 100,
            ArrowStep = VOLUME_STEP,
            MouseWheelStep = VOLUME_STEP,
        };
        volumeBar.Value = (int)MathF.Round(AudioSettings.MasterVolume * 100);
        volumeBar.ValueChanged += (s, e) =>
        {
            AudioSettings.MasterVolume = volumeBar.Value / 100f;
            ShowVolume();
        };
        ShowVolume();

        Button back = new(12, 1)
        {
            Text = "Back",
            Position = new((controls.Width - 12) / 2, 6),
        };
        back.Click += (s, e) => Exit();

        controls.Controls.Add(volumeLabel);
        controls.Controls.Add(volumeBar);
        controls.Controls.Add(back);
        Children.Add(controls);

        IsFocused = true;
    }

    private void ShowVolume() => volumeLabel.DisplayText = $"Master Volume: {volumeBar.Value}%";

    public override bool ProcessKeyboard(Keyboard keyboard)
    {
        if (keyboard.IsKeyPressed(Keys.Left)) return ChangeVolume(-VOLUME_STEP);
        if (keyboard.IsKeyPressed(Keys.Right)) return ChangeVolume(VOLUME_STEP);

        return base.ProcessKeyboard(keyboard); // Esc
    }

    private bool ChangeVolume(int change)
    {
        volumeBar.Value = Math.Clamp(volumeBar.Value + change, 0, volumeBar.MaximumValue);
        return true;
    }

    // Esc and the button wipe back to the menu
    protected override void Exit() => manager.PopScene(new WipeTransition());
}
