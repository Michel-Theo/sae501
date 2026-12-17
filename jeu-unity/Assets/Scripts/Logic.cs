// Logique de course : parcours, épreuves, bots, menace, vies (portage fidèle du prototype).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static K;

public static class G {
  // ---------- état global ----------
  public static int mode = 1; // 1 = contre le bot, 2 = deux joueurs
  public static string phase = "menu";
  public static float t, count, endT, slowT;
  public static bool infinite, paused, lite;
  public static Player[] players = new Player[0];
  public static Course C;
  // tutoriel : échauffement (formes essayées, saut) avant les vraies épreuves
  public static bool tuto, introDone, tutoJump; public static readonly HashSet<string> tutoTried = new HashSet<string>();

  static Synth A { get { return Synth.I; } }
  static void Sfx(string n) { if (A) A.Play(n); }

  public static Player MakePlayer(int i, bool bot) {
    return new Player { i = i, col = bot ? PCOL[2] : PCOL[i], skin = bot ? "BOT" : "J" + (i + 1), bot = bot ? new BotState { err = .05f * BotMiss } : null, name = bot ? "BOT" : "JOUEUR " + (i + 1) };
  }

  // ---------- parcours ----------
  static Mulberry CR;
  static float R() { return CR.Next(); }
  static float RR(float a, float b) { return a + R() * (b - a); }
  static float cx;
  static Course CB;
  static float SpanAdd(string k, float len) { len = Mathf.Round(len); CB.spans.Add(new Span { x0 = cx, x1 = cx + len, k = k }); cx += len; return cx - len; }
  public static T[] Shuffle<T>(T[] a, System.Func<float> rnd) {
    a = (T[])a.Clone();
    for (int i = a.Length - 1; i > 0; i--) { int j = Mathf.FloorToInt(rnd() * (i + 1)); var tmp = a[i]; a[i] = a[j]; a[j] = tmp; }
    return a;
  }
  public static Course BuildCourse(long seed, string[] order, bool withIntro = false) {
    CR = new Mulberry(seed); CB = new Course { order = order }; cx = 0;
    for (int bi = 0; bi < order.Length; bi++) {
      string b = order[bi];
      if (bi > 0) { float x0 = cx; SpanAdd("trans", 1500); CB.trans.Add(new TransSeg { from = order[bi - 1], to = b, x0 = x0, x1 = cx }); }
      float bx0 = cx;
      var ids = new List<string>(BIOME_MGS[b]); if (withIntro && bi == 0) ids.Insert(0, "intro");
      foreach (var id in ids) { float x0 = cx; var d = Build(id); CB.mgs.Add(new MG { id = id, biome = b, form = MgForm(id), name = MgName(id), ctrl = MgCtrl(id), lanes = id == "pluie" || id == "nenuphars", x0 = x0, x1 = cx, data = d }); }
      CB.biomes.Add(new BiomeSeg { id = b, x0 = bx0, x1 = cx });
    }
    CB.finish = cx; SpanAdd("ground", 1400); CB.end = cx; return CB;
  }
  public static string MgForm(string id) {
    switch (id) { case "gouffre": case "couloir": return "avion"; case "riviere": case "nenuphars": case "debris": return "grenouille"; case "tourbillon": case "paquets": return "bateau"; }
    return "renard";
  }
  public static string MgName(string id) {
    switch (id) {
      case "gouffre": return "Gouffre de lave"; case "riviere": return "Rivière de lave"; case "pluie": return "Pluie de feu";
      case "tourbillon": return "Tourbillon"; case "nenuphars": return "Nénuphars"; case "paquets": return "Paquets de mer";
      case "couloir": return "Couloir de vent"; case "crete": return "Crête étroite"; case "intro": return "Échauffement"; default: return "Débris rasants";
    }
  }
  public static string MgCtrl(string id) {
    switch (id) {
      case "gouffre": return "Le sol s’effondre ! Maintiens {A} pour monter dans l’air chaud et slalome entre les éruptions";
      case "riviere": return "{A} pour bondir sur la pierre suivante quand elle est verte · les pierres s’enfoncent à tour de rôle";
      case "intro": return "Les 4 boutons de forme changent ton origami · {A} : saute";
      case "pluie": return "Des boules de feu tombent ! {J} haut / bas pour esquiver les zones marquées";
      case "tourbillon": return "Martèle {A} pour pagayer et t’arracher au courant";
      case "nenuphars": return "{J} haut / bas pour viser un nénuphar sec (vert clair), {A} pour sauter";
      case "paquets": return "Secoue {J} gauche / droite pour écoper";
      case "couloir": return "{J} haut / bas pour esquiver · passe dans les anneaux pour recharger ton souffle";
      case "crete": return "Martèle {A} pendant les rafales pour t’agripper";
      default: return "Maintiens {A} pour t’aplatir, relâche pour sauter";
    }
  }
  static MGData Build(string id) {
    var d = new MGData();
    switch (id) {
      case "intro": SpanAdd("ground", 2600); break;
      case "gouffre": {
        SpanAdd("ground", 360); float c0 = SpanAdd("crumble", 320); float g0 = SpanAdd("lava", 2000); SpanAdd("ground", 320);
        float x = g0 + 140; int k = 0;
        while (x < g0 + 1800) {
          d.cols.Add(new HeatCol { x = x, w = 120, ph = R() * 6 }); x += RR(165, 205); if (x >= g0 + 1800) break;
          if (k % 2 == 0) d.obs.Add(new Eruption { k = "jet", x = x, w = 54, h = RR(105, 140), ph = R() * 3, per = RR(2.3f, 2.8f) });
          else d.obs.Add(new Eruption { k = "coulee", x = x, w = 62, yb = RR(170, 195) });
          k++; x += RR(175, 215);
        }
        d.c0 = c0; d.cliff = c0 + 320; d.g0 = g0; d.end = g0 + 2000; break;
      }
      case "riviere": {
        // pierres à distances variées (saut dosé) qui s'enfoncent dans la lave à tour de rôle
        // même période pour toute la rivière : chaque pierre émerge ~1,2 s après la précédente (toujours un passage possible)
        SpanAdd("ground", 440); float r0 = cx; float x = r0; float per = RR(3.4f, 3.6f), ph = R() * per;
        for (int k = 0; k < 6; k++) {
          x += k == 0 ? RR(170, 230) : (R() < .5f ? RR(150, 200) : RR(270, 340));
          d.stones.Add(new Stone { x = x, dy = RR(-6, 6), per = per, ph = ph }); ph -= RR(1.1f, 1.25f);
        }
        float far = x + RR(180, 240); SpanAdd("lava", far - r0); SpanAdd("ground", 440); d.bankEnd = r0; d.far = far; break;
      }
      case "pluie": SpanAdd("ground", 2300); break;
      case "tourbillon": { SpanAdd("ground", 300); float w0 = SpanAdd("water", 2100); d.pools.Add(w0 + 640); d.pools.Add(w0 + 1460); break; }
      case "nenuphars": {
        SpanAdd("ground", 380); float r0 = cx; int N = 6; float step = 200; SpanAdd("remous", N * step + 70); SpanAdd("ground", 340);
        for (int i = 0; i < N; i++) {
          var order = Shuffle(new[] { 0, 1, 2 }, R); int nDry = R() < .7f ? 2 : 1;
          var pads = new string[3]; for (int l = 0; l < 3; l++) pads[l] = System.Array.IndexOf(order, l) < nDry ? "sec" : "mouille";
          d.pads.Add(new PadCol { x = r0 + (i + 1) * step - 40, pads = pads });
        }
        d.bankEnd = r0; d.far = r0 + N * step + 70; break;
      }
      case "paquets": SpanAdd("ground", 220); SpanAdd("water", 2200); break;
      case "couloir": {
        SpanAdd("ground", 320); float c0 = cx; SpanAdd("ground", 2100); SpanAdd("ground", 220);
        float x = c0 + 330; while (x < c0 + 1950) { d.rings.Add(new Ring { x = x, y = RR(80, 215) }); x += RR(360, 450); }
        d.c0 = c0; d.c1 = c0 + 2100; break;
      }
      case "crete": { float s = SpanAdd("ridge", 2200); float x = s + 420; while (x < s + 2000) { d.gusts.Add(x); x += RR(430, 540); } break; }
      case "debris": {
        float s = SpanAdd("ground", 2300); float x = s + 440; int i = 0;
        string[] lo = { "sol-rocher", "sol-souche", "sol-debris" }, hiK = { "hauteur-plaque-roche-1", "hauteur-plaque-roche-2", "hauteur-tronc-court", "hauteur-tronc-long" };
        while (x < s + 2150) {
          if (i % 2 == 0) d.low.Add(new Obs { x = x, k = lo[Mathf.FloorToInt(R() * 3)] }); else d.high.Add(new Obs { x = x, k = hiK[Mathf.FloorToInt(R() * 4)] });
          x += RR(270, 340); i++;
        }
        break;
      }
    }
    return d;
  }
  public static Span SpanAt(float x) {
    var s = C.spans; int lo = 0, hi = s.Count - 1;
    while (lo <= hi) { int m = (lo + hi) >> 1; if (x < s[m].x0) hi = m - 1; else if (x >= s[m].x1) lo = m + 1; else return s[m]; }
    return s[s.Count - 1];
  }
  public struct BiomeAt { public string id, to; public float f; }
  public static BiomeAt BiomeAtX(float x) {
    foreach (var tr in C.trans) if (x >= tr.x0 && x < tr.x1) return new BiomeAt { id = tr.from, to = tr.to, f = (x - tr.x0) / (tr.x1 - tr.x0) };
    foreach (var b in C.biomes) if (x < b.x1) return new BiomeAt { id = b.id };
    return new BiomeAt { id = C.biomes[C.biomes.Count - 1].id };
  }
  public static MG MgAtX(float x) { foreach (var m in C.mgs) if (x >= m.x0 && x < m.x1) return m; return null; }
  public static MG CurMG(Player p) { return C.mgs[Mathf.Min(p.mg, C.mgs.Count - 1)]; }

  // ---------- libellés des commandes ----------
  public static string ActL(Player p) { return "ACTION"; }
  public static string JoyL(Player p) { return "JOYSTICK"; }
  // touche du clavier de la forme k (J1 : 1-4, J2 : U I O P)
  public static string FormKey(Player p, int k) { return p.i == 0 ? (k + 1).ToString() : "UIOP".Substring(k, 1); }
  // place du bouton de la forme k sur le panneau de la borne (voir Arcade.FORM_BTN)
  public static readonly string[] FORM_POS = { "en haut au milieu", "en haut à droite", "en bas au milieu", "en bas à droite" };
  public static string FormHint(Player p, int k) { return Arcade.Keyboard ? "touche " + FormKey(p, k) : "bouton " + FORM_POS[k]; }
  public static string CtrlTxt(Player p, string s) { return s.Replace("{A}", p.bot != null ? "action" : ActL(p)).Replace("{J}", p.bot != null ? "joystick" : JoyL(p)); }

  // ---------- entrées ----------
  static bool Held(Player p) { return p.inp.held; }
  static void Edges(Player p, float dt) {
    p.inp.rel = p.prevHeld && !p.inp.held; p.prevHeld = p.inp.held;
    if (p.joyY < -.5f && p.prevJy >= -.5f) p.inp.up = true; if (p.joyY > .5f && p.prevJy <= .5f) p.inp.down = true; p.prevJy = p.joyY;
    if (Mathf.Abs(p.joyX) > .5f) { int s = (int)Mathf.Sign(p.joyX); if (p.lastSx != 0 && s != p.lastSx) p.shakes++; p.lastSx = s; }
    p.mashE *= Mathf.Exp(-dt * 1.6f); if (p.inp.act) p.mashE += 1;
  }
  public static float MashRate(Player p) { return p.mashE * 1.6f; }
  static void ClearIn(Player p) { p.inp.act = false; p.inp.rel = false; p.inp.up = false; p.inp.down = false; p.shakes = 0; }

  // ---------- effets ----------
  // verrou des formes : pendant une épreuve, seule sa forme est disponible (et on y reste une fois pliée)
  public static bool FormAllowed(Player p, string f) {
    if (p.state != "run" && p.state != "dead") return true;
    var m = CurMG(p); return m.id == "intro" || f == m.form;
  }
  public static bool Locked(Player p) { return (p.state == "run" || p.state == "dead") && CurMG(p).id != "intro"; }
  public static void TryForm(Player p, string f) {
    if (f == null) return;
    if (FormAllowed(p, f)) { SetForm(p, f); return; }
    if (f == p.form) return;
    p.lockT = .45f; p.lockF = System.Array.IndexOf(FORMS, f); if (p.bot == null) Sfx("lock");
  }
  public static void SetForm(Player p, string f) {
    if (tuto) tutoTried.Add(f);
    if (p.form == f) return; p.prevForm = p.form; p.form = f; p.morph = .22f; Burst(p, 12, p.col.b, 220);
    p.fx.Add(new Fx { k = "ring", x = p.x, y = p.y + 20, l = .32f, max = .32f }); p.cardBounce = .25f; p.sx = 1.35f; p.sy = .65f; Sfx("fold");
  }
  public static void Pop(Player p, string t, Color c, bool big = false) {
    foreach (var f in p.fx) if (f.t == t && f.l > .5f) return;
    p.fx.Add(new Fx { k = "txt", t = t, y = p.y + 80, l = 1.1f, max = 1.1f, c = c, big = big });
  }
  static readonly string[] CONF = { "#efe3c8", "#e5641e", "#6f8fd6", "#f2b04a", "#a7b5ac", "#e03a24" };
  static void Confetti(Player p, int n) {
    for (int k = 0; k < n; k++) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 60, y = p.y + 30, vx = (Rnd() - .5f) * 600, vy = 250 + Rnd() * 450, l = 1.3f + Rnd() * .7f, c = Gfx.Hex(CONF[k % CONF.Length]), r = Rnd() * 6, sz = 6 + Rnd() * 5, cf = true });
  }
  static void Land(Player p, float iv) {
    float k = Clamp(iv / 1500, 0, .5f); if (iv > 300) p.landT = .14f; p.sx = 1 + k; p.sy = 1 - k * .8f;
    bool w = IsWater(SpanAt(p.x).k); Color c = w ? Gfx.Hex("#e8eef7") : Gfx.Rgba(239, 227, 200, .9f);
    for (int i = 0; i < (iv > 500 ? 12 : 5); i++) { float s = (i & 1) == 1 ? 1 : -1; p.parts.Add(new Part { x = p.x + s * 10, y = 2, vx = s * (80 + Rnd() * 200) * (.4f + k * 2), vy = 30 + Rnd() * 120, l = .35f + Rnd() * .2f, c = c, r = Rnd() * 6, sz = 4 + Rnd() * 4 }); }
    if (iv > 650) { p.kick = k * 14; Sfx("land"); }
    if (w && iv > 400 && CurMG(p).id != "nenuphars") Splash(p, 1); // (aux nénuphars, seule une feuille imbibée éclabousse)
  }
  public static void Splash(Player p, float s) { p.fx.Add(new Fx { k = "splash", x = p.x, y = Mathf.Max(0, p.y), l = .45f, max = .45f, big = s > 1.2f }); }
  static void Burst(Player p, int n, Color col, float spd = 160) {
    for (int k = 0; k < n; k++) { float a = Rnd() * Mathf.PI * 2, s = spd * (.4f + Rnd()); p.parts.Add(new Part { x = p.x, y = p.y + 18, vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s + 80, l = .5f + Rnd() * .3f, c = col, r = Rnd() * 6, sz = 4 + Rnd() * 5 }); }
  }
  public static void SetBanner(Player p, string t, string s, float d, Color col) { p.banner = new Banner { t = t, s = s, d = d, max = d, col = col }; }
  public static void LoseLife(Player p, string reason) {
    if (p.state != "run") return;
    p.state = "dead"; p.deadT = 1.05f; p.reason = reason; p.endForm = p.form; p.endBiome = CurMG(p).biome;
    p.dk = (p.form == "bateau" && IsWater(SpanAt(p.x).k) && reason != "Brûlé !") ? "coule" : reason == "Brûlé !" ? "brule" : reason == "Détrempé !" ? "detrempe" : "dechire";
    p.flash = 1; Sfx("lose"); Burst(p, 22, reason == "Brûlé !" ? Gfx.Hex("#ff7a1a") : reason == "Détrempé !" ? Gfx.Hex("#6f8fd6") : p.col.b, 260);
    p.hs = .08f; p.flashC = new Color(1, 70 / 255f, 30 / 255f); p.clean = false; p.streak = 0; p.close = false; p.trail.Clear();
    if (!infinite) { p.lives--; p.heartFx = new HeartFx { k = p.lives, t = 1.3f }; Sfx("crumple"); }
    p.shake = .6f; if (p.bot == null) slowT = .25f;
  }
  static void Respawn(Player p) {
    var m = CurMG(p); p.x = m.x0 + 90; p.y = 0; p.vy = 0; p.onG = true; p.wet = 0; p.stun = 0; p.inv = 1.3f; p.state = "run"; p.tx = p.x - TH_MAX; p.camX = p.x;
    p.lane = 1; p.laneT = 1; p.fuel = 1; p.spin = 0; p.close = false;
    if (p.bot != null) { var b = p.bot; b.fd = -1; b.w = -1; b.tap = 0; b.aim = -1; b.col = -1; b.ign = false; b.lo = null; b.skipO = false; }
    EnterMG(p, false);
  }
  public static void EnterMG(Player p, bool quiet) {
    var m = CurMG(p); p.ms = new MS(); var st = p.ms;
    switch (m.id) {
      case "gouffre": st.front = m.data.cliff; st.trig = false; break;
      case "riviere": st.on = -1; break;
      case "pluie": st.spawn = .5f; break;
      case "nenuphars": st.on = -1; st.sinkT = -1; break;
      case "paquets": st.fill = 0; st.next = 1.1f; st.warn = false; break;
      case "couloir": st.spawn = .8f; break;
    }
    if (!m.lanes) p.laneT = 1;
    if (!quiet) SetBanner(p, FLabel(m.form).ToUpper() + " !", m.name + " · " + CtrlTxt(p, m.ctrl), 2.2f, Gfx.Hex("#ffde59"));
  }

  // ---------- déplacement générique ----------
  public class MoveOpt { public bool noJump, jumpOnRelease; public float jumpV = -1, speed = -1, mul = 1; }
  static void GenericMove(Player p, float dt, MoveOpt o) {
    if (o == null) o = new MoveOpt(); var sp = SpanAt(p.x);
    bool jumpNow = !o.noJump && (o.jumpOnRelease ? p.inp.rel : p.inp.act) && !(IsWater(sp.k) && p.form != "bateau");
    if (jumpNow && p.onG && p.stun <= 0) { p.vy = o.jumpV > 0 ? o.jumpV : Jump(p.form); p.onG = false; Land(p, 200); p.sx = .72f; p.sy = 1.35f; if (A) A.Jump(); if (tuto) tutoJump = true; }
    float v; if (p.stun > 0) v = -60; else if (!p.onG) v = SpeedAir(p.form); else if (IsWater(sp.k)) v = SpeedWater(p.form); else v = SpeedGround(p.form);
    if (o.speed >= 0 && p.stun <= 0 && p.onG) v = o.speed; v *= (p.stun > 0 ? 1 : o.mul);
    p.x += v * dt;
    if (p.onG && p.stun <= 0 && Rnd() < dt * 16) {
      if (sp.k == "ground" && p.form == "renard") p.parts.Add(new Part { x = p.x - 16, y = 3, vx = -60 - Rnd() * 80, vy = 30 + Rnd() * 50, l = .3f, c = Gfx.Rgba(239, 227, 200, .7f), sz = 4 });
      else if (IsWater(sp.k) && p.form == "bateau") p.parts.Add(new Part { x = p.x - 30, y = 6, vx = -100 - Rnd() * 80, vy = 80 + Rnd() * 80, l = .4f, c = Gfx.Hex("#e8eef7"), sz = 4 });
    }
    if (!p.onG) {
      if (p.form == "avion" && p.fuel > 0) { p.vy -= K.G * .3f * dt; float cap = Held(p) ? -45 : -100; if (p.vy < cap) p.vy = cap; p.fuel = Mathf.Max(0, p.fuel - dt * .22f); }
      else p.vy -= K.G * dt;
    }
    float y0 = p.y; p.y += p.vy * dt;
    string L = SpanAt(p.x - 12).k, Rk = SpanAt(p.x + 12).k;
    if (p.y <= 0) {
      if (SolidK(L) || SolidK(Rk)) {
        if (!p.onG && (p.y > -30 || y0 >= 0)) { float iv = -p.vy; p.y = 0; p.vy = 0; p.onG = true; Land(p, iv); }
        else if (p.onG) p.y = 0;
      } else { p.onG = false; if (p.form == "avion" && p.fuel > 0 && p.vy < -100) p.vy = -100; if (p.vy == 0) p.vy = -10; }
    }
    string kk = SpanAt(p.x).k;
    if (p.y < -12 && kk == "lava") { LoseLife(p, "Brûlé !"); return; }
    if (p.y < -70) { LoseLife(p, "Chute !"); return; }
    float soak = p.onG && IsWater(kk) ? (p.form != "bateau" ? 1.45f : kk == "remous" ? .9f : 0) : 0;
    if (soak > 0) {
      p.wet += dt * soak;
      if (Rnd() < .3f) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 30, y = 4, vy = 60, l = .4f, c = Gfx.Hex("#a9c6ea"), sz = 3 });
      if (p.wet >= 1) { LoseLife(p, kk == "remous" && p.form == "bateau" ? "Chaviré !" : "Détrempé !"); return; }
    } else p.wet = Mathf.Max(0, p.wet - dt * .8f);
  }

  // ---------- épreuves : règles ----------
  public struct JetState { public string s; public float k; }
  public static JetState Jet(Eruption j) { float c = (t + j.ph) % j.per, w0 = j.per - 1.6f; if (c < w0) return new JetState { s = "idle" }; if (c < w0 + .6f) return new JetState { s = "warn", k = (c - w0) / .6f }; return new JetState { s = "on", k = c - w0 - .6f }; }
  public static float ColX(HeatCol c) { return c.x + Mathf.Sin(t * 1.3f + c.ph) * 16; }
  // pierres de la rivière : émergée → tremble (alerte) → s'enfonce → sous la lave → remonte
  public static float StoneDepth(Stone s, float time) {
    float c = ((time + s.ph) % s.per + s.per) % s.per, up = s.per - 1.3f;
    if (c < up) return 0; if (c < up + .25f) return (c - up) / .25f;
    if (c < s.per - .25f) return 1; return (s.per - c) / .25f;
  }
  public static float StoneWarn(Stone s, float time) { float c = ((time + s.ph) % s.per + s.per) % s.per, up = s.per - 1.3f; return c >= up - .6f && c < up ? (c - (up - .6f)) / .6f : 0; }
  public static int StoneAt(MGData d, float x) { for (int i = 0; i < d.stones.Count; i++) if (Mathf.Abs(d.stones[i].x - x) < 42) return i; return -1; }
  public static float RivHop(float dist) { return .3f + Mathf.Clamp(dist, 0, 420) / 1600; }
  // la pierre n sera-t-elle bien émergée à l'atterrissage (et juste après) si on saute maintenant depuis x ?
  public static bool RivSafe(MGData d, int n, float fromX, float time) {
    if (n >= d.stones.Count) return true; var s = d.stones[n]; float tl = time + RivHop(s.x - fromX);
    return StoneDepth(s, time) < .5f && StoneDepth(s, tl) < .2f && StoneDepth(s, tl + .35f) < .5f; // (et déjà visible maintenant)
  }
  // difficulté du bot : 0 facile, 1 normal, 2 difficile
  public static int botLvl = 1; public static string dbg = ""; // cause de chute (simulation)
  public static float BotMiss { get { return botLvl == 0 ? 2.6f : botLvl == 2 ? .25f : 1; } }
  public static float BotSlow { get { return botLvl == 0 ? 1.5f : botLvl == 2 ? .65f : 1; } }
  public static float BotMash { get { return botLvl == 0 ? .92f : botLvl == 2 ? 1.12f : 1; } }

  static bool MgMove(Player p, MG m, MS st, float dt) {
    var d = m.data;
    switch (m.id) {
      case "gouffre": {
        if (!st.trig && p.x > d.c0 - 380) { st.trig = true; p.shake = Mathf.Max(p.shake, .5f); Sfx("rumble"); }
        if (st.trig && st.front > d.c0 + 40) { st.front = Mathf.Max(d.c0 + 40, st.front - dt * 300); if (Rnd() < dt * 20) p.shake = Mathf.Max(p.shake, .12f); }
        if (p.form == "avion" && p.x >= d.c0 - 60 && p.x < d.end) {
          if (p.onG) {
            if (p.x >= st.front - 30 || p.inp.act || Held(p) || p.joyY < -.5f) { p.onG = false; p.vy = 330; if (A) A.Jump(); }
            else { p.x += (p.stun > 0 ? -40 : 200) * dt; p.y = 0; return true; }
          }
          bool inCol = d.cols.Any(c => Mathf.Abs(p.x - ColX(c)) < c.w / 2), up = (Held(p) || p.joyY < -.5f) && p.fuel > 0;
          float tv = p.joyY > .5f ? -300 : up ? (inCol ? 320 : 250) : inCol ? -40 : -170; p.vy = Lerp(p.vy, tv, Mathf.Min(1, dt * 10));
          if (up && !inCol) p.fuel -= dt * .26f; if (inCol) p.fuel = Mathf.Min(1, p.fuel + dt * .65f);
          p.fuel = Mathf.Max(0, p.fuel - dt * .05f);
          p.x += (p.stun > 0 ? -40 : 290) * dt; p.y = Mathf.Min(250, p.y + p.vy * dt); if (p.y >= 250 && p.vy > 0) p.vy = 0;
          foreach (var o in d.obs) {
            if (Mathf.Abs(p.x - o.x) > o.w / 2 + 12) continue;
            if (o.k == "jet") { var s = Jet(o); if (s.s == "on" && p.y < o.h * Mathf.Min(1, s.k * 5)) { LoseLife(p, "Brûlé !"); return true; } }
            else if (p.y + 24 > o.yb) { LoseLife(p, "Brûlé !"); return true; }
          }
          if (p.y < -24) { LoseLife(p, "Brûlé !"); return true; }
          return true;
        }
        if (p.x >= d.c0 && p.x < d.g0 && p.x >= st.front && p.y <= 0) p.onG = false;
        if (!p.onG && p.x >= d.c0 && p.x < d.g0 + 40 && (p.x >= st.front || p.y < 0)) { p.vy -= K.G * dt; p.y += p.vy * dt; p.x += SpeedAir(p.form) * .5f * dt; if (p.y < -24) LoseLife(p, "Brûlé !"); return true; }
        return false;
      }
      case "riviere": {
        // un appui sur ACTION = un bond vers la pierre suivante ; tout est dans le timing
        if (p.form != "grenouille" || st.on == -2 || p.x >= d.far) { st.hop = null; return false; }
        if (p.inp.act && st.hop == null) st.buf = .12f; else st.buf = Mathf.Max(0, st.buf - dt); // pas de saut « en réserve » pendant un bond
        if (st.hop != null) {
          var h = st.hop; h.t += dt / h.dur; float k = Mathf.Min(1, h.t); p.x = Lerp(h.x0, h.x1, k); p.y = Mathf.Sin(k * Mathf.PI) * h.hgt; p.vy = k < .5f ? 300 : -300; p.onG = false;
          if (k >= 1) {
            st.hop = null; p.y = 0; p.vy = 0;
            if (h.to < 0) { st.on = -2; p.onG = true; Land(p, 650); return true; }
            if (StoneDepth(d.stones[h.to], t) >= .5f) { dbg = "pierre sous la lave"; p.y = -14; LoseLife(p, "Brûlé !"); return true; }
            p.onG = true; Land(p, 650); st.on = h.to; st.off = 0; st.stand = 0;
          }
          return true;
        }
        if (st.on >= 0) {
          var s = d.stones[st.on]; float dep = StoneDepth(s, t); st.stand += dt;
          p.x = s.x; p.y = -dep * 30; p.onG = true;
          if (dep >= .6f) { dbg = "coulé en attendant"; LoseLife(p, "Brûlé !"); return true; }
        } else if (p.x < d.bankEnd - 12) { p.x = Mathf.Min(d.bankEnd - 12, p.x + 230 * dt); p.y = 0; p.onG = true; }
        bool ready = st.on >= 0 || p.x >= d.bankEnd - 170;
        if (ready && st.buf > 0) {
          int n = st.on + 1; float x1 = n < d.stones.Count ? d.stones[n].x : d.far + 50, dist = x1 - p.x;
          st.hop = new Hop { x0 = p.x, x1 = x1, t = 0, dur = RivHop(dist), hgt = 60 + dist * .16f, to = n < d.stones.Count ? n : -2 };
          st.buf = 0; if (A) A.Jump(); p.sx = .72f; p.sy = 1.35f;
        }
        return true;
      }
      case "tourbillon": {
        if (p.form != "bateau" || !IsWater(SpanAt(p.x).k) || !p.onG) return false;
        float rate = MashRate(p); float v = 110 + Mathf.Min(rate, 9) * 42;
        foreach (var wx in d.pools) { float dx = p.x - wx; v += -Mathf.Sign(dx) * 300 * Mathf.Exp(-Mathf.Abs(dx) / 300); }
        if (p.stun > 0) v = -60; p.x += v * dt; p.y = 0; p.paddle = rate;
        bool near = d.pools.Any(wx => Mathf.Abs(p.x - wx) < 70);
        st.trap = near ? st.trap + dt : Mathf.Max(0, st.trap - dt * 2); p.spin = near ? p.spin + dt * (3 + st.trap * 6) : p.spin * .9f;
        if (st.trap > 1.4f) { LoseLife(p, "Aspiré !"); return true; }
        return true;
      }
      case "nenuphars": {
        if (p.form != "grenouille" || st.on == -2 || p.x >= d.far) { st.hop = null; return false; }
        st.laneLock = true;
        if (p.inp.act) st.buf = .2f; else st.buf = Mathf.Max(0, st.buf - dt);
        if (st.hop != null) {
          var h = st.hop; h.t += dt / .36f; float k = Mathf.Min(1, h.t); p.x = Lerp(h.x0, h.x1, k); p.lane = Lerp(h.l0, h.l1, k); p.y = Mathf.Sin(k * Mathf.PI) * 80; p.vy = k < .5f ? 300 : -300; p.onG = false;
          if (k >= 1) {
            st.hop = null; p.y = 0; p.onG = true; p.lane = h.l1; st.on = h.to; Land(p, 600);
            // nénuphar imbibé : il cède sous la grenouille, impossible de rebondir dessus
            if (h.to >= 0 && d.pads[h.to].pads[(int)h.l1] != "sec") { st.sinkT = .5f; st.buf = 0; Pop(p, "ÇA COULE !", Gfx.Hex("#7fe0ff")); Sfx("splash"); Splash(p, 1); } else st.sinkT = -1;
          }
          return true;
        }
        if (st.sinkT >= 0) { st.sinkT -= dt; p.y = -(.5f - st.sinkT) * 40; p.wet = Mathf.Min(1, p.wet + dt * 2); if (st.sinkT < 0) { LoseLife(p, "Détrempé !"); return true; } return true; }
        if (st.on < 0) { p.x = Mathf.Min(d.bankEnd - 12, p.x + 230 * dt); p.y = 0; p.onG = true; p.lane += (p.laneT - p.lane) * Mathf.Min(1, dt * 10); }
        if (st.buf > 0 && (st.on >= 0 || p.x >= d.bankEnd - 170)) {
          int n = st.on + 1;
          st.hop = new Hop { x0 = p.x, x1 = n < d.pads.Count ? d.pads[n].x : d.far + 50, l0 = p.lane, l1 = n < d.pads.Count ? Mathf.Round(p.laneT) : p.laneT, t = 0, to = n < d.pads.Count ? n : -2 };
          st.buf = 0; if (A) A.Jump(); p.sx = .72f; p.sy = 1.35f;
        }
        return true;
      }
      case "paquets": {
        if (p.form != "bateau" || !IsWater(SpanAt(p.x).k) || !p.onG) return false;
        st.next -= dt; st.splashT = Mathf.Max(0, st.splashT - dt); if (!st.warn && st.next < .6f) { st.warn = true; st.warnT = 0; }
        if (st.warn) {
          st.warnT += dt;
          if (st.next <= 0) {
            st.fill = Mathf.Min(1, st.fill + .24f); st.next = .95f + Rnd() * .5f; st.warn = false; p.shake = .3f; p.kick = 8; Sfx("splash"); st.splashT = .5f;
            for (int k = 0; k < 16; k++) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 60, y = 30 + Rnd() * 30, vx = (Rnd() - .5f) * 260, vy = 100 + Rnd() * 200, l = .6f, c = Gfx.Hex((k & 1) == 1 ? "#e8f6fd" : "#4dbae7"), sz = 4 + Rnd() * 4 });
          }
        }
        if (p.shakes > 0) {
          st.fill = Mathf.Max(0, st.fill - .075f * p.shakes);
          for (int k = 0; k < 4 * p.shakes; k++) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 30, y = 22, vx = (Rnd() < .5f ? -1 : 1) * (120 + Rnd() * 120), vy = 160 + Rnd() * 120, l = .5f, c = Gfx.Hex("#4dbae7"), sz = 4 });
          Sfx("scoop");
        }
        p.x += (p.stun > 0 ? -60 : 330 * (1 - .7f * st.fill)) * dt; p.y = 0;
        if (st.fill >= 1) { LoseLife(p, "Coulé !"); return true; }
        return true;
      }
      case "couloir": {
        if (p.form != "avion" || p.x < d.c0 - 60 || p.x > d.c1) return false;
        bool up = p.joyY < -.5f || Held(p), down = p.joyY > .5f;
        if (p.onG) {
          if (p.fuel > .05f && (up || p.inp.act)) { p.onG = false; p.vy = 280; if (A) A.Jump(); }
          else { p.x += (p.stun > 0 ? -40 : 110) * dt; return true; }
        }
        float tv = up && p.fuel > 0 ? 330 : down ? -330 : (p.fuel > 0 ? 0 : -140); p.vy = Lerp(p.vy, tv, Mathf.Min(1, dt * 16)); p.y = Clamp(p.y + p.vy * dt, 0, 240);
        p.fuel = Mathf.Max(0, p.fuel - dt * (up ? .24f : .05f));
        if (p.y <= 0 && p.vy < 0 && !up) { p.y = 0; p.vy = 0; p.onG = true; Land(p, 320); if (p.fuel <= 0) Pop(p, "À BOUT DE SOUFFLE", Gfx.Hex("#ff9a7a")); }
        st.boost = Mathf.Max(0, st.boost - dt); p.x += (p.stun > 0 ? -80 : 330 + st.boost * 380) * dt;
        foreach (var r in d.rings) {
          if (!st.got.Contains(r.x) && Mathf.Abs(p.x - r.x) < 30 && Mathf.Abs(p.y + 12 - r.y) < 46) {
            st.got.Add(r.x); p.fuel = 1; st.boost = .9f; Pop(p, "SOUFFLE !", Gfx.Hex("#7fe0ff")); if (A) A.Check(1); Burst(p, 14, Gfx.Hex("#a8e3ee"), 220); p.punch = .08f;
          }
        }
        return true;
      }
      case "crete": {
        if (p.form != "renard") return false;
        if (!st.g || st.gT <= .7f) { GenericMove(p, dt, new MoveOpt { noJump = true }); return true; }
        float v = Lerp(-420, 220, Clamp(MashRate(p) / 6, 0, 1)); p.x += v * dt; p.y = 0; p.onG = true; return true;
      }
      case "debris": {
        if (p.form != "grenouille") return false; st.crouch = p.onG && Held(p);
        GenericMove(p, dt, new MoveOpt { jumpOnRelease = true, jumpV = 580, speed = st.crouch ? 210 : 320 }); return true;
      }
    }
    return false;
  }
  static MoveOpt MgWrong(Player p, MG m) {
    if (m.id == "couloir") { var d = m.data; return p.x > d.c0 && p.x < d.c1 ? new MoveOpt { mul = .5f } : null; }
    return null;
  }
  static void MgTick(Player p, MG m, MS st, float dt) {
    var d = m.data;
    switch (m.id) {
      case "intro": if (!introDone) p.x = Mathf.Min(p.x, m.x1 - 380); break; // tutoriel : on attend que les 4 formes soient essayées
      case "pluie": {
        if (p.x > m.x0 + 260 && p.x < m.x1 - 520) {
          st.spawn -= dt;
          if (st.spawn <= 0) {
            st.spawn = .5f + Rnd() * .3f;
            float x = p.x + 300 + Rnd() * 170; int l = Rnd() < .55f ? Mathf.RoundToInt(p.laneT) : Mathf.FloorToInt(Rnd() * 3); bool big = Rnd() < .15f;
            var used = new HashSet<int>();
            foreach (var o in st.balls) if (Mathf.Abs(o.x - x) < 240) foreach (var q in o.ls) used.Add(q);
            foreach (var o in st.zones) if (Mathf.Abs(o.x - x) < 240) foreach (var q in o.ls) used.Add(q);
            int[] ls = big ? new[] { l, l == 2 ? 1 : l + 1 } : new[] { l };
            var uni = new HashSet<int>(used); foreach (var q in ls) uni.Add(q);
            if (uni.Count >= 3) { var free = new[] { 0, 1, 2 }.Where(q => !used.Contains(q)).Take(1).ToArray(); ls = free.Length > 0 ? free : null; }
            if (ls != null) st.balls.Add(new Ball { x = x, ls = ls, w = 110 + Rnd() * 30, t = 0, T = .9f + Rnd() * .15f });
          }
        }
        foreach (var b in st.balls) {
          b.t += dt;
          if (b.t >= b.T) {
            b.done = true; st.zones.Add(new Zone { x = b.x, ls = b.ls, w = b.w, life = 2.4f, born = t });
            if (b.ls.Any(q => Mathf.Abs(q - p.lane) < 1.5f)) { p.shake = Mathf.Max(p.shake, .25f); p.kick = 6; }
            Sfx("hit");
          }
        }
        st.balls.RemoveAll(b => b.done);
        foreach (var z in st.zones) {
          z.life -= dt;
          if (z.life > 0 && Mathf.Abs(p.x - z.x) < z.w / 2 + 8 && z.ls.Any(q => Mathf.Abs(p.lane - q) < .5f) && p.y < 30) { LoseLife(p, "Brûlé !"); return; }
        }
        st.zones.RemoveAll(z => !(z.life > 0 && z.x > p.x - PX - 200));
        break;
      }
      case "couloir": {
        if (p.x > d.c0 - 200 && p.x < d.c1 - 500) {
          st.spawn -= dt;
          if (st.spawn <= 0) {
            st.spawn = .5f + Rnd() * .4f; string[] ks = { "branche", "caillou-1", "caillou-2", "feuille-automne", "feuille-verte" }; string k = ks[Mathf.FloorToInt(Rnd() * 5)];
            float y = Clamp((Rnd() < .6f ? p.y + 12 : 120) + (Rnd() - .5f) * 170, 16, 240);
            st.proj.Add(new Proj { x = p.x + W - PX + 80, y = y, k = k, r = Rnd() * 6, vr = (Rnd() - .5f) * 8 });
          }
        }
        foreach (var pr in st.proj) {
          pr.x -= 560 * dt; pr.r += pr.vr * dt;
          if (!pr.hit && p.stun <= 0 && Mathf.Abs(pr.x - p.x) < 30 && Mathf.Abs(pr.y - (p.y + 12)) < 24) {
            pr.hit = true; p.stun = .35f; p.x -= 40; p.fuel = Mathf.Max(0, p.fuel - .25f); p.shake = .35f; p.hs = .06f; Sfx("hit"); Pop(p, "AÏE !", Gfx.Hex("#ff9a7a")); Burst(p, 8, Gfx.Hex("#c9b48e"), 160); p.clean = false;
          }
        }
        st.proj.RemoveAll(pr => !(pr.x > p.x - PX - 120));
        break;
      }
      case "crete": {
        if (!st.g && st.gi < d.gusts.Count && p.x >= d.gusts[st.gi]) { st.g = true; st.gT = 0; st.gi++; Sfx("swoosh"); }
        if (st.g) {
          st.gT += dt; if (st.gT > 1.75f) { st.g = false; return; }
          if (st.gT > .7f) {
            if (p.form == "avion" && !p.onG) { LoseLife(p, "Emporté !"); return; }
            if (p.form != "renard") p.x -= 480 * dt;
            if (Rnd() < .5f) p.parts.Add(new Part { x = p.x + 200, y = 20 + Rnd() * 80, vx = -900, vy = 0, l = .3f, c = Gfx.Rgba(236, 230, 214, .8f), sz = 3 });
          }
        }
        break;
      }
      case "debris": {
        while (st.hi < d.high.Count && p.x >= d.high[st.hi].x - 560) { var h = d.high[st.hi++]; st.fly.Add(new Fly { x = p.x + W - PX + 60, k = h.k }); }
        foreach (var f in st.fly) f.x -= 380 * dt; st.fly.RemoveAll(f => !(f.x > p.x - PX - 200));
        float top = p.y + (p.form == "grenouille" && st.crouch ? 18 : p.form == "avion" ? 22 : 34);
        st.cd = Mathf.Max(0, st.cd - dt); if (p.stun > 0 || st.cd > 0) return;
        System.Action hit = () => { p.stun = .42f; p.x -= 46; p.vy = Mathf.Min(p.vy, 0); p.shake = .35f; p.hs = .07f; p.sx = .6f; p.sy = 1.3f; p.clean = false; st.cd = .9f; Sfx("hit"); Burst(p, 10, Gfx.Hex("#6b5434"), 160); Pop(p, "AÏE !", Gfx.Hex("#ff9a7a")); };
        foreach (var o in d.low) {
          var sz = OBS_SIZE[o.k];
          if (p.x + 13 > o.x && p.x - 13 < o.x + sz.x) { if (p.y < sz.y - 2) { hit(); return; } if (st.near != o) { st.near = o; st.gap = 99; } st.gap = Mathf.Min(st.gap, p.y - sz.y); }
        }
        foreach (var f in st.fly) { var sz = OBS_SIZE[f.k]; if (p.x + 13 > f.x && p.x - 13 < f.x + sz.x && top > HIGH_Y && p.y < HIGH_Y + sz.y) { hit(); return; } }
        if (st.near != null && p.x - 13 > st.near.x + OBS_SIZE[st.near.k].x) { if (st.gap < 14) { Pop(p, "OUF !", Gfx.Hex("#ffde59")); Sfx("swoosh"); } st.near = null; }
        break;
      }
    }
  }

  // ---------- bots ----------
  static void BotThink(Player p, float dt) {
    var b = p.bot; b.dt = dt; var m = CurMG(p);
    if (p.form != m.form) { if (b.fd < 0) b.fd = (.18f + Rnd() * .35f) * BotSlow + (Rnd() < b.err ? .6f : 0); b.fd -= dt; if (b.fd <= 0) { p.inp.form = m.form; b.fd = -1; } } else b.fd = -1;
    p.inp.held = false; p.joyX = 0; p.joyY = 0;
    MgBot(p, m, p.ms, b);
  }
  static void MgBot(Player p, MG m, MS st, BotState b) {
    var d = m.data;
    switch (m.id) {
      case "gouffre": {
        if (p.form != "avion") return; float target = 110; var o = d.obs.FirstOrDefault(q => q.x > p.x - 40 && q.x - p.x < 280);
        if (o != null) target = o.k == "jet" ? o.h + 45 : o.yb - 62;
        bool inCol = d.cols.Any(c => Mathf.Abs(p.x - ColX(c)) < c.w / 2);
        if (p.y < target - 6 && (p.fuel > .05f || inCol)) p.inp.held = true; else if (p.y > target + 15) p.joyY = 1;
        break;
      }
      case "riviere": {
        if (p.form != "grenouille" || st.hop != null || st.on == -2) { b.aim = -1; return; }
        bool ready = st.on >= 0 || p.x >= d.bankEnd - 14; if (!ready) { b.aim = -1; return; }
        int n = st.on + 1; bool safe = RivSafe(d, n, p.x, t);
        // le bot attend que la pierre suivante soit sûre, avec un temps de réaction (et parfois une erreur de timing)
        if (b.aim != n) { b.aim = n; b.w = -1; b.ign = Rnd() < .04f * BotMiss; b.mt = (.3f + Rnd() * .8f) * BotSlow; }
        if (!safe && !b.ign) { b.w = -1; return; }
        if (b.w < 0) { b.w = 0; if (!b.ign) b.mt = (.06f + Rnd() * .2f) * BotSlow; }
        b.mt -= b.dt; if (b.mt > 0) return;
        if (safe || b.ign) { p.inp.act = true; b.ign = false; }
        break;
      }
      case "pluie": {
        int here = Mathf.RoundToInt(p.lane); var danger = new bool[3]; var now = new bool[3];
        foreach (var z in st.zones) { float dx = z.x - p.x; if (dx > -z.w / 2 - 6 && dx < z.w / 2 + 230) foreach (var q in z.ls) danger[q] = true; if (Mathf.Abs(dx) < z.w / 2 + 18) foreach (var q in z.ls) now[q] = true; }
        foreach (var o in st.balls) { float dx = o.x - p.x; if (dx > -o.w / 2 - 6 && dx < o.w / 2 + 230) foreach (var q in o.ls) danger[q] = true; if (Mathf.Abs(dx) < o.w / 2 + 18 && o.T - o.t < .3f) foreach (var q in o.ls) now[q] = true; }
        if (!danger[Mathf.RoundToInt(p.laneT)]) return;
        if (b.col != st.balls.Count) { b.col = st.balls.Count; b.ign = Rnd() < .05f * BotMiss; }
        if (b.ign) return;
        int best = -1; int score = 99;
        for (int l = 0; l < 3; l++) { if (danger[l]) continue; bool ok = true; for (int k = Mathf.Min(l, here); k <= Mathf.Max(l, here); k++) if (now[k]) ok = false; if (!ok) continue; int s = Mathf.Abs(l - here); if (s < score) { score = s; best = l; } }
        if (best >= 0) p.laneT = best;
        break;
      }
      case "tourbillon": b.mt -= b.dt; if (b.mt <= 0) { p.inp.act = true; b.mt = 1 / ((5.6f + Rnd() * 2.4f) * BotMash); } break;
      case "nenuphars": {
        if (st.hop != null) return; bool ready = st.on >= 0 || p.x >= d.bankEnd - 14; int n = st.on + 1;
        if (n < d.pads.Count) {
          var pads = d.pads[n].pads; var pick = new List<int>(); for (int l = 0; l < 3; l++) if (pads[l] == "sec") pick.Add(l);
          pick.Sort((a, c) => Mathf.Abs(a - p.lane).CompareTo(Mathf.Abs(c - p.lane))); int ll = pick.Count > 0 ? pick[0] : 1;
          if (b.aim != n) { b.aim = n; b.laneB = Rnd() < .06f * BotMiss ? (ll + 1) % 3 : ll; } p.laneT = b.laneB;
        }
        if (!ready) { b.w = -1; return; }
        if (b.w < 0) b.w = (st.sinkT >= 0 ? .25f : .16f) + Rnd() * .3f; b.w -= b.dt; if (b.w <= 0) { p.inp.act = true; b.w = -1; }
        break;
      }
      case "paquets": {
        if (st.fill > .1f || st.warn && st.fill > 0) { b.sx -= b.dt; if (b.sx <= 0) { b.sd = -(b.sd != 0 ? b.sd : 1); b.sx = .055f + Rnd() * .03f; } p.joyX = b.sd; } else p.joyX = 0;
        break;
      }
      case "couloir": {
        if (p.form != "avion") return; if (p.onG) { if (p.fuel > .3f && p.x > d.c0 - 40) p.inp.act = true; return; }
        float cy = p.y + 12; float target = 150; var r = d.rings.FirstOrDefault(q => q.x > p.x + 10 && q.x - p.x < 650 && !st.got.Contains(q.x)); if (r != null) target = r.y;
        foreach (var pr in st.proj) { float dx = pr.x - p.x; if (dx > 0 && dx < 260 && Mathf.Abs(pr.y - cy) < 58) { target = pr.y > cy ? cy - 90 : cy + 90; break; } }
        p.joyY = target > cy + 10 ? -1 : target < cy - 10 ? 1 : 0;
        break;
      }
      case "crete": if (st.g) { b.mt -= b.dt; if (b.mt <= 0) { p.inp.act = true; b.mt = 1 / ((5.8f + Rnd() * 2.2f) * BotMash); } } break;
      case "debris": {
        if (p.form != "grenouille") return;
        bool hiNear = st.fly.Any(f => { float dx = f.x - p.x; return dx > -OBS_SIZE[f.k].x - 20 && dx < 170; });
        if (b.tap > 0) { b.tap--; p.inp.held = b.tap > 0; return; }
        if (hiNear) { p.inp.held = true; return; }
        var lo = d.low.FirstOrDefault(o => o.x - p.x > 0 && o.x - p.x < 140); if (lo != null && b.lo != lo) { b.lo = lo; b.skipO = Rnd() < .07f * BotMiss; }
        bool hiSoon = st.fly.Any(f => { float dx = f.x - p.x; return dx > 0 && dx < 460; });
        if (lo != null && !hiSoon && p.onG && lo.x - p.x < 62 + Rnd() * 20 && !b.skipO) { b.tap = 2; p.inp.held = true; return; }
        if (p.inp.held && p.onG && !hiSoon) { p.inp.held = false; return; }
        p.inp.held = false;
        break;
      }
    }
  }

  // ---------- pose (aussi utilisée par la traînée) ----------
  public static string PoseOf(Player p, string form) {
    var st = p.ms;
    if (p.stun > 0) return form == "bateau" ? "rempli-d-eau" : "touche";
    if (form == "renard") {
      if (!p.onG) return p.vy > 220 ? "esquive-haut" : "saut"; if (p.laneT < p.lane - .15f) return "esquive-haut"; if (p.laneT > p.lane + .15f || p.landT > 0) return "esquive-bas";
      if (st.g && st.gT > .7f) return "vent"; return BiomeAtX(p.x).id == "wind" ? "vent" : "course";
    }
    if (form == "grenouille") { if (!p.onG) return p.vy > 0 ? "saut" : "atterrissage"; if (st.crouch || p.landT > 0) return "aplatie"; return "attente"; }
    if (form == "avion") { if (p.onG) return "vol-plane"; if (p.vy > 120) return "montee"; if (Held(p)) return "inclinaison"; if (p.vy < -60) return "descente"; return "vol-plane"; }
    if (st.fill > .5f) return "rempli-d-eau"; return "flotte";
  }

  // ---------- mise à jour d'un joueur (pas fixe de 1/120 s) ----------
  public static System.Action<Player> ReadHuman;
  public static void UpdPlayer(Player p, float dt) {
    if (p.hs > 0) { p.hs -= dt; return; }
    p.time += (p.state == "finished" || p.state == "out") ? 0 : dt;
    foreach (var q in p.parts) { q.x += q.vx * dt; q.y += q.vy * dt; q.vx *= 1 - dt * 1.2f; q.vy -= (q.cf ? 320 : 500) * dt; if (q.cf && q.vy < -110) q.vy = -110; q.l -= dt; q.r += dt * 8; }
    p.parts.RemoveAll(q => q.l <= 0);
    if (p.banner != null) { p.banner.d -= dt; if (p.banner.d <= 0) p.banner = null; }
    p.shake = Mathf.Max(0, p.shake - dt); p.flash = Mathf.Max(0, p.flash - dt * 2); p.morph = Mathf.Max(0, p.morph - dt);
    p.animT += dt * (1 + p.paddle * .25f); p.landT = Mathf.Max(0, p.landT - dt); p.paddle = 0;
    p.sx = Lerp(p.sx, 1, Mathf.Min(1, dt * 14)); p.sy = Lerp(p.sy, 1, Mathf.Min(1, dt * 14)); p.kick *= Mathf.Pow(.0005f, dt); p.punch = Mathf.Max(0, p.punch - dt); p.cardBounce = Mathf.Max(0, p.cardBounce - dt);
    foreach (var f in p.fx) f.l -= dt; p.fx.RemoveAll(f => f.l <= 0); p.lockT = Mathf.Max(0, p.lockT - dt);
    if (p.heartFx != null) { p.heartFx.t -= dt; if (p.heartFx.t <= 0) p.heartFx = null; }
    p.trailT -= dt;
    if (p.trailT <= 0) {
      p.trailT = .04f;
      bool fast = p.state == "run" && ((p.form == "renard" && p.onG) || (p.form == "avion" && !p.onG) || (p.form == "bateau" && p.onG && IsWater(SpanAt(p.x).k)));
      if (fast) p.trail.Add(new TrailPt { x = p.x, y = p.y, lane = p.lane, f = p.form, pose = PoseOf(p, p.form), r = p.form == "avion" ? Clamp(-p.vy / 1600, -.18f, .18f) : 0 });
      if ((!fast || p.trail.Count > 5) && p.trail.Count > 0) p.trail.RemoveAt(0);
    }
    if (p.state == "dead") {
      p.deadT -= dt;
      if (p.deadT <= 0) { if (p.lives <= 0) { p.state = "out"; p.finishT = p.time; SetBanner(p, "DÉCHIRÉ !", "Plus de vies", 99, Gfx.Hex("#e5641e")); } else Respawn(p); }
      ClearIn(p); return;
    }
    if (p.state == "finished" || p.state == "out") {
      if (p.state == "finished") { p.x = Mathf.Min(p.x + 200 * dt, C.finish + 420); p.y = Mathf.Max(0, p.y - 400 * dt); if (p.y == 0) p.form = "renard"; }
      ClearIn(p); return;
    }
    if (p.state == "trans") { UpdTrans(p, dt); ClearIn(p); return; }
    if (p.bot != null) BotThink(p, dt); else ReadHuman(p);
    Edges(p, dt);
    if (p.inp.form != null) { TryForm(p, p.inp.form); p.inp.form = null; }
    var m = CurMG(p); var st = p.ms;
    if (m.lanes) { if (p.inp.up) p.laneT = Mathf.Max(0, p.laneT - 1); if (p.inp.down) p.laneT = Mathf.Min(2, p.laneT + 1); }
    st.laneLock = false;
    if (p.onG || p.form != "avion") p.fuel = Mathf.Min(1, p.fuel + dt * (p.form == "avion" ? .45f : .3f));
    bool handled = MgMove(p, m, st, dt);
    if (p.state != "run") return;
    if (!handled) GenericMove(p, dt, MgWrong(p, m));
    if (p.state != "run") return;
    if (p.stun > 0) p.stun -= dt;
    if (!st.laneLock) { float rate = p.form == "renard" ? 10 : p.form == "grenouille" ? 7 : p.form == "avion" ? 4 : 3; float tl = m.lanes ? p.laneT : 1; p.lane += Clamp(tl - p.lane, -rate * dt, rate * dt); }
    MgTick(p, m, st, dt); if (p.state != "run") return;
    ClearIn(p);
    // menace : toujours à l'écran ; avec la bonne forme elle ralentit quand elle est proche, avec la mauvaise elle rattrape
    var bm = BIOME[m.biome];
    float bs = ThreatSpeed(m.id) * (tuto ? .8f : 1), gap = p.x - p.tx, near = Clamp((gap - 30) / (TH_MAX - 30), 0, 1);
    if (m.id == "intro") p.tx = p.x - TH_MAX - 260; // échauffement du tutoriel : pas encore de menace
    else { p.tx += (p.form == m.form ? bs * (.6f + .4f * near) : bs * 1.12f) * dt; p.tx = Mathf.Max(p.tx, p.x - TH_MAX); }
    if (p.inv > 0) p.inv -= dt;
    else if (p.tx > p.x - 18) { LoseLife(p, "Rattrapé par " + (bm.threat == "LAVE" ? "la lave" : bm.threat == "TSUNAMI" ? "le tsunami" : "la tornade") + " !"); return; }
    float dd = p.x - p.tx; if (dd < 70) p.close = true; else if (p.close && dd > 220) { p.close = false; Pop(p, "ÉCHAPPÉ !", Gfx.Hex("#9dff8a")); Sfx("swoosh"); }
    // checkpoints
    if (p.x > m.x1 && p.mg < C.mgs.Count - 1) {
      p.mg++; var n = CurMG(p); p.streak = p.clean ? p.streak + 1 : 0; p.clean = true; if (A) A.Check(p.streak); Confetti(p, lite ? 14 : 36); p.flash = .35f; p.flashC = Color.white;
      Pop(p, p.streak >= 2 ? "SANS FAUTE x" + p.streak : "CHECKPOINT !", Gfx.Hex(p.streak >= 2 ? "#ffde59" : "#efe3c8"), p.streak >= 2);
      if (n.biome != m.biome) { var tr = C.trans.First(q => q.to == n.biome); p.state = "trans"; p.trans = new TransState { t = 0, x0 = p.x, tr = tr, from = m.biome, to = n.biome }; p.y = Mathf.Max(p.y, 0); p.onG = false; p.laneT = 1; }
      else EnterMG(p, false);
    }
    if (p.x >= C.finish && p.state == "run") {
      p.state = "finished"; p.finishT = p.time; p.endForm = p.form; p.endBiome = m.biome; if (A) { A.Check(0); A.PlayLater("go", .15f); } Confetti(p, 90); slowT = .6f; p.punch = .15f; p.shake = .4f;
      int r = players.Count(q => q.state == "finished"); p.rank = r; SetBanner(p, r == 1 ? "1er !" : "2e", Fmt(p.time), 99, Gfx.Hex("#efe3c8"));
    }
  }
  static void UpdTrans(Player p, float dt) {
    var T = p.trans; T.t += dt; float k = Clamp(T.t / 5, 0, 1); var tr = T.tr;
    p.x = Lerp(T.x0, tr.x1 + 40, k); p.camX = Lerp(p.camX, p.x, .2f); p.vy = 0;
    float peak = T.from == "fire" ? 170 : T.from == "water" ? 230 : 250;
    if (k < .5f) { float u = k / .5f; p.y = Mathf.Sin(u * Mathf.PI / 2) * peak; p.form = T.from == "water" && u < .8f ? "bateau" : "avion"; p.spin = 0; p.vy = 300; }
    else { float u = (k - .5f) / .5f; p.y = Mathf.Cos(u * Mathf.PI / 2) * peak; p.form = "avion"; p.spin = 0; p.vy = -200; }
    if (T.t >= 5) { p.state = "run"; p.y = 0; p.onG = true; p.trans = null; p.tx = p.x - TH_MAX; p.inv = .8f; p.spin = 0; EnterMG(p, false); if (A) A.biome = CurMG(p).biome; }
  }

  // pas fixe de 1/120 s (une erreur sur un joueur ne fige jamais la borne)
  static float acc;
  public static void StepPlayers(float dt) {
    acc += dt; int n = 0;
    while (acc >= 1f / 120 && n < 14) {
      foreach (var p in players) {
        try { UpdPlayer(p, 1f / 120); }
        catch (System.Exception e) { Debug.LogException(e); try { if (p.state == "run" || p.state == "dead") Respawn(p); } catch (System.Exception) { } }
      }
      acc -= 1f / 120; n++;
    }
    if (n >= 14) acc = 0;
  }
}
