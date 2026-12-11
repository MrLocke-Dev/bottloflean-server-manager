// Info Panel test by Bottle Of Lean: background image, menu highlight image, live menu text (style A).
// Type /infotest in game. Click a menu item to move the highlight. Click outside the panel to close.
using System.Collections.Generic;
using System.Globalization;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Info Panel Test", "Bottle Of Lean", "0.2.0")]
    public class InfoPanelTest : RustPlugin
    {
        // Images are hosted in the ui folder of the GitHub repo.
        private const string ImgBase = "https://raw.githubusercontent.com/MrLocke-Dev/bottloflean-server-manager/main/ui/";
        private const string Bg = ImgBase + "info_panel_bg.png";
        private const string Highlight = ImgBase + "menu_highlight.png";
        private const string HomeLayer = ImgBase + "home_layer.png";
        private const string BtnGo = ImgBase + "btn_tile_go.png";
        private const string BtnGhost = ImgBase + "btn_tile_ghost.png";
        private const string BtnReport = ImgBase + "btn_report.png";
        private const string BtnClose = ImgBase + "btn_close.png";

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

        [ConsoleCommand("ipt.report")]
        private void CcReport(ConsoleSystem.Arg arg) { var p = arg.Player(); if (p != null) p.ChatMessage("Report a player: coming in a later step."); }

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


            // Bottom buttons (on every page)
            Img(c, w, BtnReport, 10, 527, 200, 36); Label(c, w, "Report a player", 14, 10, 527, 200, 36, "#FFE3DA", TextAnchor.MiddleCenter);
            Click(c, w, "ipt.report", 10, 527, 200, 36);
            Img(c, w, BtnClose, 929, 527, 90, 36); Label(c, w, "Close", 14, 929, 527, 90, 36, "#F6F1E4", TextAnchor.MiddleCenter);
            Click(c, w, "ipt.close", 929, 527, 90, 36);

            if (sel == 0) DrawHome(c, w, p);

            CuiHelper.DestroyUi(p, Ui);
            CuiHelper.AddUi(p, c);
        }

        private void DrawHome(CuiElementContainer c, string w, BasePlayer p)
        {
            Img(c, w, HomeLayer, 0, 0, 1040, 580);
            Label(c, w, ("Welcome, " + p.displayName).ToUpper(), 34, 245, 16, 760, 42, "#E3D9C6");
            Label(c, w, "2x gather, active admins and a fresh map every Thursday. Here's everything you need to get going.", 14, 245, 58, 774, 22, "#D6CCB8", TextAnchor.MiddleLeft, "robotocondensed-regular.ttf");
            var info = new[] { new[] { "GATHER RATE", "2x" }, new[] { "MAX TEAM", "4 players" }, new[] { "MAP WIPE", "Thursdays 19:00" }, new[] { "BP WIPE", "Monthly" } };
            const float x0 = 245f, cw = 774f; float bw = (cw - 30f) / 4f, tw = (cw - 24f) / 3f;
            for (int i = 0; i < 4; i++)
            {
                var x = x0 + i * (bw + 10f);
                Label(c, w, info[i][0], 11, x + 12, 100, bw - 20, 18, "#A99F8E");
                Label(c, w, info[i][1], 20, x + 12, 122, bw - 20, 32, "#E3D9C6");
            }
            var tiles = new[]
            {
                new[] { "RULES", "No cheating, scripting or exploiting bugs.", "5 rules", "Read the rules", "1", "ghost" },
                new[] { "KITS", "Your Starter kit is ready to claim.", "4 kits", "Claim starter kit", "2", "go" },
                new[] { "SHOP", "You have 1,250 coins.", "12 items", "Open shop", "3", "ghost" },
            };
            for (int i = 0; i < 3; i++)
            {
                var t = tiles[i]; var x = x0 + i * (tw + 12f);
                Label(c, w, t[0], 18, x + 24, 179, tw - 30, 40, "#E3D9C6");
                Label(c, w, t[1], 15, x + 14, 226, tw - 28, 60, "#E3D9C6", TextAnchor.UpperLeft, "robotocondensed-regular.ttf");
                Label(c, w, t[2], 12, x + 14, 296, tw - 28, 20, "#8A8172", TextAnchor.MiddleLeft, "robotocondensed-regular.ttf");
                Img(c, w, t[5] == "go" ? BtnGo : BtnGhost, x + 14, 458, tw - 28, 36);
                Label(c, w, t[3], 14, x + 14, 458, tw - 28, 36, t[5] == "go" ? "#F6F1E4" : "#E3D9C6", TextAnchor.MiddleCenter);
                Click(c, w, "ipt.page " + t[4], x + 14, 458, tw - 28, 36);
            }
        }

        private static void Img(CuiElementContainer c, string parent, string url, float x, float y, float w, float h)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiRawImageComponent { Url = url, Color = "1 1 1 1" }, At(x, y, w, h) } });
        private static void Label(CuiElementContainer c, string parent, string text, int size, float x, float y, float w, float h, string col, TextAnchor align = TextAnchor.MiddleLeft, string font = "robotocondensed-bold.ttf")
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = align, Color = Hex(col) }, At(x, y, w, h) } });
        private static void Click(CuiElementContainer c, string parent, string cmd, float x, float y, float w, float h)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, At(x, y, w, h) } });

        private static string Hex(string hex)
        {
            Color col; ColorUtility.TryParseHtmlString(hex, out col);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} 1", col.r, col.g, col.b);
        }
    }
}
