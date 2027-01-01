using SadConsole.Input;
using SadConsole.UI;

namespace LuanSC.Scenes.Controls;

/// <summary>
/// A small menu at the mouse. Picking an entry, clicking anywhere else or Esc closes it.
/// </summary>
/// <remarks>
/// SadConsole has no context menu, this is a modal Window with a TreeView as the list.
/// Like any other window, whoever opens it has to dispose it after Closed and take the focus back.
/// </remarks>
public class ContextMenu : Window
{
    /// <param name="position">where its corner goes, in cells. Moved if the menu would hang off the screen.</param>
    /// <param name="entries">The menu is already closed when the action runs, so it can open a window of its own.</param>
    public ContextMenu(Point position, params (string Text, Action Click)[] entries)
        : base(entries.Max(e => e.Text.Length) + 6, entries.Length + 2) // the border, the list's indent and its scroll column
    {
        CanDrag = false;
        CloseOnEscKey = true;
        Title = "";

        TreeView list = new(Width - 2, Height - 2) { Position = new(1, 1) };
        list.SetNodes(entries.Select(entry => new TreeNode(entry.Text, entry.Text, Color.White)
        {
            Click = () =>
            {
                Hide();
                entry.Click();
            }
        }));
        Controls.Add(list);

        Position = new(
            Math.Clamp(position.X, 0, GameSettings.GAME_WIDTH - Width),
            Math.Clamp(position.Y, 0, GameSettings.GAME_HEIGHT - Height));
    }

    public override bool ProcessMouse(MouseScreenObjectState state)
    {
        // it's modal, so it hears about clicks outside of it too
        if (IsVisible && !state.IsOnScreenObject && (state.Mouse.LeftClicked || state.Mouse.RightClicked))
        {
            Hide();
            return true;
        }

        return base.ProcessMouse(state);
    }
}
