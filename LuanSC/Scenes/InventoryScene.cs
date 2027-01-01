using LuanSC.Scenes.Transitions;
using SadConsole.UI;
using SadConsole.UI.Controls;

namespace LuanSC.Scenes;

/// <summary>
/// Moves things between the Stash and a Character's Loadout.
/// </summary>
// TODO: empty for now, only the way in and out
public class InventoryScene : Scene
{
    public override string Music => "menu";

    public InventoryScene(SceneManager manager) : base(manager)
    {
        ControlsConsole controls = new(GameSettings.GAME_WIDTH - 2, GameSettings.GAME_HEIGHT - 2)
        {
            Position = new(1, 1),
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.AddTitle("Inventory");
        new Border(controls, bp);

        Label empty = new(controls.Width - 4)
        {
            DisplayText = "Nothing here yet.",
            Position = new(2, 1),
            TextColor = Color.Gray,
        };

        Button back = new(12, 1)
        {
            Text = "Back",
            Position = new((controls.Width - 12) / 2, controls.Height - 2),
        };
        back.Click += (s, e) => Exit();

        controls.Controls.Add(empty);
        controls.Controls.Add(back);
        Children.Add(controls);

        IsFocused = true;
    }

    // Esc and the button wipe back to the game menu
    protected override void Exit() => manager.PopScene(new WipeTransition());
}
