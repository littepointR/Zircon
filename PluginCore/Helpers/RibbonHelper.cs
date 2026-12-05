using System;
using System.Drawing;
using System.Windows.Forms;

namespace PluginCore.Helpers
{
    public static class RibbonHelper
    {
        public static ToolStripMenuItem AddGroup(IPluginStart start, ToolStripDropDownItem parentMenu, string title)
        {
            ToolStripMenuItem group = new ToolStripMenuItem
            {
                Name = $"{start.Name}Group",
                Text = title
            };

            parentMenu?.DropDownItems.Add(group);
            return group;
        }

        public static ToolStripMenuItem AddButton(IPluginStart start, ToolStripMenuItem group, string caption, Image largeIcon, EventHandler clickHandler)
        {
            ToolStripMenuItem button = new ToolStripMenuItem
            {
                Text = caption,
                Image = largeIcon,
                Name = $"{start.Name}{caption.Replace(" ", "")}"
            };

            if (clickHandler != null)
                button.Click += clickHandler;

            group?.DropDownItems.Add(button);
            return button;
        }
    }
}
