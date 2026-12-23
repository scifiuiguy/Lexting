using System;
using System.Drawing;
using System.Windows.Forms;

namespace LextingBackgroundService
{
    static class AppIcon
    {
        public static Icon Load()
        {
            try
            {
                var extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null)
                    return extracted;
            }
            catch (Exception)
            {
            }
            return SystemIcons.Application;
        }
    }
}
