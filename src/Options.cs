using System.Collections.Generic;
using System.Linq;
using Menu.Remix.MixedUI;
using MoreSlugcats;
using UnityEngine;
using Watcher;

namespace PainMod;

public class Options : OptionInterface {
    #region Pain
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
    private OpUpdown painFacUd;
    private OpCheckBox overlayCheck;
    private OpCheckBox painStunCheck;
    private OpUpdown painStunTh;
    private OpCheckBox painDeathCheck;
    private OpUpdown painDeathTh;
    #endregion
    #region Countermeasures
    public static Configurable<bool> Painkillers;
    public static Configurable<bool> FoodHealing;
    public static Configurable<float> DefaultFoodFac;
    public static readonly (Configurable<float> conf, float def, string id, string name)[] foodFactors = [
        (null, 0.1f, nameof(DangleFruit), "Blue fruit"),
        (null, 0.08f, nameof(WaterNut), "Bubble fruit"),
        (null, 0.08f, nameof(SlimeMold), "Slime mold / popcorn seeds"),
        (null, 0.15f,  nameof(Fly), "Batflies"),
        (null, 0.25f,  nameof(SmallNeedleWorm), "Noodleflies"),
        (null, 0.12f, nameof(VultureGrub), "Vulture grubs"),
        (null, 0.14f, nameof(Hazer), "Hazers"),
        (null, 0.14f, nameof(JellyFish), "Jellyfish"),
        (null, 0.2f,  nameof(Centipede), "Centipedes"),
        (null, 0.15f,  nameof(EggBugEgg), "Eggbug eggs"),
        (null, 0.1f, nameof(SSOracleSwarmer), "Five Pebbles' neurons"),
        (null, 0.1f, nameof(SLOracleSwarmer), "Looks to the Moon's neurons"),
        (null, 0.1f, nameof(GooieDuck), "Gooieducks"),
        (null, 0.1f, nameof(LillyPuck), "Lilypucks"),
        (null, 0.8f, nameof(DandelionPeach), "Dandelion peaches"),
        (null, 0.04f, nameof(GlowWeed), "Glow weed"),
        (null, 0.1f, nameof(Pomegranate.PomegranateSeed), "Pomegranate seeds"),
        (null, 0.1f, nameof(BoxWorm.Larva), "Fire sprite larva"),
        (null, 0.1f, nameof(Tardigrade), "Tardigrades"),
        (null, 0.14f, nameof(SandGrub), "Sand grubs"),
        (null, 0.08f, nameof(Frog), "Frogs")
    ];
    public static readonly Dictionary<string, Configurable<float>> foodFacConfig = [];
    private OpUpdown defauldFoodFac;
    private OpCheckBox foodHealing;
    private OpCheckBox painkillers;
    #endregion
    private readonly Color red = new(0.85f, 0.35f, 0.4f);
    public Options() {
        // Pain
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
        // Countermeasures
        Painkillers = config.Bind("painmod_painkillers", true, new ConfigurableInfo("Pain disappears when under the effect of mushrooms, along with a small time period afterwards"));
        FoodHealing = config.Bind("painmod_foodhealing", false, new ConfigurableInfo("Enables food healing"));
        DefaultFoodFac = config.Bind("painmod_defaultfoodfac", 0.1f, new ConfigurableInfo("How much pain any food item not present in the list below will heal"));
        for (int i = 0; i < foodFactors.Length; i++) {
            foodFactors[i].conf = config.Bind($"painmod_{foodFactors[i].id.ToLower()}fac", foodFactors[i].def, new ConfigurableInfo($"How much pain {foodFactors[i].name.ToLower()} will heal"));
            foodFacConfig.Add(foodFactors[i].id, foodFactors[i].conf);
        }    
    }
    //private Dictionary<string, OpCheckBox> sourceBoxes = [];
    public override void Initialize() {
        base.Initialize();
        var painTab = new OpTab(this, "Pain");
        var unPainTab = new OpTab(this, "Countermeasures");
        Tabs = [painTab, unPainTab];
        #region Pain
        painTab.AddItems(new OpLabel(new Vector2(20, 575), new Vector2(580, 25), "Pain", bigText: true));
        painFacUd = new OpUpdown(PainFac, new Vector2(300, 497), 100) {
            description = PainFac.info.description
        };
        painTab.AddItems(new OpLabel(new Vector2(40, 500), new Vector2(280, 25), "Pain factor", FLabelAlignment.Left), painFacUd);
        overlayCheck = new OpCheckBox(Overlay, new Vector2(10, 470)) {
            description = Overlay.info.description
        };
        painTab.AddItems(new OpLabel(new Vector2(40, 470), new Vector2(280, 25), "Overlay", FLabelAlignment.Left), overlayCheck);
        painStunCheck = new OpCheckBox(PainStun, new Vector2(10, 435)) {
            description = PainStun.info.description
        };
        painStunTh = new OpUpdown(PainStunThreshold, new Vector2(300, 432), 100f) {
            description = PainStunThreshold.info.description
        };
        painTab.AddItems(new OpLabel(new Vector2(40, 435), new Vector2(280, 25), "Stun", FLabelAlignment.Left), painStunCheck, painStunTh);
        painDeathCheck = new OpCheckBox(PainDeath, new Vector2(10, 400)) {
            description = PainDeath.info.description,
            colorEdge = red
        };
        painDeathTh = new OpUpdown(PainDeathThreshold, new Vector2(300, 397), 100f) {
            description = PainDeathThreshold.info.description,
            colorEdge = red,
            colorText = red
        };
        painTab.AddItems(new OpLabel(new Vector2(40, 400), new Vector2(280, 25), "Lethal pain", FLabelAlignment.Left) { color = red } , painDeathCheck, painDeathTh,
            new OpLabel(new Vector2(10, 330), new Vector2(580, 25), "Pain sources", bigText: true));
        int y = 290;
        int x = 10;
        foreach ((var conf, string name, string desc) in sources) {
            var box = new OpCheckBox(conf, new Vector2(x, y)) {
                description = desc
            };
            //sourceBoxes.Add(name, box);
            painTab.AddItems(box, new OpLabel(new Vector2(x + 30, y), new Vector2(100, 25), name, FLabelAlignment.Left));
            y -= 30;
            if (y > 40) continue;
            y = 320;
            x += 150;
        }
        #endregion
        #region Countermeasures
        unPainTab.AddItems(new OpLabel(new Vector2(20, 575), new Vector2(580, 25), "Countermeasures", bigText: true));
        painkillers = new OpCheckBox(Painkillers, new Vector2(10, 500)) {
            description = Painkillers.info.description
        };
        unPainTab.AddItems(new OpLabel(new Vector2(40, 500), new Vector2(280, 25), "Mushrooms as painkillers", FLabelAlignment.Left), painkillers,
            new OpLabel(new Vector2(20, 450), new Vector2(580, 25), "Food healing", bigText: true));
        foodHealing = new OpCheckBox(FoodHealing, new Vector2(10, 400)) {
            description = FoodHealing.info.description
        };
        defauldFoodFac = new OpUpdown(DefaultFoodFac, new Vector2(300, 397), 100, 2) {
            description = DefaultFoodFac.info.description
        };
        var sbox = new OpScrollBox(new Vector2(25, 25), new Vector2(550, 350), 1f) {
            description = "Use this area to configure each food item's healing value"
        };
        unPainTab.AddItems(foodHealing, new OpLabel(new Vector2(40, 400), new Vector2(200, 25), "Enable", FLabelAlignment.Left),
            defauldFoodFac, new OpLabel(new Vector2(410, 400), new Vector2(200, 25), "Default", FLabelAlignment.Left),
            sbox);
        y = 10;
        foreach (var (conf, def, id, name) in foodFactors.Reverse()) {
            var label = new OpLabel(new Vector2(10, y + 2), new Vector2(275, 25), name, FLabelAlignment.Left);
            var ud = new OpUpdown(conf, new Vector2(250, y), 100f, 2) {
                description = conf.info.description
            };
            sbox.AddItems(label, ud);
            y += 40;
        }
        sbox.contentSize = y;
        #endregion
    }
}