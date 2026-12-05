using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PluginCore
{
    /// <summary>
    /// Optional plugin capability for contributing row actions to supported editor views.
    /// Existing plugins do not need to implement this interface.
    /// </summary>
    public interface IPluginGridActionProvider
    {
        IEnumerable<PluginGridAction> GetGridActions(Type rowType);
    }

    public sealed class PluginGridAction
    {
        public string Key { get; init; }
        public string Caption { get; init; }
        public string ToolTip { get; init; }
        public Image Image { get; init; }
        public Func<object, bool> CanExecute { get; init; }
        public Action<PluginGridActionContext> Execute { get; init; }
    }

    public sealed class PluginGridActionContext
    {
        public object Row { get; }
        public IWin32Window Owner { get; }

        public PluginGridActionContext(object row, IWin32Window owner)
        {
            Row = row;
            Owner = owner;
        }
    }

    public static class PluginGridActionRegistry
    {
        public static IReadOnlyList<(IPluginStart Plugin, PluginGridAction Action)> GetActions(Type rowType)
        {
            List<(IPluginStart Plugin, PluginGridAction Action)> result = new List<(IPluginStart, PluginGridAction)>();

            foreach (IPluginStart plugin in PluginLoader.Instance.Plugins.ToArray())
            {
                if (plugin.Type is not IPluginGridActionProvider provider) continue;

                IEnumerable<PluginGridAction> actions;
                try
                {
                    actions = provider.GetGridActions(rowType) ?? Enumerable.Empty<PluginGridAction>();
                }
                catch (Exception ex)
                {
                    plugin.LogMessage($"Unable to load grid actions for {rowType.Name}: {ex}");
                    continue;
                }

                foreach (PluginGridAction action in actions)
                {
                    if (action != null && !string.IsNullOrWhiteSpace(action.Key) && action.Execute != null)
                        result.Add((plugin, action));
                }
            }

            return result;
        }
    }
}
