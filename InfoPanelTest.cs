// Info Panel test by Bottle Of Lean
// Background and buttons are images (hosted in the repo's ui folder); all words are live text.
// /infotest opens it. Admins get "Edit page": every word on the page becomes editable, then Save.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Oxide.Core;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Info Panel Test", "Bottle Of Lean", "0.3.0")]
    public class InfoPanelTest : RustPlugin
    {
        private const string ImgBase = "https://raw.githubusercontent.com/MrLocke-Dev/bottloflean-server-manager/main/ui/";
        private const string Bg = ImgBase + "info_panel_bg.png";
        private const string HomeLayer = ImgBase + "home_layer.png";
        private const string BtnGo = ImgBase + "btn_tile_go.png";
        private const string BtnGhost = ImgBase + "btn_tile_ghost.png";
        private const string BtnReport = ImgBase + "btn_report.png";
        private const string BtnClose = ImgBase + "btn_close.png";
        private const string PermEdit = "infopaneltest.edit";

        private const string Ui = "IPT.Root", W = Ui + ".w", Menu = Ui + ".menu", Page = Ui + ".page", Bar = Ui + ".bar";
        private const int PageCount = 8;

        // ---------- Text: defaults, saved text and each admin's unsaved edits ----------
        private static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
        {
            ["menu.0"] = "Home", ["menu.1"] = "Rules", ["menu.2"] = "Kits", ["menu.3"] = "Shop",
            ["menu.4"] = "Clans", ["menu.5"] = "Teleport", ["menu.6"] = "Server info", ["menu.7"] = "Links",
            ["home.title"] = "Welcome, {player}",
            ["home.sub"] = "2x gather, active admins and a fresh map every Thursday. Here's everything you need to get going.",
            ["home.info.0.label"] = "GATHER RATE", ["home.info.0.value"] = "2x",
            ["home.info.1.label"] = "MAX TEAM", ["home.info.1.value"] = "4 players",
            ["home.info.2.label"] = "MAP WIPE", ["home.info.2.value"] = "Thursdays 19:00",
            ["home.info.3.label"] = "BP WIPE", ["home.info.3.value"] = "Monthly",
            ["home.tile.0.title"] = "RULES", ["home.tile.0.desc"] = "No cheating, scripting or exploiting bugs.", ["home.tile.0.note"] = "5 rules", ["home.tile.0.btn"] = "Read the rules",
            ["home.tile.1.title"] = "KITS", ["home.tile.1.desc"] = "Your Starter kit is ready to claim.", ["home.tile.1.note"] = "4 kits", ["home.tile.1.btn"] = "Claim starter kit",
            ["home.tile.2.title"] = "SHOP", ["home.tile.2.desc"] = "You have 1,250 coins.", ["home.tile.2.note"] = "12 items", ["home.tile.2.btn"] = "Open shop",
            ["bar.report"] = "Report a player", ["bar.close"] = "Close",
        };
        private Dictionary<string, string> saved = new Dictionary<string, string>();
        private readonly Dictionary<ulong, Dictionary<string, string>> drafts = new Dictionary<ulong, Dictionary<string, string>>();
        private readonly Dictionary<ulong, int> selected = new Dictionary<ulong, int>();

        private void Init()
        {
            permission.RegisterPermission(PermEdit, this);
            saved = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<string, string>>(Name) ?? new Dictionary<string, string>();
        }
        private void Unload() { foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, Ui); }

        private bool CanEdit(BasePlayer p) => p.IsAdmin || permission.UserHasPermission(p.UserIDString, PermEdit);
        private bool Editing(BasePlayer p) => drafts.ContainsKey(p.userID);
        private string Raw(BasePlayer p, string key)
        {
            Dictionary<string, string> d; string v;
            if (drafts.TryGetValue(p.userID, out d) && d.TryGetValue(key, out v)) return v;
            if (saved.TryGetValue(key, out v)) return v;
            return Defaults.TryGetValue(key, out v) ? v : key;
        }
        private string Shown(BasePlayer p, string key) => Raw(p, key).Replace("{player}", p.displayName);

        // ---------- Commands ----------
        [ChatCommand("infotest")]
        private void CmdOpen(BasePlayer player, string command, string[] args) => Open(player);

        [ConsoleCommand("ipt.page")]
        private void CcPage(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); int i;
            if (p == null || !int.TryParse(arg.GetString(0), out i)) return;
            i = Mathf.Clamp(i, 0, PageCount - 1);
            int old; selected.TryGetValue(p.userID, out old); selected[p.userID] = i;
            if (i != old) DrawPage(p);
            DrawMenu(p);
        }
        [ConsoleCommand("ipt.report")]
        private void CcReport(ConsoleSystem.Arg arg) { var p = arg.Player(); if (p != null) p.ChatMessage("Report a player: coming in a later step."); }
        [ConsoleCommand("ipt.close")]
        private void CcClose(ConsoleSystem.Arg arg) { var p = arg.Player(); if (p == null) return; drafts.Remove(p.userID); CuiHelper.DestroyUi(p, Ui); }

        [ConsoleCommand("ipt.edit")]
        private void CcEdit(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !CanEdit(p)) return;
            var what = arg.GetString(0);
            if (what == "start") drafts[p.userID] = new Dictionary<string, string>();
            else if (what == "cancel") drafts.Remove(p.userID);
            else if (what == "save")
            {
                Dictionary<string, string> d;
                if (drafts.TryGetValue(p.userID, out d)) foreach (var kv in d) { if (Defaults.ContainsKey(kv.Key) && kv.Value == Defaults[kv.Key]) saved.Remove(kv.Key); else saved[kv.Key] = kv.Value; }
                Interface.Oxide.DataFileSystem.WriteObject(Name, saved);
                drafts.Remove(p.userID); p.ChatMessage("Info Panel text saved.");
            }
            else if (what == "reset")
            {
                Dictionary<string, string> d; if (!drafts.TryGetValue(p.userID, out d)) return;
                int sel; selected.TryGetValue(p.userID, out sel);
                var prefix = sel == 0 ? "home." : "page" + sel + ".";
                foreach (var k in Defaults.Keys.Where(k => k.StartsWith(prefix) || k.StartsWith("menu.") || k.StartsWith("bar."))) d[k] = Defaults[k];
            }
            DrawPage(p); DrawMenu(p); DrawBar(p);
        }

        // Text boxes send "ipt.set <key> <new text>" when the admin presses Enter or clicks away.
        [ConsoleCommand("ipt.set")]
        private void CcSet(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !CanEdit(p)) return;
            Dictionary<string, string> d; if (!drafts.TryGetValue(p.userID, out d)) return;
            var full = arg.FullString.ToString().Trim(); var sp = full.IndexOf(' ');
            var key = sp < 0 ? full : full.Substring(0, sp); var val = sp < 0 ? "" : full.Substring(sp + 1).Trim().Trim('"');
            if (!Defaults.ContainsKey(key)) return;
            d[key] = val;
        }

        // ---------- Drawing ----------
        private void Open(BasePlayer p)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = Ui, Parent = "Overlay", Components = {
                new CuiImageComponent { Color = "0 0 0 0.45", Material = "assets/content/ui/uibackgroundblur.mat" },
                new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" },
                new CuiNeedsCursorComponent(), new CuiNeedsKeyboardComponent() } });
            c.Add(new CuiElement { Parent = Ui, Components = { new CuiButtonComponent { Command = "ipt.close", Color = "0 0 0 0" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } } });
            c.Add(new CuiElement { Name = W, Parent = Ui, Components = {
                new CuiRawImageComponent { Url = Bg, Color = "1 1 1 1" },
                new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-520 -290", OffsetMax = "520 290" } } });
            Label(c, W, ConVar.Server.hostname.ToUpper(), 19, 32, 16, 180, 30, "#E3D9C6");
            CuiHelper.DestroyUi(p, Ui); CuiHelper.AddUi(p, c);
            DrawPage(p); DrawMenu(p); DrawBar(p);
        }

        private void DrawMenu(BasePlayer p)
        {
            int sel; selected.TryGetValue(p.userID, out sel); var ed = Editing(p);
            var c = Holder(Menu);
            var y0 = 60 + sel * 38;
            c.Add(new CuiElement { Parent = Menu, Components = { new CuiImageComponent { Color = Hex("#CD412B", 0.22f) }, At(10, y0, 200, 36) } });
            c.Add(new CuiElement { Parent = Menu, Components = { new CuiImageComponent { Color = Hex("#CD412B") }, At(10, y0, 3, 36) } });
            for (int i = 0; i < PageCount; i++)
            {
                var y = 60 + i * 38;
                if (ed)
                {
                    Field(c, Menu, p, "menu." + i, 15, 18, y + 3, 158, 30, i == sel ? "#F3EBDD" : "#A99F8E");
                    Click(c, Menu, $"ipt.page {i}", 180, y, 30, 36); Label(c, Menu, "›", 18, 180, y, 30, 36, "#A99F8E", TextAnchor.MiddleCenter);
                }
                else { Label(c, Menu, Shown(p, "menu." + i), 15, 24, y, 180, 36, i == sel ? "#F3EBDD" : "#A99F8E"); Click(c, Menu, $"ipt.page {i}", 10, y, 200, 36); }
            }
            Show(p, Menu, c);
        }

        private void DrawPage(BasePlayer p)
        {
            int sel; selected.TryGetValue(p.userID, out sel);
            var c = Holder(Page);
            if (sel == 0) DrawHome(c, p);
            Show(p, Page, c);
        }

        private void DrawHome(CuiElementContainer c, BasePlayer p)
        {
            var ed = Editing(p);
            Img(c, Page, HomeLayer, 0, 0, 1040, 580);
            Text(c, p, "home.title", 34, 245, 16, 760, 42, "#E3D9C6", upper: true);
            Text(c, p, "home.sub", 14, 245, 58, 774, 22, "#D6CCB8", font: Reg);
            const float x0 = 245f, cw = 774f; float bw = (cw - 30f) / 4f, tw = (cw - 24f) / 3f;
            for (int i = 0; i < 4; i++)
            {
                var x = x0 + i * (bw + 10f);
                Text(c, p, $"home.info.{i}.label", 11, x + 12, 100, bw - 20, 18, "#A99F8E");
                Text(c, p, $"home.info.{i}.value", 20, x + 12, 122, bw - 20, 32, "#E3D9C6");
            }
            for (int i = 0; i < 3; i++)
            {
                var x = x0 + i * (tw + 12f); var go = i == 1;
                Text(c, p, $"home.tile.{i}.title", 18, x + 24, 179, tw - 30, 40, "#E3D9C6");
                Text(c, p, $"home.tile.{i}.desc", 15, x + 14, 226, tw - 28, ed ? 30 : 60, "#E3D9C6", TextAnchor.UpperLeft, Reg);
                Text(c, p, $"home.tile.{i}.note", 12, x + 14, 296, tw - 28, 20, "#8A8172", font: Reg);
                Img(c, Page, go ? BtnGo : BtnGhost, x + 14, 458, tw - 28, 36);
                Text(c, p, $"home.tile.{i}.btn", 14, x + 14, 458, tw - 28, 36, go ? "#F6F1E4" : "#E3D9C6", TextAnchor.MiddleCenter);
                if (!ed) Click(c, Page, "ipt.page " + (i + 1), x + 14, 458, tw - 28, 36);
            }
        }

        // Bottom row: Report and Close, plus Edit page for admins (Cancel / Reset page / Save while editing).
        private void DrawBar(BasePlayer p)
        {
            var c = Holder(Bar); var ed = Editing(p);
            Img(c, Bar, BtnReport, 10, 527, 200, 36);
            if (ed) Field(c, Bar, p, "bar.report", 14, 16, 530, 188, 30, "#FFE3DA", TextAnchor.MiddleCenter);
            else { Label(c, Bar, Shown(p, "bar.report"), 14, 10, 527, 200, 36, "#FFE3DA", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.report", 10, 527, 200, 36); }
            if (ed)
            {
                Img(c, Bar, BtnGhost, 595, 527, 100, 36); Label(c, Bar, "Cancel", 14, 595, 527, 100, 36, "#E3D9C6", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.edit cancel", 595, 527, 100, 36);
                Img(c, Bar, BtnGhost, 703, 527, 110, 36); Label(c, Bar, "Reset page", 14, 703, 527, 110, 36, "#E3D9C6", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.edit reset", 703, 527, 110, 36);
                Img(c, Bar, BtnClose, 821, 527, 100, 36); Label(c, Bar, "Save", 14, 821, 527, 100, 36, "#F6F1E4", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.edit save", 821, 527, 100, 36);
                Field(c, Bar, p, "bar.close", 14, 933, 530, 82, 30, "#F6F1E4", TextAnchor.MiddleCenter);
                Label(c, Bar, "Press Enter after typing in a box. Use {player} for the player's name.", 11, 230, 527, 360, 36, "#8A8172", TextAnchor.MiddleLeft, Reg);
            }
            else if (CanEdit(p))
            {
                Img(c, Bar, BtnGhost, 811, 527, 110, 36); Label(c, Bar, "Edit page", 14, 811, 527, 110, 36, "#E3D9C6", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.edit start", 811, 527, 110, 36);
            }
            Img(c, Bar, BtnClose, 929, 527, 90, 36);
            if (!ed) { Label(c, Bar, Shown(p, "bar.close"), 14, 929, 527, 90, 36, "#F6F1E4", TextAnchor.MiddleCenter); Click(c, Bar, "ipt.close", 929, 527, 90, 36); }
            Show(p, Bar, c);
        }

        // ---------- Helpers ----------
        private const string Bold = "robotocondensed-bold.ttf", Reg = "robotocondensed-regular.ttf";

        // A piece of page text: a label normally, an outlined text box in edit mode.
        private void Text(CuiElementContainer c, BasePlayer p, string key, int size, float x, float y, float w, float h, string col, TextAnchor align = TextAnchor.MiddleLeft, string font = Bold, bool upper = false)
        {
            if (Editing(p)) { Field(c, Page, p, key, size, x - 4, y, w + 8, Mathf.Max(h, size + 12), col, align == TextAnchor.UpperLeft ? TextAnchor.MiddleLeft : align, font); return; }
            var t = Shown(p, key); Label(c, Page, upper ? t.ToUpper() : t, size, x, y, w, h, col, align, font);
        }
        private void Field(CuiElementContainer c, string parent, BasePlayer p, string key, int size, float x, float y, float w, float h, string col, TextAnchor align = TextAnchor.MiddleLeft, string font = Bold)
        {
            var name = CuiHelper.GetGuid();
            c.Add(new CuiElement { Name = name, Parent = parent, Components = { new CuiImageComponent { Color = Hex("#000000", 0.25f) }, At(x, y, w, h) } });
            var o = Hex("#8A7A55");
            c.Add(new CuiElement { Parent = name, Components = { new CuiImageComponent { Color = o }, new CuiRectTransformComponent { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = "0 -1", OffsetMax = "0 0" } } });
            c.Add(new CuiElement { Parent = name, Components = { new CuiImageComponent { Color = o }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 0", OffsetMin = "0 0", OffsetMax = "0 1" } } });
            c.Add(new CuiElement { Parent = name, Components = { new CuiImageComponent { Color = o }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 1", OffsetMin = "0 0", OffsetMax = "1 0" } } });
            c.Add(new CuiElement { Parent = name, Components = { new CuiImageComponent { Color = o }, new CuiRectTransformComponent { AnchorMin = "1 0", AnchorMax = "1 1", OffsetMin = "-1 0", OffsetMax = "0 0" } } });
            c.Add(new CuiElement { Parent = name, Components = {
                new CuiInputFieldComponent { Text = Raw(p, key), FontSize = size, Font = font, Align = align, Color = Hex(col), CharsLimit = 200, Command = "ipt.set " + key, NeedsKeyboard = true },
                new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "4 0", OffsetMax = "-4 0" } } });
        }
        private static CuiElementContainer Holder(string name)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = name, Parent = W, Components = { At(0, 0, 1040, 580) } }); // empty holder: no image, never blocks clicks
            return c;
        }
        private static void Show(BasePlayer p, string name, CuiElementContainer c) { CuiHelper.DestroyUi(p, name); CuiHelper.AddUi(p, c); }
        private static void Img(CuiElementContainer c, string parent, string url, float x, float y, float w, float h)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiRawImageComponent { Url = url, Color = "1 1 1 1" }, At(x, y, w, h) } });
        private static void Label(CuiElementContainer c, string parent, string text, int size, float x, float y, float w, float h, string col, TextAnchor align = TextAnchor.MiddleLeft, string font = Bold)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = align, Color = Hex(col) }, At(x, y, w, h) } });
        private static void Click(CuiElementContainer c, string parent, string cmd, float x, float y, float w, float h)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, At(x, y, w, h) } });
        // Positions are in panel pixels (1040 x 580) from the panel's top-left corner.
        private static CuiRectTransformComponent At(float x, float y, float w, float h) => new CuiRectTransformComponent
        {
            AnchorMin = "0 1", AnchorMax = "0 1",
            OffsetMin = string.Format(CultureInfo.InvariantCulture, "{0} {1}", x, -(y + h)),
            OffsetMax = string.Format(CultureInfo.InvariantCulture, "{0} {1}", x + w, -y)
        };
        private static string Hex(string hex, float a = 1f)
        {
            Color col; ColorUtility.TryParseHtmlString(hex, out col);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} {3:0.###}", col.r, col.g, col.b, a);
        }
    }
}
