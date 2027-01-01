using LuanSC.Data;
using LuanSC.Data.Combat;
using LuanSC.Data.Components;
using LuanSC.Data.Components.Attacks;
using LuanSC.Data.Components.Effects;
using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Items;
using LuanSC.Objects.Weapons;
using LuanSC.Scenes.Transitions;
using SadConsole.Input;
using SadConsole.UI;
using SadConsole.UI.Controls;
using System;
using System.Collections.Generic;
using System.Text;
using Direction = LuanSC.Data.Direction;

namespace LuanSC.Scenes;

/// <summary>
/// Every registered item, weapon, piece of gear and spell, one tab each. Picking one types out everything about it in the info panel.
/// The lists fill themselves from IdDictionary, so anything with [Register] shows up here.
/// </summary>
public class ItemIndexScene : Scene
{
    public override string Music => "fffdsfdf_vorbis";

    /// <summary>
    /// Left half, the tabs with a list in each.
    /// </summary>
    private ControlsConsole Controls { get; }

    /// <summary>
    /// Right half, the details of whatever is picked.
    /// </summary>
    private ScreenSurface InfoPanel { get; }

    // types the info panel out, every line at once
    private readonly TypedText text;

    // biggest shape the info panel draws, in cells. Anything bigger is only described
    private const int MAX_GRID_HEIGHT = 15;

    public ItemIndexScene(SceneManager manager) : base(manager)
    {
        Controls = new(GameSettings.GAME_WIDTH / 2, GameSettings.GAME_HEIGHT)
        {
            Position = new(0, 0),
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        int listWidth = Controls.Width - 2;
        int listHeight = Controls.Height - 2;

        TabControl tabControl = new(
            [
                new TabItem("Items", ListPanel(listWidth, listHeight, IdDictionary.ItemIds.Select(IdDictionary.Item).Select(i => NewEntry(i.Glyph, i.Name, i)))),
                new TabItem("Weapons", ListPanel(listWidth, listHeight, IdDictionary.WeaponIds.Select(IdDictionary.Weapon).Select(w => NewEntry(w.Glyph, w.Name, w)))),
                new TabItem("Gear", ListPanel(listWidth, listHeight, IdDictionary.GearIds.Select(IdDictionary.Gear).Select(g => NewEntry(g.Glyph, g.Name, g)))),
                new TabItem("Spells", ListPanel(listWidth, listHeight, IdDictionary.SpellIds.Select(IdDictionary.Spell).Select(s => NewEntry(NO_GLYPH, s.Name, s)))),
            ],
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
        bp.AddTitle("Item Info", Color.Black, Color.White, HorizontalAlignment.Center);
        Border b = new(InfoPanel, bp);

        text = new TypedText(InfoPanel);
        InfoPanel.MouseButtonClicked += (s, e) => text.Finish();

        Children.Add(InfoPanel);

        Show(null);
        IsFocused = true;
    }

    /// <summary>
    /// One row of a list. Name is what it's sorted by, Text has the glyph in front too. Thing is the Item, Weapon, Gear or ISpell it stands for.
    /// </summary>
    private sealed record Entry(string Name, string Text, object Thing)
    {
        public override string ToString() => Text; // what the ListBox draws
    }

    private const char NO_GLYPH = (char)0;

    private static Entry NewEntry(char glyph, string name, object thing) => new(name, GlyphPrefix(glyph) + name, thing);

    // the glyph and a space, or nothing for things without one
    private static string GlyphPrefix(char glyph) => glyph == NO_GLYPH ? "" : $"{glyph} ";

    /// <summary>
    /// A tab's content: a list of entries, sorted by name. Picking one shows it in the info panel.
    /// </summary>
    private Panel ListPanel(int width, int height, IEnumerable<Entry> entries)
    {
        Panel panel = new(width, height);

        ListBox list = new(width, height - 2) { Position = new(0, 0) }; 
        foreach (Entry entry in entries.OrderBy(e => e.Name))
            list.Items.Add(entry);

        list.SelectedItemChanged += (s, e) => Show(e.Item as Entry);

        panel.Add(list);
        return panel;
    }

    /// <summary>
    /// Types out everything about the entry in the info panel. Null asks to pick something.
    /// </summary>
    private void Show(Entry entry)
    {
        text.Clear();

        switch (entry?.Thing)
        {
            case Item item: ShowItem(item); break;
            case Weapon weapon: ShowWeapon(weapon); break;
            case Gear gear: ShowGear(gear); break;
            case ISpell spell: ShowSpell(spell, 1); break;
            default: text.Add("Pick something on the left.", Color.Gray, 1); break;
        }

        text.Start();
    }

    // the first line: the glyph if there is one, then the name
    private int Title(char glyph, Color glyphColour, string name)
        => glyph == NO_GLYPH
            ? text.Add(name, Color.Yellow, 1)
            : text.AddLine(text.Piece(GlyphPrefix(glyph), glyphColour) + text.Piece(name, Color.Yellow), 1);

    private void ShowItem(Item item)
    {
        int y = Title(item.Glyph, item.Colour, item.Name);
        y = text.Add($"Manufacturer: {item.Manufacturer}", Color.Gray, y) + 1;
        y = Description(item.Description, y);

        if (!item.CanPickUp)
            y = text.Add("Can't be picked up.", Color.Gray, y);

        if (item.Held is not null)
        {
            y = text.Add("While held:", Color.Gray, y);
            y = EffectLines(item.Held(), y) + 1;
        }

        if (item.Use is not null)
        {
            y = text.Add(item.Consumable ? "Use (one each time):" : "Use (never runs out):", Color.Gray, y);
            y = ShowSpell(item.Use, y, title: false);
        }

        if (item.Held is null && item.Use is null)
            text.Add("Useless.", Color.Gray, y);
    }

    private void ShowWeapon(Weapon weapon)
    {
        int y = Title(weapon.Glyph, Color.White, weapon.Name);
        y = text.Add($"Manufacturer: {weapon.Manufacturer}", Color.Gray, y) + 1;
        y = Description(weapon.Description, y);

        y = Stat("Class", Classes(weapon.UsableBy), y);
        y = Stat("Damage", $"{weapon.Damage}", y);
        y = Stat("Spread", $"+/-{weapon.Spread ?? DamageDice.DefaultSpread}%", y);
        y = Stat("Crit chance", $"{DamageDice.BaseCritChance * weapon.CritChanceModifier * 100:0.##}%", y);
        if (weapon.Costs.Count > 0)
            y = Stat("Cost per attack", Costs(weapon.Costs), y);
        if (weapon.ClipSize is int clip)
            y = Stat("Clip", $"{clip}", y);
        y++;

        y = text.Add(weapon.Abilities.Count == 1 ? "Attack:" : $"Attacks ({weapon.Abilities.Count} hits per attack):", Color.Gray, y);
        foreach (IAbility ability in weapon.Abilities)
        {
            y = text.Add($"  {ability.Name}: {ability.Damage} {Kind(ability.Type, ability.Element)}", Color.White, y);
            y = text.Add($"  {ability.Description}", Color.DarkGray, y);
        }
        y++;

        y = text.Add("Usable range: ", Color.Gray, y) + 1; // a blank line before the grid
        Grid(weapon.Range.GetRotated(Direction.RIGHT), user: (0, 0), target: null, y);
    }

    private void ShowGear(Gear gear)
    {
        int y = Title(gear.Glyph, Color.White, gear.Name);
        y = text.Add($"Manufacturer: {gear.Manufacturer}", Color.Gray, y) + 1;
        y = Description(gear.Description, y);

        y = Stat("Slot", gear.Slot.ToString(), y);
        y = Stat("Class", Classes(gear.UsableBy), y) + 1;

        y = text.Add("While worn:", Color.Gray, y);
        foreach (Func<IEffect> make in gear.Effects)
            y = EffectLines(make(), y);
    }

    /// <param name="title">False for an item's Use, the item already gave the name and description.</param>
    /// <returns>The next free row.</returns>
    private int ShowSpell(ISpell spell, int y, bool title = true)
    {
        if (title)
        {
            y = text.Add(spell.Name, Color.Yellow, y) + 1;
            y = Description(spell.Description, y);
            y = Stat("Type", spell.Type.ToString(), y);
            y = Stat("Class", Classes(spell.UsableBy), y);
        }

        y = Stat("Cost", spell.Costs.Count > 0 ? Costs(spell.Costs) : "Free", y);

        switch (spell.Targeting)
        {
            case Targeting.SELF:
                y = Stat("Target", "Self", y) + 1;
                y = text.Add("Area, facing right:", Color.Gray, y) + 1;
                return Grid(spell.Area.GetRotated(Direction.RIGHT), user: (0, 0), target: null, y);

            case Targeting.FACING:
                y = Stat("Target", "The cell in front", y) + 1;
                y = text.Add("Area, facing right:", Color.Gray, y) + 1;
                return Grid(spell.Area.GetRotated(Direction.RIGHT).Select(p => p + new Point(1, 0)), user: (0, 0), target: (1, 0), y);

            default:
                y = Stat("Target", $"Any cell up to {spell.Range} away", y) + 1;
                y = text.Add("Area around the target, facing right:", Color.Gray, y) + 1;
                return Grid(spell.Area.GetRotated(Direction.RIGHT), user: null, target: (0, 0), y);
        }
    }

    /// <summary>
    /// The effect's name, kind and the stats it changes. Returns the next free row.
    /// </summary>
    private int EffectLines(IEffect effect, int y)
    {
        string tags = effect.Tags == EffectTag.None ? "" : $" ({effect.Tags.ToString().Replace(", ", "/")})";
        y = text.Add($"  {effect.Name}{tags}", Color.White, y);

        if (effect is IStatModifier stats)
        {
            if (stats.DEF != 0) y = text.Add($"  {stats.DEF:+0;-0} DEF", Color.White, y);
            if (stats.RES != 0) y = text.Add($"  {stats.RES:+0;-0} RES", Color.White, y);
        }

        if (effect is ICritModifier crit)
        {
            if (crit.CritChance != 0) y = text.Add($"  {crit.CritChance * 100:+0.##;-0.##}% crit chance", Color.White, y);
            if (crit.CritDamage != 0) y = text.Add($"  {crit.CritDamage * 100:+0.##;-0.##}% crit damage", Color.White, y);
        }

        return y;
    }

    // box lines in the IBM font (code page 437)
    private const char BOX_TOP_LEFT = (char)218, BOX_TOP_RIGHT = (char)191, BOX_BOTTOM_LEFT = (char)192, BOX_BOTTOM_RIGHT = (char)217;
    private const char BOX_HORIZONTAL = (char)196, BOX_VERTICAL = (char)179;

    /// <summary>
    /// Draws cells as a grid in a box, one character per cell: @ the user, X a cell that's hit,
    /// + the target when it isn't hit itself, . the rest.
    /// Only describes it if it's too big for the panel. Returns the next free row.
    /// </summary>
    private int Grid(IEnumerable<Point> hits, Point? user, Point? target, int y)
    {
        HashSet<Point> hit = hits.ToHashSet();
        List<Point> all = hit.ToList();
        if (user is Point u) all.Add(u);
        if (target is Point t) all.Add(t);

        if (all.Count == 0) return text.Add("  Nothing.", Color.DarkGray, y);

        int minX = all.Min(p => p.X), maxX = all.Max(p => p.X);
        int minY = all.Min(p => p.Y), maxY = all.Max(p => p.Y);
        int width = maxX - minX + 1, height = maxY - minY + 1;

        // the indent, the box's two sides and a blank cell of padding inside each side
        if (width + 6 > text.Width || height > MAX_GRID_HEIGHT)
            return text.Add($"  Too big to draw: {hit.Count} cells, {width} x {height}.", Color.DarkGray, y);

        // one blank cell of padding between the box and the grid on every side
        string edge = new(BOX_HORIZONTAL, width + 2);
        ColoredString padding = text.Piece($"  {BOX_VERTICAL}{new string(' ', width + 2)}{BOX_VERTICAL}", Color.Gray);

        y = text.AddLine(text.Piece($"  {BOX_TOP_LEFT}{edge}{BOX_TOP_RIGHT}", Color.Gray), y);
        y = text.AddLine(padding, y);

        for (int row = minY; row <= maxY; row++)
        {
            ColoredString line = text.Piece($"  {BOX_VERTICAL} ", Color.Gray);
            for (int col = minX; col <= maxX; col++)
            {
                Point cell = (col, row);
                line += cell == user ? text.Piece($"{(char)0x02}", hit.Contains(cell) ? Color.Red : Color.Yellow)
                      : hit.Contains(cell) ? text.Piece($"{(char)0xDB}", Color.Red)
                      : cell == target ? text.Piece("+", Color.Cyan)
                      : text.Piece($"{(char)0x00}", Color.DarkGray);
            }
            line += text.Piece($" {BOX_VERTICAL}", Color.Gray);
            y = text.AddLine(line, y);
        }

        y = text.AddLine(padding, y);
        return text.AddLine(text.Piece($"  {BOX_BOTTOM_LEFT}{edge}{BOX_BOTTOM_RIGHT}", Color.Gray), y);
    }

    // "Damage: 10", the label grey and the value white
    private int Stat(string label, string value, int y)
        => text.AddLine(text.Piece($"{label}: ", Color.Gray) + text.Piece(value, Color.White), y);

    private int Description(string description, int y)
        => text.Add(string.IsNullOrWhiteSpace(description) ? "No description." : description, Color.White, y) + 1;

    // "PHYSICAL", or "MAGIC Fire/Electric", same as the fight feed
    private static string Kind(DamageType type, Element element)
        => element == Element.None ? $"{type}" : $"{type} {element.ToString().Replace(", ", "/")}";

    // "RANGER/ENGINEER"
    private static string Classes(UnitClass usableBy)
        => usableBy == UnitClass.NONE ? "Any" : usableBy.ToString().Replace(", ", "/");

    private static string Costs(IEnumerable<ResourceCost> costs)
        => string.Join(", ", costs.Select(c => $"{c.Amount} {c.Type}"));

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
