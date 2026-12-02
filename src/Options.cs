using System.Collections.Generic;
using Menu.Remix.MixedUI;
using UnityEngine;

namespace PainMod;

public class Options : OptionInterface {
    public static Configurable<float> PainFac;
    public static Configurable<bool> Overlay;
    public static Configurable<bool> PainStun;
    public static Configurable<float> PainStunThreshold;
    public static Configurable<bool> PainDeath;
    public static Configurable<float> PainDeathThreshold;
    public static readonly (Configurable<bool> conf, string name, string desc)[] sources = [
        (null, "Stun", "Makes any stun cause pain. (Excludes ones caused by the pain)"),
        (null, "Impacts", "Terrain impacts will cause pain"),
        (null, "General violence", "Most types of violence (getting hit with rocks, explosions, bees etc.) will cause pain"),
        (null, "Lizard bites", "Lizard bites will cause pain. The scale depends on the lizard's kill chance"),
        (null, "Flames", "Being close to an open flame will cause pain.")
    ];
    public static readonly Dictionary<string, Configurable<bool>> sourceConfig = [];
    private readonly Color red = new(0.85f, 0.35f, 0.4f);
    public Options() {
        PainFac = config.Bind("painmod_painfac", 1f, new ConfigurableInfo("Pain values will be multiplied by this"));
        Overlay = config.Bind("painmod_overlay", true, new ConfigurableInfo("Shows a red overlay when in pain"));
        PainStun = config.Bind("painmod_painstun", true, new ConfigurableInfo("Stuns the player if the pain is high enough. Disabling will make the mod purely cosmetic"));
        PainStunThreshold = config.Bind("painmod_painstunthreshold", 1f, new ConfigurableInfo("At what point stuns will take effect. Defaults to 1"));
        PainDeath = config.Bind("painmod_paindeath", false, new ConfigurableInfo("High enough pain values will kill the player. May turn normally harmless things into lethal hazards"));
        PainDeathThreshold = config.Bind("painmod_paindeaththreshold", 3f, new ConfigurableInfo("At what point will pain kill you (death only occurs if stuns can). Defaults to 3"));
        for (int i = 0; i < sources.Length; i++) {
            sources[i].conf = config.Bind($"painmod_{sources[i].name.ToLower().Replace(' ', '_')}source", true, new ConfigurableInfo(sources[i].desc));
            sourceConfig.Add(sources[i].name, sources[i].conf);
        }
    }
    private OpUpdown painFacUd;
    private OpCheckBox overlayCheck;
    private OpCheckBox painStunCheck;
    private OpUpdown painStunTh;
    private OpCheckBox painDeathCheck;
    private OpUpdown painDeathTh;
    //private Dictionary<string, OpCheckBox> sourceBoxes = [];
    public override void Initialize() {
        base.Initialize();
        var tab = new OpTab(this);
        Tabs = [tab];
        tab.AddItems(new OpLabel(new Vector2(20, 575), new Vector2(580, 25), "General config", bigText: true));
        painFacUd = new OpUpdown(PainFac, new Vector2(300, 497), 100) {
            description = PainFac.info.description
        };
        tab.AddItems(new OpLabel(new Vector2(40, 500), new Vector2(280, 25), "Pain factor", FLabelAlignment.Left), painFacUd);
        overlayCheck = new OpCheckBox(Overlay, new Vector2(10, 470)) {
            description = Overlay.info.description
        };
        tab.AddItems(new OpLabel(new Vector2(40, 470), new Vector2(280, 25), "Overlay", FLabelAlignment.Left), overlayCheck);
        painStunCheck = new OpCheckBox(PainStun, new Vector2(10, 435)) {
            description = PainStun.info.description
        };
        painStunTh = new OpUpdown(PainStunThreshold, new Vector2(300, 432), 100f) {
            description = PainStunThreshold.info.description
        };
        tab.AddItems(new OpLabel(new Vector2(40, 435), new Vector2(280, 25), "Stun", FLabelAlignment.Left), painStunCheck, painStunTh);
        painDeathCheck = new OpCheckBox(PainDeath, new Vector2(10, 400)) {
            description = PainDeath.info.description,
            colorEdge = red
        };
        painDeathTh = new OpUpdown(PainDeathThreshold, new Vector2(300, 397), 100f) {
            description = PainDeathThreshold.info.description,
            colorEdge = red,
            colorText = red
        };
        tab.AddItems(new OpLabel(new Vector2(40, 400), new Vector2(280, 25), "Lethal pain", FLabelAlignment.Left) { color = red } , painDeathCheck, painDeathTh,
            new OpLabel(new Vector2(10, 330), new Vector2(580, 25), "Pain sources", bigText: true));
        int y = 290;
        int x = 10;
        foreach ((var conf, string name, string desc) in sources) {
            var box = new OpCheckBox(conf, new Vector2(x, y)) {
                description = desc
            };
            //sourceBoxes.Add(name, box);
            tab.AddItems(box, new OpLabel(new Vector2(x + 30, y), new Vector2(100, 25), name, FLabelAlignment.Left));
            y -= 30;
            if (y > 40) continue;
            y = 320;
            x += 150;
        }
    }
}