// Info Panel test by Bottle Of Lean: background image, menu highlight image, live menu text (style A).
// Type /infotest in game. Click a menu item to move the highlight. Click outside the panel to close.
using System.Collections.Generic;
using System.Globalization;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Info Panel Test", "Bottle Of Lean", "0.1.0")]
    public class InfoPanelTest : RustPlugin
    {
        // Images are hosted in the ui folder of the GitHub repo.
        private const string ImgBase = "https://raw.githubusercontent.com/MrLocke-Dev/bottloflean-server-manager/main/ui/";
        private const string Bg = ImgBase + "info_panel_bg.png";
        private const string Highlight = ImgBase + "menu_highlight.png";

        private const string Ui = "IPT.Root";
        private static readonly string[] Pages = { "Home", "Rules", "Kits", "Shop", "Clans", "Teleport", "Server info", "Links" };
        private readonly Dictionary<ulong, int> selected = new Dictionary<ulong, int>();

        [ChatCommand("infotest")]
        private void CmdOpen(BasePlayer player, string command, string[] args) => Draw(player);

        [ConsoleCommand("ipt.page")]
        private void CcPage(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); int i;
            if (p == null || !int.TryParse(arg.GetString(0), out i)) return;
            selected[p.userID] = Mathf.Clamp(i, 0, Pages.Length - 1);
            Draw(p);
        }

        [ConsoleCommand("ipt.close")]
        private void CcClose(ConsoleSystem.Arg arg) { var p = arg.Player(); if (p != null) CuiHelper.DestroyUi(p, Ui); }

        private void Unload() { foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, Ui); }

        // Positions are in panel pixels (1040 x 580), measured from the panel's top-left corner.
        private static CuiRectTransformComponent At(float x, float y, float w, float h) => new CuiRectTransformComponent
        {
            AnchorMin = "0 1", AnchorMax = "0 1",
            OffsetMin = string.Format(CultureInfo.InvariantCulture, "{0} {1}", x, -(y + h)), OffsetMax = string.Format(CultureInfo.InvariantCulture, "{0} {1}", x + w, -y)
        };

        private void Draw(BasePlayer p)
        {
            int sel; selected.TryGetValue(p.userID, out sel);
            var c = new CuiElementContainer();

            // Dimmed backdrop: clicking it closes the panel (temporary until the Close button is designed).
            c.Add(new CuiElement { Name = Ui, Parent = "Overlay", Components = {
                new CuiImageComponent { Color = "0 0 0 0.45", Material = "assets/content/ui/uibackgroundblur.mat" },
                new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" },
                new CuiNeedsCursorComponent() } });
            c.Add(new CuiElement { Parent = Ui, Components = {
                new CuiButtonComponent { Command = "ipt.close", Color = "0 0 0 0" },
                new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } } });

            // Panel background image
            var w = Ui + ".w";
            c.Add(new CuiElement { Name = w, Parent = Ui, Components = {
                new CuiRawImageComponent { Url = Bg, Color = "1 1 1 1" },
                new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-520 -290", OffsetMax = "520 290" } } });

            // Server name next to the red mark
            c.Add(new CuiElement { Parent = w, Components = {
                new CuiTextComponent { Text = ConVar.Server.hostname.ToUpper(), FontSize = 19, Font = "robotocondensed-bold.ttf", Align = TextAnchor.MiddleLeft, Color = Hex("#E3D9C6") },
                At(32, 16, 180, 30) } });

            // Menu: highlight image behind the selected row, then live text, then a click area per row
            c.Add(new CuiElement { Parent = w, Components = { new CuiRawImageComponent { Url = Highlight, Color = "1 1 1 1" }, At(10, 60 + sel * 38, 200, 36) } });
            for (int i = 0; i < Pages.Length; i++)
            {
                var y = 60 + i * 38;
                c.Add(new CuiElement { Parent = w, Components = {
                    new CuiTextComponent { Text = Pages[i], FontSize = 15, Font = "robotocondensed-bold.ttf", Align = TextAnchor.MiddleLeft, Color = Hex(i == sel ? "#F3EBDD" : "#A99F8E") },
                    At(24, y, 180, 36) } });
                c.Add(new CuiElement { Parent = w, Components = { new CuiButtonComponent { Command = $"ipt.page {i}", Color = "0 0 0 0" }, At(10, y, 200, 36) } });
            }

            CuiHelper.DestroyUi(p, Ui);
            CuiHelper.AddUi(p, c);
        }

        private static string Hex(string hex)
        {
            Color col; ColorUtility.TryParseHtmlString(hex, out col);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} 1", col.r, col.g, col.b);
        }
    }
}
