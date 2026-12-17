// Données du jeu : constantes, joueurs, parcours, états des épreuves (portage du prototype HTML).
using System.Collections.Generic;
using UnityEngine;

public static class K {
  public const float W = 1280, H = 720, VH = 352, BAND = 16, GY = 268, PX = 360;
  public static readonly string[] FORMS = { "grenouille", "avion", "bateau", "renard" };
  public static string FLabel(string f) { return f == "grenouille" ? "Grenouille" : f == "avion" ? "Avion" : f == "bateau" ? "Bateau" : "Renard"; }
  public const float G = 1900;
  public static float SpeedGround(string f) { return f == "renard" ? 340 : f == "grenouille" ? 235 : f == "avion" ? 180 : 110; }
  public static float SpeedWater(string f) { return f == "bateau" ? 330 : f == "renard" ? 140 : f == "grenouille" ? 150 : 120; }
  public static float SpeedAir(string f) { return f == "renard" ? 310 : f == "grenouille" ? 285 : f == "avion" ? 340 : 300; }
  public static float Jump(string f) { return f == "renard" ? 500 : f == "grenouille" ? 800 : f == "avion" ? 430 : 460; }
  public const float TH_MAX = 300;
  public static float ThreatSpeed(string id) {
    switch (id) { case "gouffre": return 235; case "riviere": return 185; case "pluie": return 280; case "tourbillon": return 225; case "nenuphars": return 200;
      case "paquets": return 235; case "couloir": return 270; case "crete": return 215; case "debris": return 265; }
    return 255;
  }
  public static readonly Dictionary<string, string[]> BIOME_MGS = new Dictionary<string, string[]> {
    { "fire", new[] { "gouffre", "riviere", "pluie" } }, { "water", new[] { "tourbillon", "nenuphars", "paquets" } }, { "wind", new[] { "couloir", "crete", "debris" } } };
  public const float LDY = 24, HIGH_Y = 30;
  public static float LaneY(float l) { return (l - 1) * LDY; }
  public static bool IsWater(string k) { return k == "water" || k == "remous"; }
  public static bool SolidK(string k) { return k == "ground" || k == "water" || k == "remous" || k == "ridge" || k == "trans" || k == "crumble"; }
  public static readonly Dictionary<string, Vector2> OBS_SIZE = new Dictionary<string, Vector2> {
    { "sol-rocher", new Vector2(56, 40) }, { "sol-souche", new Vector2(50, 46) }, { "sol-debris", new Vector2(74, 34) },
    { "hauteur-plaque-roche-1", new Vector2(66, 24) }, { "hauteur-plaque-roche-2", new Vector2(66, 26) }, { "hauteur-tronc-court", new Vector2(66, 30) }, { "hauteur-tronc-long", new Vector2(104, 30) } };

  public class Biome {
    public string name, threat; public float tspeed; public Color[] sky; public Color[][] layers; public Color groundTop, groundBody, groundEdge, accent;
  }
  static Color X(string h) { return Gfx.Hex(h); }
  public static readonly Dictionary<string, Biome> BIOME = new Dictionary<string, Biome> {
    { "fire", new Biome { name = "LE VOLCAN", threat = "LAVE", tspeed = 255, sky = new[] { X("#f45e33"), X("#fc6537"), X("#ff7b46") },
      layers = new[] { new[] { X("#4a120d"), X("#2e0b08") }, new[] { X("#7a1a12"), X("#55120c") }, new[] { X("#b8321a"), X("#86210f") } },
      groundTop = X("#efe3c8"), groundBody = X("#3b1410"), groundEdge = X("#1a0806"), accent = X("#e5641e") } },
    { "water", new Biome { name = "LE TSUNAMI", threat = "TSUNAMI", tspeed = 270, sky = new[] { X("#3e6573"), X("#466f7c"), X("#56808c") },
      layers = new[] { new[] { X("#9fb1e3"), X("#7f93cf") }, new[] { X("#5d7cc0"), X("#45629f") }, new[] { X("#2f5089"), X("#22396a") } },
      groundTop = X("#e4dcc4"), groundBody = X("#1975c0"), groundEdge = X("#0e417e"), accent = X("#0b59a6") } },
    { "wind", new Biome { name = "LA TORNADE", threat = "TORNADE", tspeed = 285, sky = new[] { X("#4f6178"), X("#7b8fa3"), X("#b4c1ca") },
      layers = new[] { new[] { X("#8e9b95"), X("#77847e") }, new[] { X("#6e7f7a"), X("#56635f") }, new[] { X("#46524f"), X("#323b39") } },
      groundTop = X("#d8c39a"), groundBody = X("#7a5b3c"), groundEdge = X("#3b2a1b"), accent = X("#46524f") } },
  };
  public class PCol { public Color b, shade, line, tag; }
  public static readonly PCol[] PCOL = {
    new PCol { b = X("#ed8156"), shade = X("#c15125"), line = X("#2b2220"), tag = X("#e8622c") },
    new PCol { b = X("#5999e0"), shade = X("#2769b3"), line = X("#1d2433"), tag = X("#5999e0") },
    new PCol { b = X("#a2a7b0"), shade = X("#737881"), line = X("#2b2220"), tag = X("#a2a7b0") } };

  public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
  public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
  public static float Hash(float i, float s) { double x = System.Math.Sin(i * 127.1 + s * 311.7) * 43758.5453; return (float)(x - System.Math.Floor(x)); }
  public static float BackOut(float t) { const float c = 1.70158f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }
  public static float Rnd() { return Random.value * 0.99999f; }
  public static string Fmt(float t) { int m = Mathf.FloorToInt(t / 60); float s = t - m * 60; return m + ":" + (s < 10 ? "0" : "") + s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }
  public static float Mod(float a, float b) { float r = a % b; return r; } // reste à la manière de JS (même signe que a)
}

// ---------- parcours ----------
public class Span { public float x0, x1; public string k; }
public class TransSeg { public string from, to; public float x0, x1; }
public class BiomeSeg { public string id; public float x0, x1; }
public class MG { public string id, biome, form, name, ctrl; public bool lanes; public float x0, x1; public MGData data; }
public class HeatCol { public float x, w, ph; }
public class Eruption { public string k; public float x, w, h, ph, per, yb; }
public class Stone { public float x, dy, per, ph; }
public class PadCol { public float x; public string[] pads; }
public class Ring { public float x, y; }
public class Obs { public float x; public string k; }
public class MGData {
  public float c0, c1, cliff, g0, end, bankEnd, far;
  public List<HeatCol> cols = new List<HeatCol>(); public List<Eruption> obs = new List<Eruption>();
  public List<Stone> stones = new List<Stone>(); public List<float> pools = new List<float>();
  public List<PadCol> pads = new List<PadCol>(); public List<Ring> rings = new List<Ring>();
  public List<float> gusts = new List<float>(); public List<Obs> low = new List<Obs>(), high = new List<Obs>();
}
public class Course {
  public List<Span> spans = new List<Span>(); public List<MG> mgs = new List<MG>(); public List<TransSeg> trans = new List<TransSeg>();
  public List<BiomeSeg> biomes = new List<BiomeSeg>(); public string[] order; public float finish, end;
}

// ---------- états d'épreuve ----------
public class Hop { public float x0, x1, t, l0, l1, dur = .36f, hgt = 95; public int to; }
public class Ball { public float x, w, t, T; public int[] ls; public bool done; }
public class Zone { public float x, w, life, born; public int[] ls; }
public class Proj { public float x, y, r, vr; public string k; public bool hit; }
public class Fly { public float x; public string k; }
public class MS {
  // gouffre
  public float front; public bool trig; public Dictionary<int, float> fallT = new Dictionary<int, float>();
  // rivière / nénuphars
  public float[] sink = new float[4]; public int on = -1; public Hop hop; public float buf, stand, sinkT = -1, off; public bool laneLock;
  // pluie
  public List<Ball> balls = new List<Ball>(); public List<Zone> zones = new List<Zone>(); public float spawn;
  // tourbillon
  public float trap;
  // paquets
  public float fill, next; public bool warn; public float warnT, splashT;
  // couloir
  public List<Proj> proj = new List<Proj>(); public float boost; public HashSet<float> got = new HashSet<float>();
  // crête
  public int gi; public bool g; public float gT;
  // débris
  public List<Fly> fly = new List<Fly>(); public int hi; public bool crouch; public Obs near; public float gap, cd;
}

// ---------- joueur ----------
public class Part { public float x, y, vx, vy, l, r, sz; public Color c; public bool cf; }
public class Fx { public string k, t; public float x, y, l, max; public Color c; public bool big; }
public class TrailPt { public float x, y, lane, r; public string f, pose; }
public class Banner { public string t, s; public float d, max; public Color col; }
public class TransState { public float t, x0; public TransSeg tr; public string from, to; }
public class HeartFx { public int k; public float t; }
public class Inp { public bool act, held, rel, up, down; public string form; }
public class BotState { public float fd = -1, w = -1, mt, sx, sd = 1, err = .05f, dt; public int tap, aim = -1, col = -1, laneB; public bool ign, skipO; public Obs lo; }
public class Player {
  public int i; public K.PCol col; public string skin, name, prevForm; public BotState bot;
  public float animT, landT; public string dk = "dechire";
  public float x = 120, y, vy; public string form = "renard"; public bool onG = true; public int lives = 3; public string state = "run"; public int mg;
  public float wet, stun, inv, morph, deadT; public string reason = "";
  public float tx = 120 - 300, camX = 120, camY, shake; public Banner banner; public TransState trans; public float time, finishT; public int rank;
  public Inp inp = new Inp(); public float lane = 1, laneT = 1, fuel = 1, mashE, joyX, joyY; public bool prevHeld; public float prevJy; public int lastSx, shakes;
  public float spin, paddle; public MS ms = new MS(); public List<Part> parts = new List<Part>(); public float beatT, flash; public Color flashC = Color.white;
  public float sx = 1, sy = 1, hs, kick, punch, cardBounce; public List<Fx> fx = new List<Fx>(); public List<TrailPt> trail = new List<TrailPt>(); public float trailT;
  public HeartFx heartFx; public int streak; public bool clean = true, close; public string entry;
  // forme refusée (verrou) : petite secousse de la carte ; forme et zone au moment de l'arrivée / de la défaite
  public float lockT; public int lockF = -1; public string endForm = "renard", endBiome = "fire";
}
