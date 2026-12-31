using LuanSC.Data.Components;
using LuanSC.Objects;
using SadConsole.UI;
using SadConsole.UI.Controls;

namespace LuanSC.Scenes;

public partial class CombatScene
{
    private GameObject currentBoss; // who the boss bar is showing, null for nobody

    /// <summary>
    /// Points the boss bar at the first boss in the arena, summoned ones included. Runs every frame, like the HUD.
    /// Empty without a boss, except when the fight is over: then the last boss stays up with their empty bar.
    /// </summary>
    private void UpdateBossBar()
    {
        GameObject boss = gameObjects.FirstOrDefault(obj => obj.GetComponent<BossComponent>() is not null);

        if (boss is not null || fightResult is null)
            currentBoss = boss;

        bossBar.Show(currentBoss);
    }

    /// <summary>
    /// The boss's name, and under it their HP as stacked bars: ##### x3.
    /// The number counts the bars left, the one being emptied included. The next bar's colour shows behind the current one.
    /// </summary>
    /// <remarks>
    /// Redraws the same way as the HUD, read the remarks there before touching Apply.
    /// </remarks>
    private class BossBar : ControlsConsole
    {
        private const int MARGIN = 1;      // lines up with the inside of the arena border
        private const int COUNT_WIDTH = 5; // a space, then up to "x999"

        // from the last bar up, repeats if there are more bars than colours
        private static readonly Color[] barColors = [Color.Red, Color.DarkOrange, Color.Green, Color.Blue, Color.Purple];

        private sealed record State(string Name, int Current, int Max, int Bars, bool ShowValue);

        private readonly Label nameLabel;
        private readonly TrackedBar bar;
        private readonly Label countLabel;
        private readonly int defaultTrackGlyph;

        // what's on screen right now, null means hidden
        private State shown;

        public BossBar(int width) : base(width, 2)
        {
            int inner = width - MARGIN * 2;
            int barWidth = inner - COUNT_WIDTH;

            nameLabel = new(inner) { Position = new(MARGIN, 0), IsVisible = false };
            bar = new(barWidth, 1, HorizontalAlignment.Left) { Position = new(MARGIN, 1), IsVisible = false };
            countLabel = new(COUNT_WIDTH - 1) { Position = new(MARGIN + barWidth + 1, 1), IsVisible = false };

            defaultTrackGlyph = bar.BackgroundGlyph;

            Controls.Add(nameLabel);
            Controls.Add(bar);
            Controls.Add(countLabel);
        }

        /// <summary>
        /// Shows this boss, or nothing if null. Only touches the controls if something changed.
        /// </summary>
        public void Show(GameObject boss)
        {
            State next = null;

            // looked up every time, a form swaps the HPComponent
            if (boss?.GetComponent<BossComponent>() is BossComponent info && boss.GetComponent<HPComponent>() is HPComponent hp)
                next = new State(info.Title ?? boss.Name, hp.Current, hp.Max, info.Bars, info.ShowValue);

            if (next == shown) return; // records compare by value

            Apply(next);
        }

        private void Apply(State state)
        {
            shown = state;
            Controls.IsDirty = true;

            bool visible = state is not null;
            nameLabel.IsVisible = visible;
            bar.IsVisible = visible;
            countLabel.IsVisible = visible;
            if (!visible) return;

            (int left, float progress) = Split(state.Current, state.Max, state.Bars);

            nameLabel.DisplayText = state.Name;
            nameLabel.TextColor = Color.White;

            bar.Progress = progress;
            bar.DisplayText = state.ShowValue ? $"{state.Current} / {state.Max}" : "";
            bar.DisplayTextColor = Color.White;
            bar.BarColor = BarColorOf(Math.Max(left, 1));

            if (left > 1)
            {
                (int glyph, Color color, Color background) = HudBar.DimTrack(BarColorOf(left - 1));
                bar.SetTrack(glyph, color, background);
            }
            else
            {
                bar.SetTrack(defaultTrackGlyph, null, null); // nothing behind the last one
            }

            countLabel.DisplayText = $"x{left}";
            countLabel.TextColor = Color.White;

            // we run after SadConsole's update, so redraw by hand
            foreach (ControlBase control in new ControlBase[] { nameLabel, bar, countLabel })
            {
                control.IsDirty = true;
                control.UpdateAndRedraw(TimeSpan.Zero);
            }
        }

        /// <summary>
        /// Splits one HP pool into equal bars.
        /// </summary>
        /// <returns>how many bars are left, and how full the current one is from 0 to 1. A full boss has every bar left at 1.</returns>
        private static (int Left, float Progress) Split(int current, int max, int bars)
        {
            if (current <= 0 || max <= 0) return (0, 0f);

            // in units of 1 / bars HP, so it stays exact when max doesn't divide evenly
            long total = (long)current * bars;
            int left = (int)((total + max - 1) / max); // rounded up
            return (left, (float)(total - (long)(left - 1) * max) / max);
        }

        private static Color BarColorOf(int number) => barColors[(number - 1) % barColors.Length];
    }
}
