using LuanSC.Characters;
using LuanSC.Data;
using LuanSC.Data.Components;
using SadConsole.Components;
using SadConsole.Effects;
using SadConsole.Renderers;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Levels;

namespace LuanSC.Scenes
{
    public partial class CombatScene : Scene
    {
        // Surface is where the gameobjects are drawn
        private LayeredScreenSurface surface;

        // Arena draw order, bottom to top:
        //   layer 0  surface.Surface  empty, free for terrain
        //   layer 1  overlay          weapon range and targeting highlights, redrawn every frame
        //   layer 2  effects          spell animations
        //   entities                  every game object, always above all layers
        //   surface.Children          AnimatedEffects, drawn after the whole surface so they cover entities too
        private CellSurface overlay;

        /// <summary>
        /// Top arena layer for spell animations. Still drawn under entities.
        /// </summary>
        // TODO: shaders. The MonoGame host takes HLSL effects (OutputSurfaceRenderStep.ShaderEffect on the arena
        // would also draw over entities, or DoFinalDraw = false for full screen). Needs the MonoGame content
        // pipeline set up to compile .fx files first. Get to this later.
        private CellSurface effects;

        // Controls
        private ControlsConsole controls;
        private HUD hud;
        private BossBar bossBar;

        private CombatSettings settings;
        private FightFeed fightFeed;
        private ScreenSurface order;

        private TickerText tickerText;

        private Rectangle view;

        private bool overlayVisible = true;

        // drives the weapon range X's blinking, 500ms on then 500ms off
        private TimeSpan overlayBlinkTimer;

        public override string Music => settings.Music;

        public CombatScene(SceneManager manager, CombatSettings settings) : base(manager)
        {
            // Setup use mouse
            this.UseMouse = true;


            // the player's own characters, on levels that let them bring some
            settings = settings.WithParty(GameSession.Party);

            // Set up surfaces and borders
            this.settings = settings;

            /// Main surface for game objects. Has the entity manager attached to it.
            surface = new(settings.Width, settings.Height);
            //surface.FontSize *= settings.FontScale;
            surface.Resize(settings.Width, settings.Height, false);

            /// Overlay surface for effects and cursor and range patterns
            //overlay = new(settings.Width, settings.Height);
            //overlay.Position = new(1, 1);
            //overlay.FontSize *= settings.FontScale;
            //overlay.Resize(settings.Width, settings.Height, false);

            // while the warning here is sensible, layered console is supposed to come with a layered surface so if it doesn't then fuck what now
            overlay = surface.GetSadComponent<LayeredSurface>().Create();

            // created after overlay so it sits on top of it
            effects = surface.GetSadComponent<LayeredSurface>().Create();

            // the view is capped at what fits on screen, bigger arenas scroll
            view = new(0, 0, Math.Min(surface.Width, GameSettings.ARENA_VIEW_SIZE), Math.Min(surface.Height, GameSettings.ARENA_VIEW_SIZE));

            // now sync view with the arena and overlay
            surface.ViewWidth = view.Width;
            surface.ViewHeight = view.Height;

            // inside the arena border, under the boss bar. A small arena sits in the middle of the space
            surface.Position = new(1 + (GameSettings.ARENA_VIEW_SIZE - view.Width) / 2, 3 + (GameSettings.ARENA_VIEW_SIZE - view.Height) / 2);

            // zoom, panning and the camera, see CombatScene_Zoom
            HookCamera();


            Border.BorderParameters parameters = Border.BorderParameters.GetDefault();
            ShapeParameters shapeParams = ShapeParameters.CreateStyledBoxThick(Color.White);
            parameters.ChangeBorderStyle(shapeParams);
            parameters.AddTitle("Arena");
            parameters.TitleBackground = Color.White;
            parameters.TitleForeground = Color.Red;
            parameters.ChangeBorderForegroundColor(Color.Gray);
            new Border(surface, parameters);

            Children.Add(surface);

            // LAYOUT. Everything is placed from these so the arena size can change.
            // Left: boss bar on top, the arena under it. Right: the sidebar, fight feed on top,
            // turn order and HUD side by side under it, ticker on the bottom row.
            const int panelSize = 20; // turn order and HUD, borders not included
            int sidebarX = GameSettings.ARENA_VIEW_SIZE + 2; // where the sidebar's borders start
            int feedHeight = GameSettings.GAME_HEIGHT - panelSize - 5; // whatever's left over: 2 borders each for the feed and panels, 1 ticker row
            int panelY = feedHeight + 3;

            // ticker text for humour
            tickerText = new(GameSettings.SIDEBAR_WIDTH, 1, "ss13tips.txt");
            tickerText.Position = (sidebarX, GameSettings.GAME_HEIGHT - 1);

            Children.Add(tickerText);

            // CONTROLS
            //controls = new(21, 21);
            //controls.Position = new(46, GameSettings.GAME_HEIGHT / 2 + 1);

            //parameters = Border.BorderParameters.GetDefault();
            //parameters.AddTitle("Controls");
            //new Border(controls, parameters);

            //Children.Add(controls);

            // setup bossbar console
            bossBar = new(GameSettings.ARENA_VIEW_SIZE + 2);
            bossBar.Position = new(0, 0);

            Children.Add(bossBar);

            // HUD
            hud = new(panelSize, panelSize);
            hud.Position = new(sidebarX + GameSettings.SIDEBAR_WIDTH - panelSize - 1, panelY); // against the right edge
            parameters = Border.BorderParameters.GetDefault();
            parameters.AddTitle("HUD");
            new Border(hud, parameters);

            Children.Add(hud);

            // FIGHT FEED
            fightFeed = new FightFeed(GameSettings.SIDEBAR_WIDTH - 2, feedHeight);
            fightFeed.Position = new(sidebarX + 1, 1);

            Children.Add(fightFeed);

            // TURN ORDER
            order = new(panelSize, panelSize);
            order.Position = new(sidebarX + 1, panelY);
            parameters = Border.BorderParameters.GetDefault();
            parameters.AddTitle("Turn Order");
            new Border(order, parameters);

            Children.Add(order);


            // make sure that only the scene itself is focused
            foreach (ScreenSurface child in Children)
            {
                child.UseKeyboard = false;
                child.IsFocused = false;
                child.FocusOnMouseClick = false;
            }

            // REALLY make sure this scene is focused
            this.IsFocused = true;

            // subscribe to my youtube channel (the event bus)
            combatEventHandler = HandleCombatEvent;
            Subscribe();

            // mouse cursor over the arena
            HookCursor();

            // Set up game objects and entities
            InitObjects(settings);

        }

        public override void Update(TimeSpan delta)
        {
            // before base.Update so a result window gets updated before it's drawn, or its controls stay blank
            DisposeClosedWindows();
            if (!IsPaused) UpdateFightEnd(delta);

            base.Update(delta);

            // before the return below, it has to update even if nobody has a turn
            UpdateBossBar();

            if (currentControlledGameObject is null) return;

            // keep the current unit on screen when zoomed in
            FollowCamera();

            // if there is an AI component run that instead
            if (!IsPaused && currentControlledGameObject.GetComponent<ControllableComponent>() is null)
                UpdateAI(delta);

            // the AI can end the fight, e.g. by killing the last friend, and then nobody has a turn
            if (currentControlledGameObject is null) return;

            overlayBlinkTimer += delta;

            // Refresh the overlay if it's visible and is dirty. Targeting always draws, H or not
            if (overlayVisible || IsTargeting)
                UpdateOverlay();

            bool controllable = currentControlledGameObject.GetComponent<ControllableComponent>() is not null;

            // every component that wants to be in the HUD gets a say
            hud.Show(currentControlledGameObject.Components
                .OfType<IHudDisplay>()
                .Where(c => controllable || c is not ActionComponent) // AI action counters drain too fast to be worth showing
                .SelectMany(c => c.GetHudBars()));
        }

        private void UpdateOverlay()
        {
            overlay.Clear();

            if (currentControlledGameObject is null) return;

            // This is only used for pattern rendering for now
            // Get current pattern from active controllable object.

            // Check that it is controllable object's turn
            if(currentControlledGameObject.GetComponent<ControllableComponent>() is null) return;

            // aiming a spell replaces the weapon range
            if (IsTargeting)
            {
                DrawTargeting();
                return;
            }

            // check for a weapon component
            WeaponComponent w = currentControlledGameObject.GetComponent<WeaponComponent>();
            if (w == null) return;

            // off half of the blink, the overlay's already cleared so there's nothing else to do
            if (overlayBlinkTimer.TotalMilliseconds % 1000 >= 500) return;

            var pattern = w.Weapon.Range;
            foreach (var cell in pattern.GetRotated(currentControlledGameObject.Direction))
            {
                int drawX = currentControlledGameObject.Position.X + cell.X;
                int drawY = currentControlledGameObject.Position.Y + cell.Y;
                if (drawX >= 0 && drawX < overlay.Width && drawY >= 0 && drawY < overlay.Height)
                {
                    ColoredGlyph g = new(OverlayColor(WEAPON_RANGE_COLOR), Color.Transparent, 'X');
                    overlay.SetCellAppearance(drawX, drawY, g);
                }
            }
        }
    }
}
