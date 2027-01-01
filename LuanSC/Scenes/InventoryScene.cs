using LuanSC.Characters;
using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects.Equipment;
using LuanSC.Objects.Items;
using LuanSC.Objects.Weapons;
using LuanSC.Scenes.Controls;
using LuanSC.Scenes.Transitions;
using SadConsole.UI;
using SadConsole.UI.Controls;

namespace LuanSC.Scenes;

/// <summary>
/// The party and what they have equipped on the left, as a tree. The stash on the right.
/// A click on a character picks them, a click on a thing moves it: from the stash to the picked character, or from a character back to the stash.
/// </summary>
/// <remarks>
/// Every change goes through Party or Character, which know the rules, and then Refresh builds both sides again.
/// </remarks>
public class InventoryScene : Scene
{
    public override string Music => "menu";

    private const int INFO_HEIGHT = 6;

    private static Party Party => GameSession.Party;

    private string selectedId; // the character things go to, null only if nobody is recruited
    private Character Selected => Party.Find(selectedId);

    private readonly TreeView partyTree;
    private readonly TreeView itemList;
    private readonly TreeView weaponList;
    private readonly TreeView gearList;
    private readonly TreeView spellList;

    private readonly ScreenSurface info; // about the row under the mouse
    private readonly Label message;      // why the last click didn't work
    private readonly Button joinButton;

    public InventoryScene(SceneManager manager) : base(manager)
    {
        ControlsConsole controls = new(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
            // a click would take the keyboard off the scene and Esc would stop working
            UseKeyboard = false,
            FocusOnMouseClick = false,
        };

        int half = GameSettings.GAME_WIDTH / 2;
        int bodyHeight = GameSettings.GAME_HEIGHT - INFO_HEIGHT - 6; // the info box, its border, the message and the buttons

        partyTree = NewTree(half - 2, bodyHeight - 2);
        partyTree.Position = new(1, 2);
        controls.Controls.Add(new Label(half - 2) { DisplayText = "Party", Position = new(1, 0), TextColor = Color.Yellow });
        controls.Controls.Add(partyTree);

        int tabWidth = GameSettings.GAME_WIDTH - half;
        itemList = NewTree(tabWidth - 2, bodyHeight - 4);
        weaponList = NewTree(tabWidth - 2, bodyHeight - 4);
        gearList = NewTree(tabWidth - 2, bodyHeight - 4);
        spellList = NewTree(tabWidth - 2, bodyHeight - 4);

        controls.Controls.Add(new TabControl(
            [
                NewTab("Items", itemList),
                NewTab("Weapons", weaponList),
                NewTab("Gear", gearList),
                NewTab("Spells", spellList), // not in the stash, what the picked character has learned
            ],
            tabWidth, bodyHeight)
        { Position = new(half, 0) });

        message = new(GameSettings.GAME_WIDTH - 2) { Position = new(1, GameSettings.GAME_HEIGHT - 3), TextColor = Color.Orange };
        controls.Controls.Add(message);

        joinButton = new(20, 1) { Position = new(1, GameSettings.GAME_HEIGHT - 1) };
        joinButton.Click += (s, e) => JoinOrLeave();
        controls.Controls.Add(joinButton);

        Button back = new(12, 1) { Text = "Back", Position = new(GameSettings.GAME_WIDTH - 13, GameSettings.GAME_HEIGHT - 1) };
        back.Click += (s, e) => Exit();
        controls.Controls.Add(back);

        info = new(GameSettings.GAME_WIDTH - 2, INFO_HEIGHT)
        {
            Position = new(1, bodyHeight + 1),
            UseMouse = false,
            UseKeyboard = false,
        };
        Border.BorderParameters bp = Border.BorderParameters.GetDefault();
        bp.AddTitle("Info");
        new Border(info, bp);

        Children.Add(controls);
        Children.Add(info);

        selectedId = (Party.Members.FirstOrDefault() ?? Party.Characters.FirstOrDefault())?.Id;
        Refresh();
        ShowInfo(null);
        IsFocused = true;
    }

    private TreeView NewTree(int width, int height)
    {
        TreeView tree = new(width, height);
        tree.HoverChanged += node => ShowInfo(node?.Tag);
        return tree;
    }

    private static TabItem NewTab(string header, TreeView list)
    {
        Panel panel = new(list.Width, list.Height + 2);
        panel.Add(list);
        return new TabItem(header, panel);
    }

    /// <summary>
    /// Runs a change, shows why it was refused if it was, and builds both sides again.
    /// </summary>
    /// <param name="change">returns the reason, or null if it worked</param>
    private void Do(Func<string> change)
    {
        message.DisplayText = change() ?? "";
        Refresh();
    }

    private void Do(Action change) => Do(() => { change(); return null; });

    private void Select(Character character) => Do(() => { selectedId = character.Id; });

    private void JoinOrLeave()
    {
        if (Selected is not Character character) return;

        if (Party.IsMember(character.Id)) Do(() => Party.Leave(character.Id));
        else Do(() => Party.Join(character.Id));
    }

    private void Refresh()
    {
        partyTree.SetNodes(
        [
            CharacterBranch("party", $"Members ({Party.MemberIds.Count}/{Party.MAX_MEMBERS})", Party.Members),
            CharacterBranch("reserve", $"Reserve ({Party.Reserve.Count()})", Party.Reserve),
        ]);

        itemList.SetNodes(StashList(Party.Stash.Items, IdDictionary.Item, i => i.Name, i => i.Glyph, i => i.Colour, _ => UnitClass.NONE,
            id => Selected.PackItem(id, Party.Stash)));
        weaponList.SetNodes(StashList(Party.Stash.Weapons, IdDictionary.Weapon, w => w.Name, w => w.Glyph, _ => Color.White, w => w.UsableBy,
            id => Selected.EquipWeapon(id, Party.Stash)));
        gearList.SetNodes(StashList(Party.Stash.Gear, IdDictionary.Gear, g => g.Name, g => g.Glyph, _ => Color.White, g => g.UsableBy,
            id => Selected.EquipGear(id, Party.Stash)));
        spellList.SetNodes(LearnedSpells());

        joinButton.IsEnabled = Selected is not null;
        joinButton.Text = Selected is not null && Party.IsMember(selectedId) ? "Move to reserve" : "Add to party";
    }

    // LEFT SIDE

    private TreeNode CharacterBranch(string key, string title, IEnumerable<Character> characters) => new(key, title, Color.Yellow)
    {
        Children = characters.Select(CharacterNode).ToList()
    };

    private TreeNode CharacterNode(Character character)
    {
        Loadout loadout = character.Loadout;
        Stash stash = Party.Stash;

        List<ISpell> alwaysThere = character.Learned.Select(IdDictionary.Spell).Where(s => !Character.NeedsSlot(s)).ToList();

        return new TreeNode(character.Id, character.Name, Color.White)
        {
            RightText = $"{character.Class} Lv {character.Level}",
            Glyph = character.Glyph,
            GlyphColour = character.Colour,
            Highlighted = character.Id == selectedId,
            StartCollapsed = character.Id != selectedId, // everyone open is a lot to scroll through
            Click = () => Select(character),
            RightClick = mouse => OpenWindow(new ContextMenu(mouse,
                ("More info", () => OpenWindow(new CharacterInfoWindow(character))))),
            Tag = character,
            Children =
            [
                Branch("weapon", "Weapon", loadout.Weapon is null ? [] : [WeaponNode(character, IdDictionary.Weapon(loadout.Weapon))]),
                GearBranch(character, "armour", "Armour", loadout.Armour, character.ArmourSlots),
                GearBranch(character, "accessories", "Accessories", loadout.Accessories, character.AccessorySlots),
                Branch("skills", "Skills", alwaysThere.Select(s => new TreeNode(s.Id, s.Name, Color.LightGray) { Tag = s })),
                Branch("spells", $"Spells ({loadout.Spells.Count}/{character.SpellSlots})", loadout.Spells.Select(IdDictionary.Spell).Select(s =>
                    new TreeNode(s.Id, s.Name, Color.White) { Tag = s, Click = () => Do(() => character.DropSpell(s.Id)) })),
                Branch("bag", "Bag", loadout.Items.Counts.OrderBy(pair => pair.Key).Select(pair =>
                {
                    Item item = IdDictionary.Item(pair.Key);
                    return new TreeNode(pair.Key, $"{item.Name} x{pair.Value}", Color.White)
                    {
                        Glyph = item.Glyph,
                        GlyphColour = item.Colour,
                        Tag = item,
                        Click = () => Do(() => { character.UnpackItem(pair.Key, stash); })
                    };
                })),
            ]
        };
    }

    private TreeNode WeaponNode(Character character, Weapon weapon) => new(weapon.Id, weapon.Name, Color.White)
    {
        Glyph = weapon.Glyph,
        Tag = weapon,
        Click = () => Do(() => character.UnequipWeapon(Party.Stash))
    };

    private TreeNode GearBranch(Character character, string key, string title, List<string> worn, int slots)
        => Branch(key, $"{title} ({worn.Count}/{slots})", worn.Select(IdDictionary.Gear).Select(gear => new TreeNode(gear.Id, gear.Name, Color.White)
        {
            Glyph = gear.Glyph,
            Tag = gear,
            Click = () => Do(() => character.UnequipGear(gear.Id, Party.Stash))
        }));

    // one part of a loadout, with something in it even when there's nothing, so it still looks like a branch
    private static TreeNode Branch(string key, string title, IEnumerable<TreeNode> children)
    {
        List<TreeNode> nodes = children.ToList();
        if (nodes.Count == 0) nodes.Add(new TreeNode("empty", "empty", Color.DimGray));
        return new TreeNode(key, title, Color.Gray) { Children = nodes };
    }

    // RIGHT SIDE

    /// <summary>
    /// One row for each kind of thing in the pile. Things the picked character's class can't use are dark, a click still says why.
    /// </summary>
    /// <param name="give">gives one to the picked character. Returns why not, or null</param>
    private List<TreeNode> StashList<T>(Pile pile, Func<string, T> make, Func<T, string> name, Func<T, char> glyph, Func<T, Color> colour,
        Func<T, UnitClass> usableBy, Func<string, string> give)
    {
        List<TreeNode> nodes = pile.Counts
            .Select(pair => (Id: pair.Key, Count: pair.Value, Thing: make(pair.Key)))
            .OrderBy(row => name(row.Thing))
            .Select(row =>
            {
                bool usable = Selected is not null && Selected.Class.CanUse(usableBy(row.Thing));
                return new TreeNode(row.Id, $"{name(row.Thing)} x{row.Count}", usable ? Color.White : Color.DimGray)
                {
                    Glyph = glyph(row.Thing),
                    GlyphColour = usable ? colour(row.Thing) : Color.DimGray,
                    Tag = row.Thing,
                    Click = () => Do(() => Selected is null ? "Pick a character first." : give(row.Id))
                };
            })
            .ToList();

        return OrNothing(nodes, "Nothing in the stash.");
    }

    private List<TreeNode> LearnedSpells()
    {
        if (Selected is not Character character) return [];

        List<TreeNode> nodes = character.Learned.Select(IdDictionary.Spell).Where(Character.NeedsSlot)
            .Select(spell => new TreeNode(spell.Id, spell.Name, character.Loadout.Spells.Contains(spell.Id) ? Color.DimGray : Color.White)
            {
                Tag = spell,
                Click = () => Do(() => character.PickSpell(spell.Id))
            })
            .ToList();

        return OrNothing(nodes, $"{character.Name} hasn't learned any spells.");
    }

    private static List<TreeNode> OrNothing(List<TreeNode> nodes, string text)
        => nodes.Count > 0 ? nodes : [new TreeNode("nothing", text, Color.DimGray)];

    // INFO

    private void ShowInfo(object thing)
    {
        (string title, string description, string details) = thing switch
        {
            Character c => (c.Name, $"HP {c.MaxHp}  MP {c.MaxMp}  SP {c.MaxSp}  DEF {c.Def}  RES {c.Res}%  Speed {c.Speed}", $"Class: {c.Class}"),
            Item i => (i.Name, i.Description, i.Manufacturer),
            Weapon w => (w.Name, w.Description, $"{w.Damage} dmg, class: {w.UsableBy.UsableByText()}"),
            Gear g => (g.Name, g.Description, $"{g.Slot}, class: {g.UsableBy.UsableByText()}"),
            ISpell s => (s.Name, s.Description, $"{s.Type}, cost: {(s.Costs.Count > 0 ? string.Join(", ", s.Costs.Select(c => $"{c.Amount} {c.Type}")) : "free")}"),
            _ => (null, "Click character name and arrow for details. Right click it for more. Click item to equip or remove from selected character.", null)
        };

        info.Surface.Clear();

        int y = 0;
        Write(title, Color.Yellow);
        Write(description, Color.White);
        Write(details, Color.Gray);

        void Write(string text, Color colour)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            foreach (string line in text.WordWrap(info.Surface.Width - 2))
            {
                if (y >= info.Surface.Height) return;
                info.Surface.Print(1, y++, line, colour);
            }
        }
    }

    // WINDOWS

    // Closed fires from inside the window's own Hide, so they get disposed later in Update, same as in CombatScene
    private readonly List<Window> closedWindows = new();

    private void OpenWindow(Window window)
    {
        window.Closed += (s, e) =>
        {
            closedWindows.Add(window);
            IsFocused = true; // or Esc stops working
        };
        window.Show(true);
    }

    public override void Update(TimeSpan delta)
    {
        base.Update(delta);

        foreach (Window window in closedWindows)
            DisposeTree(window);
        closedWindows.Clear();
    }

    // Esc and the button wipe back to the game menu
    protected override void Exit() => manager.PopScene(new WipeTransition());
}
