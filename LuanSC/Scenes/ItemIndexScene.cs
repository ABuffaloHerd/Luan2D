using LuanSC.Scenes.Transitions;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Scenes;

public class ItemIndexScene : Scene
{
    private ScreenSurface surface;
    public override string Music => "menu";
    public override int MusicLayers => 3;

    public ItemIndexScene(SceneManager manager) : base(manager)
    {
        surface = new(40, 30);
        surface.Position = new(GameSettings.GAME_WIDTH / 2 - surface.Width / 2, GameSettings.GAME_HEIGHT / 2 - surface.Height / 2);
        Border.CreateForSurface(surface, "The Index");
        ControlsConsole controls = new(surface.Width - 2, surface.Height - 2)
        {
            Position = new(1, 1)
        };
        Button b = new(20, 1)
        {
            Text = "Back",
            Position = new(controls.Width / 2 - 10, controls.Height - 3)
        };
        b.Click += (s, e) =>
        {
            GameRoot.sceneManger.PopScene(new WipeTransition());
        };

        Children.Add(surface);
        controls.Controls.Add(b);
        surface.Children.Add(controls);
    }
}
