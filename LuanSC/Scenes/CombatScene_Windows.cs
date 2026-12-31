using System;
using System.Collections.Generic;
using System.Text;
using SadConsole.Instructions;
using SadConsole.UI;
using SadConsole.UI.Controls;
using LuanSC.Data.Components;
using LuanSC.Data.Components.Effects;
using LuanSC.Data.Spells;
using LuanSC.Objects;
using LuanSC.Objects.Weapons;
using LuanSC.Objects.Items;

namespace LuanSC.Scenes;

public partial class CombatScene
{
    private int windowInstances = 0;

    // Closed fires from inside the window's own Hide, often from one of its buttons, so they get disposed later in Update
    private readonly List<Window> closedWindows = new();

    private void DisposeClosedWindows()
    {
        foreach (Window window in closedWindows)
            DisposeTree(window);

        closedWindows.Clear();
    }

    private void DisplaySpellbook()
    {
        if (windowInstances > 0) return;

        // only your own units, and only on their turn
        GameObject caster = currentControlledGameObject;
        if (caster?.GetComponent<ControllableComponent>() is null) return;

        SpellbookComponent book = caster.GetComponent<SpellbookComponent>();
        InventoryComponent bag = caster.GetComponent<InventoryComponent>();

        // might need to make this a class var
        Window spellbook = new Window(90, 40)
        {
            Title = $"{caster.Name}'s Actions",
            CanDrag = true,
            UseMouse = true,
            CloseOnEscKey = true,
        };

        windowInstances++;

        // Hide may or may not raise Closed, so make sure this only runs once
        bool closed = false;
        void OnClosed()
        {
            if (closed) return;
            closed = true;
            windowInstances--;
            closedWindows.Add(spellbook);
            RestoreFocus();
        }

        spellbook.Closed += (sender, args) => OnClosed();

        // content area, the tab control adds its headers and border around this
        int contentWidth = spellbook.Width - 2;
        int contentHeight = spellbook.Height - 2;

        TabControl tabs = new(
        [
            BuildSpellTab("Spells", ActionType.SPELL, caster, book, contentWidth, contentHeight, Cast),
            BuildSpellTab("Skills", ActionType.SKILL, caster, book, contentWidth, contentHeight, Cast),
            BuildSpellTab("Special", ActionType.SPECIAL, caster, book, contentWidth, contentHeight, Cast),
            BuildItemTab("Items", caster, bag, contentWidth, contentHeight, Cast)
        ], contentWidth, contentHeight)
        {
            Position = new(1, 1)
        };
        spellbook.Controls.Add(tabs);

        spellbook.Position = new((GameSettings.GAME_WIDTH / 2) - (spellbook.Width / 2) - 1, (GameSettings.GAME_HEIGHT / 2) - (spellbook.Height / 2) + 1);
        spellbook.Show(true);

        // closes the book before casting so targeting gets the keyboard back
        void Cast(ISpell spell)
        {
            spellbook.Hide();
            OnClosed();
            this.Cast(caster, spell);
        }
    }

    /// <summary>
    /// One tab of the spellbook. A button per spell with its cost, greyed out if it can't be cast right now.
    /// </summary>
    private static TabItem BuildSpellTab(string header, ActionType type, GameObject caster, SpellbookComponent book, int width, int height, Action<ISpell> cast)
    {
        Panel panel = new(width, height);
        // overwrite the width parameter so that buttons don't overlap with the panel etc.
        width -= 2;

        List<ISpell> spells = book?.OfType(type).ToList() ?? new();
        if (spells.Count == 0)
        {
            panel.Add(new Label("Nothing here.") { Position = new(1, 1) });
            return new TabItem(header, panel);
        }

        int y = 0;
        foreach (ISpell spell in spells)
            y = AddSpellRow(panel, spell, caster, spell.Name, 0, y, width, cast);

        return new TabItem(header, panel);
    }

    /// <summary>
    /// The Items tab. Every stack the caster carries with its glyph in front: a button for the ones that can be used,
    /// plain text for the ones that only work while held.
    /// </summary>
    private static TabItem BuildItemTab(string header, GameObject caster, InventoryComponent bag, int width, int height, Action<ISpell> cast)
    {
        const int Indent = 2; // room for the glyph and a gap

        Panel panel = new(width, height);
        width -= 2;

        List<(Item Item, int Count)> items = bag?.Items.ToList() ?? new();
        if (items.Count == 0)
        {
            panel.Add(new Label("Nothing here.") { Position = new(1, 1) });
            return new TabItem(header, panel);
        }

        int y = 0;
        foreach ((Item item, int count) in items)
        {
            // the same glyph and colour it has on the arena floor
            panel.Add(new Label(1) { DisplayText = item.Glyph.ToString(), Position = new(0, y), TextColor = item.Colour });

            string text = count > 1 ? $"{item.Name} x{count}" : item.Name;

            if (item.Use is not null)
            {
                y = AddSpellRow(panel, new ItemUse(item), caster, text, Indent, y, width, cast);
                continue;
            }

            // nothing to press
            string note = item.Held is not null ? "Works while held" : "Can't be used";
            panel.Add(new Label(width - Indent) { DisplayText = text, Position = new(Indent, y) });
            panel.Add(new Label(width - Indent) { DisplayText = $" {note}", Position = new(Indent, y + 1), TextColor = Color.Gray });
            panel.Add(new Label(width - Indent) { DisplayText = $" {item.Description}", Position = new(Indent, y + 2), TextColor = Color.DarkGray });
            y += 4;
        }

        return new TabItem(header, panel);
    }

    /// <summary>
    /// One row of a tab: a button, then the cost and the description under it. Greyed out if it can't be cast right now.
    /// </summary>
    /// <param name="text">What the button says, usually the spell's name.</param>
    /// <param name="x">Left edge of the row. The row runs from there to width.</param>
    /// <returns>The y for the next row.</returns>
    private static int AddSpellRow(Panel panel, ISpell spell, GameObject caster, string text, int x, int y, int width, Action<ISpell> cast)
    {
        Button button = new(width - x, 1)
        {
            Text = text,
            Position = new(x, y),
            IsEnabled = spell.CanCast(caster)
        };
        button.Click += (sender, args) => cast(spell);
        panel.Add(button);

        string costs = spell.Costs.Count > 0
            ? string.Join(", ", spell.Costs.Select(c => $"{c.Amount} {c.Type}"))
            : "Free";
        string targeting = spell.Targeting switch
        {
            Targeting.CURSOR => $"range {spell.Range}",
            Targeting.SELF => "self",
            _ => "in front"
        };

        panel.Add(new Label(width - x) { DisplayText = $" {costs}, {targeting}", Position = new(x, y + 1), TextColor = Color.Gray });
        panel.Add(new Label(width - x) { DisplayText = $" {spell.Description}", Position = new(x, y + 2), TextColor = Color.DarkGray });

        return y + 4;
    }

    // the post build step copies Resources next to the exe
    private static readonly string HelpPath = Path.Combine(AppContext.BaseDirectory, "Resources", "Asset", "help.txt");

    // time per character, so a longer help file takes longer to type out
    private static readonly TimeSpan HelpTypingSpeed = TimeSpan.FromMilliseconds(2);

    private void DisplayHelp()
    {
        if (windowInstances > 0) return;

        Window help = new Window(GameSettings.GAME_WIDTH - 10, GameSettings.GAME_HEIGHT - 10)
        {
            Title = $"Help",
            CanDrag = true,
            UseMouse = true,
            CloseOnEscKey = true,
        };

        windowInstances++;

        help.Closed += (sender, args) =>
        {
            windowInstances--;
            closedWindows.Add(help);
            RestoreFocus();
        };

        // read every time it opens so the file can be edited without restarting
        string text = File.Exists(HelpPath)
            ? File.ReadAllText(HelpPath).Replace("\r\n", "\n")
            : "Help file not found.";

        // inside the border, with a cell of padding. Mouse and keyboard stay with the window so dragging and Esc still work
        Console page = new(help.Width - 4, help.Height - 4)
        {
            Position = new(2, 2),
            UseMouse = false,
            UseKeyboard = false,
        };
        page.Cursor.UseLinuxLineEndings = true; // \n starts a new line instead of just moving down
        page.Cursor.IsVisible = true;
        help.Children.Add(page);

        // [c:r f:cyan] and friends colour the text. Time it on the parsed length so the colour codes don't slow it down
        ColoredString coloured = ColoredString.Parser.Parse(text);

        // types the text out like the visual novel scene does
        DrawString typing = new(coloured, HelpTypingSpeed * coloured.Length)
        {
            Cursor = page.Cursor,
            RemoveOnFinished = true,
        };
        page.SadComponents.Add(typing);

        help.Position = new((GameSettings.GAME_WIDTH / 2) - (help.Width / 2) - 1, (GameSettings.GAME_HEIGHT / 2) - (help.Height / 2) + 1);
        help.Show(true);
    }

    // TODO: add more info to the inspect window, like components and their values, maybe a list of actions the object can take, etc.
    private void Inspect(GameObject obj)
    {
        if (windowInstances > 0) return;
        Window inspect = new Window(70, 40)
        {
            Title = $"Inspecting {obj.Name}",
            CanDrag = true,
            UseMouse = true,
            CloseOnEscKey = true,
        };
        windowInstances++;
        inspect.Closed += (sender, args) =>
        {
            windowInstances--;
            closedWindows.Add(inspect);
            RestoreFocus();
        };
        // content area, the tab control adds its headers and border around this
        int contentWidth = inspect.Width - 2;
        int contentHeight = inspect.Height - 2;
        Panel panel = new(contentWidth, contentHeight);
        BuildInfoPanel(panel, obj, contentWidth - 2);
        TabControl tabs = new(
            [
                new TabItem("Info", panel),
                BuildStatusTab("Status", obj, contentWidth, contentHeight)
            ],
            contentWidth, contentHeight)
        {
            Position = new(1, 1)
        };
        inspect.Controls.Add(tabs);
        inspect.Position = new((GameSettings.GAME_WIDTH / 2) - (inspect.Width / 2) - 1, (GameSettings.GAME_HEIGHT / 2) - (inspect.Height / 2) + 1);
        inspect.Show(true);
    }

    /// <summary>
    /// Name, type, HP, DEF, RES, weapon and actions. Effects are in the Status tab. Lines for things the object doesn't have (HP on a wall, a weapon) are left out.
    /// A snapshot, it doesn't update while the window is open.
    /// </summary>
    
    private static int width_offset = 2; // subtracted from width to make the info panel fit inside the window. SadConsole doesn't have a way to get the inner width of a window, so this is a workaround.
    private static void BuildInfoPanel(Panel panel, GameObject obj, int width)
    {
        int y = 1;
        width -= width_offset;
        void Line(string text, Color? colour = null)
        {
            panel.Add(new Label(width) { DisplayText = text, Position = new(1, y), TextColor = colour ?? Color.White });
            y++;
        }

        // an item on the floor has none of the unit stats, it gets its own lines
        if (obj is ItemGameObject drop)
        {
            Item item = drop.Item;

            Line($"{item.Glyph} {item.Name}", item.Colour);
            Line($"Manufacturer: {item.Manufacturer}", Color.Gray); // items only, a weapon's would clutter a unit's panel
            if (drop.Count > 1) Line($"Count: {drop.Count}");

            y++;
            Line(item.Description);

            y++;
            if (item.Use is not null) Line(item.Consumable ? "Used up when used." : "Can be used any number of times.", Color.Gray);
            if (item.Held is not null) Line("Works while held.", Color.Gray);
            Line(item.CanPickUp ? "Walk over it to pick it up." : "Can't be picked up.", Color.Gray);
            return;
        }

        Line($"Name: {obj.Name}");
        Line($"Type: {obj.UnitType.ToString().Replace(", ", "/")}");

        HPComponent hp = obj.GetComponent<HPComponent>();
        if (hp is not null)
        {
            // some bosses hide their HP
            string value = obj.GetComponent<BossComponent>() is { ShowValue: false } ? "???" : $"{hp.Current} / {hp.Max}";
            Line($"HP  : {value}", Color.Red);
            Line($"DEF : {Stat(hp.DEF, hp.TotalDEF)}", Color.LightGray);
            Line($"RES : {Stat(hp.RES, hp.TotalRES, "%")}", Color.LightBlue);
        }

        // the total, and what effects did to it if they did anything, e.g. "15 (+5)"
        static string Stat(int normal, int total, string unit = "")
            => total == normal ? $"{total}{unit}" : $"{total}{unit} ({total - normal:+0;-0}{unit})";

        Weapon weapon = obj.GetComponent<WeaponComponent>()?.Weapon;
        if (weapon is not null)
        {
            string costs = weapon.Costs.Count > 0
                ? ", " + string.Join(", ", weapon.Costs.Select(c => $"{c.Amount} {c.Type}"))
                : "";

            // each ability has its own type, e.g. "PHYSICAL" or "PHYSICAL/TRUE". Plain "dmg" if it has no abilities
            string types = string.Join("/", weapon.Abilities.Select(a => a.Type).Distinct());
            if (types.Length == 0) types = "dmg";

            Line($"Weapon: {weapon.Name} ({weapon.Damage} {types}{costs})", Color.Orange);
        }

        // what's left this turn. Refills at the start of the unit's own turn, so anyone else shows what they had left over
        ActionComponent actions = obj.GetComponent<ActionComponent>();
        if (actions is not null)
        {
            y++;
            Line("Actions left:");

            foreach (ActionType type in Enum.GetValues<ActionType>())
            {
                // a type that isn't configured has no limit
                string left = actions.IsLimited(type) ? $"{actions.Remaining(type)} / {actions.Max(type)}" : "no limit";
                Line($" {type}: {left}", Color.Yellow);
            }
        }
    }

    /// <summary>
    /// The Status tab. Every active effect with its duration and what it does, oldest first.
    /// A snapshot like the Info tab.
    /// </summary>
    private static TabItem BuildStatusTab(string header, GameObject obj, int width, int height)
    {
        const int RowHeight = 3;  // name, description, blank line
        const int TabHeaders = 4; // rows the tab control takes for its headers and border

        Panel panel = new(width, height);
        int lineWidth = width - 4;

        List<IEffect> active = obj.GetComponent<EffectComponent>()?.Effects.ToList() ?? new();
        if (active.Count == 0)
        {
            panel.Add(new Label(lineWidth) { DisplayText = "No status effects.", Position = new(1, 1), TextColor = Color.Gray });
            return new TabItem(header, panel);
        }

        // too many to fit, the last row says how many are missing
        int rows = (height - TabHeaders - 1) / RowHeight;
        int fits = active.Count > rows ? rows - 1 : active.Count;

        int y = 1;
        foreach (IEffect effect in active.Take(fits))
        {
            string duration = effect.Duration < 0 ? "permanent" : $"{effect.Duration} turn{(effect.Duration == 1 ? "" : "s")}";

            // buffs green, debuffs red, anything else plain
            Color colour = effect.Tags.HasFlag(EffectTag.Buff) ? Color.Green
                : effect.Tags.HasFlag(EffectTag.Debuff) ? Color.Red
                : Color.White;

            panel.Add(new Label(lineWidth) { DisplayText = $"{effect.Name} ({duration})", Position = new(1, y), TextColor = colour });
            panel.Add(new Label(lineWidth) { DisplayText = $" {effect.Description}", Position = new(1, y + 1), TextColor = Color.Gray });
            y += RowHeight;
        }

        if (fits < active.Count)
            panel.Add(new Label(lineWidth) { DisplayText = $"...and {active.Count - fits} more.", Position = new(1, y), TextColor = Color.Gray });

        return new TabItem(header, panel);
    }

    private void RestoreFocus()
    {
        this.IsFocused = true;
    }
}
