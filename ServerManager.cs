// Server Manager by Bottle Of Lean
// One plugin for Oxide or Carbon: admin panel, Info Panel (home, rules, kits, shop, clans, teleport, server info, links),
// coins, gather & loot rates, skip-night voting, clans, homes/teleports and player reports.
// Installed and kept up to date by the Server Manager desktop app. Settings live in oxide/config/ServerManager.json.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Plugins;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Server Manager", "Bottle Of Lean", "1.1.1")]
    [Description("Admin panel, Info Panel, kits, shop, coins, clans, teleport, gather & loot, skip night and reports")]
    public class ServerManager : RustPlugin
    {
        #region Config

        private const string PermAdmin = "servermanager.admin";
        private const string PermVip = "servermanager.vip";
        private const string UiInfo = "SM.Info";
        private const string UiAdmin = "SM.Admin";
        private const string UiReport = "SM.Report";
        private const string UiNight = "SM.Night";
        private const string UiToast = "SM.Toast";
        private const string UiTp = "SM.TpReq";

        private PluginConfig cfg;

        public class KitItem { public string Shortname; public int Amount = 1; public ulong Skin; }
        public class Kit
        {
            public string Name; public string Description = ""; public double CooldownHours = 24; public int Cost; public string Permission = "";
            public bool OncePerWipe; public string Color = "#6E8F2F"; public List<KitItem> Items = new List<KitItem>();
        }
        public class ShopItem { public string Shortname; public string Name; public int Amount = 1; public int Price = 100; public string Category = "Resources"; }
        public class LinkRow { public string Name; public string Url; }
        public class InfoRow { public string Name; public string Value; }

        public class PluginConfig
        {
            [JsonProperty("General")] public GeneralCfg General = new GeneralCfg();
            [JsonProperty("Info Panel")] public InfoCfg Info = new InfoCfg();
            [JsonProperty("Kits")] public List<Kit> Kits = new List<Kit>();
            [JsonProperty("Shop")] public ShopCfg Shop = new ShopCfg();
            [JsonProperty("Coins")] public CoinsCfg Coins = new CoinsCfg();
            [JsonProperty("Gather & Loot")] public GatherCfg Gather = new GatherCfg();
            [JsonProperty("Skip Night")] public NightCfg Night = new NightCfg();
            [JsonProperty("Clans")] public ClansCfg Clans = new ClansCfg();
            [JsonProperty("Teleport")] public TpCfg Teleport = new TpCfg();
            [JsonProperty("Reports")] public ReportsCfg Reports = new ReportsCfg();
        }
        public class GeneralCfg
        {
            public string ServerName = "[EU] MAIN";
            public string ChatPrefix = "[SM]";
            public string PrefixColor = "#CD412B";
            [JsonProperty("Chat icon Steam ID (0 = default)")] public ulong ChatIcon = 0;
            public string AccentColor = "#CD412B";
            [JsonProperty("Dashboard image link (direct .png link, e.g. https://i.imgur.com/abc123.png)")] public string DashboardImage = "";
            [JsonProperty("Wipe day (for the dashboard)")] public string WipeDay = "Thursday";
            [JsonProperty("Wipe time (server time, HH:mm)")] public string WipeTime = "19:00";
        }
        public class InfoCfg
        {
            public bool Enabled = true;
            [JsonProperty("Open on join: Every join | First join | Never")] public string OpenOnJoin = "First join";
            [JsonProperty("Page order (Home, Rules, Kits, Shop, Clans, Teleport, Server info, Links)")]
            public List<string> Pages = new List<string> { "Home", "Rules", "Kits", "Shop", "Clans", "Teleport", "Server info", "Links" };
            [JsonProperty("Hidden pages")] public List<string> Hidden = new List<string>();
            [JsonProperty("Menu names")] public Dictionary<string, string> Labels = new Dictionary<string, string>();
            public string WelcomeTitle = "WELCOME, {player}";
            public string WelcomeText = "2x gather, active admins and a fresh map every Thursday. Here's everything you need to get going.";
            public List<string> Rules = new List<string> { "No cheating, scripting or exploiting bugs", "No racism, hate speech or harassment", "Max team size: 4 players", "No raiding or griefing at monuments", "Respect staff decisions · appeal on Discord" };
            public bool NumberRules = true;
            public List<InfoRow> ServerInfo = new List<InfoRow> { new InfoRow { Name = "Gather rate", Value = "2x" }, new InfoRow { Name = "Max team", Value = "4" }, new InfoRow { Name = "Map wipe", Value = "Thursdays 19:00" }, new InfoRow { Name = "BP wipe", Value = "Monthly" } };
            public List<LinkRow> Links = new List<LinkRow> { new LinkRow { Name = "Discord", Url = "discord.gg/yourserver" }, new LinkRow { Name = "Website", Url = "yourserver.com" }, new LinkRow { Name = "Vote", Url = "rust-servers.net/server/0" } };
        }
        public class ShopCfg { public bool Enabled = true; public List<ShopItem> Items = new List<ShopItem>(); }
        public class CoinsCfg
        {
            public bool Enabled = true; public string Name = "Coins"; public int Starting = 0;
            public int PerMinuteOnline = 1; public int PerPlayerKill = 10; public int PerAnimalKill = 2; public int PerNpcKill = 5; public int PerBarrel = 1;
            [JsonProperty("VIP multiplier")] public float VipMultiplier = 1.5f;
            [JsonProperty("Lose % on death (0 = off)")] public int DeathLossPercent = 0;
        }
        public class GatherCfg
        {
            public bool Enabled = true;
            [JsonProperty("Overall gather multiplier")] public float Gather = 2f;
            [JsonProperty("Per resource (shortname: multiplier, overrides overall)")] public Dictionary<string, float> PerResource = new Dictionary<string, float> { ["sulfur.ore"] = 2f, ["metal.ore"] = 2f, ["hq.metal.ore"] = 2f };
            [JsonProperty("Pickup multiplier (hemp, mushrooms, stones on the ground)")] public float Pickup = 2f;
            [JsonProperty("Loot multiplier (crates and barrels, stackable items only)")] public float Loot = 1f;
        }
        public class NightCfg
        {
            public bool Enabled = true; [JsonProperty("Percent of players needed")] public int Percent = 60; [JsonProperty("Vote seconds")] public int VoteSeconds = 60;
            [JsonProperty("Vote starts at hour (0-24)")] public float StartHour = 19.5f; [JsonProperty("Skip to hour")] public float SkipTo = 8f;
        }
        public class ClansCfg { public bool Enabled = true; public int MaxMembers = 4; public int TagLength = 4; public bool PlayersCanCreate = true; public string ChatCommand = "c"; }
        public class TpCfg
        {
            public bool Enabled = true;
            [JsonProperty("Homes per player (0 = unlimited)")] public int Homes = 2;
            [JsonProperty("VIP homes (0 = unlimited)")] public int VipHomes = 5;
            [JsonProperty("Countdown seconds")] public int Countdown = 15;
            [JsonProperty("VIP countdown seconds")] public int VipCountdown = 5;
            [JsonProperty("Cooldown minutes")] public int CooldownMinutes = 10;
            [JsonProperty("Teleports per type per day (0 = unlimited)")] public int Daily = 5;
            [JsonProperty("Cost to skip a cooldown (0 = off)")] public int SkipCost = 50;
            [JsonProperty("Allow Outpost and Bandit Camp")] public bool Warps = true;
            [JsonProperty("Team mates teleport instantly (no request)")] public bool TeamInstant = true;
            [JsonProperty("Request seconds")] public int RequestSeconds = 30;
            [JsonProperty("Warp spots (set in game with /setwarp outpost|bandit)")] public Dictionary<string, string> WarpSpots = new Dictionary<string, string>();
        }
        public class ReportsCfg { public bool Enabled = true; public List<string> Reasons = new List<string> { "Cheating", "Abusive chat", "Griefing", "Team limit", "Exploiting", "Other" }; }

        protected override void LoadDefaultConfig()
        {
            cfg = new PluginConfig();
            cfg.Kits = new List<Kit>
            {
                new Kit { Name = "Starter", Description = "Basics for your first night", CooldownHours = 24, Color = "#6E8F2F", Items = Items("hatchet:1", "pickaxe:1", "bandage:5", "apple:3", "torch:1", "waterjug:1") },
                new Kit { Name = "Builder", Description = "Everything to start a base", CooldownHours = 12, Color = "#D9772F", Items = Items("hammer:1", "building.planner:1", "cupboard.tool:1", "door.hinged.wood:2", "lock.key:2", "wood:3000") },
                new Kit { Name = "Weapons", Description = "A fighting start", Cost = 250, OncePerWipe = true, Color = "#CD412B", Items = Items("rifle.semiauto:1", "ammo.rifle:128", "pistol.revolver:1", "ammo.pistol:60", "syringe.medical:4") },
                new Kit { Name = "VIP", Description = "Thanks for supporting the server", CooldownHours = 6, Permission = PermVip, Color = "#D9C9A8", Items = Items("rifle.ak:1", "ammo.rifle:256", "metal.refined:100", "largemedkit:10", "metal.facemask:1", "metal.plate.torso:1") },
            };
            cfg.Shop.Items = new List<ShopItem>
            {
                new ShopItem { Shortname = "rifle.ak", Name = "Assault rifle", Price = 900, Category = "Weapons" },
                new ShopItem { Shortname = "rifle.semiauto", Name = "Semi-auto rifle", Price = 450, Category = "Weapons" },
                new ShopItem { Shortname = "pistol.semiauto", Name = "Pistol", Price = 150, Category = "Weapons" },
                new ShopItem { Shortname = "bow.hunting", Name = "Hunting bow", Price = 40, Category = "Weapons" },
                new ShopItem { Shortname = "ammo.rifle", Name = "Rifle ammo ×64", Amount = 64, Price = 120, Category = "Ammo" },
                new ShopItem { Shortname = "ammo.pistol", Name = "Pistol ammo ×64", Amount = 64, Price = 60, Category = "Ammo" },
                new ShopItem { Shortname = "wood", Name = "Wood ×5000", Amount = 5000, Price = 80, Category = "Resources" },
                new ShopItem { Shortname = "stones", Name = "Stone ×5000", Amount = 5000, Price = 100, Category = "Resources" },
                new ShopItem { Shortname = "metal.fragments", Name = "Metal fragments ×2000", Amount = 2000, Price = 150, Category = "Resources" },
                new ShopItem { Shortname = "metal.refined", Name = "HQM ×50", Amount = 50, Price = 200, Category = "Resources" },
                new ShopItem { Shortname = "largemedkit", Name = "Large medkit ×3", Amount = 3, Price = 60, Category = "Medical" },
                new ShopItem { Shortname = "syringe.medical", Name = "Medical syringe ×5", Amount = 5, Price = 50, Category = "Medical" },
            };
        }
        private static List<KitItem> Items(params string[] s) => s.Select(x => { var p = x.Split(':'); return new KitItem { Shortname = p[0], Amount = int.Parse(p[1]) }; }).ToList();

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try { cfg = Config.ReadObject<PluginConfig>(); if (cfg == null) throw new Exception("empty"); }
            catch (Exception e) { PrintError($"Config has an error, using defaults until it's fixed: {e.Message}"); LoadDefaultConfig(); return; }
            // Add pages that came in newer versions so they appear in the menu.
            foreach (var p in new[] { "Home", "Rules", "Kits", "Shop", "Clans", "Teleport", "Server info", "Links" })
                if (!cfg.Info.Pages.Contains(p)) cfg.Info.Pages.Add(p);
            SaveConfig();
        }
        protected override void SaveConfig() => Config.WriteObject(cfg, true);

        #endregion

        #region Data

        public class Home { public string Name; public float X, Y, Z; [JsonIgnore] public Vector3 Pos => new Vector3(X, Y, Z); }
        public class PlayerData
        {
            public string Name = ""; public long Balance; public bool SeenPanel; public bool AcceptedRules;
            public Dictionary<string, double> KitUsed = new Dictionary<string, double>(); // kit -> unix seconds
            public List<Home> Homes = new List<Home>();
            public string UsageDay = ""; public Dictionary<string, int> UsedToday = new Dictionary<string, int>();
            public Dictionary<string, double> TpCooldown = new Dictionary<string, double>(); // kind -> unix seconds when ready
            public double MutedUntil;
        }
        public class Clan { public string Tag; public string Name; public ulong Owner; public List<ulong> Members = new List<ulong>(); public List<ulong> Invites = new List<ulong>(); public double Created; }
        public class Report { public int Id; public ulong Reporter; public string ReporterName; public ulong Target; public string TargetName; public string Reason; public string Details; public double Time; public string Status = "open"; public string Outcome = ""; }
        public class StoredData
        {
            public Dictionary<ulong, PlayerData> Players = new Dictionary<ulong, PlayerData>();
            public Dictionary<string, Clan> Clans = new Dictionary<string, Clan>();
            public List<Report> Reports = new List<Report>();
            public int NextReport = 1; public string WipeId = "";
            public Dictionary<string, int> PlayerHours = new Dictionary<string, int>(); // "yyyy-MM-dd HH" -> peak players
        }
        private StoredData data;
        private bool dataDirty;

        private PlayerData P(BasePlayer p) => P(p.userID, p.displayName);
        private PlayerData P(ulong id, string name = null)
        {
            PlayerData d;
            if (!data.Players.TryGetValue(id, out d)) { d = new PlayerData { Balance = cfg.Coins.Starting }; data.Players[id] = d; dataDirty = true; }
            if (name != null && d.Name != name) { d.Name = name; dataDirty = true; }
            return d;
        }
        private void SaveData() { if (data != null) Interface.Oxide.DataFileSystem.WriteObject(Name, data); dataDirty = false; }
        private static double Now => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

        #endregion

        #region Lifecycle

        private Timer coinTimer, saveTimer, nightTimer;

        private void Init()
        {
            permission.RegisterPermission(PermAdmin, this);
            permission.RegisterPermission(PermVip, this);
            data = Interface.Oxide.DataFileSystem.ReadObject<StoredData>(Name) ?? new StoredData();
            cmd.AddChatCommand(string.IsNullOrEmpty(cfg.Clans.ChatCommand) ? "c" : cfg.Clans.ChatCommand.TrimStart('/'), this, nameof(CmdClanChat));
        }

        private void OnServerInitialized()
        {
            // A new map means a wipe: clear homes and once-per-wipe kits (balances and clans stay).
            var wipeId = $"{World.Size}_{World.Seed}_{SaveRestore.SaveCreatedTime.Ticks}";
            if (data.WipeId != wipeId)
            {
                if (!string.IsNullOrEmpty(data.WipeId))
                {
                    foreach (var pd in data.Players.Values) { pd.Homes.Clear(); pd.TpCooldown.Clear(); foreach (var k in cfg.Kits.Where(k => k.OncePerWipe)) pd.KitUsed.Remove(k.Name); }
                    Puts("New wipe found: homes and once-per-wipe kits were reset");
                }
                data.WipeId = wipeId; dataDirty = true;
            }
            coinTimer = timer.Every(60f, () => { PayOnlineCoins(); TrackMinute(); });
            TrackMinute(); LoadImages();
            saveTimer = timer.Every(300f, () => { if (dataDirty) SaveData(); });
            nightTimer = timer.Every(10f, NightTick);
            Puts($"Server Manager {Version} by Bottle Of Lean is running. Type /sm in game (needs {PermAdmin} or owner) and /info for players.");
        }

        private void Unload()
        {
            foreach (var p in BasePlayer.activePlayerList) DestroyAll(p);
            foreach (var t in tpPending.Values) t.Timer?.Destroy();
            SaveData();
        }
        private void OnServerSave() { if (dataDirty) SaveData(); }
        private void OnNewSave(string filename) { foreach (var pd in data.Players.Values) { pd.Homes.Clear(); pd.TpCooldown.Clear(); } dataDirty = true; }

        private void OnPlayerConnected(BasePlayer player) { P(player); justJoined.Add(player.userID); Ev("JOIN", $"{player.displayName} joined ({BasePlayer.activePlayerList.Count}/{ConVar.Server.maxplayers})"); }
        private void OnPlayerDisconnected(BasePlayer player, string reason)
        {
            DestroyAll(player); CancelTp(player.userID, null); inputs.Remove(player.userID); godMode.Remove(player.userID); lastPos.Remove(player.userID);
            Ev("LEAVE", $"{player.displayName} left");
            nightVotes.Remove(player.userID);
        }
        private readonly HashSet<ulong> justJoined = new HashSet<ulong>();
        private void OnPlayerSleepEnded(BasePlayer player)
        {
            if (player == null || !justJoined.Remove(player.userID) || !cfg.Info.Enabled) return;
            var d = P(player);
            if (cfg.Info.OpenOnJoin == "Every join" || (cfg.Info.OpenOnJoin == "First join" && !d.SeenPanel))
            {
                d.SeenPanel = true; dataDirty = true;
                timer.Once(1.5f, () => { if (player != null && player.IsConnected) OpenInfo(player, VisiblePages().FirstOrDefault() ?? "Home"); });
            }
        }

        private void DestroyAll(BasePlayer p)
        {
            foreach (var n in new[] { UiInfo, UiAdmin, UiReport, UiNight, UiToast, UiTp }) CuiHelper.DestroyUi(p, n);
            openUi.Remove(p.userID);
        }

        #endregion

        #region Chat helpers

        private void Say(BasePlayer p, string msg)
        {
            if (p == null || !p.IsConnected) return;
            var text = $"<color={cfg.General.PrefixColor}>{cfg.General.ChatPrefix}</color> {msg}";
            p.SendConsoleCommand("chat.add", 2, cfg.General.ChatIcon, text);
        }
        private void SayAll(string msg) { foreach (var p in BasePlayer.activePlayerList) Say(p, msg); }
        private bool IsAdmin(BasePlayer p) => p != null && (p.IsAdmin || permission.UserHasPermission(p.UserIDString, PermAdmin));
        private bool IsVip(BasePlayer p) => permission.UserHasPermission(p.UserIDString, PermVip);
        private static string Dur(double secs)
        {
            if (secs <= 0) return "now"; var t = TimeSpan.FromSeconds(secs);
            if (t.TotalDays >= 1) return $"{(int)t.TotalDays}d {t.Hours}h"; if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes}m"; if (t.TotalMinutes >= 1) return $"{t.Minutes}m {t.Seconds}s"; return $"{t.Seconds}s";
        }
        private BasePlayer FindOnline(string q)
        {
            if (string.IsNullOrEmpty(q)) return null; ulong id;
            if (ulong.TryParse(q, out id)) return BasePlayer.FindByID(id);
            var exact = BasePlayer.activePlayerList.FirstOrDefault(p => p.displayName.Equals(q, StringComparison.OrdinalIgnoreCase));
            return exact ?? BasePlayer.activePlayerList.FirstOrDefault(p => p.displayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        private string Cur => cfg.Coins.Name;

        #endregion

        #region Coins

        private void PayOnlineCoins()
        {
            if (!cfg.Coins.Enabled || cfg.Coins.PerMinuteOnline <= 0) return;
            foreach (var p in BasePlayer.activePlayerList) if (!p.IsSleeping() && !p.IsDead()) Give(p, cfg.Coins.PerMinuteOnline, false);
        }
        private void Give(BasePlayer p, int amount, bool tell)
        {
            if (!cfg.Coins.Enabled || amount == 0) return;
            if (amount > 0 && IsVip(p)) amount = Mathf.CeilToInt(amount * cfg.Coins.VipMultiplier);
            P(p).Balance += amount; dataDirty = true;
            if (tell) Toast(p, $"+{amount} {Cur.ToLower()}", "#E3B15A");
        }
        private bool Spend(BasePlayer p, int amount)
        {
            if (amount <= 0) return true;
            if (!cfg.Coins.Enabled) { Say(p, $"{Cur} are turned off on this server."); return false; }
            var d = P(p); if (d.Balance < amount) { Say(p, $"You need <color=#E3B15A>{amount}</color> {Cur.ToLower()} (you have {d.Balance})."); return false; }
            d.Balance -= amount; dataDirty = true; return true;
        }

        private void OnEntityDeath(BaseCombatEntity entity, HitInfo info)
        {
            if (entity == null) return;
            var victim = entity as BasePlayer;
            if (victim != null && ((ulong)victim.userID).IsSteamId())
            {
                CancelTp(victim.userID, "you died");
                if (cfg.Coins.Enabled && cfg.Coins.DeathLossPercent > 0)
                {
                    var d = P(victim); var lose = d.Balance * cfg.Coins.DeathLossPercent / 100; if (lose > 0) { d.Balance -= lose; dataDirty = true; }
                }
            }
            if (!cfg.Coins.Enabled || info == null) return;
            var killer = info.InitiatorPlayer; if (killer == null || !((ulong)killer.userID).IsSteamId()) return;
            if (victim != null) { if (((ulong)victim.userID).IsSteamId()) { if (victim != killer) Give(killer, cfg.Coins.PerPlayerKill, true); } else Give(killer, cfg.Coins.PerNpcKill, true); return; }
            if (entity is BaseAnimalNPC) { Give(killer, cfg.Coins.PerAnimalKill, true); return; }
            if (entity is LootContainer && entity.ShortPrefabName.Contains("barrel")) Give(killer, cfg.Coins.PerBarrel, false);
        }

        [ChatCommand("balance")]
        private void CmdBalance(BasePlayer p, string c, string[] a) => Say(p, $"You have <color=#E3B15A>{P(p).Balance}</color> {Cur.ToLower()}.");

        #endregion

        #region Gather & loot

        private float GatherMult(string shortname)
        {
            float m; return cfg.Gather.PerResource != null && cfg.Gather.PerResource.TryGetValue(shortname, out m) ? m : cfg.Gather.Gather;
        }
        private void OnDispenserGather(ResourceDispenser dispenser, BaseEntity entity, Item item)
        {
            if (!cfg.Gather.Enabled || item == null) return;
            var m = GatherMult(item.info.shortname); if (Math.Abs(m - 1f) > 0.001f) item.amount = Mathf.Max(1, Mathf.RoundToInt(item.amount * m));
        }
        private void OnDispenserBonus(ResourceDispenser dispenser, BasePlayer player, Item item) => OnDispenserGather(dispenser, player, item);
        private void OnCollectiblePickup(CollectibleEntity collectible, BasePlayer player)
        {
            if (!cfg.Gather.Enabled || collectible == null || collectible.itemList == null || Math.Abs(cfg.Gather.Pickup - 1f) < 0.001f) return;
            foreach (var ia in collectible.itemList) ia.amount = Mathf.Max(1f, Mathf.Round(ia.amount * cfg.Gather.Pickup));
        }
        private void OnLootSpawn(LootContainer container)
        {
            if (!cfg.Gather.Enabled || Math.Abs(cfg.Gather.Loot - 1f) < 0.001f || container == null) return;
            NextTick(() =>
            {
                if (container == null || container.IsDestroyed || container.inventory == null) return;
                foreach (var it in container.inventory.itemList.ToList())
                    if (it.info.stackable > 1 && it.info.category != ItemCategory.Weapon) it.amount = Mathf.Clamp(Mathf.RoundToInt(it.amount * cfg.Gather.Loot), 1, it.info.stackable);
                container.inventory.MarkDirty();
            });
        }

        #endregion

        #region Skip night

        private readonly HashSet<ulong> nightVotes = new HashSet<ulong>();
        private bool nightVoteActive; private float nightVoteEnds; private string nightDoneFor = "";

        private bool IsNight() { var h = TOD_Sky.Instance.Cycle.Hour; return h >= cfg.Night.StartHour || h < 5f; }
        private void NightTick()
        {
            if (!cfg.Night.Enabled || TOD_Sky.Instance == null) return;
            var key = TOD_Sky.Instance.Cycle.Day.ToString() + "-" + TOD_Sky.Instance.Cycle.Month;
            if (nightVoteActive)
            {
                if (Time.realtimeSinceStartup >= nightVoteEnds) EndNightVote(false); else DrawNightAll();
                return;
            }
            if (IsNight() && nightDoneFor != key && BasePlayer.activePlayerList.Count > 0 && TOD_Sky.Instance.Cycle.Hour >= cfg.Night.StartHour)
            {
                nightDoneFor = key; nightVoteActive = true; nightVotes.Clear(); nightVoteEnds = Time.realtimeSinceStartup + cfg.Night.VoteSeconds;
                SayAll($"Night is falling. Type <color=#E3B15A>/skip</color> to vote to skip to morning ({NightNeeded()} votes needed).");
                DrawNightAll();
            }
        }
        private int NightNeeded() => Mathf.Max(1, Mathf.CeilToInt(BasePlayer.activePlayerList.Count * cfg.Night.Percent / 100f));
        private void EndNightVote(bool skip)
        {
            nightVoteActive = false;
            foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, UiNight);
            if (skip) { TOD_Sky.Instance.Cycle.Hour = cfg.Night.SkipTo; SayAll("Enough votes: skipping to morning."); }
            else SayAll("Not enough votes. The night stays.");
            nightVotes.Clear();
        }
        [ChatCommand("skip")]
        private void CmdSkip(BasePlayer p, string c, string[] a)
        {
            if (!cfg.Night.Enabled) { Say(p, "Skip night is turned off."); return; }
            if (!nightVoteActive) { Say(p, IsNight() ? "The vote for tonight has finished." : "You can vote when night falls."); return; }
            if (!nightVotes.Add(p.userID)) { Say(p, "You already voted."); return; }
            if (nightVotes.Count >= NightNeeded()) EndNightVote(true); else DrawNightAll();
        }
        private void DrawNightAll() { foreach (var p in BasePlayer.activePlayerList) DrawNight(p); }
        private void DrawNight(BasePlayer p)
        {
            var c = new CuiElementContainer();
            var need = NightNeeded(); var left = Mathf.Max(0, Mathf.CeilToInt(nightVoteEnds - Time.realtimeSinceStartup));
            c.Add(new CuiElement { Name = UiNight, Parent = "Hud", Components = { new CuiImageComponent { Color = Col("#1E1B17", 0.88f) }, new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = "-190 112", OffsetMax = "190 146" } } });
            c.Add(new CuiElement { Parent = UiNight, Components = { new CuiImageComponent { Color = Col("#2A251E") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 0", OffsetMin = "0 0", OffsetMax = "0 3" } } });
            c.Add(new CuiElement { Parent = UiNight, Components = { new CuiImageComponent { Color = Col("#E3B15A") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = $"{Mathf.Clamp01((float)nightVotes.Count / need).ToString(CultureInfo.InvariantCulture)} 0", OffsetMin = "0 0", OffsetMax = "0 3" } } });
            Txt(c, UiNight, $"<b>SKIP NIGHT</b>  {nightVotes.Count} / {need} votes · {left}s", 13, "10 4", "370 34", TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            Txt(c, UiNight, nightVotes.Contains(p.userID) ? "<color=#9CC05A>✓ voted</color>" : "type <color=#E3B15A>/skip</color>", 12, "250 4", "372 34", TextAnchor.MiddleRight, "#A99F8E");
            CuiHelper.DestroyUi(p, UiNight); CuiHelper.AddUi(p, c);
        }

        #endregion

        #region Clans

        private Clan ClanOf(ulong id) => data.Clans.Values.FirstOrDefault(c => c.Members.Contains(id));
        public string GetClanTag(ulong id) { var c = ClanOf(id); return c?.Tag; } // for other plugins

        [ChatCommand("clan")]
        private void CmdClan(BasePlayer p, string c, string[] a)
        {
            if (!cfg.Clans.Enabled) { Say(p, "Clans are turned off."); return; }
            if (a.Length == 0) { OpenInfo(p, "Clans"); return; }
            var sub = a[0].ToLower(); var rest = a.Skip(1).ToArray();
            switch (sub)
            {
                case "create": ClanCreate(p, rest.ElementAtOrDefault(0), string.Join(" ", rest.Skip(1))); break;
                case "invite": ClanInvite(p, string.Join(" ", rest)); break;
                case "join": ClanJoin(p, rest.ElementAtOrDefault(0)); break;
                case "leave": ClanLeave(p); break;
                case "kick": ClanKick(p, string.Join(" ", rest)); break;
                case "disband": ClanDisband(p); break;
                default: Say(p, "/clan create TAG Name · /clan invite name · /clan join TAG · /clan leave · /clan kick name · /clan disband · /" + cfg.Clans.ChatCommand + " message"); break;
            }
        }
        private bool ClanCreate(BasePlayer p, string tag, string name)
        {
            if (!cfg.Clans.PlayersCanCreate && !IsAdmin(p)) { Say(p, "Making clans is turned off on this server."); return false; }
            if (ClanOf(p.userID) != null) { Say(p, "Leave your clan first."); return false; }
            tag = new string((tag ?? "").ToUpper().Where(char.IsLetterOrDigit).ToArray());
            if (tag.Length < 2 || tag.Length > cfg.Clans.TagLength) { Say(p, $"A clan tag is 2 to {cfg.Clans.TagLength} letters or numbers."); return false; }
            if (data.Clans.ContainsKey(tag)) { Say(p, "That tag is taken."); return false; }
            data.Clans[tag] = new Clan { Tag = tag, Name = string.IsNullOrWhiteSpace(name) ? tag : name.Trim(), Owner = p.userID, Members = { p.userID }, Created = Now };
            dataDirty = true; Say(p, $"Clan <color=#E3B15A>[{tag}]</color> made. Invite people with /clan invite name."); return true;
        }
        private void ClanInvite(BasePlayer p, string who)
        {
            var c = ClanOf(p.userID); if (c == null) { Say(p, "You're not in a clan."); return; }
            if (c.Owner != p.userID) { Say(p, "Only the clan leader can invite."); return; }
            if (c.Members.Count >= cfg.Clans.MaxMembers) { Say(p, $"Your clan is full ({cfg.Clans.MaxMembers} max)."); return; }
            var t = FindOnline(who); if (t == null) { Say(p, "Player not found."); return; }
            if (ClanOf(t.userID) != null) { Say(p, $"{t.displayName} is already in a clan."); return; }
            if (!c.Invites.Contains(t.userID)) c.Invites.Add(t.userID); dataDirty = true;
            Say(p, $"Invited {t.displayName}."); Say(t, $"{p.displayName} invited you to <color=#E3B15A>[{c.Tag}] {c.Name}</color>. Type /clan join {c.Tag} or open /clan.");
        }
        private void ClanJoin(BasePlayer p, string tag)
        {
            Clan c; tag = (tag ?? "").ToUpper();
            if (!data.Clans.TryGetValue(tag, out c) || !c.Invites.Contains(p.userID)) { Say(p, "You don't have an invite from that clan."); return; }
            if (ClanOf(p.userID) != null) { Say(p, "Leave your clan first."); return; }
            if (c.Members.Count >= cfg.Clans.MaxMembers) { Say(p, "That clan is full."); return; }
            c.Invites.Remove(p.userID); c.Members.Add(p.userID); dataDirty = true;
            foreach (var m in c.Members) Say(BasePlayer.FindByID(m), $"{p.displayName} joined [{c.Tag}].");
        }
        private void ClanLeave(BasePlayer p)
        {
            var c = ClanOf(p.userID); if (c == null) { Say(p, "You're not in a clan."); return; }
            c.Members.Remove(p.userID);
            if (c.Members.Count == 0) { data.Clans.Remove(c.Tag); Say(p, $"You left and [{c.Tag}] was closed."); }
            else { if (c.Owner == p.userID) c.Owner = c.Members[0]; Say(p, $"You left [{c.Tag}]."); foreach (var m in c.Members) Say(BasePlayer.FindByID(m), $"{p.displayName} left the clan."); }
            dataDirty = true;
        }
        private void ClanKick(BasePlayer p, string who)
        {
            var c = ClanOf(p.userID); if (c == null || c.Owner != p.userID) { Say(p, "Only the clan leader can remove people."); return; }
            ulong id; var t = FindOnline(who);
            if (ulong.TryParse(who, out id) && c.Members.Contains(id)) { } else if (t != null) id = t.userID; else { var pd = data.Players.FirstOrDefault(x => c.Members.Contains(x.Key) && x.Value.Name.Equals(who, StringComparison.OrdinalIgnoreCase)); id = pd.Key; }
            if (id == 0 || id == p.userID || !c.Members.Remove(id)) { Say(p, "They're not in your clan."); return; }
            dataDirty = true; Say(p, "Removed from the clan."); Say(BasePlayer.FindByID(id), $"You were removed from [{c.Tag}].");
        }
        private void ClanDisband(BasePlayer p)
        {
            var c = ClanOf(p.userID); if (c == null || c.Owner != p.userID) { Say(p, "Only the clan leader can close the clan."); return; }
            foreach (var m in c.Members) Say(BasePlayer.FindByID(m), $"[{c.Tag}] was closed by the leader.");
            data.Clans.Remove(c.Tag); dataDirty = true;
        }
        private void CmdClanChat(BasePlayer p, string c, string[] a)
        {
            var clan = ClanOf(p.userID); if (clan == null) { Say(p, "You're not in a clan."); return; }
            if (a.Length == 0) { Say(p, $"/{c} message"); return; }
            var msg = string.Join(" ", a);
            foreach (var m in clan.Members) { var t = BasePlayer.FindByID(m); if (t != null) t.SendConsoleCommand("chat.add", 0, p.UserIDString, $"<color=#9CC05A>[{clan.Tag}] {p.displayName}</color>: {msg}"); }
        }

        #endregion

        #region Teleport

        private class TpJob { public ulong Who; public Vector3 To; public string Label; public string Kind; public Timer Timer; public float Ends; }
        private class TpRequest { public ulong From; public ulong To; public float Ends; public Timer Timer; }
        private readonly Dictionary<ulong, TpJob> tpPending = new Dictionary<ulong, TpJob>();
        private readonly Dictionary<ulong, TpRequest> tpRequests = new Dictionary<ulong, TpRequest>(); // keyed by target

        private int HomesLimit(BasePlayer p) => IsVip(p) ? cfg.Teleport.VipHomes : cfg.Teleport.Homes;
        private int CountdownFor(BasePlayer p) => IsVip(p) ? cfg.Teleport.VipCountdown : cfg.Teleport.Countdown;
        private int UsedToday(PlayerData d, string kind) { if (d.UsageDay != Today) { d.UsageDay = Today; d.UsedToday.Clear(); } int n; return d.UsedToday.TryGetValue(kind, out n) ? n : 0; }
        private int LeftToday(BasePlayer p, string kind) => cfg.Teleport.Daily <= 0 ? int.MaxValue : Mathf.Max(0, cfg.Teleport.Daily - UsedToday(P(p), kind));
        private double CooldownLeft(BasePlayer p, string kind) { double t; return P(p).TpCooldown.TryGetValue(kind, out t) ? Math.Max(0, t - Now) : 0; }

        private string CanTeleport(BasePlayer p, string kind)
        {
            if (!cfg.Teleport.Enabled) return "Teleport is turned off.";
            if (p.IsDead() || p.IsWounded()) return "You can't teleport right now.";
            if (p.isMounted) return "Get off what you're riding first.";
            if (p.IsSwimming()) return "You can't teleport while swimming.";
            if (p.metabolism != null && p.metabolism.bleeding.value > 0) return "You're bleeding. Heal first.";
            if (p.SecondsSinceAttacked < 10f) return $"You were hurt recently. Wait {Mathf.CeilToInt(10f - p.SecondsSinceAttacked)}s.";
            if (tpPending.ContainsKey(p.userID)) return "You're already teleporting.";
            if (LeftToday(p, kind) <= 0) return "No teleports of this type left today.";
            var cd = CooldownLeft(p, kind); if (cd > 0) return $"Cooldown: {Dur(cd)} left" + (cfg.Teleport.SkipCost > 0 && cfg.Coins.Enabled ? $" (skip for {cfg.Teleport.SkipCost} {Cur.ToLower()} in /tp)" : "") + ".";
            return null;
        }

        private void StartTp(BasePlayer p, Vector3 to, string label, string kind, bool instant = false)
        {
            var why = CanTeleport(p, kind); if (why != null) { Say(p, why); return; }
            var secs = instant ? 0 : CountdownFor(p);
            if (secs <= 0) { DoTp(p, to, label, kind); return; }
            var job = new TpJob { Who = p.userID, To = to, Label = label, Kind = kind, Ends = Time.realtimeSinceStartup + secs };
            job.Timer = timer.Once(secs, () => { tpPending.Remove(p.userID); if (p != null && p.IsConnected && !p.IsDead()) DoTp(p, to, label, kind); });
            tpPending[p.userID] = job;
            Say(p, $"Teleporting to <color=#9CC05A>{label}</color> in {secs}s. Don't get hurt. /tpc to cancel.");
            if (openUi.ContainsKey(p.userID) && openUi[p.userID] == "Teleport") OpenInfo(p, "Teleport");
        }
        private void DoTp(BasePlayer p, Vector3 to, string label, string kind)
        {
            if (p.isMounted) p.EnsureDismounted();
            if (p.HasParent()) p.SetParent(null, true, true);
            p.Teleport(to);
            var d = P(p); UsedToday(d, kind); int n; d.UsedToday[kind] = (d.UsedToday.TryGetValue(kind, out n) ? n : 0) + 1;
            if (cfg.Teleport.CooldownMinutes > 0) d.TpCooldown[kind] = Now + cfg.Teleport.CooldownMinutes * 60;
            dataDirty = true; Say(p, $"Teleported to <color=#9CC05A>{label}</color>.");
        }
        private void CancelTp(ulong id, string why)
        {
            TpJob j; if (!tpPending.TryGetValue(id, out j)) return;
            j.Timer?.Destroy(); tpPending.Remove(id);
            if (why != null) Say(BasePlayer.FindByID(id), $"Teleport cancelled: {why}.");
        }

        // Taking damage cancels a teleport countdown; admins in god mode take no damage.
        private object OnEntityTakeDamage(BaseCombatEntity entity, HitInfo info)
        {
            var p = entity as BasePlayer; if (p == null || !((ulong)p.userID).IsSteamId()) return null;
            if (godMode.Contains(p.userID)) return true;
            if (info != null && info.damageTypes.Total() > 0 && tpPending.ContainsKey(p.userID)) CancelTp(p.userID, "you got hurt");
            return null;
        }

        private Vector3? WarpSpot(string key)
        {
            string s; if (cfg.Teleport.WarpSpots.TryGetValue(key, out s)) { var v = s.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); if (v.Length == 3) return new Vector3(v[0], v[1], v[2]); }
            var mon = TerrainMeta.Path?.Monuments?.FirstOrDefault(m => m != null && m.name.IndexOf(key == "outpost" ? "compound" : "bandit_town", StringComparison.OrdinalIgnoreCase) >= 0);
            if (mon == null) return null;
            var pos = mon.transform.position + mon.transform.forward * 0f; RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 60f, Vector3.down, out hit, 120f, Physics.AllLayers)) pos = hit.point + Vector3.up * 0.5f; else pos.y = TerrainMeta.HeightMap.GetHeight(pos) + 0.5f;
            return pos;
        }

        [ChatCommand("sethome")] private void CmdSetHome(BasePlayer p, string c, string[] a) => SetHome(p, a.Length > 0 ? a[0] : null);
        [ChatCommand("removehome")] private void CmdRemoveHome(BasePlayer p, string c, string[] a) { if (a.Length == 0) { Say(p, "/removehome name"); return; } RemoveHome(p, a[0]); }
        [ChatCommand("home")]
        private void CmdHome(BasePlayer p, string c, string[] a)
        {
            if (a.Length == 0) { OpenInfo(p, "Teleport"); return; }
            if (a[0] == "add" || a[0] == "set") { SetHome(p, a.ElementAtOrDefault(1)); return; }
            if (a[0] == "remove" || a[0] == "del") { if (a.Length > 1) RemoveHome(p, a[1]); return; }
            if (a[0] == "list") { var hs = P(p).Homes; Say(p, hs.Count == 0 ? "No homes yet. Stand in your base and type /sethome name." : "Your homes: " + string.Join(", ", hs.Select(h => h.Name))); return; }
            var home = P(p).Homes.FirstOrDefault(h => h.Name.Equals(a[0], StringComparison.OrdinalIgnoreCase));
            if (home == null) { Say(p, $"No home called {a[0]}. /home list"); return; }
            StartTp(p, home.Pos, "home " + home.Name, "home");
        }
        private bool SetHome(BasePlayer p, string name)
        {
            if (!cfg.Teleport.Enabled) { Say(p, "Teleport is turned off."); return false; }
            var d = P(p); var lim = HomesLimit(p);
            name = new string((name ?? "").ToLower().Where(char.IsLetterOrDigit).Take(12).ToArray());
            if (string.IsNullOrEmpty(name)) name = "home" + (d.Homes.Count + 1);
            if (lim > 0 && d.Homes.Count >= lim) { Say(p, $"You have {lim} homes already. Remove one first."); return false; }
            if (d.Homes.Any(h => h.Name == name)) { Say(p, $"You already have a home called {name}."); return false; }
            if (!p.IsBuildingAuthed()) { Say(p, "Stand inside your own base (where you have building privilege) to set a home."); return false; }
            var pos = p.transform.position; d.Homes.Add(new Home { Name = name, X = pos.x, Y = pos.y, Z = pos.z }); dataDirty = true;
            Say(p, $"Home <color=#9CC05A>{name}</color> set. Use /home {name}."); return true;
        }
        private void RemoveHome(BasePlayer p, string name)
        {
            var n = P(p).Homes.RemoveAll(h => h.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            dataDirty = true; Say(p, n > 0 ? $"Home {name} removed." : $"No home called {name}.");
        }
        [ChatCommand("outpost")] private void CmdOutpost(BasePlayer p, string c, string[] a) => Warp(p, "outpost");
        [ChatCommand("bandit")] private void CmdBandit(BasePlayer p, string c, string[] a) => Warp(p, "bandit");
        private void Warp(BasePlayer p, string key)
        {
            if (!cfg.Teleport.Warps) { Say(p, "Outpost and Bandit teleports are turned off."); return; }
            var pos = WarpSpot(key); if (pos == null) { Say(p, $"This map has no {(key == "outpost" ? "Outpost" : "Bandit Camp")}."); return; }
            StartTp(p, pos.Value, key == "outpost" ? "Outpost" : "Bandit Camp", key);
        }
        [ChatCommand("setwarp")]
        private void CmdSetWarp(BasePlayer p, string c, string[] a)
        {
            if (!IsAdmin(p)) return; var k = (a.ElementAtOrDefault(0) ?? "").ToLower();
            if (k != "outpost" && k != "bandit") { Say(p, "/setwarp outpost|bandit (stand where players should arrive) · /setwarp reset outpost|bandit"); return; }
            var v = p.transform.position; cfg.Teleport.WarpSpots[k] = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", v.x, v.y, v.z); SaveConfig(); Say(p, $"{k} arrival spot saved.");
        }

        [ChatCommand("tpr")]
        private void CmdTpr(BasePlayer p, string c, string[] a) { if (a.Length == 0) { OpenInfo(p, "Teleport"); return; } RequestTp(p, FindOnline(string.Join(" ", a))); }
        private void RequestTp(BasePlayer p, BasePlayer t)
        {
            if (t == null || t == p) { Say(p, "Player not found."); return; }
            var why = CanTeleport(p, "tpr"); if (why != null) { Say(p, why); return; }
            if (cfg.Teleport.TeamInstant && p.currentTeam != 0 && p.currentTeam == t.currentTeam) { StartTp(p, t.transform.position, t.displayName, "tpr"); return; }
            if (tpRequests.Values.Any(r => r.From == p.userID)) { Say(p, "You already have a request out. /tpc to cancel it."); return; }
            TpRequest old; if (tpRequests.TryGetValue(t.userID, out old)) { Say(p, $"{t.displayName} already has a request waiting. Try again soon."); return; }
            var req = new TpRequest { From = p.userID, To = t.userID, Ends = Time.realtimeSinceStartup + cfg.Teleport.RequestSeconds };
            req.Timer = timer.Once(cfg.Teleport.RequestSeconds, () => { if (tpRequests.Remove(t.userID)) { Say(p, $"{t.displayName} didn't answer."); if (t != null) CuiHelper.DestroyUi(t, UiTp); } });
            tpRequests[t.userID] = req;
            Say(p, $"Asked {t.displayName}. They have {cfg.Teleport.RequestSeconds}s to accept.");
            Say(t, $"<color=#E3B15A>{p.displayName}</color> wants to teleport to you. /tpa to accept, /tpc to deny.");
            DrawTpRequest(t, p);
        }
        [ChatCommand("tpa")]
        private void CmdTpa(BasePlayer t, string c, string[] a)
        {
            TpRequest r; if (!tpRequests.TryGetValue(t.userID, out r)) { Say(t, "No one is asking to teleport to you."); return; }
            tpRequests.Remove(t.userID); r.Timer?.Destroy(); CuiHelper.DestroyUi(t, UiTp);
            var from = BasePlayer.FindByID(r.From); if (from == null) { Say(t, "They left."); return; }
            Say(t, $"Accepted. {from.displayName} is on the way."); StartTp(from, t.transform.position, t.displayName, "tpr");
        }
        [ChatCommand("tpc")]
        private void CmdTpc(BasePlayer p, string c, string[] a)
        {
            if (tpPending.ContainsKey(p.userID)) { CancelTp(p.userID, "you cancelled it"); return; }
            TpRequest r;
            if (tpRequests.TryGetValue(p.userID, out r)) { tpRequests.Remove(p.userID); r.Timer?.Destroy(); CuiHelper.DestroyUi(p, UiTp); Say(p, "Request denied."); Say(BasePlayer.FindByID(r.From), $"{p.displayName} said no."); return; }
            var mine = tpRequests.Values.FirstOrDefault(x => x.From == p.userID);
            if (mine != null) { tpRequests.Remove(mine.To); mine.Timer?.Destroy(); var t = BasePlayer.FindByID(mine.To); if (t != null) CuiHelper.DestroyUi(t, UiTp); Say(p, "Request cancelled."); return; }
            Say(p, "Nothing to cancel.");
        }
        private void DrawTpRequest(BasePlayer t, BasePlayer from)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = UiTp, Parent = "Hud", Components = { new CuiImageComponent { Color = Col("#1E1B17", 0.92f) }, new CuiRectTransformComponent { AnchorMin = "1 0.5", AnchorMax = "1 0.5", OffsetMin = "-330 40", OffsetMax = "-16 92" } } });
            c.Add(new CuiElement { Parent = UiTp, Components = { new CuiImageComponent { Color = Col("#E3B15A") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 1", OffsetMin = "0 0", OffsetMax = "3 0" } } });
            Txt(c, UiTp, $"<b>{Esc(from.displayName)}</b> wants to come to you", 13, "12 26", "310 48", TextAnchor.MiddleLeft, "#E3D9C6");
            Txt(c, UiTp, "Type <color=#9CC05A>/tpa</color> to accept or <color=#E8735A>/tpc</color> to say no", 12, "12 4", "310 26", TextAnchor.MiddleLeft, "#A99F8E");
            CuiHelper.DestroyUi(t, UiTp); CuiHelper.AddUi(t, c);
        }

        #endregion

        #region Kits & shop

        private string KitState(BasePlayer p, Kit k, out double wait)
        {
            wait = 0;
            if (!string.IsNullOrEmpty(k.Permission) && !permission.UserHasPermission(p.UserIDString, k.Permission) && !IsAdmin(p)) return "locked";
            double last; var d = P(p);
            if (d.KitUsed.TryGetValue(k.Name, out last))
            {
                if (k.OncePerWipe) return "claimed";
                wait = last + k.CooldownHours * 3600 - Now; if (wait > 0) return "cooldown";
            }
            return k.Cost > 0 ? "cost" : "ready";
        }
        private void ClaimKit(BasePlayer p, string name)
        {
            var k = cfg.Kits.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)); if (k == null) { Say(p, "No such kit."); return; }
            double wait; var st = KitState(p, k, out wait);
            if (st == "locked") { Say(p, "You don't have access to that kit."); return; }
            if (st == "claimed") { Say(p, "You already claimed that kit this wipe."); return; }
            if (st == "cooldown") { Say(p, $"Ready in {Dur(wait)}."); return; }
            var free = p.inventory.containerMain.capacity - p.inventory.containerMain.itemList.Count + p.inventory.containerBelt.capacity - p.inventory.containerBelt.itemList.Count;
            if (free < k.Items.Count) { Say(p, $"Make space first ({k.Items.Count} slots needed)."); return; }
            if (k.Cost > 0 && !Spend(p, k.Cost)) return;
            foreach (var it in k.Items)
            {
                var item = ItemManager.CreateByName(it.Shortname, Math.Max(1, it.Amount), it.Skin);
                if (item == null) { PrintWarning($"Kit {k.Name}: unknown item {it.Shortname}"); continue; }
                p.GiveItem(item, BaseEntity.GiveItemReason.PickedUp);
            }
            P(p).KitUsed[k.Name] = Now; dataDirty = true; Say(p, $"<color=#9CC05A>{k.Name}</color> kit claimed."); Ev("KIT", $"{p.displayName} claimed {k.Name}");
        }
        [ChatCommand("kit")]
        private void CmdKit(BasePlayer p, string c, string[] a) { if (a.Length == 0) OpenInfo(p, "Kits"); else ClaimKit(p, string.Join(" ", a)); }

        private void Buy(BasePlayer p, int index, int qty)
        {
            if (!cfg.Shop.Enabled || !cfg.Coins.Enabled) { Say(p, "The shop is closed."); return; }
            if (index < 0 || index >= cfg.Shop.Items.Count) return; var s = cfg.Shop.Items[index]; qty = Mathf.Clamp(qty, 1, 10);
            var def = ItemManager.FindItemDefinition(s.Shortname); if (def == null) { Say(p, "That item isn't available."); PrintWarning($"Shop: unknown item {s.Shortname}"); return; }
            if (!Spend(p, s.Price * qty)) return;
            var total = s.Amount * qty;
            while (total > 0) { var n = Math.Min(total, Math.Max(1, def.stackable)); p.GiveItem(ItemManager.Create(def, n), BaseEntity.GiveItemReason.PickedUp); total -= n; }
            Say(p, $"Bought {(qty > 1 ? qty + "× " : "")}<color=#9CC05A>{s.Name}</color> for {s.Price * qty} {Cur.ToLower()}.");
        }
        [ChatCommand("shop")] private void CmdShop(BasePlayer p, string c, string[] a) => OpenInfo(p, "Shop");

        #endregion

        #region Reports

        [ChatCommand("report")]
        private void CmdReport(BasePlayer p, string c, string[] a)
        {
            if (!cfg.Reports.Enabled) { Say(p, "Reports are turned off."); return; }
            if (a.Length >= 2) { var t = FindOnline(a[0]); if (t == null) { Say(p, "Player not found."); return; } SendReport(p, t.userID, t.displayName, cfg.Reports.Reasons.FirstOrDefault(r => r.Equals(a[1], StringComparison.OrdinalIgnoreCase)) ?? "Other", string.Join(" ", a.Skip(2))); return; }
            OpenReport(p);
        }
        private void SendReport(BasePlayer p, ulong target, string targetName, string reason, string details)
        {
            if (target == p.userID) { Say(p, "You can't report yourself."); return; }
            if (data.Reports.Count(r => r.Reporter == p.userID && Now - r.Time < 600) >= 3) { Say(p, "You've sent a lot of reports. Please wait a few minutes."); return; }
            var r = new Report { Id = data.NextReport++, Reporter = p.userID, ReporterName = p.displayName, Target = target, TargetName = targetName, Reason = reason, Details = details ?? "", Time = Now };
            data.Reports.Add(r); if (data.Reports.Count > 500) data.Reports.RemoveAt(0); dataDirty = true; Ev("REPORT", $"{reason} report on \"{targetName}\"");
            Say(p, $"Report #{r.Id} sent. Thanks, an admin will look at it.");
            Puts($"[Server Manager] Report #{r.Id}: {targetName} ({target}) for {reason} by {p.displayName}. {details}");
            foreach (var adm in BasePlayer.activePlayerList.Where(IsAdmin)) Say(adm, $"New report: <color=#E8735A>{targetName}</color> for {reason}. /sm to review.");
        }
        private void Resolve(BasePlayer admin, int id, string outcome, int minutes)
        {
            var r = data.Reports.FirstOrDefault(x => x.Id == id); if (r == null) return;
            var target = BasePlayer.FindByID(r.Target);
            switch (outcome)
            {
                case "warn": if (target != null) Say(target, $"<color=#E8735A>Warning from an admin:</color> {r.Reason}. Please follow the rules."); break;
                case "mute": P(r.Target, r.TargetName).MutedUntil = Now + minutes * 60; if (target != null) Say(target, $"You're muted for {Dur(minutes * 60)} ({r.Reason})."); break;
                case "kick": if (target != null) target.Kick(r.Reason); Ev("KICK", $"{r.TargetName} kicked ({r.Reason})"); break;
                case "ban":
                    ServerUsers.Set(r.Target, ServerUsers.UserGroup.Banned, r.TargetName, r.Reason + " (report #" + r.Id + ")");
                    ServerUsers.Save(); if (target != null) target.Kick("Banned: " + r.Reason); Ev("BAN", $"{r.TargetName} banned ({r.Reason})"); break;
            }
            r.Status = outcome == "none" ? "closed" : "resolved"; r.Outcome = outcome; dataDirty = true;
            Say(admin, $"Report #{r.Id} {(outcome == "none" ? "closed" : "done: " + outcome)}.");
            var rep = BasePlayer.FindByID(r.Reporter); if (rep != null) Say(rep, $"Your report on {r.TargetName} was looked at. {(outcome == "none" ? "No action was needed." : "Action was taken. Thanks!")}");
        }
        private object OnPlayerChat(BasePlayer player, string message, ConVar.Chat.ChatChannel channel)
        {
            if (player == null) return null; PlayerData d;
            if (data.Players.TryGetValue(player.userID, out d) && d.MutedUntil > Now) { Say(player, $"You're muted for {Dur(d.MutedUntil - Now)}."); return true; }
            return null;
        }

        #endregion

        #region UI basics

        private const string Bold = "robotocondensed-bold.ttf";
        private const string Reg = "robotocondensed-regular.ttf";
        private readonly Dictionary<ulong, string> openUi = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, Dictionary<string, string>> inputs = new Dictionary<ulong, Dictionary<string, string>>();
        private readonly Dictionary<ulong, Dictionary<string, string>> uiState = new Dictionary<ulong, Dictionary<string, string>>();
        private readonly HashSet<ulong> godMode = new HashSet<ulong>();

        private string In(BasePlayer p, string k) { Dictionary<string, string> d; string v; return inputs.TryGetValue(p.userID, out d) && d.TryGetValue(k, out v) ? v : ""; }
        private void SetIn(BasePlayer p, string k, string v) { Dictionary<string, string> d; if (!inputs.TryGetValue(p.userID, out d)) inputs[p.userID] = d = new Dictionary<string, string>(); d[k] = v; }
        private string St(BasePlayer p, string k, string def = "") { Dictionary<string, string> d; string v; return uiState.TryGetValue(p.userID, out d) && d.TryGetValue(k, out v) ? v : def; }
        private void SetSt(BasePlayer p, string k, string v) { Dictionary<string, string> d; if (!uiState.TryGetValue(p.userID, out d)) uiState[p.userID] = d = new Dictionary<string, string>(); d[k] = v; }

        private static string Col(string hex, float a = 1f)
        {
            Color c; if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.white;
            return string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} {3:0.###}", c.r, c.g, c.b, a);
        }
        private static string Esc(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
        // Positions are pixels from the top-left of the parent: x, y, width, height.
        private static CuiRectTransformComponent R(float x, float y, float w, float h) => new CuiRectTransformComponent
        { AnchorMin = "0 1", AnchorMax = "0 1", OffsetMin = $"{F(x)} {F(-(y + h))}", OffsetMax = $"{F(x + w)} {F(-y)}" };
        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static CuiRectTransformComponent Full => new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" };

        private void Box(CuiElementContainer c, string parent, string name, float x, float y, float w, float h, string col, float a = 1f)
            => c.Add(new CuiElement { Name = name ?? CuiHelper.GetGuid(), Parent = parent, Components = { new CuiImageComponent { Color = Col(col, a) }, R(x, y, w, h) } });
        private void Label(CuiElementContainer c, string parent, string text, int size, float x, float y, float w, float h, TextAnchor al = TextAnchor.MiddleLeft, string col = "#E3D9C6", string font = Reg)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = al, Color = Col(col) }, R(x, y, w, h) } });
        private void Txt(CuiElementContainer c, string parent, string text, int size, string oMin, string oMax, TextAnchor al, string col, string font = Reg)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = al, Color = Col(col) }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = oMin, OffsetMax = oMax } } });
        // kind: go | ghost | red | amber | off | tab | tabon
        private void Btn(CuiElementContainer c, string parent, string text, string command, float x, float y, float w, float h, string kind = "ghost", int size = 13)
        {
            string bg, fg; float a = 1f;
            switch (kind)
            {
                case "go": bg = "#6E8F2F"; fg = "#F6F1E4"; break;
                case "red": bg = "#8F3A2A"; fg = "#FFE3DA"; a = 0.55f; break;
                case "redfill": bg = cfg.General.AccentColor; fg = "#FFF3E3"; break;
                case "amber": bg = "#E3B15A"; fg = "#E3B15A"; a = 0.16f; break;
                case "off": bg = "#25211B"; fg = "#6E6556"; break;
                case "tabon": bg = cfg.General.AccentColor; fg = "#F3EBDD"; a = 0.25f; break;
                case "tab": bg = "#000000"; fg = "#A99F8E"; a = 0f; break;
                default: bg = "#25211B"; fg = "#E3D9C6"; break;
            }
            var name = CuiHelper.GetGuid();
            c.Add(new CuiElement { Name = name, Parent = parent, Components = { new CuiButtonComponent { Command = command, Color = Col(bg, a) }, R(x, y, w, h) } });
            if (kind == "tabon") c.Add(new CuiElement { Parent = name, Components = { new CuiImageComponent { Color = Col(cfg.General.AccentColor) }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 1", OffsetMin = "0 0", OffsetMax = "3 0" } } });
            c.Add(new CuiElement { Parent = name, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = Bold, Align = kind == "tab" || kind == "tabon" ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Color = Col(fg) }, kind == "tab" || kind == "tabon" ? new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "14 0", OffsetMax = "0 0" } : Full } });
        }
        private void InputBox(CuiElementContainer c, string parent, BasePlayer p, string key, string hint, float x, float y, float w, float h, int limit = 40)
        {
            var bg = CuiHelper.GetGuid(); var cur = In(p, key);
            c.Add(new CuiElement { Name = bg, Parent = parent, Components = { new CuiImageComponent { Color = Col("#25211B") }, R(x, y, w, h) } });
            c.Add(new CuiElement { Parent = bg, Components = { new CuiImageComponent { Color = Col("#40392F") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 0", OffsetMin = "0 0", OffsetMax = "0 1" } } });
            if (string.IsNullOrEmpty(cur)) c.Add(new CuiElement { Parent = bg, Components = { new CuiTextComponent { Text = hint, FontSize = 12, Font = Reg, Align = TextAnchor.MiddleLeft, Color = Col("#6E6556") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "8 0", OffsetMax = "-4 0" } } });
            c.Add(new CuiElement { Parent = bg, Components = { new CuiInputFieldComponent { Text = cur, FontSize = 13, Font = Reg, Align = TextAnchor.MiddleLeft, Color = Col("#E3D9C6"), CharsLimit = limit, Command = $"sm.in {key}", NeedsKeyboard = true }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "8 0", OffsetMax = "-4 0" } } });
        }
        private void Head(CuiElementContainer c, string parent, string title, float x, float y, float w, string stripe = "#CD412B", string right = null)
        {
            var n = CuiHelper.GetGuid(); Box(c, parent, n, x, y, w, 34, "#302A22", 0.85f); Box(c, n, null, 10, 8, 4, 18, stripe);
            Label(c, n, title.ToUpper(), 15, 22, 0, w - 30, 34, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            if (right != null) Label(c, n, right, 11, 0, 0, w - 10, 34, TextAnchor.MiddleRight, "#A99F8E");
        }
        private void Toast(BasePlayer p, string text, string col = "#9CC05A")
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = UiToast, Parent = "Hud", FadeOut = 0.4f, Components = { new CuiImageComponent { Color = Col("#1E1B17", 0.9f), FadeIn = 0.2f }, new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = "-90 150", OffsetMax = "90 176" } } });
            c.Add(new CuiElement { Parent = UiToast, Components = { new CuiTextComponent { Text = text, FontSize = 13, Font = Bold, Align = TextAnchor.MiddleCenter, Color = Col(col) }, Full } });
            CuiHelper.DestroyUi(p, UiToast); CuiHelper.AddUi(p, c);
            timer.Once(2f, () => { if (p != null) CuiHelper.DestroyUi(p, UiToast); });
        }

        // Shared window: 1040 × 580 in the middle of the screen, with a dimmed backdrop.
        private CuiElementContainer Window(string name, out string root)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = name, Parent = "Overlay", Components = { new CuiImageComponent { Color = "0 0 0 0.55", Material = "assets/content/ui/uibackgroundblur.mat" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" }, new CuiNeedsCursorComponent(), new CuiNeedsKeyboardComponent() } });
            root = name + ".w";
            c.Add(new CuiElement { Name = root, Parent = name, Components = { new CuiImageComponent { Color = Col("#1E1B17", 0.96f) }, new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-520 -290", OffsetMax = "520 290" } } });
            return c;
        }

        // Newer Rust passes console arguments as StringView instead of string: turn them into plain strings either way.
        private static string[] ArgList(ConsoleSystem.Arg arg) => arg.Args == null ? new string[0] : arg.Args.Select(x => x.ToString()).ToArray();

        [ConsoleCommand("sm.in")]
        private void CcInput(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !arg.HasArgs()) return;
            var args = ArgList(arg); if (args.Length == 0) return;
            SetIn(p, args[0], string.Join(" ", args.Skip(1)).Trim());
        }

        #endregion

        #region Info Panel

        private List<string> VisiblePages()
        {
            return cfg.Info.Pages.Where(pg => !cfg.Info.Hidden.Contains(pg)
                && (pg != "Shop" || (cfg.Shop.Enabled && cfg.Coins.Enabled)) && (pg != "Clans" || cfg.Clans.Enabled) && (pg != "Teleport" || cfg.Teleport.Enabled) && (pg != "Kits" || cfg.Kits.Count > 0)).ToList();
        }
        private string LabelOf(string pg) { string l; return cfg.Info.Labels != null && cfg.Info.Labels.TryGetValue(pg, out l) && !string.IsNullOrEmpty(l) ? l : pg; }

        [ChatCommand("info")]
        private void CmdInfo(BasePlayer p, string c, string[] a)
        {
            if (!cfg.Info.Enabled) { Say(p, "The Info Panel is turned off."); return; }
            var want = a.Length > 0 ? VisiblePages().FirstOrDefault(x => x.StartsWith(string.Join(" ", a), StringComparison.OrdinalIgnoreCase)) : null;
            OpenInfo(p, want ?? VisiblePages().FirstOrDefault() ?? "Home");
        }
        [ChatCommand("rules")] private void CmdRules(BasePlayer p, string c, string[] a) => OpenInfo(p, "Rules");
        [ChatCommand("tp")] private void CmdTp(BasePlayer p, string c, string[] a) => OpenInfo(p, "Teleport");

        private void OpenInfo(BasePlayer p, string page)
        {
            if (p == null || !p.IsConnected) return;
            var pages = VisiblePages(); if (!pages.Contains(page)) page = pages.FirstOrDefault() ?? "Home";
            string w; var c = Window(UiInfo, out w);
            // left menu
            Box(c, w, w + ".nav", 0, 0, 220, 580, "#181512", 0.6f);
            Box(c, w, null, 220, 0, 1, 580, "#3A342B");
            Box(c, w, null, 18, 20, 6, 22, cfg.General.AccentColor);
            Label(c, w, Esc(cfg.General.ServerName).ToUpper(), 19, 32, 16, 180, 30, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            float y = 60;
            foreach (var pg in pages)
            {
                var tag = pg == "Kits" ? KitsReady(p) : pg == "Teleport" && tpRequests.ContainsKey(p.userID) ? "1 REQUEST" : "";
                Btn(c, w, LabelOf(pg), $"sm.ui page {pg.Replace(' ', '_')}", 10, y, 200, 36, pg == page ? "tabon" : "tab", 15);
                if (!string.IsNullOrEmpty(tag)) { Box(c, w, w + ".tag" + pg.GetHashCode(), 140, y + 10, 62, 16, pg == "Kits" ? "#6E8F2F" : "#E3B15A"); Label(c, w + ".tag" + pg.GetHashCode(), tag, 9, 0, 0, 62, 16, TextAnchor.MiddleCenter, pg == "Kits" ? "#F6F1E4" : "#1E1B17", Bold); }
                y += 38;
            }
            if (cfg.Reports.Enabled) Btn(c, w, "⚑  Report a player", "sm.ui report", 10, 527, 200, 36, "red", 14);
            // page area
            var area = w + ".area"; Box(c, w, area, 221, 0, 819, 580, "#000000", 0f);
            var title = page == "Home" ? cfg.Info.WelcomeTitle.Replace("{player}", Esc(p.displayName)) : LabelOf(page);
            Label(c, area, title.ToUpper(), 34, 24, 16, 640, 42, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            Label(c, area, PageSub(page), 14, 24, 58, 700, 22, TextAnchor.MiddleLeft, "#D6CCB8");
            if (cfg.Coins.Enabled && (page == "Shop" || page == "Kits")) { Box(c, area, area + ".bal", 655, 20, 140, 34, "#25211B"); Label(c, area + ".bal", $"{Cur.ToUpper()}  <color=#E3B15A>{P(p).Balance}</color>", 14, 0, 0, 140, 34, TextAnchor.MiddleCenter, "#A99F8E", Bold); }
            var body = area + ".body"; Box(c, area, body, 24, 92, 771, 420, "#000000", 0f);
            switch (page)
            {
                case "Home": DrawHome(c, body, p, pages); break;
                case "Rules": DrawRules(c, body, p); break;
                case "Kits": DrawKits(c, body, p); break;
                case "Shop": DrawShop(c, body, p); break;
                case "Clans": DrawClans(c, body, p); break;
                case "Teleport": DrawTeleport(c, body, p); break;
                case "Server info": DrawServerInfo(c, body, p); break;
                case "Links": DrawLinks(c, body, p); break;
            }
            if (IsAdmin(p)) Btn(c, area, "Admin panel", "sm.ui admin", 24, 527, 130, 36, "amber", 13);
            Btn(c, area, "Close", "sm.ui close", 705, 527, 90, 36, "go", 14);
            CuiHelper.DestroyUi(p, UiInfo); CuiHelper.DestroyUi(p, UiAdmin); CuiHelper.AddUi(p, c);
            openUi[p.userID] = page;
        }
        private string PageSub(string page)
        {
            switch (page)
            {
                case "Home": return Esc(cfg.Info.WelcomeText);
                case "Rules": return "The rules everyone plays by.";
                case "Kits": return "Free kits for every player. Some refresh daily, some once per wipe.";
                case "Shop": return $"Spend {Cur.ToLower()} earned from playing.";
                case "Clans": return $"Team up, share a base and fight together. Max {cfg.Clans.MaxMembers} per clan.";
                case "Teleport": return "Go to a player, your homes, Outpost or Bandit Camp. Same as /tpr, /home, /outpost and /bandit.";
                case "Server info": return "Rates, team size and wipe times.";
                case "Links": return "Find us outside the game. Press a link to get it in chat.";
            }
            return "";
        }
        private string KitsReady(BasePlayer p) { double w; var n = cfg.Kits.Count(k => KitState(p, k, out w) == "ready"); return n > 0 ? n + " READY" : ""; }

        private void DrawHome(CuiElementContainer c, string b, BasePlayer p, List<string> pages)
        {
            var rows = cfg.Info.ServerInfo.Take(4).ToList(); float cw = rows.Count == 0 ? 0 : (771f - (rows.Count - 1) * 10) / rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                var n = b + ".i" + i; Box(c, b, n, i * (cw + 10), 0, cw, 70, "#25211B", 0.85f);
                Label(c, n, rows[i].Name.ToUpper(), 11, 12, 8, cw - 20, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
                Label(c, n, Esc(rows[i].Value), 20, 12, 28, cw - 20, 32, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            }
            var tiles = new List<string[]>();
            if (pages.Contains("Rules")) tiles.Add(new[] { "Rules", "#CD412B", cfg.Info.Rules.FirstOrDefault() ?? "", $"{cfg.Info.Rules.Count} rules", "Read the rules", "sm.ui page Rules" });
            if (pages.Contains("Kits")) { double w; var st = cfg.Kits.Count > 0 ? KitState(p, cfg.Kits[0], out w) : "none"; tiles.Add(new[] { "Kits", "#6E8F2F", st == "ready" ? $"Your {cfg.Kits[0].Name} kit is ready to claim." : "Free kits for every player.", cfg.Kits.Count + " kits", st == "ready" ? $"Claim {cfg.Kits[0].Name.ToLower()} kit" : "Open kits", st == "ready" ? $"sm.ui kit {cfg.Kits[0].Name.Replace(' ', '_')}" : "sm.ui page Kits" }); }
            if (pages.Contains("Shop")) tiles.Add(new[] { "Shop", "#E3B15A", $"You have {P(p).Balance} {Cur.ToLower()}.", cfg.Shop.Items.Count + " items", "Open shop", "sm.ui page Shop" });
            if (pages.Contains("Teleport") && tiles.Count < 3) tiles.Add(new[] { "Teleport", "#6FA3C7", "Homes, friends, Outpost and Bandit Camp.", "/home · /tpr · /outpost", "Open teleport", "sm.ui page Teleport" });
            if (tiles.Count == 0) return;
            float tw = (771f - (tiles.Count - 1) * 12) / tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i]; var n = b + ".t" + i; Box(c, b, n, i * (tw + 12), 86, tw, 330, "#25211B", 0.85f);
                Box(c, n, n + ".h", 0, 0, tw, 40, "#302A22", 0.85f); Box(c, n + ".h", null, 12, 10, 4, 20, t[1]);
                Label(c, n + ".h", t[0].ToUpper(), 18, 24, 0, tw - 30, 40, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Label(c, n, Esc(t[2]), 15, 14, 54, tw - 28, 60, TextAnchor.UpperLeft, "#E3D9C6");
                Label(c, n, t[3], 12, 14, 118, tw - 28, 20, TextAnchor.MiddleLeft, "#8A8172");
                Btn(c, n, t[4], t[5], 14, 280, tw - 28, 36, i == 1 && t[5].StartsWith("sm.ui kit") ? "go" : "ghost", 14);
            }
        }
        private void DrawRules(CuiElementContainer c, string b, BasePlayer p)
        {
            var n = b + ".r"; Box(c, b, n, 0, 0, 771, 420, "#25211B", 0.85f); float y = 10;
            for (int i = 0; i < cfg.Info.Rules.Count && y < 400; i++)
            {
                if (cfg.Info.NumberRules) { Box(c, n, n + i, 14, y + 6, 28, 28, cfg.General.AccentColor, 0.2f); Label(c, n + i, (i + 1).ToString(), 14, 0, 0, 28, 28, TextAnchor.MiddleCenter, "#E8735A", Bold); }
                Label(c, n, Esc(cfg.Info.Rules[i]), 16, cfg.Info.NumberRules ? 54 : 16, y, 700, 40, TextAnchor.MiddleLeft, "#E3D9C6");
                Box(c, n, null, 0, y + 40, 771, 1, "#2F2A23"); y += 44;
            }
        }
        private void DrawKits(CuiElementContainer c, string b, BasePlayer p)
        {
            var kits = cfg.Kits; var sel = St(p, "kit", kits.FirstOrDefault()?.Name ?? ""); var k = kits.FirstOrDefault(x => x.Name == sel) ?? kits.FirstOrDefault(); if (k == null) return;
            var l = b + ".kl"; Box(c, b, l, 0, 0, 230, 420, "#25211B", 0.85f); float y = 6;
            foreach (var kit in kits.Take(9))
            {
                double w; var st = KitState(p, kit, out w);
                Btn(c, l, kit.Name, $"sm.ui kitsel {kit.Name.Replace(' ', '_')}", 6, y, 218, 42, kit == k ? "tabon" : "tab", 15);
                Label(c, l, StateText(st, w, kit), 10, 120, y, 98, 42, TextAnchor.MiddleRight, StateCol(st), Bold); y += 46;
            }
            var d = b + ".kd"; Box(c, b, d, 242, 0, 529, 420, "#25211B", 0.85f);
            Head(c, d, k.Name + " kit", 0, 0, 529, k.Color, Esc(k.Description));
            Label(c, d, $"WHAT'S INSIDE · {k.Items.Count} ITEMS", 11, 14, 44, 400, 20, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            for (int i = 0; i < k.Items.Count && i < 12; i++)
            {
                var it = k.Items[i]; var def = ItemManager.FindItemDefinition(it.Shortname); float x = 14 + (i % 6) * 84, yy = 70 + (i / 6) * 96;
                var s = d + ".s" + i; Box(c, d, s, x, yy, 76, 76, "#302A22");
                if (def != null) c.Add(new CuiElement { Parent = s, Components = { new CuiImageComponent { ItemId = def.itemid, SkinId = it.Skin }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "8 8", OffsetMax = "-8 -8" } } });
                if (it.Amount > 1) Label(c, s, "×" + it.Amount, 11, 0, 56, 72, 18, TextAnchor.MiddleRight, "#D6CCB8", Bold);
                Label(c, d, def != null ? def.displayName.english : it.Shortname, 10, x - 4, yy + 76, 84, 16, TextAnchor.MiddleCenter, "#8A8172");
            }
            double wait; var state = KitState(p, k, out wait);
            Label(c, d, k.OncePerWipe ? "Once per wipe" : $"Every {k.CooldownHours}h", 13, 14, 300, 250, 22, TextAnchor.MiddleLeft, "#A99F8E");
            if (k.Cost > 0) Label(c, d, $"Costs {k.Cost} {Cur.ToLower()}", 13, 14, 320, 250, 22, TextAnchor.MiddleLeft, "#E3B15A");
            var label = state == "ready" ? $"Claim {k.Name} kit" : state == "cost" ? $"Buy for {k.Cost}" : state == "cooldown" ? $"Ready in {Dur(wait)}" : state == "claimed" ? "Claimed this wipe" : "Locked";
            Btn(c, d, label, $"sm.ui kit {k.Name.Replace(' ', '_')}", 14, 364, 501, 42, state == "ready" ? "go" : state == "cost" ? "amber" : "off", 16);
        }
        private string StateText(string st, double w, Kit k) => st == "ready" ? "READY" : st == "cost" ? $"{k.Cost} {Cur.ToUpper()}" : st == "cooldown" ? Dur(w).ToUpper() : st == "claimed" ? "CLAIMED" : "LOCKED";
        private string StateCol(string st) => st == "ready" ? "#9CC05A" : st == "cost" || st == "cooldown" ? "#E3B15A" : "#8A8172";

        private void DrawShop(CuiElementContainer c, string b, BasePlayer p)
        {
            var cats = new List<string> { "All" }; cats.AddRange(cfg.Shop.Items.Select(i => i.Category).Distinct());
            var cat = St(p, "cat", "All"); var page = int.Parse(St(p, "shoppage", "0"));
            var l = b + ".cats"; Box(c, b, l, 0, 0, 150, 420, "#25211B", 0.85f); float y = 6;
            foreach (var ct in cats.Take(9)) { Btn(c, l, ct, $"sm.ui cat {ct.Replace(' ', '_')}", 6, y, 138, 36, ct == cat ? "tabon" : "tab", 14); y += 40; }
            var list = cfg.Shop.Items.Select((it, i) => new { it, i }).Where(x => cat == "All" || x.it.Category == cat).ToList();
            var per = 10; var pages = Math.Max(1, (list.Count + per - 1) / per); page = Mathf.Clamp(page, 0, pages - 1);
            var g = b + ".g"; Box(c, b, g, 162, 0, 609, 420, "#000000", 0f);
            int n = 0;
            foreach (var x in list.Skip(page * per).Take(per))
            {
                float gx = (n % 2) * 306, gy = (n / 2) * 74; var cell = g + ".c" + n; Box(c, g, cell, gx, gy, 300, 68, "#25211B", 0.85f);
                var def = ItemManager.FindItemDefinition(x.it.Shortname);
                Box(c, cell, cell + ".i", 8, 8, 52, 52, "#302A22");
                if (def != null) c.Add(new CuiElement { Parent = cell + ".i", Components = { new CuiImageComponent { ItemId = def.itemid }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "5 5", OffsetMax = "-5 -5" } } });
                Label(c, cell, Esc(x.it.Name), 14, 70, 8, 150, 24, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Label(c, cell, $"<color=#E3B15A>●</color> {x.it.Price}", 13, 70, 34, 120, 24, TextAnchor.MiddleLeft, "#E3D9C6");
                Btn(c, cell, "Buy", $"sm.ui buy {x.i} 1", 222, 18, 66, 32, P(p).Balance >= x.it.Price ? "go" : "off", 13); n++;
            }
            if (pages > 1)
            {
                Btn(c, b, "‹", $"sm.ui shoppage {page - 1}", 162, 384, 36, 32, page > 0 ? "ghost" : "off");
                Label(c, b, $"{page + 1} / {pages}", 13, 202, 384, 80, 32, TextAnchor.MiddleCenter, "#A99F8E");
                Btn(c, b, "›", $"sm.ui shoppage {page + 1}", 286, 384, 36, 32, page < pages - 1 ? "ghost" : "off");
            }
        }

        private void DrawClans(CuiElementContainer c, string b, BasePlayer p)
        {
            var clan = ClanOf(p.userID);
            if (clan == null)
            {
                var a = b + ".new"; Box(c, b, a, 0, 0, 380, 420, "#25211B", 0.85f); Head(c, a, "Make a clan", 0, 0, 380, "#9CC05A");
                if (!cfg.Clans.PlayersCanCreate) { Label(c, a, "Only admins can make clans on this server.", 14, 14, 50, 350, 40, TextAnchor.UpperLeft, "#A99F8E"); }
                else
                {
                    Label(c, a, $"TAG (2–{cfg.Clans.TagLength} LETTERS)", 11, 14, 48, 340, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold); InputBox(c, a, p, "ctag", "e.g. RUST", 14, 68, 352, 34, cfg.Clans.TagLength);
                    Label(c, a, "CLAN NAME", 11, 14, 112, 340, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold); InputBox(c, a, p, "cname", "e.g. Rust Rustlers", 14, 132, 352, 34, 30);
                    Label(c, a, "Type in a box and press Enter, then press Make clan.", 12, 14, 172, 352, 20, TextAnchor.MiddleLeft, "#8A8172");
                    Btn(c, a, "Make clan", "sm.ui clancreate", 14, 204, 352, 38, "go", 15);
                }
                var inv = data.Clans.Values.Where(x => x.Invites.Contains(p.userID)).ToList();
                var r = b + ".inv"; Box(c, b, r, 392, 0, 379, 420, "#25211B", 0.85f); Head(c, r, "Invites", 0, 0, 379, "#E3B15A", inv.Count.ToString());
                if (inv.Count == 0) Label(c, r, "No invites yet. Ask a clan leader to type /clan invite " + Esc(p.displayName), 13, 14, 48, 350, 60, TextAnchor.UpperLeft, "#8A8172");
                float y = 44; foreach (var x in inv.Take(7)) { Label(c, r, $"<b>[{x.Tag}]</b> {Esc(x.Name)}  <color=#8A8172>{x.Members.Count}/{cfg.Clans.MaxMembers}</color>", 14, 14, y, 250, 36, TextAnchor.MiddleLeft); Btn(c, r, "Join", $"sm.ui clanjoin {x.Tag}", 290, y + 3, 76, 30, x.Members.Count < cfg.Clans.MaxMembers ? "go" : "off", 13); y += 42; }
                return;
            }
            var lead = clan.Owner == p.userID;
            var m = b + ".m"; Box(c, b, m, 0, 0, 480, 420, "#25211B", 0.85f); Head(c, m, $"[{clan.Tag}] {Esc(clan.Name)}", 0, 0, 480, "#CD412B", $"{clan.Members.Count} / {cfg.Clans.MaxMembers}");
            float yy = 44;
            foreach (var id in clan.Members)
            {
                var online = BasePlayer.FindByID(id) != null; var nm = P(id).Name;
                Box(c, m, null, 14, yy + 13, 8, 8, online ? "#9CC05A" : "#4A4338");
                Label(c, m, Esc(nm) + (id == clan.Owner ? "  <color=#E3B15A>LEADER</color>" : ""), 14, 30, yy, 300, 34, TextAnchor.MiddleLeft);
                if (lead && id != p.userID) Btn(c, m, "Kick", $"sm.ui clankick {id}", 392, yy + 3, 74, 28, "red", 12);
                yy += 38;
            }
            Btn(c, m, lead ? "Close clan" : "Leave clan", lead && clan.Members.Count == 1 ? "sm.ui clanleave" : lead ? "sm.ui clandisband" : "sm.ui clanleave", 14, 370, 140, 36, "red", 13);
            var r2 = b + ".act"; Box(c, b, r2, 492, 0, 279, 420, "#25211B", 0.85f); Head(c, r2, "Invite a player", 0, 0, 279, "#9CC05A");
            if (lead && clan.Members.Count < cfg.Clans.MaxMembers)
            {
                var online = BasePlayer.activePlayerList.Where(x => x != p && ClanOf(x.userID) == null).OrderBy(x => x.displayName).Take(7).ToList(); float y2 = 44;
                foreach (var o in online) { Label(c, r2, Esc(o.displayName), 13, 14, y2, 170, 32, TextAnchor.MiddleLeft); Btn(c, r2, clan.Invites.Contains(o.userID) ? "Sent" : "Invite", $"sm.ui claninvite {o.UserIDString}", 190, y2 + 2, 76, 28, clan.Invites.Contains(o.userID) ? "off" : "go", 12); y2 += 36; }
                if (online.Count == 0) Label(c, r2, "No one online to invite.", 13, 14, 50, 250, 30, TextAnchor.UpperLeft, "#8A8172");
            }
            else Label(c, r2, lead ? "Your clan is full." : "Only the leader can invite.", 13, 14, 50, 250, 30, TextAnchor.UpperLeft, "#8A8172");
            Label(c, r2, $"Clan chat: /{cfg.Clans.ChatCommand} message", 12, 14, 380, 250, 30, TextAnchor.MiddleLeft, "#A99F8E");
        }

        private void DrawTeleport(CuiElementContainer c, string b, BasePlayer p)
        {
            TpJob job;
            float top = 0;
            if (tpPending.TryGetValue(p.userID, out job))
            {
                var g = b + ".go"; Box(c, b, g, 0, 0, 771, 34, "#6E8F2F", 0.18f);
                Label(c, g, $"Teleporting to {Esc(job.Label)} in {Mathf.CeilToInt(job.Ends - Time.realtimeSinceStartup)}s · cancels if you get hurt", 14, 12, 0, 600, 34, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Btn(c, g, "Cancel", "sm.ui tpc", 680, 4, 84, 26, "ghost", 12); top = 42;
            }
            float h = 420 - top; var d = P(p); var lim = HomesLimit(p);
            // homes
            var hc = b + ".homes"; Box(c, b, hc, 0, top, 230, h, "#25211B", 0.85f); Head(c, hc, "Homes", 0, 0, 230, "#9CC05A", lim > 0 ? $"{d.Homes.Count} of {lim}" : $"{d.Homes.Count} · no limit");
            float y = 44; var left = LeftToday(p, "home"); var cd = CooldownLeft(p, "home");
            foreach (var home in d.Homes.Take(4))
            {
                var hb = hc + ".h" + home.Name; Box(c, hc, hb, 10, y, 210, 64, "#6E8F2F", 0.1f);
                Label(c, hb, Esc(home.Name), 15, 10, 4, 150, 24, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Btn(c, hb, "✕", $"sm.ui delhome {home.Name}", 178, 6, 24, 22, "red", 11);
                Btn(c, hb, cd > 0 ? (cfg.Teleport.SkipCost > 0 && cfg.Coins.Enabled ? $"Skip cooldown · {cfg.Teleport.SkipCost}" : "Wait " + Dur(cd)) : left <= 0 ? "None left today" : "Teleport home",
                    cd > 0 ? (cfg.Teleport.SkipCost > 0 && cfg.Coins.Enabled ? "sm.ui tpskip home" : "sm.ui noop") : $"sm.ui home {home.Name}", 10, 32, 192, 26, cd > 0 ? "amber" : left <= 0 ? "off" : "go", 12);
                y += 70;
            }
            if (lim <= 0 || d.Homes.Count < lim)
            {
                var nb = hc + ".new"; Box(c, hc, nb, 10, y, 210, 96, "#000000", 0f); Box(c, nb, null, 0, 0, 210, 1, "#5A5246");
                Label(c, nb, $"Home {d.Homes.Count + 1} · empty", 13, 0, 4, 210, 20, TextAnchor.MiddleLeft, "#8A8172");
                InputBox(c, nb, p, "home", "Name it, e.g. farm", 0, 26, 210, 28, 12);
                Btn(c, nb, "+ Set home where I stand", "sm.ui sethome", 0, 60, 210, 30, "amber", 12);
            }
            Label(c, hc, cfg.Teleport.Daily > 0 ? $"{left} home teleports left today" : "No daily limit", 11, 10, h - 26, 210, 20, TextAnchor.MiddleLeft, "#8A8172");
            // players
            var pc = b + ".pl"; var pw = cfg.Teleport.Warps ? 316f : 529f; Box(c, b, pc, 242, top, pw, h, "#25211B", 0.85f);
            Head(c, pc, "Players", 0, 0, pw, "#6FA3C7", cfg.Teleport.Daily > 0 ? $"{LeftToday(p, "tpr")} left today" : "");
            InputBox(c, pc, p, "tpq", "Search players… (press Enter)", 10, 42, pw - 20, 28, 24);
            var q = In(p, "tpq"); var list = BasePlayer.activePlayerList.Where(x => x != p && (q == "" || x.displayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).OrderByDescending(x => x.currentTeam != 0 && x.currentTeam == p.currentTeam).ThenBy(x => x.displayName).Take(7).ToList();
            float py = 76; var tcd = CooldownLeft(p, "tpr");
            foreach (var o in list)
            {
                var team = cfg.Teleport.TeamInstant && p.currentTeam != 0 && p.currentTeam == o.currentTeam;
                Label(c, pc, Esc(o.displayName) + (team ? "  <color=#8A8172>team</color>" : ""), 13, 14, py, pw - 120, 30, TextAnchor.MiddleLeft);
                Btn(c, pc, tcd > 0 ? Dur(tcd) : team ? "Teleport" : "Request", $"sm.ui tpr {o.UserIDString}", pw - 100, py + 2, 88, 26, tcd > 0 ? "off" : team ? "go" : "ghost", 12); py += 32;
            }
            if (list.Count == 0) Label(c, pc, "No one else is online.", 13, 14, 80, 280, 24, TextAnchor.MiddleLeft, "#8A8172");
            TpRequest req;
            if (tpRequests.TryGetValue(p.userID, out req))
            {
                var from = BasePlayer.FindByID(req.From); var rq = pc + ".rq"; Box(c, pc, rq, 10, h - 76, pw - 20, 66, "#E3B15A", 0.1f);
                Label(c, rq, $"<b>{Esc(from?.displayName ?? "?")}</b> wants to come to you · {Mathf.CeilToInt(req.Ends - Time.realtimeSinceStartup)}s", 13, 10, 4, pw - 40, 24, TextAnchor.MiddleLeft);
                Btn(c, rq, "Accept · /tpa", "sm.ui tpa", 10, 32, (pw - 50) / 2, 28, "go", 12); Btn(c, rq, "Deny · /tpc", "sm.ui tpc", 20 + (pw - 50) / 2, 32, (pw - 50) / 2, 28, "ghost", 12);
            }
            else Label(c, pc, cfg.Teleport.TeamInstant ? "Team mates teleport straight away. Everyone else gets a request." : "Every player gets a request to accept.", 11, 12, h - 30, pw - 24, 24, TextAnchor.MiddleLeft, "#8A8172");
            // warps
            if (!cfg.Teleport.Warps) return;
            var wc = b + ".w"; Box(c, b, wc, 570, top, 201, h, "#25211B", 0.85f); Head(c, wc, "Safe zones", 0, 0, 201, "#E3B15A");
            float wy = 44;
            foreach (var key in new[] { "outpost", "bandit" })
            {
                var wl = LeftToday(p, key); var wcd = CooldownLeft(p, key); var card = wc + "." + key;
                Box(c, wc, card, 10, wy, 181, 116, "#302A22", 0.6f); Box(c, card, null, 0, 0, 181, 3, "#E3B15A");
                Label(c, card, key == "outpost" ? "Outpost" : "Bandit Camp", 15, 10, 8, 120, 24, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Label(c, card, wcd > 0 ? Dur(wcd) : "READY", 11, 100, 8, 72, 24, TextAnchor.MiddleRight, wcd > 0 ? "#E3B15A" : "#9CC05A", Bold);
                Label(c, card, $"/{key} · " + (cfg.Teleport.Daily > 0 ? $"{wl} left today" : "no daily limit"), 11, 10, 34, 165, 20, TextAnchor.MiddleLeft, "#8A8172");
                Btn(c, card, wcd > 0 ? (cfg.Teleport.SkipCost > 0 && cfg.Coins.Enabled ? $"Skip · {cfg.Teleport.SkipCost}" : "Wait") : wl <= 0 ? "None left" : "Teleport",
                    wcd > 0 ? (cfg.Teleport.SkipCost > 0 && cfg.Coins.Enabled ? $"sm.ui tpskip {key}" : "sm.ui noop") : $"sm.ui warp {key}", 10, 72, 161, 32, wcd > 0 ? "amber" : wl <= 0 ? "off" : "go", 13);
                wy += 126;
            }
        }
        private void DrawServerInfo(CuiElementContainer c, string b, BasePlayer p)
        {
            var n = b + ".si"; Box(c, b, n, 0, 0, 771, 420, "#25211B", 0.85f); float y = 6;
            var rows = cfg.Info.ServerInfo.Select(r => new[] { r.Name, r.Value }).ToList();
            rows.Add(new[] { "Players online", $"{BasePlayer.activePlayerList.Count} / {ConVar.Server.maxplayers}" });
            if (cfg.Gather.Enabled) rows.Add(new[] { "Gather rate", (cfg.Gather.Gather % 1 == 0 ? ((int)cfg.Gather.Gather).ToString() : cfg.Gather.Gather.ToString("0.0", CultureInfo.InvariantCulture)) + "x" });
            if (cfg.Teleport.Enabled) rows.Add(new[] { "Homes", cfg.Teleport.Homes > 0 ? cfg.Teleport.Homes.ToString() : "Unlimited" });
            foreach (var r in rows.Take(10)) { Label(c, n, Esc(r[0]), 15, 16, y, 400, 40, TextAnchor.MiddleLeft, "#A99F8E"); Label(c, n, Esc(r[1]), 15, 360, y, 395, 40, TextAnchor.MiddleRight, "#E3D9C6", Bold); Box(c, n, null, 0, y + 40, 771, 1, "#2F2A23"); y += 41; }
        }
        private void DrawLinks(CuiElementContainer c, string b, BasePlayer p)
        {
            float y = 0; int i = 0;
            foreach (var l in cfg.Info.Links.Take(7))
            {
                var n = b + ".l" + i; Box(c, b, n, 0, y, 771, 52, "#25211B", 0.85f);
                Label(c, n, Esc(l.Name), 16, 16, 0, 200, 52, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                Label(c, n, Esc(l.Url), 14, 220, 0, 420, 52, TextAnchor.MiddleLeft, "#E8735A");
                Btn(c, n, "Get link", $"sm.ui link {i}", 660, 10, 98, 32, "ghost", 13); y += 60; i++;
            }
        }

        #endregion

        #region Report window

        private void OpenReport(BasePlayer p)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = UiReport, Parent = "Overlay", Components = { new CuiImageComponent { Color = "0 0 0 0.6" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" }, new CuiNeedsCursorComponent(), new CuiNeedsKeyboardComponent() } });
            var w = UiReport + ".w";
            c.Add(new CuiElement { Name = w, Parent = UiReport, Components = { new CuiImageComponent { Color = Col("#1E1B17", 0.98f) }, new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-320 -238", OffsetMax = "320 237" } } });
            Label(c, w, "REPORT A PLAYER", 28, 20, 14, 500, 36, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            Btn(c, w, "✕", "sm.ui rpclose", 592, 16, 32, 30, "ghost", 14);
            var who = St(p, "rpwho"); var reason = St(p, "rpreason", cfg.Reports.Reasons.FirstOrDefault() ?? "Other");
            Label(c, w, "WHO", 11, 20, 60, 200, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            InputBox(c, w, p, "rpq", "Search name… (press Enter)", 20, 80, 280, 28, 24);
            var q = In(p, "rpq"); var list = BasePlayer.activePlayerList.Where(x => x != p && (q == "" || x.displayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(x => x.displayName).Take(8).ToList();
            float y = 114; foreach (var o in list) { Btn(c, w, Esc(o.displayName), $"sm.ui rpwho {o.UserIDString}", 20, y, 280, 30, who == o.UserIDString ? "tabon" : "tab", 13); y += 32; }
            if (list.Count == 0) Label(c, w, "No players found.", 13, 20, 116, 280, 24, TextAnchor.MiddleLeft, "#8A8172");
            Label(c, w, "WHY", 11, 320, 60, 200, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            int i = 0; foreach (var r in cfg.Reports.Reasons.Take(8)) { Btn(c, w, r, $"sm.ui rpreason {r.Replace(' ', '_')}", 320 + (i % 2) * 152, 80 + (i / 2) * 36, 146, 30, r == reason ? "tabon" : "ghost", 13); i++; }
            Label(c, w, "WHAT HAPPENED (OPTIONAL)", 11, 320, 232, 300, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            InputBox(c, w, p, "rpdet", "Where, when… (press Enter)", 320, 252, 300, 28, 120);
            var target = string.IsNullOrEmpty(who) ? null : BasePlayer.FindByID(ulong.Parse(who));
            Label(c, w, target != null ? $"Reporting <b>{Esc(target.displayName)}</b> for {reason}" : "Pick a player on the left", 13, 20, 400, 420, 24, TextAnchor.MiddleLeft, "#A99F8E");
            Btn(c, w, "Send report", "sm.ui rpsend", 470, 425, 150, 36, target != null ? "redfill" : "off", 14);
            CuiHelper.DestroyUi(p, UiReport); CuiHelper.AddUi(p, c);
        }

        #endregion

        #region Admin panel

        [ChatCommand("sm")]
        private void CmdAdmin(BasePlayer p, string c, string[] a)
        {
            if (!IsAdmin(p)) { Say(p, "You need to be an admin. Add your Steam ID as owner in the Server Manager app (Players → Admins)."); return; }
            OpenAdmin(p, a.Length > 0 ? a[0] : St(p, "atab", "Dashboard"));
        }
        private void OpenAdmin(BasePlayer p, string tab)
        {
            if (tab == "Dashboard") { SetSt(p, "atab", tab); OpenDash(p); return; }
            SetSt(p, "atab", tab); string w; var c = Window(UiAdmin, out w);
            Box(c, w, null, 0, 0, 1040, 56, "#000000", 0f); Box(c, w, null, 20, 16, 8, 24, cfg.General.AccentColor);
            Label(c, w, "SERVER MANAGER <size=12><color=#A99F8E>by Bottle Of Lean</color></size>", 22, 38, 10, 520, 36, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
            Label(c, w, $"{Esc(ConVar.Server.hostname)} · {BasePlayer.activePlayerList.Count} online", 13, 380, 10, 520, 36, TextAnchor.MiddleRight, "#A99F8E");
            Btn(c, w, "✕", "sm.ui close", 992, 12, 34, 32, "ghost", 14); Box(c, w, null, 0, 56, 1040, 1, "#3A342B");
            var tabs = new[] { "Dashboard", "Players", "Reports", "Built-ins" }; float y = 72;
            var open = data.Reports.Count(r => r.Status == "open");
            foreach (var t in tabs) { Btn(c, w, t + (t == "Reports" && open > 0 ? $"  <color=#E3B15A>{open}</color>" : ""), $"sm.ui atab {t}", 10, y, 200, 36, t == tab ? "tabon" : "tab", 15); y += 40; }
            Btn(c, w, "Open Info Panel", "sm.ui page Home", 10, 527, 200, 36, "ghost", 13);
            Box(c, w, null, 220, 57, 1, 523, "#3A342B");
            var body = w + ".b"; Box(c, w, body, 240, 72, 780, 492, "#000000", 0f);
            switch (tab)
            {
                case "Players": AdminPlayers(c, body, p); break;
                case "Reports": AdminReports(c, body, p); break;
                case "Built-ins": AdminBuiltIns(c, body, p); break;
                default: AdminDash(c, body, p); break;
            }
            CuiHelper.DestroyUi(p, UiAdmin); CuiHelper.DestroyUi(p, UiInfo); CuiHelper.AddUi(p, c); openUi[p.userID] = "admin";
        }
        private void AdminDash(CuiElementContainer c, string b, BasePlayer p)
        {
            var stats = new[] {
                new[] { "PLAYERS", $"{BasePlayer.activePlayerList.Count} / {ConVar.Server.maxplayers}", $"{ServerMgr.Instance?.connectionQueue?.Queued ?? 0} in queue" },
                new[] { "SERVER FPS", Performance.report.frameRate.ToString(), "target 30+" },
                new[] { "ENTITIES", BaseNetworkable.serverEntities.Count.ToString("N0"), "on the map" },
                new[] { "UPTIME", Dur(Time.realtimeSinceStartup), "since restart" } };
            for (int i = 0; i < 4; i++) { var n = b + ".s" + i; Box(c, b, n, i * 197, 0, 188, 76, "#25211B", 0.85f); Label(c, n, stats[i][0], 11, 12, 8, 160, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold); Label(c, n, stats[i][1], 22, 12, 26, 170, 30, TextAnchor.MiddleLeft, "#E3D9C6", Bold); Label(c, n, stats[i][2], 11, 12, 54, 160, 16, TextAnchor.MiddleLeft, "#8A8172"); }
            var q = b + ".q"; Box(c, b, q, 0, 90, 384, 250, "#25211B", 0.85f); Head(c, q, "Quick actions", 0, 0, 384);
            Btn(c, q, "Save world", "sm.ui act save", 12, 46, 174, 36); Btn(c, q, "Skip to day", "sm.ui act day", 198, 46, 174, 36);
            Btn(c, q, "Make it night", "sm.ui act night", 12, 90, 174, 36); Btn(c, q, godMode.Contains(p.userID) ? "God mode: ON" : "God mode: off", "sm.ui act god", 198, 90, 174, 36, godMode.Contains(p.userID) ? "go" : "ghost");
            Btn(c, q, "Noclip (fly)", "sm.ui act noclip", 12, 134, 174, 36); Btn(c, q, "Heal me", "sm.ui act heal", 198, 134, 174, 36);
            Label(c, q, "BROADCAST TO EVERYONE", 11, 12, 180, 300, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            InputBox(c, q, p, "bc", "Message… (press Enter)", 12, 200, 270, 34, 120); Btn(c, q, "Send", "sm.ui act broadcast", 290, 200, 82, 34, "go");
            var r = b + ".r"; Box(c, b, r, 396, 90, 384, 250, "#25211B", 0.85f); Head(c, r, "Needs attention", 0, 0, 384, "#E3B15A", data.Reports.Count(x => x.Status == "open") + " open");
            float y = 44; foreach (var rp in data.Reports.Where(x => x.Status == "open").OrderByDescending(x => x.Time).Take(5)) { Label(c, r, $"<b>{Esc(rp.TargetName)}</b>  <color=#8A8172>{rp.Reason} · by {Esc(rp.ReporterName)}</color>", 13, 12, y, 280, 34, TextAnchor.MiddleLeft); Btn(c, r, "Review", $"sm.ui review {rp.Id}", 296, y + 3, 76, 28, "amber", 12); y += 38; }
            if (y == 44) Label(c, r, "Nothing needs you right now.", 13, 12, 50, 350, 24, TextAnchor.MiddleLeft, "#8A8172");
            var g = b + ".g"; Box(c, b, g, 0, 352, 780, 140, "#25211B", 0.85f); Head(c, g, "Built-in features", 0, 0, 780, "#6FA3C7");
            var feats = new[] { new[] { "Info Panel", cfg.Info.Enabled ? "on" : "off" }, new[] { "Coins", cfg.Coins.Enabled ? "on" : "off" }, new[] { "Gather & Loot", cfg.Gather.Enabled ? cfg.Gather.Gather + "x" : "off" }, new[] { "Skip Night", cfg.Night.Enabled ? cfg.Night.Percent + "%" : "off" }, new[] { "Clans", cfg.Clans.Enabled ? data.Clans.Count + " clans" : "off" }, new[] { "Teleport", cfg.Teleport.Enabled ? "on" : "off" }, new[] { "Reports", cfg.Reports.Enabled ? "on" : "off" } };
            for (int i = 0; i < feats.Length; i++) { float x = 12 + (i % 4) * 192, yy = 46 + (i / 4) * 44; Label(c, g, feats[i][0], 14, x, yy, 120, 36, TextAnchor.MiddleLeft); Label(c, g, feats[i][1].ToUpper(), 11, x + 100, yy, 76, 36, TextAnchor.MiddleRight, feats[i][1] == "off" ? "#8A8172" : "#9CC05A", Bold); }
        }
        private void AdminPlayers(CuiElementContainer c, string b, BasePlayer p)
        {
            InputBox(c, b, p, "apq", "Search players… (press Enter)", 0, 0, 380, 32, 24);
            var q = In(p, "apq"); var page = int.Parse(St(p, "apage", "0"));
            var list = BasePlayer.activePlayerList.Where(x => q == "" || x.displayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || x.UserIDString.Contains(q)).OrderBy(x => x.displayName).ToList();
            var per = 10; var pages = Math.Max(1, (list.Count + per - 1) / per); page = Mathf.Clamp(page, 0, pages - 1);
            var t = b + ".t"; Box(c, b, t, 0, 42, 780, 410, "#25211B", 0.85f);
            Label(c, t, "PLAYER", 11, 12, 0, 200, 30, TextAnchor.MiddleLeft, "#A99F8E", Bold); Label(c, t, "COINS", 11, 250, 0, 80, 30, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            float y = 30;
            foreach (var o in list.Skip(page * per).Take(per))
            {
                Box(c, t, null, 0, y, 780, 1, "#2F2A23");
                Label(c, t, Esc(o.displayName) + (IsAdmin(o) ? "  <color=#E3B15A>ADMIN</color>" : ""), 13, 12, y, 230, 37, TextAnchor.MiddleLeft);
                Label(c, t, P(o).Balance.ToString(), 13, 250, y, 70, 37, TextAnchor.MiddleLeft, "#E3B15A");
                var id = o.UserIDString; float bx = 330;
                foreach (var a in new[] { new[] { "Go to", "goto", "ghost" }, new[] { "Bring", "bring", "ghost" }, new[] { "Heal", "heal", "ghost" }, new[] { "+100", "coins", "amber" }, new[] { "Kick", "kick", "red" }, new[] { "Ban", "ban", "red" } })
                { Btn(c, t, a[0], $"sm.ui pact {a[1]} {id}", bx, y + 5, 68, 27, a[2], 12); bx += 74; }
                y += 37;
            }
            if (pages > 1) { Btn(c, b, "‹ Back", $"sm.ui apage {page - 1}", 0, 460, 80, 30, page > 0 ? "ghost" : "off"); Label(c, b, $"{page + 1} / {pages}", 13, 86, 460, 80, 30, TextAnchor.MiddleCenter, "#A99F8E"); Btn(c, b, "Next ›", $"sm.ui apage {page + 1}", 170, 460, 80, 30, page < pages - 1 ? "ghost" : "off"); }
        }
        private void AdminReports(CuiElementContainer c, string b, BasePlayer p)
        {
            var sel = St(p, "rid"); var open = data.Reports.Where(r => r.Status == "open").OrderByDescending(r => r.Time).ToList();
            var l = b + ".l"; Box(c, b, l, 0, 0, 300, 492, "#25211B", 0.85f); Head(c, l, "Open reports", 0, 0, 300, "#E3B15A", open.Count.ToString());
            float y = 44; foreach (var r in open.Take(11)) { Btn(c, l, $"{Esc(r.TargetName)} · {r.Reason}", $"sm.ui review {r.Id}", 6, y, 288, 36, sel == r.Id.ToString() ? "tabon" : "tab", 13); y += 40; }
            if (open.Count == 0) Label(c, l, "No open reports.", 13, 12, 50, 270, 24, TextAnchor.MiddleLeft, "#8A8172");
            var rep = data.Reports.FirstOrDefault(r => r.Id.ToString() == sel && r.Status == "open") ?? open.FirstOrDefault();
            var d = b + ".d"; Box(c, b, d, 312, 0, 468, 492, "#25211B", 0.85f);
            if (rep == null) { Label(c, d, "Pick a report on the left.", 14, 16, 16, 400, 30, TextAnchor.MiddleLeft, "#8A8172"); return; }
            Head(c, d, $"Report #{rep.Id} · {Esc(rep.TargetName)}", 0, 0, 468, "#E8735A", DateTimeOffset.FromUnixTimeSeconds((long)rep.Time).UtcDateTime.ToString("dd MMM HH:mm") + " UTC");
            Label(c, d, $"<color=#A99F8E>Reason</color>  {rep.Reason}", 14, 16, 46, 440, 24, TextAnchor.MiddleLeft);
            Label(c, d, $"<color=#A99F8E>Sent by</color>  {Esc(rep.ReporterName)}", 14, 16, 72, 440, 24, TextAnchor.MiddleLeft);
            Label(c, d, $"<color=#A99F8E>Online</color>  {(BasePlayer.FindByID(rep.Target) != null ? "<color=#9CC05A>yes</color>" : "no")}  ·  <color=#A99F8E>Reports on them</color>  {data.Reports.Count(x => x.Target == rep.Target)}", 14, 16, 98, 440, 24, TextAnchor.MiddleLeft);
            Box(c, d, d + ".det", 16, 130, 436, 110, "#0F0E0C"); Label(c, d + ".det", string.IsNullOrEmpty(rep.Details) ? "<color=#6E6556>No details given.</color>" : Esc(rep.Details), 13, 10, 6, 416, 98, TextAnchor.UpperLeft);
            Label(c, d, "WHAT HAPPENS", 11, 16, 254, 300, 18, TextAnchor.MiddleLeft, "#A99F8E", Bold);
            var acts = new[] { new[] { "Warn them", "warn 0", "ghost" }, new[] { "Mute 1 hour", "mute 60", "amber" }, new[] { "Mute 24 hours", "mute 1440", "amber" }, new[] { "Kick", "kick 0", "red" }, new[] { "Ban", "ban 0", "red" }, new[] { "No action · close", "none 0", "ghost" } };
            for (int i = 0; i < acts.Length; i++) Btn(c, d, acts[i][0], $"sm.ui resolve {rep.Id} {acts[i][1]}", 16 + (i % 2) * 222, 276 + (i / 2) * 44, 214, 36, acts[i][2], 13);
            Label(c, d, "The person who reported gets told it was looked at.", 12, 16, 450, 436, 24, TextAnchor.MiddleLeft, "#8A8172");
        }
        private void AdminBuiltIns(CuiElementContainer c, string b, BasePlayer p)
        {
            Label(c, b, "Turn features on and off, and change the main numbers. Everything else is in oxide/config/ServerManager.json (edit it in the Server Manager app → Plugins → Config).", 13, 0, 0, 780, 36, TextAnchor.UpperLeft, "#A99F8E");
            var rows = new List<string[]>
            {
                new[] { "Info Panel", "info", cfg.Info.Enabled ? "on" : "off", "" , ""},
                new[] { "Coins", "coins", cfg.Coins.Enabled ? "on" : "off", "Per minute online", cfg.Coins.PerMinuteOnline.ToString() },
                new[] { "Gather & Loot", "gather", cfg.Gather.Enabled ? "on" : "off", "Gather multiplier", cfg.Gather.Gather.ToString("0.0", CultureInfo.InvariantCulture) + "x" },
                new[] { "Loot multiplier", "loot", "", "Crates and barrels", cfg.Gather.Loot.ToString("0.0", CultureInfo.InvariantCulture) + "x" },
                new[] { "Skip Night", "night", cfg.Night.Enabled ? "on" : "off", "Votes needed", cfg.Night.Percent + "%" },
                new[] { "Clans", "clans", cfg.Clans.Enabled ? "on" : "off", "Max in a clan", cfg.Clans.MaxMembers.ToString() },
                new[] { "Teleport", "tp", cfg.Teleport.Enabled ? "on" : "off", "Homes per player", cfg.Teleport.Homes > 0 ? cfg.Teleport.Homes.ToString() : "Unlimited" },
                new[] { "Teleport cooldown", "tpcool", "", "Minutes", cfg.Teleport.CooldownMinutes.ToString() },
                new[] { "Reports", "reports", cfg.Reports.Enabled ? "on" : "off", "", "" },
            };
            float y = 44;
            foreach (var r in rows)
            {
                var n = b + ".r" + r[1]; Box(c, b, n, 0, y, 780, 44, "#25211B", 0.85f);
                Label(c, n, r[0], 15, 14, 0, 220, 44, TextAnchor.MiddleLeft, "#E3D9C6", Bold);
                if (r[2] != "") Btn(c, n, r[2] == "on" ? "ON" : "OFF", $"sm.ui feat {r[1]}", 230, 8, 70, 28, r[2] == "on" ? "go" : "off", 12);
                if (r[3] != "") { Label(c, n, r[3], 13, 330, 0, 200, 44, TextAnchor.MiddleLeft, "#A99F8E"); Btn(c, n, "−", $"sm.ui num {r[1]} -1", 560, 8, 32, 28); Label(c, n, r[4], 14, 596, 0, 100, 44, TextAnchor.MiddleCenter, "#E3D9C6", Bold); Btn(c, n, "+", $"sm.ui num {r[1]} 1", 700, 8, 32, 28); }
                y += 48;
            }
        }

        #endregion


        #region Image dashboard (made from the design)

        // The dashboard background is an image of the design with the live parts left empty.
        // Live numbers, the chart, the lists and invisible buttons are drawn on top.
        private string dashImg;
        private readonly List<string[]> events = new List<string[]>(); // time, type, text
        private readonly Dictionary<ulong, Vector3> lastPos = new Dictionary<ulong, Vector3>();
        private readonly Dictionary<ulong, int> idleMinutes = new Dictionary<ulong, int>();
        private readonly HashSet<ulong> restartArmed = new HashSet<ulong>();

        private void LoadImages()
        {
            dashImg = (cfg.General.DashboardImage ?? "").Trim();
            if (dashImg == "") PrintWarning("No dashboard image link set. Put the link to dashboard.png in the config under \"Dashboard image link\".");
        }
        private void Ev(string type, string text)
        {
            events.Insert(0, new[] { DateTime.Now.ToString("HH:mm"), type, text });
            if (events.Count > 30) events.RemoveAt(events.Count - 1);
        }
        private void TrackMinute()
        {
            var key = DateTime.Now.ToString("yyyy-MM-dd HH"); int peak; var n = BasePlayer.activePlayerList.Count;
            if (!data.PlayerHours.TryGetValue(key, out peak) || n > peak) { data.PlayerHours[key] = n; dataDirty = true; }
            if (data.PlayerHours.Count > 48) foreach (var old in data.PlayerHours.Keys.OrderBy(k => k).Take(data.PlayerHours.Count - 48).ToList()) data.PlayerHours.Remove(old);
            foreach (var p in BasePlayer.activePlayerList)
            {
                Vector3 was; var pos = p.transform.position;
                if (lastPos.TryGetValue(p.userID, out was) && Vector3.Distance(was, pos) < 0.5f) { int m; idleMinutes.TryGetValue(p.userID, out m); idleMinutes[p.userID] = m + 1; }
                else idleMinutes[p.userID] = 0;
                lastPos[p.userID] = pos;
            }
        }
        private DateTime NextWipe()
        {
            DayOfWeek day; if (!Enum.TryParse(cfg.General.WipeDay, true, out day)) day = DayOfWeek.Thursday;
            TimeSpan t; if (!TimeSpan.TryParse(cfg.General.WipeTime, out t)) t = new TimeSpan(19, 0, 0);
            var now = DateTime.Now; var d = now.Date.Add(t);
            for (int i = 0; i < 8; i++) { var c = d.AddDays(i); if (c.DayOfWeek == day && c > now) return c; }
            return d.AddDays(7);
        }
        private static double HookMs(Plugin pl)
        {
            object t = pl.TotalHookTime;
            if (t is TimeSpan) return ((TimeSpan)t).TotalMilliseconds;
            try { return Convert.ToDouble(t) * 1000.0; } catch { return 0; }
        }

        private void Text(CuiElementContainer c, string parent, string text, int size, float x, float y, float w, float h, string col, TextAnchor al = TextAnchor.MiddleLeft, string font = Reg)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = al, Color = Col(col) }, R(x, y, w, h) } });
        private void Hit(CuiElementContainer c, string parent, string cmd, float x, float y, float w, float h)
            => c.Add(new CuiElement { Parent = parent, Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, R(x, y, w, h) } });

        private void OpenDash(BasePlayer p)
        {
            LoadImages();
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Name = UiAdmin, Parent = "Overlay", Components = { new CuiImageComponent { Color = "0 0 0 0.45", Material = "assets/content/ui/uibackgroundblur.mat" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" }, new CuiNeedsCursorComponent(), new CuiNeedsKeyboardComponent() } });
            var w = UiAdmin + ".w";
            c.Add(new CuiElement { Name = w, Parent = UiAdmin, Components = { new CuiRawImageComponent { Url = dashImg, Color = "1 1 1 1" }, new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-600 -320", OffsetMax = "600 320" } } });
            const string Mono = "droidsansmono.ttf";
            var online = BasePlayer.activePlayerList.Count; var wipe = NextWipe(); var toWipe = (wipe - DateTime.Now).TotalSeconds;

            // header
            Text(c, w, $"{Esc(ConVar.Server.hostname)}  ·  Next wipe in {Dur(toWipe)}", 13, 432, 16, 600, 28, "#C9BFAB");
            // stat cards
            var memMb = Performance.report.memoryUsageSystem;
            var stats = new[]
            {
                new[] { $"{online} / {ConVar.Server.maxplayers}", $"{ServerMgr.Instance?.connectionQueue?.Queued ?? 0} in queue" },
                new[] { Performance.report.frameRate.ToString(), "target 30+" },
                new[] { memMb >= 1024 ? (memMb / 1024f).ToString("0.0", CultureInfo.InvariantCulture) + " GB" : memMb + " MB", "used by server" },
                new[] { BaseNetworkable.serverEntities.Count.ToString("N0", CultureInfo.InvariantCulture), "on the map" },
                new[] { Dur(Time.realtimeSinceStartup), "since restart" },
                new[] { Dur(toWipe), wipe.ToString("ddd HH:mm", CultureInfo.InvariantCulture) },
            };
            var xs = new[] { 251f, 409f, 568f, 726f, 885f, 1043f };
            for (int i = 0; i < 6; i++) { Text(c, w, stats[i][0], 18, xs[i], 101, 130, 24, "#E3D9C6", TextAnchor.MiddleLeft, Mono); Text(c, w, stats[i][1], 11, xs[i], 124, 130, 16, "#8A8172"); }

            // players chart: one bar per hour for the last 24 hours
            var now = DateTime.Now; var vals = new int[24]; var labels = new string[24];
            for (int i = 0; i < 24; i++) { var h = now.AddHours(i - 23); int v; data.PlayerHours.TryGetValue(h.ToString("yyyy-MM-dd HH"), out v); vals[i] = v; labels[i] = h.ToString("HH:00"); }
            var max = Mathf.Max(1, vals.Max()); var peakIdx = Array.IndexOf(vals, vals.Max());
            Text(c, w, $"Peak <color=#E3D9C6>{vals.Max()}</color> at {labels[peakIdx]}", 12, 640, 172, 195, 18, "#A99F8E", TextAnchor.MiddleRight);
            const float cx = 255f, cw = 580f, cb = 352f, ch = 150f; var bw = cw / 24f;
            for (int i = 0; i < 24; i++)
            {
                var bh = Mathf.Max(2f, ch * vals[i] / max);
                c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col(i == 23 ? "#CD412B" : "#6E8F2F") }, R(cx + i * bw + 2, cb - bh, bw - 4, bh) } });
            }
            for (int i = 0; i < 5; i++) { var idx = i * 6; Text(c, w, i == 4 ? "now" : labels[idx], 11, cx + idx * bw + (i == 4 ? -36 : 0), 358, 60, 16, "#8A8172", i == 4 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, Mono); }

            // quick actions (the buttons are part of the image; these are click areas over them)
            Hit(c, w, "sm.ui dash save", 874, 199, 141, 38);
            Hit(c, w, "sm.ui dash day", 1023, 199, 141, 38);
            Hit(c, w, "sm.ui dash idle", 874, 245, 141, 38);
            if (restartArmed.Contains(p.userID)) { c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col("#CD412B") }, R(1023, 245, 141, 38) } }); Text(c, w, "Click again: restart in 5 min", 11, 1023, 245, 141, 38, "#FFF3E3", TextAnchor.MiddleCenter, Bold); }
            Hit(c, w, "sm.ui dash restart", 1023, 245, 141, 38);
            var bc = In(p, "bc");
            if (string.IsNullOrEmpty(bc)) Text(c, w, "Message to all players (press Enter)", 12, 884, 314, 205, 34, "#6E6556");
            c.Add(new CuiElement { Parent = w, Components = { new CuiInputFieldComponent { Text = bc, FontSize = 12, Font = Reg, Align = TextAnchor.MiddleLeft, Color = Col("#E3D9C6"), CharsLimit = 120, Command = "sm.in bc", NeedsKeyboard = true }, R(884, 314, 205, 34) } });
            Hit(c, w, "sm.ui dash broadcast", 1102, 312, 62, 36);

            // plugin health: slowest plugins by total hook time
            var pls = plugins.GetAll().Where(x => x != null && !x.IsCorePlugin).ToList();
            Text(c, w, $"<color=#9CC05A>{pls.Count}</color> running", 12, 253, 432, 200, 18, "#C9BFAB");
            var slow = pls.Select(x => new { x.Title, Ms = HookMs(x) }).OrderByDescending(x => x.Ms).Take(4).ToList();
            var slowMax = Math.Max(1.0, slow.Count > 0 ? slow[0].Ms : 1.0); float py = 456;
            foreach (var pl in slow)
            {
                Text(c, w, Esc(pl.Title), 12, 253, py, 98, 18, "#E3D9C6");
                c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col("#3A342B") }, R(350, py + 6, 112, 6) } });
                c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col("#CD412B") }, R(350, py + 6, Mathf.Max(3f, (float)(112 * pl.Ms / slowMax)), 6) } });
                Text(c, w, pl.Ms >= 1000 ? (pl.Ms / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " s" : Math.Round(pl.Ms) + " ms", 11, 463, py, 50, 18, "#A99F8E", TextAnchor.MiddleRight, Mono);
                py += 24;
            }
            Hit(c, w, "sm.ui atab Built-ins", 450, 408, 60, 20);

            // recent events
            var colors = new Dictionary<string, string> { ["JOIN"] = "#9CC05A", ["KIT"] = "#9CC05A", ["REPORT"] = "#E3B15A", ["BAN"] = "#E8735A", ["KICK"] = "#E8735A", ["LEAVE"] = "#A99F8E" };
            float ey = 431;
            if (events.Count == 0) Text(c, w, "Nothing yet. Joins, reports, kits and bans show up here.", 12, 545, ey, 320, 20, "#8A8172");
            foreach (var e in events.Take(6))
            {
                string col; if (!colors.TryGetValue(e[1], out col)) col = "#A99F8E";
                Text(c, w, e[0], 12, 545, ey, 46, 20, "#8A8172", TextAnchor.MiddleLeft, Mono);
                Text(c, w, e[1], 12, 594, ey, 62, 20, col, TextAnchor.MiddleLeft, Bold);
                Text(c, w, Esc(e[2]), 12, 658, ey, 210, 20, "#E3D9C6");
                ey += 26;
            }
            Hit(c, w, "sm.ui atab Reports", 820, 408, 55, 20);

            // open reports, grouped by player
            var open = data.Reports.Where(r => r.Status == "open").ToList();
            if (open.Count > 0)
            {
                c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col("#8F2F22") }, R(1140, 409, 22, 16) } });
                Text(c, w, open.Count.ToString(), 11, 1140, 409, 22, 16, "#FFE3DA", TextAnchor.MiddleCenter, Bold);
            }
            var groups = open.GroupBy(r => r.Target).Select(g => new { First = g.OrderByDescending(r => r.Time).First(), N = g.Count() }).OrderByDescending(x => x.First.Time).Take(3).ToList();
            float ry = 438;
            if (groups.Count == 0) Text(c, w, "No open reports.", 12, 913, ry, 240, 20, "#8A8172");
            foreach (var g in groups)
            {
                Text(c, w, Esc(g.First.TargetName), 14, 913, ry, 175, 18, "#E3D9C6", TextAnchor.MiddleLeft, Bold);
                Text(c, w, $"{Esc(g.First.Reason)} · {g.N} report{(g.N == 1 ? "" : "s")}", 11, 913, ry + 17, 175, 15, "#A99F8E");
                c.Add(new CuiElement { Parent = w, Components = { new CuiButtonComponent { Command = $"sm.ui review {g.First.Id}", Color = Col("#25211B") }, R(1095, ry, 69, 30) } });
                Text(c, w, "Resolve", 12, 1095, ry, 69, 30, "#E3D9C6", TextAnchor.MiddleCenter, Bold);
                c.Add(new CuiElement { Parent = w, Components = { new CuiImageComponent { Color = Col("#3A342B") }, R(906, ry + 40, 258, 1) } });
                ry += 47;
            }

            // menu and close
            Hit(c, w, "sm.ui atab Built-ins", 11, 118, 196, 40);   // Plugins
            Hit(c, w, "sm.ui atab Players", 11, 162, 196, 40);     // Players
            Hit(c, w, "sm.ui atab Players", 11, 206, 196, 40);     // Permissions
            Hit(c, w, "sm.ui atab Reports", 11, 250, 196, 40);     // Logs
            Hit(c, w, "sm.ui atab Built-ins", 11, 294, 196, 40);   // Settings
            Hit(c, w, "sm.ui close", 1135, 11, 44, 36);

            CuiHelper.DestroyUi(p, UiAdmin); CuiHelper.DestroyUi(p, UiInfo); CuiHelper.AddUi(p, c); openUi[p.userID] = "admin";
        }

        private void DashAct(BasePlayer p, string what)
        {
            switch (what)
            {
                case "save": ConsoleSystem.Run(ConsoleSystem.Option.Server, "server.save"); Say(p, "World saved."); break;
                case "day": TOD_Sky.Instance.Cycle.Hour = 9f; Say(p, "It's day."); break;
                case "idle":
                {
                    var idle = BasePlayer.activePlayerList.Where(x => !IsAdmin(x) && idleMinutes.ContainsKey(x.userID) && idleMinutes[x.userID] >= 15).ToList();
                    foreach (var x in idle) { Ev("KICK", $"{x.displayName} kicked (idle)"); x.Kick("Idle for 15 minutes"); }
                    Say(p, idle.Count == 0 ? "Nobody has been idle for 15 minutes." : $"Kicked {idle.Count} idle player{(idle.Count == 1 ? "" : "s")}.");
                    break;
                }
                case "restart":
                    if (!restartArmed.Remove(p.userID)) { restartArmed.Add(p.userID); timer.Once(5f, () => restartArmed.Remove(p.userID)); break; }
                    ConsoleSystem.Run(ConsoleSystem.Option.Server, "restart 300 \"Server restart\""); Say(p, "Restart in 5 minutes. Players are being warned."); Ev("RESTART", $"Restart started by {p.displayName}");
                    break;
                case "broadcast":
                {
                    var m = In(p, "bc"); if (string.IsNullOrEmpty(m)) { Say(p, "Type a message, press Enter, then Send."); break; }
                    SayAll($"<color=#E3B15A>{Esc(m)}</color>"); SetIn(p, "bc", ""); break;
                }
            }
            OpenDash(p);
        }


        #endregion

        #region UI commands

        [ConsoleCommand("sm.ui")]
        private void CcUi(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !arg.HasArgs()) return;
            var a = ArgList(arg); if (a.Length == 0) return; var cmd = a[0]; string page; openUi.TryGetValue(p.userID, out page);
            Func<int, string> s = n => a.Length > n ? a[n].Replace('_', ' ') : "";
            switch (cmd)
            {
                case "close": DestroyAll(p); return;
                case "noop": return;
                case "page": OpenInfo(p, s(1)); return;
                case "admin": if (IsAdmin(p)) OpenAdmin(p, St(p, "atab", "Dashboard")); return;
                case "report": CuiHelper.DestroyUi(p, UiInfo); OpenReport(p); return;
                // kits & shop
                case "kitsel": SetSt(p, "kit", s(1)); OpenInfo(p, "Kits"); return;
                case "kit": ClaimKit(p, s(1)); OpenInfo(p, page == "Home" ? "Home" : "Kits"); return;
                case "cat": SetSt(p, "cat", s(1)); SetSt(p, "shoppage", "0"); OpenInfo(p, "Shop"); return;
                case "shoppage": SetSt(p, "shoppage", s(1)); OpenInfo(p, "Shop"); return;
                case "buy": Buy(p, int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1); OpenInfo(p, "Shop"); return;
                case "link": { int i; if (int.TryParse(a[1], out i) && i < cfg.Info.Links.Count) Say(p, $"{cfg.Info.Links[i].Name}: <color=#E8735A>{cfg.Info.Links[i].Url}</color>"); return; }
                // clans
                case "clancreate": if (ClanCreate(p, In(p, "ctag"), In(p, "cname"))) { SetIn(p, "ctag", ""); SetIn(p, "cname", ""); } OpenInfo(p, "Clans"); return;
                case "clanjoin": ClanJoin(p, s(1)); OpenInfo(p, "Clans"); return;
                case "claninvite": ClanInvite(p, a[1]); OpenInfo(p, "Clans"); return;
                case "clankick": ClanKick(p, a[1]); OpenInfo(p, "Clans"); return;
                case "clanleave": ClanLeave(p); OpenInfo(p, "Clans"); return;
                case "clandisband": ClanDisband(p); OpenInfo(p, "Clans"); return;
                // teleport
                case "home": { var h = P(p).Homes.FirstOrDefault(x => x.Name == a[1]); if (h != null) StartTp(p, h.Pos, "home " + h.Name, "home"); if (!tpPending.ContainsKey(p.userID)) OpenInfo(p, "Teleport"); else DestroyAll(p); return; }
                case "sethome": if (SetHome(p, In(p, "home"))) SetIn(p, "home", ""); OpenInfo(p, "Teleport"); return;
                case "delhome": RemoveHome(p, a[1]); OpenInfo(p, "Teleport"); return;
                case "warp": Warp(p, a[1]); if (!tpPending.ContainsKey(p.userID)) OpenInfo(p, "Teleport"); else DestroyAll(p); return;
                case "tpr": { ulong id; if (ulong.TryParse(a[1], out id)) RequestTp(p, BasePlayer.FindByID(id)); if (tpPending.ContainsKey(p.userID)) DestroyAll(p); else OpenInfo(p, "Teleport"); return; }
                case "tpa": CmdTpa(p, "tpa", new string[0]); OpenInfo(p, "Teleport"); return;
                case "tpc": CmdTpc(p, "tpc", new string[0]); OpenInfo(p, "Teleport"); return;
                case "tpskip": { var k = a[1]; if (cfg.Teleport.SkipCost > 0 && CooldownLeft(p, k) > 0 && Spend(p, cfg.Teleport.SkipCost)) { P(p).TpCooldown.Remove(k); dataDirty = true; Say(p, "Cooldown skipped."); } OpenInfo(p, "Teleport"); return; }
                // reports
                case "rpclose": CuiHelper.DestroyUi(p, UiReport); return;
                case "rpwho": SetSt(p, "rpwho", a[1]); OpenReport(p); return;
                case "rpreason": SetSt(p, "rpreason", s(1)); OpenReport(p); return;
                case "rpsend":
                {
                    ulong id; if (!ulong.TryParse(St(p, "rpwho"), out id)) { OpenReport(p); return; }
                    var t = BasePlayer.FindByID(id); SendReport(p, id, t != null ? t.displayName : P(id).Name, St(p, "rpreason", "Other"), In(p, "rpdet"));
                    SetIn(p, "rpdet", ""); SetSt(p, "rpwho", ""); CuiHelper.DestroyUi(p, UiReport); return;
                }
            }
            if (!IsAdmin(p)) return;
            switch (cmd)
            {
                case "atab": OpenAdmin(p, s(1)); return;
                case "dash": DashAct(p, a.Length > 1 ? a[1] : ""); return;
                case "apage": SetSt(p, "apage", a[1]); OpenAdmin(p, "Players"); return;
                case "review": SetSt(p, "rid", a[1]); OpenAdmin(p, "Reports"); return;
                case "resolve": Resolve(p, int.Parse(a[1]), a[2], int.Parse(a[3])); SetSt(p, "rid", ""); OpenAdmin(p, "Reports"); return;
                case "act": AdminAct(p, a[1]); OpenAdmin(p, "Dashboard"); return;
                case "pact": PlayerAct(p, a[1], ulong.Parse(a[2])); OpenAdmin(p, "Players"); return;
                case "feat": ToggleFeature(a[1]); SaveConfig(); OpenAdmin(p, "Built-ins"); return;
                case "num": Nudge(a[1], int.Parse(a[2])); SaveConfig(); OpenAdmin(p, "Built-ins"); return;
            }
        }
        private void AdminAct(BasePlayer p, string what)
        {
            switch (what)
            {
                case "save": ConsoleSystem.Run(ConsoleSystem.Option.Server, "server.save"); Say(p, "World saved."); break;
                case "day": TOD_Sky.Instance.Cycle.Hour = 9f; Say(p, "It's day."); break;
                case "night": TOD_Sky.Instance.Cycle.Hour = 22f; Say(p, "It's night."); break;
                case "god": if (!godMode.Remove(p.userID)) godMode.Add(p.userID); Say(p, godMode.Contains(p.userID) ? "God mode on." : "God mode off."); break;
                case "noclip": if (p.IsAdmin) p.SendConsoleCommand("noclip"); else Say(p, "Noclip needs you to be an owner (ownerid)."); break;
                case "heal": p.health = p.MaxHealth(); p.metabolism.calories.value = p.metabolism.calories.max; p.metabolism.hydration.value = p.metabolism.hydration.max; p.metabolism.bleeding.value = 0; p.SendNetworkUpdate(); Say(p, "Healed."); break;
                case "broadcast": { var m = In(p, "bc"); if (string.IsNullOrEmpty(m)) { Say(p, "Type a message first, then press Enter."); return; } SayAll($"<color=#E3B15A>{Esc(m)}</color>"); SetIn(p, "bc", ""); break; }
            }
        }
        private void PlayerAct(BasePlayer admin, string what, ulong id)
        {
            var t = BasePlayer.FindByID(id); if (t == null) { Say(admin, "They left."); return; }
            switch (what)
            {
                case "goto": admin.Teleport(t.transform.position); break;
                case "bring": t.Teleport(admin.transform.position); Say(t, "An admin brought you to them."); break;
                case "heal": t.health = t.MaxHealth(); t.metabolism.bleeding.value = 0; t.SendNetworkUpdate(); Say(admin, $"Healed {t.displayName}."); break;
                case "coins": P(t).Balance += 100; dataDirty = true; Say(admin, $"Gave {t.displayName} 100 {Cur.ToLower()}."); Say(t, $"An admin gave you 100 {Cur.ToLower()}."); break;
                case "kick": Ev("KICK", $"{t.displayName} kicked by {admin.displayName}"); t.Kick("Kicked by an admin"); Say(admin, $"Kicked {t.displayName}."); break;
                case "ban": ServerUsers.Set(t.userID, ServerUsers.UserGroup.Banned, t.displayName, "Banned by an admin"); ServerUsers.Save(); Ev("BAN", $"{t.displayName} banned by {admin.displayName}"); t.Kick("Banned"); Say(admin, $"Banned {t.displayName}."); break;
            }
        }
        private void ToggleFeature(string k)
        {
            switch (k)
            {
                case "info": cfg.Info.Enabled = !cfg.Info.Enabled; break;
                case "coins": cfg.Coins.Enabled = !cfg.Coins.Enabled; break;
                case "gather": cfg.Gather.Enabled = !cfg.Gather.Enabled; break;
                case "night": cfg.Night.Enabled = !cfg.Night.Enabled; if (!cfg.Night.Enabled && nightVoteActive) EndNightVote(false); break;
                case "clans": cfg.Clans.Enabled = !cfg.Clans.Enabled; break;
                case "tp": cfg.Teleport.Enabled = !cfg.Teleport.Enabled; break;
                case "reports": cfg.Reports.Enabled = !cfg.Reports.Enabled; break;
            }
        }
        private void Nudge(string k, int d)
        {
            switch (k)
            {
                case "coins": cfg.Coins.PerMinuteOnline = Mathf.Clamp(cfg.Coins.PerMinuteOnline + d, 0, 100); break;
                case "gather": cfg.Gather.Gather = Mathf.Clamp(cfg.Gather.Gather + d * 0.5f, 0.5f, 20f); break;
                case "loot": cfg.Gather.Loot = Mathf.Clamp(cfg.Gather.Loot + d * 0.5f, 0.5f, 10f); break;
                case "night": cfg.Night.Percent = Mathf.Clamp(cfg.Night.Percent + d * 5, 10, 100); break;
                case "clans": cfg.Clans.MaxMembers = Mathf.Clamp(cfg.Clans.MaxMembers + d, 1, 20); break;
                case "tp": cfg.Teleport.Homes = cfg.Teleport.Homes == 0 ? (d < 0 ? 10 : 0) : (cfg.Teleport.Homes + d > 10 ? 0 : Mathf.Max(1, cfg.Teleport.Homes + d)); break;
                case "tpcool": cfg.Teleport.CooldownMinutes = Mathf.Clamp(cfg.Teleport.CooldownMinutes + d, 0, 120); break;
            }
        }

        #endregion
    }
}
