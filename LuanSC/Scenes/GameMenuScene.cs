using LuanSC.Scenes.Transitions;
using SadConsole.UI;
using SadConsole.UI.Controls;

namespace LuanSC.Scenes;

/// <summary>
/// What Start Game opens: everything there is to do between fights. Esc goes back to the main menu.
/// </summary>
public class GameMenuScene : Scene
{
    public override string Music => "menu";

    private const int BUTTON_WIDTH = 20;

    public GameMenuScene(SceneManager manager) : base(manager)
    {
        ControlsConsole controls = new(40, 11)
        {
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };
        controls.Position = new((GameSettings.GAME_WIDTH - controls.Width) / 2, (GameSettings.GAME_HEIGHT - controls.Height) / 2);

        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.AddTitle("Start Game");
        new Border(controls, bp);

        AddButton(controls, "Level Select", 2, () => manager.PushScene(m => new BattleSelectionScene(m)));
        AddButton(controls, "Inventory", 4, () => manager.PushScene(m => new InventoryScene(m), new WipeTransition()));
        AddButton(controls, "Back", 8, Exit);

        Children.Add(controls);
        IsFocused = true;
    }

    private static void AddButton(ControlsConsole controls, string text, int y, Action click)
    {
        Button button = new(BUTTON_WIDTH, 1)
        {
            Text = text,
            Position = new((controls.Width - BUTTON_WIDTH) / 2, y),
        };
        button.Click += (s, e) => click();
        controls.Controls.Add(button);
    }
}
