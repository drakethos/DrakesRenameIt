using DrakeModsLibs.UI;
using DrakeRenameit.UI.Toolkit;

namespace DrakeRenameit.UI;

/// <summary>
/// The Paper tab the tab host talks to (<see cref="Show"/>, <see cref="Hide"/>, <see cref="TabId"/>): the Paper window in the
/// suite's UI Toolkit look (<see cref="PaperWorkshopPanel"/>).
/// </summary>
internal static class PaperTabPanel
{
    public const string TabId = "renameit.paper";

    /// <summary>The tab host opened the Paper tab for <paramref name="ctx"/>'s item.</summary>
    internal static void Show(DrakeTabPageContext ctx) => PaperWorkshopPanel.Show(ctx);

    /// <summary>Tab host switching away (or the wall session ending): hide without ending the host session.</summary>
    internal static void Hide() => PaperWorkshopPanel.Hide();

    /// <summary>User dismissed the Paper panel: end the tab-host / wall session.</summary>
    internal static void CloseAndEndHost()
    {
        Hide();
        DrakeTabHost.Close();
    }
}
