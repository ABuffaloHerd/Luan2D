using SadConsole.UI.Controls;

namespace LuanSC.Scenes.Controls;

/// <summary>
/// One row of a TreeView, and the rows under it.
/// </summary>
/// <param name="key">Names this row among its siblings, e.g. an ID. The tree remembers what's collapsed by the path of keys,
/// so keep it the same when the tree is rebuilt. Don't put a count in it.</param>
public sealed class TreeNode(string key, string text, Color colour)
{
    public string Key { get; } = key;
    public string Text { get; } = text;
    public Color Colour { get; } = colour;

    /// <summary>
    /// Drawn in front of the text in its own colour. 0 for none.
    /// </summary>
    public char Glyph { get; init; }
    public Color GlyphColour { get; init; } = Color.White;

    /// <summary>
    /// Drawn at the right edge, in the colour of the text. Null for none. Text is cut short if there isn't room for both.
    /// </summary>
    public string RightText { get; init; }

    /// <summary>
    /// Draws the row on a lighter background, e.g. for the one that's picked.
    /// </summary>
    public bool Highlighted { get; init; }

    /// <summary>
    /// Starts collapsed, until the player opens it.
    /// </summary>
    public bool StartCollapsed { get; init; }

    /// <summary>
    /// What a click on the row does. Null opens and closes the branch. The arrow in front always does that.
    /// </summary>
    public Action Click { get; init; }

    /// <summary>
    /// What a right click on the row does, e.g. open a ContextMenu. Gets the mouse position in cells from the corner of the screen.
    /// </summary>
    public Action<Point> RightClick { get; init; }

    /// <summary>
    /// Whatever the row stands for. The tree doesn't look at it, it's for the HoverChanged handler.
    /// </summary>
    public object Tag { get; init; }

    public List<TreeNode> Children { get; init; } = new();
}

/// <summary>
/// A scrolling tree with branches that open and close. Works as a plain clickable list too, when no row has children.
/// To change anything, build the rows again and call SetNodes. What's open and the scroll position stay as they were.
/// </summary>
public class TreeView : ControlBase
{
    private const int INDENT = 2;
    private const int SCROLL_STEP = 3;

    // IBM font (code page 437)
    private const char ARROW_OPEN = (char)31, ARROW_CLOSED = (char)16, ARROW_UP = (char)30, ARROW_DOWN = (char)31;

    private sealed record Row(TreeNode Node, string Path, int Depth);

    private IReadOnlyList<TreeNode> roots = [];

    // by path. Branches not in here are as StartCollapsed says
    private readonly Dictionary<string, bool> open = new();

    private readonly List<Row> rows = new(); // the ones that aren't inside a closed branch
    private int scroll;                      // the row at the top
    private Point? mouse;                    // null when it's not over the tree
    private TreeNode hovered;

    /// <summary>
    /// The mouse is on a different row now. Null when it's on none.
    /// </summary>
    public event Action<TreeNode> HoverChanged;

    public TreeView(int width, int height) : base(width, height)
    {
        TabStop = false;
    }

    public void SetNodes(IEnumerable<TreeNode> nodes)
    {
        roots = nodes.ToList();
        Rebuild();
    }

    private void Rebuild()
    {
        rows.Clear();
        foreach (TreeNode root in roots)
            AddRows(root, "", 0);

        ScrollTo(scroll); // there may be fewer rows now
    }

    private void AddRows(TreeNode node, string parent, int depth)
    {
        Row row = new(node, $"{parent}/{node.Key}", depth);
        rows.Add(row);

        if (!IsOpen(row)) return;
        foreach (TreeNode child in node.Children)
            AddRows(child, row.Path, depth + 1);
    }

    private bool IsOpen(Row row) => open.TryGetValue(row.Path, out bool isOpen) ? isOpen : !row.Node.StartCollapsed;

    private void Toggle(Row row)
    {
        open[row.Path] = !IsOpen(row);
        Rebuild();
    }

    private void ScrollTo(int top)
    {
        scroll = Math.Clamp(top, 0, Math.Max(0, rows.Count - Height));
        IsDirty = true;
        UpdateHover(); // other rows are under the mouse now
    }

    private bool CanScrollUp => scroll > 0;
    private bool CanScrollDown => scroll + Height < rows.Count;

    // the last column is only for the scroll arrows
    private bool IsOnArrow(Point cell, out int direction)
    {
        direction = 0;
        if (cell.X != Width - 1) return false;

        if (cell.Y == 0 && CanScrollUp) direction = -1;
        else if (cell.Y == Height - 1 && CanScrollDown) direction = 1;
        return direction != 0;
    }

    private Row RowAt(Point? cell)
    {
        if (cell is not Point p || p.X < 0 || p.X >= Width - 1 || p.Y < 0 || p.Y >= Height) return null;

        int index = scroll + p.Y;
        return index < rows.Count ? rows[index] : null;
    }

    private void UpdateHover()
    {
        TreeNode now = RowAt(mouse)?.Node;
        if (now == hovered) return;

        hovered = now;
        IsDirty = true;
        HoverChanged?.Invoke(hovered);
    }

    protected override void OnMouseIn(ControlMouseState state)
    {
        base.OnMouseIn(state);
        mouse = state.MousePosition;

        // positive is down, same as SadConsole's own scroll bars
        int wheel = Math.Sign(state.OriginalMouseState.Mouse.ScrollWheelValueChange);
        if (wheel != 0) ScrollTo(scroll + wheel * SCROLL_STEP);
        else UpdateHover();
    }

    protected override void OnMouseExit(ControlMouseState state)
    {
        base.OnMouseExit(state);
        mouse = null;
        UpdateHover();
    }

    protected override void OnLeftMouseClicked(ControlMouseState state)
    {
        base.OnLeftMouseClicked(state);

        if (IsOnArrow(state.MousePosition, out int direction))
        {
            ScrollTo(scroll + direction * SCROLL_STEP);
            return;
        }

        if (RowAt(state.MousePosition) is not Row row) return;

        bool onMarker = state.MousePosition.X / INDENT == row.Depth;
        bool isBranch = row.Node.Children.Count > 0;

        if (isBranch && (onMarker || row.Node.Click is null)) Toggle(row);
        else row.Node.Click?.Invoke(); // may call SetNodes, so nothing after this
    }

    protected override void OnRightMouseClicked(ControlMouseState state)
    {
        base.OnRightMouseClicked(state);
        RowAt(state.MousePosition)?.Node.RightClick?.Invoke(state.OriginalMouseState.WorldCellPosition);
    }

    public override void UpdateAndRedraw(TimeSpan time)
    {
        if (!IsDirty) return;

        SadConsole.UI.Colors theme = FindThemeColors();
        RefreshThemeStateColors(theme);

        Color normal = theme.ControlHostBackground;
        Surface.DefaultBackground = normal;
        Surface.Clear();

        for (int y = 0; y < Height && scroll + y < rows.Count; y++)
        {
            Row row = rows[scroll + y];
            TreeNode node = row.Node;
            Color background = node == hovered ? Color.DarkSlateGray : node.Highlighted ? Color.DimGray : normal;

            for (int column = 0; column < Width - 1; column++)
                Surface.SetBackground(column, y, background);

            // the right side first, the rest gets the room that's left
            int end = Width - 1;
            if (!string.IsNullOrEmpty(node.RightText))
            {
                int right = Math.Max(0, end - node.RightText.Length);
                int start = right;
                Print(ref start, y, node.RightText, end, node.Colour, background);
                end = Math.Max(0, right - 1); // a gap between the two
            }

            int x = row.Depth * INDENT;
            if (node.Children.Count > 0)
                Print(ref x, y, $"{(IsOpen(row) ? ARROW_OPEN : ARROW_CLOSED)} ", end, Color.Gray, background);
            else
                x += INDENT; // lines up with the branches next to it

            if (node.Glyph != 0)
                Print(ref x, y, $"{node.Glyph} ", end, node.GlyphColour, background);

            Print(ref x, y, node.Text, end, node.Colour, background);
        }

        if (CanScrollUp) Surface.SetGlyph(Width - 1, 0, ARROW_UP, Color.Yellow);
        if (CanScrollDown) Surface.SetGlyph(Width - 1, Height - 1, ARROW_DOWN, Color.Yellow);

        IsDirty = false;
    }

    // cuts the text off before the end column, and moves x past it
    private void Print(ref int x, int y, string text, int end, Color colour, Color background)
    {
        int room = end - x;
        if (room <= 0) return;
        if (text.Length > room) text = text[..room];

        Surface.Print(x, y, text, colour, background);
        x += text.Length;
    }
}
