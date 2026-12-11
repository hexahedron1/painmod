using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ArenaBehaviors;
using MonoMod.Cil;
using MoreSlugcats;
using RWCustom;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PainMod;

public class PlayerData {
    public float pain;
    public PainOverlay overlay;
}
public static class Hooks {
    public static readonly ConditionalWeakTable<Player, PlayerData> playerData = new();
    public static bool GetPainData(this Player key, out PlayerData data) {
        if (key.isSlugpup) {
            data = null;
            return false;
        }
        data = playerData.GetOrCreateValue(key);
        return data != null;
    }
    public static readonly Dictionary<SlugcatStats.Name, float> PainFac = [];
    public static float GetPainFac(this Player player) => PainFac.TryGetValue(player.slugcatStats.name, out float res) ? res : 1f;
    public static void AddPain(this Player plr, float pain) {
        if (!plr.GetPainData(out var data)) return;
        data.pain += Math.Min(pain, 2) * (data.pain > 2f ? 1/data.pain : 1) * Mathf.Exp(-Mathf.Pow(2, data.pain/10)) * Options.PainFac.Value * (1 - plr.Adrenaline/2);
    }
    public static bool Init;
    public static void Apply() {
        On.DebugMouse.Update += On_DebugMouse_Update;
        On.Creature.Violence += On_Creature_Violence;
        On.RainWorld.OnModsInit += On_RainWorld_OnModsInit;
        On.Player.Update += On_Player_Update;
        On.Player.TerrainImpact += On_Player_TerrainImpact;
        On.Player.Stun += On_Player_Stun;
        On.Player.Grabbed += On_Player_Grabbed;
        On.Watcher.FlameJet.UpdateDamage += On_FlameJet_UpdateDamage;
        On.Player.ObjectEaten += On_Player_ObjectEaten;
    }
    private static void On_Player_ObjectEaten(On.Player.orig_ObjectEaten orig, Player self, IPlayerEdible edible) {
        orig(self, edible);
        if (!Options.FoodHealing.Value || !self.GetPainData(out var data)) return;
        var m = Options.foodFacConfig.TryGetValue(edible.GetType().Name, out var value) ? value.Value : Options.DefaultFoodFac.Value;
        Plugin.Logger.LogDebug($"Healed pain from food: {m}");
        data.pain = Mathf.Max(data.pain - m * edible.FoodPoints, 0);
    }
    private static void On_FlameJet_UpdateDamage(On.Watcher.FlameJet.orig_UpdateDamage orig, Watcher.FlameJet self) {
        orig(self);
        foreach (var objs in self.room.physicalObjects) {
            foreach (var obj in objs) {
                if (obj is not Player player) continue;
                Vector2 vector2 = player.mainBodyChunk.pos - self.pos;
                for (int i = 0; i < self.jetPos.Length - 1; i++) {
                    float t = (Time.frameCount % 10) * 0.1f;
                    Vector2 b = Vector2.Lerp(self.jetPos[i], self.jetPos[i + 1], t);
                    float num1 = Mathf.Lerp(self.jetScale[i], self.jetScale[i + 1], t);
                    float num3 = Vector2.Distance(vector2, b);
                    if (num3 >= num1*1.5) continue;
                    player.AddPain(0.00125f * self.temperature);
                }
            }
        }
    }
    private static void On_Player_Grabbed(On.Player.orig_Grabbed orig, Player self, Creature.Grasp grasp) {
        orig(self, grasp);
        if (grasp.grabber is not Lizard lizard) return;
        if (!Options.sourceConfig["Lizard bites"].Value) return;
        float p = Mathf.Sqrt(lizard.lizardParams.biteDamageChance);
        self.AddPain(p);
    }
    private static void On_Player_Stun(On.Player.orig_Stun orig, Player self, int st) {
        orig(self, st);
        if (self.room.physicalObjects.Any(x => x.Any(y => y is Oracle)) || !Options.sourceConfig["Stun"].Value) return;
        self.AddPain(st/80f);
    }
    public static void PainlessStun(this Player player, int st) {
        if (player.room != null) {
            if (player.Malnourished)
                st = Mathf.RoundToInt(st * (player.exhausted ? 2f : 1.5f));
            if (st > Random.Range(5, 12)) {
                if (player.dangerGrasp == null && (!ModManager.MMF || !MMF.cfgJetfishItemProtection.Value || player.stunDamageType != Creature.DamageType.Blunt))
                    player.LoseAllGrasps();
                player.standing = false;
                player.feetStuckPos = null;
            }
            if (st > Random.Range(40, 80) && player.spearOnBack is { spear: not null } && (!ModManager.MMF || !MMF.cfgJetfishItemProtection.Value || player.stunDamageType != Creature.DamageType.Blunt))
                player.spearOnBack.DropSpear();
            if ((ModManager.MSC || ModManager.CoopAvailable) && st > Random.Range(40, 80) && player.slugOnBack is { slugcat: not null } && player.stunDamageType != Creature.DamageType.Blunt)
                player.slugOnBack.DropSlug();
            if (st > player.stun && st > 10) {
                player.room.PlaySound(SoundID.UI_Slugcat_Stunned_Init, player.mainBodyChunk);
                player.lastStun = st;
            }
        }
        if (ModManager.MSC && player.Wounded)
            player.aerobicLevel = 1f;
        player.stun = Mathf.Max(player.stun, st);
    }
    private static void On_Player_TerrainImpact(On.Player.orig_TerrainImpact orig, Player self, int chunk, IntVector2 direction, float speed, bool firstContact) {
        orig(self, chunk, direction, speed, firstContact);
        if (!self.GetPainData(out var data) || !firstContact) return;
        if (data.pain > 0.1f) self.AddPain(data.pain*speed/100);
        if (!Options.sourceConfig["Impacts"].Value) return;
        if (speed <= (self.isGourmand ? 40f : 35f) || self.immuneToFallDamage > 0 && (!ModManager.MSC || self.tongue is { Attached: true })) return;
        var p = Custom.LerpMap(speed, self.isGourmand ? 40f : 35f, self.isGourmand ? 80f : 60f, 0.1f, 1.4f, 2.5f);
        self.AddPain(p);
    }
    private static void On_Player_Update(On.Player.orig_Update orig, Player self, bool eu) {
        orig(self, eu);
        if (!self.GetPainData(out var data)) return;
        float p = data.pain * (1 - self.Adrenaline);
        if (p > 0) {
            if (data.overlay != null && data.overlay.room != self.room) {
                data.overlay.Destroy();
                data.overlay = null;
            }
            if (data.overlay == null) {
                data.overlay = new PainOverlay(self);
                self.room.AddObject(data.overlay);
            }
            data.overlay.pain = self.dead ? 0f : p;
        }
        if (data.overlay != null && p <= 0 && Mathf.Approximately(data.overlay.fade, 0f)) {
            data.overlay.Destroy();
            data.overlay = null;
        }
        self.exhausted = self.exhausted || p > 0.5f;
        //self.deaf = (int)Mathf.Max(self.deaf, p > 1f ? Mathf.Lerp(0f, 120f, Mathf.Clamp(Custom.LerpMap(p, 1f, 2f, 0, 120), 0, 1)) : 0f); 
        if (data.pain > 0) data.pain -= 0.00025f*(Mathf.Pow(data.pain, 2f) + 1)*(1 + self.Adrenaline)*(self.bodyMode == Player.BodyModeIndex.Crawl ? 1.2f : 1);
    }
    private static void On_RainWorld_OnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self) {
        orig(self);
        if (Init) return;
        Init = true;
        try {
            MachineConnector.SetRegisteredOI("hexahedron1.pain", new Options());
            string file = AssetManager.ResolveFilePath("PainMultipliers.txt");
            if (!File.Exists(file)) return;
            Plugin.Logger.LogInfo("Parsing pain multipliers");
            foreach (string line in File.ReadAllLines(file)) {
                string[] split = Regex.Split(line, ":");
                if (!ExtEnumBase.TryParse(typeof(SlugcatStats.Name), split[0], false, out var name)) {
                    Plugin.Logger.LogWarning($"Unknown SlugcatStats.Name: {split[0]}");
                    continue;
                }
                if (!float.TryParse(split[1], out float fac)) {
                    Plugin.Logger.LogWarning($"Unable to parse as float: {split[1]}");
                    continue;
                }
                PainFac.Add((SlugcatStats.Name)name, fac);
                Plugin.Logger.LogInfo($"{name}: {fac}");
            }
        } catch (Exception e) {
            Plugin.Logger.LogError("ERROR");
            Plugin.Logger.LogError(e);
        }
    }
    private static void On_Creature_Violence(On.Creature.orig_Violence orig, Creature self, BodyChunk source, Vector2? directionAndMomentum, BodyChunk hitChunk, PhysicalObject.Appendage.Pos hitAppendage, Creature.DamageType type, float damage, float stunBonus) {
        orig(self, source, directionAndMomentum, hitChunk, hitAppendage, type, damage, stunBonus);
        if (self is not Player plr || self.room.physicalObjects.Any(x => x.Any(y => y is Oracle)) || !Options.sourceConfig["General violence"].Value) return;
        float p = (damage + stunBonus / 40f)*plr.GetPainFac();
        plr.AddPain(p);
    }
    private static void On_DebugMouse_Update(On.DebugMouse.orig_Update orig, DebugMouse self, bool eu) {
        orig(self, eu);
        if (!self.room.readyForAI || !self.room.BeingViewed) return;
        string text = self.label.text;
        text += "\n== Pain data ==";
        int i = 0;
        foreach (var player in self.room.PlayersInRoom) {
            if (!player.GetPainData(out var data)) continue;
            text += $"\n  Player {i++}\n    pain: {data.pain}\n    adrenaline: {player.Adrenaline}";
            if (data.overlay != null) text += $"\n    spike: {data.overlay.spike}\n      counter: {data.overlay.spikeCounter}";
            text += $"\n    oracle in room: {self.room.physicalObjects.Any(x => x.Any(y => y is Oracle))}";
        }
        self.label.text = text;
        self.label2.text = text;
    }
    public static void Unapply() {
        On.DebugMouse.Update -= On_DebugMouse_Update;
        On.Creature.Violence -= On_Creature_Violence;
        On.RainWorld.OnModsInit -= On_RainWorld_OnModsInit;
        On.Player.Update -= On_Player_Update;
        On.Player.TerrainImpact -= On_Player_TerrainImpact;
        On.Player.Stun -= On_Player_Stun;
        On.Player.Grabbed -= On_Player_Grabbed;
        On.Watcher.FlameJet.UpdateDamage -= On_FlameJet_UpdateDamage;
    }
}