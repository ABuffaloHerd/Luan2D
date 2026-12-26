using LuanSC.Data;
using LuanSC.Scenes.Transitions;
using SadConsole.Input;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using LuanSC.Data.Levels;

namespace LuanSC.Scenes
{
    public class Menu : Scene
    {
        private ScreenSurface surface;

        public override string Music => "menu";

        public Menu(SceneManager manager) : base(manager)
        {
            surface = new(40, 30);
            surface.Position = new(GameSettings.GAME_WIDTH / 2 - surface.Width / 2, GameSettings.GAME_HEIGHT / 2 - surface.Height / 2);

            Border.CreateForSurface(surface, "The Void");

            ControlsConsole controls = new(surface.Width - 2, surface.Height - 2)
            {
                Position = new(1, 1)
            };

            Button b = new(20, 1)
            {
                Text = "Start Game",
                Position = new(controls.Width / 2 - 10, 5)
            };
            b.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new BattleSelectionScene(manager));
            };

            Button b2 = new(20, 1)
            {
                Text = "Test Scene", // deprecated. marked for removal
                Position = new(controls.Width / 2 - 10, 7)
            };
            b2.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new TestScene(manager));
            };

            Button b3 = new(20, 1)
            {
                Text = "Visual Novel Scene",
                Position = new(controls.Width / 2 - 10, 9)
            };
            b3.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new VisualNovelScene(manager));
            };

            Button b4 = new(20, 1)
            {
                Text = "Combat Scene", // deprecated, use Battle Selection instead. marked for removal
                Position = new(controls.Width / 2 - 10, 11)
            };
            b4.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new CombatScene(manager, LevelRegistry.ConditionTest()), new RandomGarbageTransition(TimeSpan.FromMilliseconds(500)));
            };

            Button b5 = new(20, 1)
            {
                Text = "Glyph Viewer",
                Position = new(controls.Width / 2 - 10, 13)
            };
            b5.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new GlyphViewerScene(manager), new WipeTransition());
            };

            Button b6 = new(20, 1)
            {
                Text = "The Index",
                Position = new(controls.Width / 2 - 10, 15)
            };
            b6.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new ItemIndexScene(manager), new WipeTransition());
            };

            Button b7 = new(20, 1)
            {
                Text = "Music Room",
                Position = new(controls.Width / 2 - 10, 17)
            };
            b7.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new MusicRoomScene(manager), new WipeTransition());
            };

            Button b8 = new(20, 1)
            {
                Text = "Settings",
                Position = new(controls.Width / 2 - 10, 19)
            };
            b8.Click += (s, e) =>
            {
                GameRoot.sceneManger.PushScene(manager => new SettingsScene(manager), new WipeTransition());
            };

            controls.Controls.Add(b);
            controls.Controls.Add(b2);
            controls.Controls.Add(b3);
            controls.Controls.Add(b4);
            controls.Controls.Add(b5);
            controls.Controls.Add(b6);
            controls.Controls.Add(b7);
            controls.Controls.Add(b8);

            surface.Children.Add(controls);

            Children.Add(surface); 
        }
    }
}
