using RWCustom;
using UnityEngine;

namespace PainMod;

// we have RedsIllness at home
public class PainOverlay(Player p) : CosmeticSprite {
  public Player player = p;
  public float pain;
  public float Severity => Mathf.Lerp(pain, 0.75f, Mathf.InverseLerp(2720f, 120f, counter) * 0.5f);
  public DisembodiedDynamicSoundLoop soundLoop;
  public float fade;
  public float lastFade;
  public float targetFade;
  public int counter;
  internal bool spike;
  internal int spikeCounter;
  private float rot;
  private float targetRot;
  private int spikeInt;
  public bool CanShowPlayer() {
    return !player.inShortcut && !player.dead && player.room != null && player.room.ViewedByAnyCamera(player.firstChunk.pos, 100f);
  }
  public override void Update(bool eu) {
    base.Update(eu);
    if (room == null)
      return;
    if (Options.Overlay.Value) player.aerobicLevel = Mathf.Max(player.aerobicLevel, Mathf.Pow(pain, 1.5f));
    if (Options.Overlay.Value && pain > 0.7) player.Blink(6);
    lastFade = fade;
    counter++;
    float pkill = 1 - player.Adrenaline;
    if (Options.PainStun.Value) {
      spikeInt++;
      if (!spike && pain >= Options.PainStunThreshold.Value/pkill && spikeInt > 30 && Random.value < pain / 20f) spike = true;
      if (spike) spikeCounter++;
      if (spikeCounter >= 40) {
        spike = false;
        spikeCounter = 0;
        player.PainlessStun((int)((pain - 0.2f) * 40 * Random.value));
        if (Options.PainDeath.Value && pain >= Options.PainDeathThreshold.Value) {
          player.Die();
        }
        spikeInt = 0;
      }
      targetRot = spikeCounter*2;
    }
    float p = (pain + spikeCounter/20f)*pkill;
    targetFade = (1f - (Mathf.Sin(counter / 40f * Mathf.PI) + 1)/16)*p/(p+1);
    fade = Mathf.Lerp(fade, targetFade, 0.2f);
    rot = Mathf.Lerp(rot, targetRot, 0.2f);
    pos = (player.firstChunk.pos * 2f + player.bodyChunks[1].pos) / 3f;
    if (Options.Overlay.Value) {
      if (soundLoop == null) {
        soundLoop = new DisembodiedDynamicSoundLoop(this) {
          sound = SoundID.Reds_Illness_LOOP,
          VolumeGroup = 1
        };
      } else {
        soundLoop.Update();
        soundLoop.Volume = Custom.LerpAndTick(soundLoop.Volume, Mathf.Pow((float)(fade / 2.0), 0.5f), 0.06f, 0.14f);
      }
    } else {
      soundLoop?.emitter.Destroy();
      soundLoop = null;
    }
    /*
    if (fit > 0.0) {
      fit += 1f / fitLength;
      player.aerobicLevel = Mathf.Max(player.aerobicLevel, Mathf.Pow(CurrentFitIntensity, 1.5f));
      if (CurrentFitIntensity > 0.7)
        player.Blink(6);
      if (fit > 1.0)
        fit = 0.0f;
    } else if (Random.value < 1.0 / (60.0 + Mathf.Lerp(0.1f, 1f / 1000f, Severity) * (double) counter)) {
      fitSeverity = Custom.SCurve(Mathf.Pow(Random.value, Mathf.Lerp(3.4f, 0.4f, Severity)), 0.7f);
      fitLength = Mathf.Lerp(80f, 240f, Mathf.Pow(Random.value, Mathf.Lerp(1.6f, 0.4f, (float) ((fitSeverity + (double) Severity) / 2.0))));
      fitSeverity = Mathf.Pow(fitSeverity, Mathf.Lerp(1.4f, 0.4f, Severity));
      fit += 1f / fitLength;
    }
    lastFade = fade;
    lastViableFade = viableFade;
    lastRot = rot;
    sin += 1f / Mathf.Lerp(120f, 30f, fluc3);
    fluc = Custom.LerpAndTick(fluc, fluc1, 0.02f, 0.015f);
    fluc1 = Custom.LerpAndTick(fluc1, fluc2, 0.02f, 0.015f);
    fluc2 = Custom.LerpAndTick(fluc2, fluc3, 0.02f, 0.015f);
    if (Mathf.Abs(fluc2 - fluc3) < 0.01)
      fluc3 = Random.value;
    fade = Mathf.Pow(CurrentFitIntensity * (float) (0.85 + 0.15 * Mathf.Sin((float) (sin * Mathf.PI * 2.0))), Mathf.Lerp(1.5f, 0.5f, fluc));
    rot += (float) (rotDir * (double) fade * (0.5 + 0.5 * fluc) * 7.0 * (0.1 + 0.9 * Mathf.InverseLerp(1f, 4f, Vector2.Distance(player.firstChunk.lastLastPos, player.firstChunk.pos))));
    if (!CanShowPlayer() || player.room != room) {
      viableFade = Mathf.Max(0.0f, viableFade - 0.03f);
      if (viableFade <= 0.0 && lastViableFade <= 0.0) {
        AbortFit();
        Destroy();
      }
    } else {
      viableFade = Mathf.Min(1f, viableFade + 0.03f);
      pos = (room.game.Players[0].realizedCreature.firstChunk.pos * 2f + room.game.Players[0].realizedCreature.bodyChunks[1].pos) / 3f;
    }
    if (fade == 0.0 && lastFade > 0.0) rotDir = Random.value < 0.5 ? -1f : 1f;
    if (soundLoop == null && fade > 0.0) {
      soundLoop = new DisembodiedDynamicSoundLoop(this) {
        sound = SoundID.Reds_Illness_LOOP,
        VolumeGroup = 1
      };
    } else {
      if (soundLoop == null) return;
      soundLoop.Update();
      soundLoop.Volume = Custom.LerpAndTick(soundLoop.Volume, Mathf.Pow((float) ((fade + (double) CurrentFitIntensity) / 2.0), 0.5f), 0.06f, 0.14f);
    }*/
  }
  public override void Destroy() {
    base.Destroy();
    soundLoop?.emitter?.Destroy();
  }
  public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam) {
    base.InitiateSprites(sLeaser, rCam);
    sLeaser.sprites = new FSprite[1];
    sLeaser.sprites[0] = new FSprite("Futile_White") {
      shader = rCam.game.rainWorld.Shaders[nameof (RedsIllness)]
    };
    AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("GrabShaders"));
  }
  public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos) {
    base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
    float num = Mathf.Lerp(lastFade, fade, timeStacker);
    if (num == 0.0 || !Options.Overlay.Value) {
      sLeaser.sprites[0].isVisible = false;
    } else {
      sLeaser.sprites[0].isVisible = true;
      sLeaser.sprites[0].x = Mathf.Clamp(Mathf.Lerp(lastPos.x, pos.x, timeStacker) - camPos.x, 0.0f, rCam.sSize.x);
      sLeaser.sprites[0].y = Mathf.Clamp(Mathf.Lerp(lastPos.y, pos.y, timeStacker) - camPos.y, 0.0f, rCam.sSize.y);
      sLeaser.sprites[0].scaleX = (float) ((rCam.sSize.x * (6.0 - 3.0 * num) + 2.0) / 16.0);
      sLeaser.sprites[0].scaleY = (float) ((rCam.sSize.x * (6.0 - 3.0 * num) + 2.0) / 16.0);
      sLeaser.sprites[0].rotation = rot;
      sLeaser.sprites[0].color = new Color(num, num, 0.0f, 0.0f);
    }
  }
}