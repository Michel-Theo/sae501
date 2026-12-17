// Rendu de la course (portage du dessin canvas du prototype).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static K;

public static class Tex {
  public static Texture2D atlas, heart, heartEmpty, clouds;
  public static readonly Dictionary<string, Texture2D> ob = new Dictionary<string, Texture2D>(), dec = new Dictionary<string, Texture2D>(), vol = new Dictionary<string, Texture2D>();
  public static Texture2D[] vag = new Texture2D[5];
  public static void Load() {
    atlas = Resources.Load<Texture2D>("img/sprites");
    heart = Resources.Load<Texture2D>("img/ui/coeur"); heartEmpty = Resources.Load<Texture2D>("img/ui/coeur-vide");
    foreach (var k in AssetData.Obstacles.Keys) ob[k] = Resources.Load<Texture2D>("img/obstacles/" + k);
    foreach (var k in AssetData.Decor.Keys) dec[k] = Resources.Load<Texture2D>("img/decor-tornade/" + k);
    foreach (var k in AssetData.VolY0.Keys) vol[k] = Resources.Load<Texture2D>("img/decor-volcan/" + k);
    for (int i = 0; i < 5; i++) vag[i] = Resources.Load<Texture2D>("img/vagues/vague-" + (i + 1));
    clouds = Resources.Load<Texture2D>("img/vagues/nuages");
    laveCol = J("lave_collines"); feu = J("feu"); lave = J("lave"); coulee = J("coulee"); splash = J("eclabousse"); cascade = J("cascade"); tsunami = J("tsunami");
    for (int i = 0; i < 6; i++) rocher[i] = J("rocher" + (i + 1));
    boule = J("boule_feu"); solEau = J("sol_eau"); confetti = J("confetti");
  }
  // assets de la créa (volcan, eau)
  public static Texture2D laveCol, feu, lave, coulee, splash, cascade, tsunami, boule, solEau, confetti; public static readonly Texture2D[] rocher = new Texture2D[6];
  // boule de feu de la créa : centre de la tête (fraction de l'image) et direction de la traînée (radians, y vers le bas)
  public static readonly Vector2 BOULE_C = new Vector2(.30f, .69f); public const float BOULE_AX = -.872f;
  // boule de feu dont la traînée pointe dans la direction ang ; h = hauteur de l'image
  public static void Boule(float x, float y, float ang, float h, float alpha = 1) {
    if (!boule) return; float w = h * boule.width / boule.height; float old = Gfx.Alpha;
    Gfx.Save(); Gfx.Alpha = old * alpha; Gfx.Translate(Mathf.Round(x), Mathf.Round(y)); Gfx.Rotate(ang - BOULE_AX);
    Gfx.Image(boule, -w * BOULE_C.x, -h * BOULE_C.y, w, h); Gfx.Restore(); Gfx.Alpha = old;
  }
  static Texture2D J(string n) { return Resources.Load<Texture2D>("jeu/" + n); }
  // image posée sur sa base (bas centre), hauteur h
  public static void Base(Texture2D t, float cx, float by, float h, bool flip = false) { if (!t) return; float w = h * t.width / t.height; Gfx.Image(t, cx - w / 2, by - h, w, h, flip); }
}

public static class Rd {
  static float T { get { return G.t; } }
  static Color X(string h) { return Gfx.Hex(h); }
  static Color Rgba(float r, float g, float b, float a) { return Gfx.Rgba(r, g, b, a); }
  static float Rnd() { return K.Rnd(); }
  static float Sx(Player p, float wx) { return Mathf.Round(PX + wx - p.camX); }
  static float Sy(Player p, float wy) { return Mathf.Round(GY + p.camY - wy); }
  static int Frame4(float sp = 8) { return 1 + Mathf.FloorToInt(T * sp) % 4; }
  static float JMod(float a, float b) { return a % b; }

  // ---------- décors ----------
  static void VGrad(float x, float y, float w, float h, Color c0, Color c1) { Gfx.FillRectPaint(x, y, w, h, 1, 1, (px, py) => Color.Lerp(c0, c1, (py - y) / h)); }
  static void SkyGrad(string b, float a) {
    var s = BIOME[b].sky; float old = Gfx.Alpha; Gfx.Alpha = a;
    VGrad(0, 0, W, VH * .6f, s[0], s[1]); VGrad(0, VH * .6f, W, VH * .4f, s[1], s[2]); Gfx.Alpha = old;
  }
  static void DrawTile(Texture2D c, float tx, float top, float w, float h, bool flip) { Gfx.Image(c, Mathf.Round(tx), Mathf.Round(top), w + 1, h, flip); }
  static readonly float[] VAG_P = { .05f, .1f, .17f, .26f, .38f }, VAG_SPD = { 5, 9, 14, 20, 28 };
  const float VAG_S = 1.05f;
  static void DrawVagues(float camX, float camY, float a) {
    float TW = AssetData.VagW * VAG_S; Gfx.Alpha = a;
    if (Tex.clouds) {
      var c = Tex.clouds; float cs = .62f, cw = TW * cs, ch = c.height * cs, off = camX * .02f + T * 7;
      for (int k = Mathf.FloorToInt(off / cw); k <= Mathf.FloorToInt((off + W) / cw); k++) DrawTile(c, k * cw - off, -14 + camY * .02f, cw, ch, (k & 1) == 1);
    }
    for (int i = 0; i < 5; i++) {
      var b = Tex.vag[i]; if (!b) continue;
      float off = camX * VAG_P[i] + T * VAG_SPD[i] + Mathf.Sin(T * .7f + i * 1.3f) * 12, bob = Mathf.Sin(T * (1.1f + i * .17f) + i * .9f) * (2 + i * 1.4f);
      float bs = GY + 110 + camY * VAG_P[i] * .6f + bob, h = b.height, top = bs - (AssetData.VagH * VAG_S - AssetData.VagBandY0[i]);
      for (int k = Mathf.FloorToInt(off / TW) - 1; k <= Mathf.FloorToInt((off + W) / TW) + 1; k++) DrawTile(b, k * TW - off, top, TW, h, (k & 1) == 1);
    }
    Gfx.Alpha = 1;
  }
  static readonly string[] VOL_N = { "1_ciel", "2_montagnes", "3_volcan", "4_roches", "5_avant" }; static readonly float[] VOL_P = { .02f, .05f, .09f, .17f, .3f };
  static void DrawVolcanDecor(float camX, float camY, float a) {
    float bs = GY + 70; Gfx.Alpha = a;
    for (int i = 0; i < 5; i++) {
      string n = VOL_N[i]; Texture2D img; if (!Tex.vol.TryGetValue(n, out img) || !img) continue; if (G.lite && n == "4_roches") continue;
      float TW = AssetData.VolW, off = camX * VOL_P[i], top = bs - AssetData.VolH + AssetData.VolY0[n] + camY * VOL_P[i] * .5f;
      for (int k = Mathf.FloorToInt(off / TW); k <= Mathf.FloorToInt((off + W) / TW); k++) DrawTile(img, k * TW - off, top, TW, img.height, (k & 1) == 1);
      if (i == 0) Meteors(a);
    }
    Gfx.Alpha = 1;
  }
  // boules de feu crachées par le volcan, loin dans le ciel (elles passent derrière les montagnes : simple décor)
  static void Meteors(float a) {
    if (G.lite || !Tex.boule) return;
    for (int k = 0; k < 3; k++) {
      float per = 4.6f + k * 1.3f, life = 1.9f, ph = (T + k * 2.1f) % per; if (ph > life) continue;
      float u = ph / life, sx = W * (.45f + .22f * k) + Hash(k, Mathf.Floor((T + k * 2.1f) / per)) * 160;
      float x = sx - u * 300, y = -30 + u * 190;
      Tex.Boule(x, y, Mathf.Atan2(-190, 300), 30 + k * 6, Mathf.Min(1, (1 - u) * 4) * .9f); // (Gfx.Alpha vaut déjà a)
    }
  }
  static readonly string[] DEC_N = { "2_nuages", "3_eclairs", "4_montagnes", "5_foret-lointaine", "6_foret-moyenne", "7_foret-proche" };
  static readonly float[] DEC_P = { .02f, .03f, .05f, .12f, .24f, .42f }, DEC_D = { 9, 0, 0, 0, 0, 0 };
  static void DrawDecor(float camX, float camY, float a) {
    float bs = GY + 56;
    for (int i = 0; i < DEC_N.Length; i++) {
      string n = DEC_N[i]; Texture2D img; if (!Tex.dec.TryGetValue(n, out img) || !img) continue; if (G.lite && n == "6_foret-moyenne") continue;
      float al = a;
      if (n == "3_eclairs") { float ph = T % 3.7f; if (ph > .18f) continue; al = a * (1 - ph / .18f); Gfx.Alpha = al * .18f; Gfx.FillRect(0, 0, W, VH, Color.white); }
      Gfx.Alpha = al; var md = AssetData.Decor[n];
      float TW = md[0], off = camX * DEC_P[i] + T * DEC_D[i], top = bs - md[1] + md[2] + camY * DEC_P[i] * .5f;
      for (int k = Mathf.FloorToInt(off / TW); k <= Mathf.FloorToInt((off + W) / TW); k++) DrawTile(img, k * TW - off, top, TW, img.height, (k & 1) == 1);
    }
    Gfx.Alpha = 1;
  }
  static void DrawDecorFront(Player p) {
    Texture2D img; if (!Tex.dec.TryGetValue("8_premier-plan", out img) || !img) return;
    var B = G.BiomeAtX(p.camX); float a = B.id == "wind" ? (B.to != null ? 1 - Clamp(B.f * 1.4f - .2f, 0, 1) : 1) : B.to == "wind" ? Clamp(B.f * 1.4f - .2f, 0, 1) : 0; if (a <= 0) return;
    var md = AssetData.Decor["8_premier-plan"]; float TW = md[0], off = p.camX * 1.15f, top = GY + 64 - md[1] + md[2] + p.camY;
    Gfx.Alpha = a; for (int k = Mathf.FloorToInt(off / TW); k <= Mathf.FloorToInt((off + W) / TW); k++) DrawTile(img, k * TW - off, top, TW, img.height, (k & 1) == 1); Gfx.Alpha = 1;
  }
  static void Background(Player p) {
    var B = G.BiomeAtX(p.camX); float camY = p.camY;
    System.Action<string, float> draw = (b, a) => {
      SkyGrad(b, a);
      if (b == "fire") DrawVolcanDecor(p.camX, camY, a); else if (b == "water") DrawVagues(p.camX, camY, a); else DrawDecor(p.camX, camY, a);
    };
    draw(B.id, 1); if (B.to != null && B.f > 0) draw(B.to, Clamp(B.f * 1.4f - .2f, 0, 1));
  }

  // ---------- sol ----------
  static float worldOff;
  // bord déchiré, calé sur le monde (il ne « bouge » pas quand la caméra avance)
  static void TornTop(float x0, float x1, float y, float amp, float seed) {
    Gfx.LineTo(x0, y);
    float a = Mathf.Max(x0, -40), b = Mathf.Min(x1, W + 40);
    for (float xw = Mathf.Ceil((a + worldOff) / 10) * 10; xw - worldOff < b; xw += 10) Gfx.LineTo(xw - worldOff, y + (Hash(Mathf.Floor(xw / 10) + seed, 5) - .5f) * amp);
    Gfx.LineTo(x1, y);
  }
  static float CL(float x) { return Mathf.Clamp(x, -60, W + 60); }
  static void DrawSlab(Player p, float x0, float x1, float gy, Biome bm, float s0, bool lanes) {
    float top = lanes ? gy - LDY - 14 : gy; float a = CL(x0), b = CL(x1);
    Gfx.Begin(); Gfx.MoveTo(a + 6, VH); TornTop(a + 6, b + 6, top + 6, 5, 7); Gfx.LineTo(b + 6, VH); Gfx.Fill(Rgba(0, 0, 0, .3f));
    Gfx.Begin(); Gfx.MoveTo(a, VH); TornTop(a, b, top + 12, 6, 0); Gfx.LineTo(b, VH); Gfx.Fill(bm.groundBody);
    if (lanes) {
      Gfx.Begin(); Gfx.MoveTo(a, gy + LDY + 16); TornTop(a, b, top, 5, 13); Gfx.LineTo(b, gy + LDY + 16); Gfx.Fill(bm.groundTop);
      foreach (float l in new[] { .5f, 1.5f }) { float yy = gy + LaneY(l) + 4; Gfx.Begin(); Gfx.MoveTo(a, yy); Gfx.LineTo(b, yy); Gfx.Stroke(Rgba(0, 0, 0, .12f), 2, 14, 10); }
    } else {
      Gfx.Begin(); Gfx.MoveTo(a, gy + 16); TornTop(a, b, gy, 5, 13); Gfx.LineTo(b, gy + 16); Gfx.LineTo(b, gy + 20); Gfx.LineTo(a, gy + 22); Gfx.Fill(bm.groundTop);
    }
    Gfx.FillRect(x0, top + 14, 3, VH, bm.groundEdge); Gfx.FillRect(x1 - 3, top + 14, 3, VH, bm.groundEdge);
  }
  static void Flame(float x, float bs, float w, float h, float ph) {
    var F = Tex.feu;
    if (F) {
      // flamme de la créa : elle danse (étirement, balancement, miroir alterné)
      float k = T * 9 + ph * 5, sy = 1 + .1f * Mathf.Sin(k) + .05f * Mathf.Sin(k * 2.3f), sx = 1 - .07f * Mathf.Sin(k + 1);
      bool flip = ((int)(T * 5 + ph * 3) & 1) == 1;
      float hh = h * sy, ww = Mathf.Clamp(w, h * .45f, h * .95f) * sx;
      Gfx.Save(); Gfx.Translate(Mathf.Round(x), Mathf.Round(bs)); Gfx.Rotate(Mathf.Sin(k * .7f) * .05f);
      Gfx.Image(F, -ww / 2, -hh, ww, hh, flip); Gfx.Restore(); return;
    }
    var A = Art.flames; if (!A) return; int f = ((int)(T * 12 + ph * 5) % Art.FL_N + Art.FL_N) % Art.FL_N;
    Gfx.Image(A, f * Art.FL_W, 0, Art.FL_W, Art.FL_H, Mathf.Round(x - w / 2), Mathf.Round(bs - h * (Art.FL_H - 14) / Art.FL_H), Mathf.Round(w), Mathf.Round(h));
  }
  static readonly Color[] LAVA = { Gfx.Hex("#7a1508"), Gfx.Hex("#d43b12"), Gfx.Hex("#ff8a2a") };
  // bande d'image répétée en miroir, calée sur le monde (shift = décalage monde), découpée entre a et b (écran)
  static void TileH(Texture2D t, float a, float b, float top, float h, float tw, float shift) {
    float o = worldOff - shift;
    for (int k = Mathf.FloorToInt((a + o) / tw); k * tw - o < b; k++) {
      float sx = k * tw - o, c0 = Mathf.Max(sx, a), c1 = Mathf.Min(sx + tw, b); if (c1 <= c0) continue;
      bool flip = (k & 1) == 1; float u0 = (c0 - sx) / tw, u1 = (c1 - sx) / tw;
      if (flip) { float q = u0; u0 = 1 - u1; u1 = 1 - q; }
      Gfx.Image(t, u0 * t.width, 0, (u1 - u0) * t.width, t.height, c0, top, c1 - c0, h, flip);
    }
  }
  static readonly Color LAVA_DEEP = Gfx.Hex("#f2a052");
  static void DrawLava(Player p, float x0, float x1, float gy) {
    float a = CL(x0), b = CL(x1); if (b <= a) return;
    var lt = Tex.laveCol;
    if (lt) {
      // nappe de lave de la créa (collines de papier orange) : deux couches qui ondulent et glissent doucement
      float th = 66, tw = th * lt.width / lt.height;
      Gfx.FillRect(a, gy + 40, b - a, VH - gy, LAVA_DEEP);
      for (int l = 0; l < 2; l++) {
        float top = gy - 2 + l * 16 + Mathf.Sin(T * (1.5f + l * .6f) + l * 2) * 2.5f;
        TileH(lt, a, b, top, th - l * 8, tw * (l == 0 ? 1.15f : 1), (l == 0 ? T * 9 : -T * 16) + l * 300);
      }
      // bulles qui éclatent à la surface
      for (int q = 0; q < 6; q++) {
        float ph = (T * .7f + q * .37f) % 1, wx = Mathf.Floor((p.camX + q * 211) / 260) * 260 + Hash(q, Mathf.Floor((p.camX + q * 211) / 260)) * 200, bx = wx - worldOff;
        if (bx < a + 8 || bx > b - 8) continue; Gfx.Alpha = 1 - ph; Gfx.FillCircle(bx, gy + 22 - ph * 10, 2 + ph * 4, X("#ffd27a")); Gfx.Alpha = 1;
      }
      return;
    }
    for (int l = 0; l < 3; l++) {
      Gfx.Begin(); Gfx.MoveTo(a, VH); float yy = gy + 30 - l * 7;
      for (float x = a; x <= b; x += 12) Gfx.LineTo(x, yy + Mathf.Sin((x + p.camX) * .04f + T * (3 + l) + l) * 5);
      Gfx.LineTo(b, yy + Mathf.Sin((b + p.camX) * .04f + T * (3 + l) + l) * 5); Gfx.LineTo(b, VH); Gfx.Fill(LAVA[l]);
    }
  }
  static readonly Color[] WATER = { Gfx.Hex("#0e417e"), Gfx.Hex("#0b59a6"), Gfx.Hex("#2a93d1") };
  static readonly Color WATER_DEEP = Gfx.Hex("#57ade2");
  static void DrawWater(Player p, float x0, float x1, float gy, bool rough = false, bool lanes = false) {
    float a = CL(x0), b = CL(x1); if (b <= a) return;
    var se = Tex.solEau;
    if (se) {
      // sol d'eau de la créa (vagues de papier bleu) : il glisse et se balance ; plus agité dans les remous
      float th = 96, tw = th * se.width / se.height, top = gy - (lanes ? LDY + 8 : 4) + Mathf.Sin(T * (rough ? 3.2f : 1.7f)) * (rough ? 3.5f : 2);
      Gfx.FillRect(a, top + th - 6, b - a, VH + 40 - top, WATER_DEEP);
      TileH(se, a, b, top, th, tw, T * (rough ? 38 : 13));
      for (int q = 0; q < 5; q++) {
        float ph = (T * .8f + q * .41f) % 1, wx = Mathf.Floor((p.camX + q * 173) / 230) * 230 + Hash(q, Mathf.Floor((p.camX + q * 173) / 230)) * 180, bx = wx - worldOff;
        if (bx < a + 8 || bx > b - 8) continue; Gfx.Alpha = (1 - ph) * .8f; Gfx.FillEllipse(bx, top + 10 - ph * 4, 5 + ph * 9, 2 + ph, X("#e8f6fd")); Gfx.Alpha = 1;
      }
      if (rough) {
        int n = Mathf.CeilToInt((x1 - x0) / 90);
        for (int k = 0; k < n; k++) {
          float cx = x0 + k * 90 + 45 + Mathf.Sin(T * 2 + k) * 10; if (cx < -40 || cx > W + 40) continue; float cy = top + 34 + (k % 2) * 12;
          Gfx.Begin(); Gfx.Arc(cx, cy, 10 + 4 * Mathf.Sin(T * 4 + k), T * 3 + k, T * 3 + k + 4); Gfx.Stroke(Rgba(232, 246, 253, .7f), 2);
        }
      }
      return;
    }
    for (int l = 0; l < 3; l++) {
      Gfx.Begin(); Gfx.MoveTo(a, VH); float yy = gy + 22 - l * 8, am = rough ? 8 : 4;
      for (float x = a; x <= b; x += 14) Gfx.LineTo(x, yy + Mathf.Sin((x + p.camX) * .03f + T * (2 + l * .7f) * (rough ? 2 : 1) + l * 2) * am);
      Gfx.LineTo(b, VH); Gfx.Fill(WATER[l]);
    }
    Gfx.Begin(); for (float x = a; x <= b; x += 14) Gfx.LineTo(x, gy + 6 + Mathf.Sin((x + p.camX) * .03f + T * 3.4f + 4) * 4); Gfx.Stroke(Rgba(232, 246, 253, .85f), 2);
    if (rough) {
      int n = Mathf.CeilToInt((x1 - x0) / 90);
      for (int k = 0; k < n; k++) {
        float cx = x0 + k * 90 + 45 + Mathf.Sin(T * 2 + k) * 10; if (cx < -40 || cx > W + 40) continue; float cy = gy + 20 + (k % 2) * 10;
        Gfx.Begin(); Gfx.Arc(cx, cy, 10 + 4 * Mathf.Sin(T * 4 + k), T * 3 + k, T * 3 + k + 4); Gfx.Stroke(Rgba(232, 246, 253, .7f), 2);
      }
    }
  }
  static void DrawSpans(Player p) {
    float b0 = p.camX - PX - 40, b1 = p.camX + W - PX + 40;
    foreach (var s in G.C.spans) {
      if (s.x1 < b0 || s.x0 > b1) continue;
      float x0 = Sx(p, s.x0), x1 = Sx(p, s.x1), gy = Sy(p, 0); var bm = BIOME[G.BiomeAtX(s.x0).id];
      if (s.k == "ground") { var m = G.MgAtX(s.x0 + 1); DrawSlab(p, x0, x1, gy, bm, s.x0, m != null && m.lanes); }
      else if (s.k == "trans") DrawTransGround(p, s);
      else if (s.k == "lava") { DrawLava(p, x0, x1, gy); if (Rnd() < .15f) p.parts.Add(new Part { x = s.x0 + Rnd() * (s.x1 - s.x0), y = -20, vy = 120 + Rnd() * 80, l = .6f, c = X("#ffb04a"), sz = 3 }); }
      else if (IsWater(s.k)) { var m = G.MgAtX(s.x0 + 1); DrawWater(p, x0, x1, gy, s.k == "remous", m != null && m.lanes); }
      else if (s.k == "crumble") DrawLava(p, x0, x1, gy);
      else if (s.k == "ridge") {
        float a = CL(x0), b = CL(x1);
        Gfx.FillRectPaint(a, gy + 10, b - a, VH - gy, 1, 1, (px, py) => Color.Lerp(Rgba(70, 82, 79, .5f), Rgba(30, 36, 34, .85f), (py - gy) / (VH - gy)));
        float tw = 200;
        for (float x = x0; x < x1; x += tw - 2) { if (x + tw < -10 || x > W + 10) continue; ObFit("crete-etroite", x, gy + 70, tw, 0, x0, x1); }
      }
    }
  }
  // rochers de la créa au premier plan de la zone volcan, sous la piste (jamais à hauteur de course : pas d'ambiguïté avec les obstacles)
  static void DrawFireRocks(Player p) {
    float b0 = p.camX - PX - 200, b1 = p.camX + W - PX + 200, gy = Sy(p, 0); const float CELL = 380;
    for (int i = Mathf.FloorToInt(b0 / CELL); i * CELL < b1; i++) {
      float wx = i * CELL + Hash(i, 5) * 220; var sp = G.SpanAt(wx); if (sp.k != "ground" || G.BiomeAtX(wx).id != "fire") continue;
      var s1 = G.SpanAt(wx - 70); var s2 = G.SpanAt(wx + 70); if (s1.k != "ground" || s2.k != "ground") continue;
      var t = Tex.rocher[Mathf.Abs(i * 7 + 3) % 6]; if (!t) continue;
      float h = 74 + Hash(i, 6) * 30, x = Sx(p, wx); if (x < -120 || x > W + 120) continue;
      Gfx.Tint = new Color(.96f, .92f, .9f); Tex.Base(t, x, gy + 26 + h, h, (i & 1) == 1); Gfx.Tint = Color.white;
    }
  }
  static void DrawTransGround(Player p, Span s) {
    float x0 = Sx(p, s.x0), x1 = Sx(p, s.x1), gy = Sy(p, 0); var tr = G.C.trans.First(q => q.x0 == s.x0);
    if (tr.from == "fire") {
      Gfx.Poly(new[] { x0, VH, x0, gy, x0 + 180, gy, x0 + 150, VH }, X("#3b1410")); Gfx.FillRect(x0, gy, 180, 6, X("#efe3c8")); DrawLava(p, x0 + 150, x0 + 700, gy + 20);
    } else if (tr.from == "water") {
      float e = x0 + 760;
      for (int l = 0; l < 3; l++) {
        Gfx.Begin(); Gfx.MoveTo(x0, VH);
        for (float x = x0; x <= e; x += 16) { float wx = (x - x0) / (e - x0); Gfx.LineTo(x, gy + 20 - l * 10 - Mathf.Sin(wx * Mathf.PI * .95f) * (230 - l * 20) + Mathf.Sin(x * .04f + T * 3) * 5); }
        Gfx.LineTo(e, VH); Gfx.Fill(WATER[l]);
      }
      Gfx.Begin(); for (float x = x0; x <= e; x += 16) { float wx = (x - x0) / (e - x0); Gfx.LineTo(x, gy - 20 - Mathf.Sin(wx * Mathf.PI * .95f) * 210 + Mathf.Sin(x * .04f + T * 3) * 5); } Gfx.Stroke(X("#e8f6fd"), 4);
    } else {
      Gfx.Poly(new[] { x0, VH, x0, gy, x0 + 200, gy, x0 + 160, VH }, X("#7a5b3c")); Gfx.FillRect(x0, gy, 200, 6, X("#d8c39a"));
      // courant ascendant au bout de la falaise : l'avion s'y laisse porter (plus de tornade, ce n'était pas lisible)
      float cx = x0 + 330;
      Gfx.FillRectPaint(cx - 110, -10, 220, gy + 30, 8, 1, (px, py) => Rgba(236, 246, 250, .16f * (1 - Mathf.Abs(px - cx) / 110)));
      for (int k = 0; k < 14; k++) {
        float ph = JMod(T * (.9f + Hash(k, 2) * .5f) + Hash(k, 3), 1), y = gy + 20 - ph * (gy + 80), xx = cx - 80 + Hash(k, 4) * 160 + Mathf.Sin(T * 3 + k) * 8;
        Gfx.Alpha = Mathf.Sin(ph * Mathf.PI) * .75f; Gfx.Line(xx, y + 36, xx + Mathf.Sin(T * 4 + k) * 4, y, Color.white, 2.5f);
      }
      Color[] leaf = { X("#c98a3a"), X("#8e9b95"), X("#6fae5a"), X("#e0b25a") };
      for (int k = 0; k < 7; k++) {
        float ph = JMod(T * .55f + k * .143f, 1), y = gy - ph * (gy + 40), xx = cx + Mathf.Sin(ph * 9 + k * 2) * 60;
        Gfx.Alpha = Mathf.Min(1, Mathf.Sin(ph * Mathf.PI) * 2); Gfx.Save(); Gfx.Translate(xx, y); Gfx.Rotate(T * 5 + k);
        Gfx.FillEllipse(0, 0, 7, 3.5f, leaf[k % 4]); Gfx.Restore();
      }
      Gfx.Alpha = 1;
      for (int k = 0; k < 3; k++) { float yy = gy - 40 - k * 70 - JMod(T * 60, 70); Tx("▲", cx, yy, 22, Rgba(255, 255, 255, .35f)); }
    }
    float a = x1 - 420;
    if (tr.to == "water") {
      DrawWater(p, a, x1, gy); Gfx.FillEllipse(x1 - 70, gy + 8, 70, 12, X("#3e8a5a")); Gfx.Poly(new[] { x1 - 70, gy + 8, x1, gy + 4, x1 - 20, gy + 16 }, X("#2c6a43"));
    } else DrawSlab(p, a + 160, x1 + 4, gy, BIOME[tr.to], s.x0, false);
  }
  static void DrawFlags(Player p) {
    var C = G.C;
    for (int i = 0; i < C.mgs.Count - 1; i++) {
      var m = C.mgs[i]; float x = Sx(p, m.x1), y = Sy(p, 0); if (x < -20 || x > W + 20) continue; bool done = p.mg > i;
      Gfx.FillRect(x, y - 70, 3, 70, X("#24160f")); Gfx.Poly(new[] { x + 3, y - 70, x + 34, y - 60, x + 3, y - 48 }, done ? X("#efe3c8") : X("#e5641e"));
    }
    float fx = Sx(p, C.finish), fy = Sy(p, 0);
    if (fx > -60 && fx < W + 60) {
      Gfx.FillRect(fx - 4, fy - 150, 6, 150, X("#24160f")); Gfx.FillRect(fx + 90, fy - 150, 6, 150, X("#24160f"));
      for (int r = 0; r < 3; r++) for (int c = 0; c < 10; c++) Gfx.FillRect(fx + c * 9.4f, fy - 150 + r * 10 + Mathf.Sin(T * 4 + c * .6f) * 3, 9.4f, 10, ((r + c) & 1) == 1 ? X("#24160f") : X("#efe3c8"));
      Gfx.Text("ARRIVÉE", fx + 18, fy - 158, 13, X("#efe3c8"));
    }
  }

  // ---------- obstacles (images de l'équipe créa) ----------
  static bool ObFit(string n, float x, float yb, float w, float rot = 0, float clip0 = float.MinValue, float clip1 = float.MaxValue) {
    Texture2D t; float[] o; if (!Tex.ob.TryGetValue(n, out t) || !t || !AssetData.Obstacles.TryGetValue(n, out o)) return false;
    float bw = Mathf.Max(1, o[4] - o[2]), s = w / bw;
    float dx = -(o[2] + bw / 2) * s, dy = -((o[3] + o[5]) / 2) * s, dw = o[0] * s, dh = o[1] * s;
    float cxp = x + w / 2, cyp = yb - (o[5] - o[3]) * s / 2;
    if (rot == 0 && (clip0 > float.MinValue || clip1 < float.MaxValue)) {
      // découpe horizontale (tuiles de la crête)
      float ax = cxp + dx, bx = ax + dw, sx0 = 0, sw = t.width;
      if (ax < clip0) { float k = (clip0 - ax) / dw; sx0 += t.width * k; sw -= t.width * k; ax = clip0; }
      if (bx > clip1) { float k = (bx - clip1) / (bx - ax); sw -= sw * k; bx = clip1; }
      if (bx <= ax || sw <= 0) return true;
      Gfx.Image(t, sx0, 0, sw, t.height, ax, cyp + dy, bx - ax, dh); return true;
    }
    Gfx.Save(); Gfx.Translate(cxp, cyp); if (rot != 0) Gfx.Rotate(rot); Gfx.Image(t, dx, dy, dw, dh); Gfx.Restore(); return true;
  }
  static bool ObCenter(string n, float cx, float cy, float h, float rot = 0, float alpha = 1) {
    Texture2D t; float[] o; if (!Tex.ob.TryGetValue(n, out t) || !t || !AssetData.Obstacles.TryGetValue(n, out o)) return false;
    float bh = Mathf.Max(1, o[5] - o[3]), s = h / bh;
    Gfx.Save(); Gfx.Alpha *= alpha; Gfx.Translate(cx, cy); if (rot != 0) Gfx.Rotate(rot);
    Gfx.Image(t, -((o[2] + o[4]) / 2) * s, -((o[3] + o[5]) / 2) * s, o[0] * s, o[1] * s); Gfx.Restore(); return true;
  }

  // ---------- épreuves : dessin ----------
  static void DrawMGs(Player p, bool front) {
    float b0 = p.camX - PX - 400, b1 = p.camX + W - PX + 400;
    foreach (var m in G.C.mgs) {
      if (m.x1 < b0 || m.x0 > b1) continue;
      // pendant la transition, l'épreuve suivante n'a pas encore d'état
      MS st = p.state != "trans" && G.CurMG(p) == m ? p.ms : null;
      if (!front) MgBack(p, m, st); else MgFront(p, m, st);
    }
  }
  static void MgBack(Player p, MG m, MS st) {
    var d = m.data; float gy = Sy(p, 0);
    switch (m.id) {
      case "intro": {
        // tutoriel : barrière de papier tant que les 4 formes n'ont pas été essayées
        float bx = Sx(p, m.x1 - 330); if (G.introDone || bx < -80 || bx > W + 80) break;
        Gfx.FillRect(bx - 50, gy - 130, 8, 130, X("#24160f")); Gfx.FillRect(bx + 42, gy - 130, 8, 130, X("#24160f"));
        for (int k = 0; k < 3; k++) { float yy = gy - 112 + k * 38; Gfx.Poly(new[] { bx - 46, yy, bx + 46, yy + 6, bx + 46, yy + 22, bx - 46, yy + 16 }, (k & 1) == 0 ? X("#e5641e") : X("#efe3c8")); }
        Padlock(bx, gy - 150 + Mathf.Sin(T * 3) * 3, X("#ffde59"));
        break;
      }
      case "gouffre": {
        float top = Sy(p, 330), front = st != null ? st.front : d.cliff, TW = 32;
        for (int i = 0; i < 10; i++) {
          float wx = d.c0 + i * TW, x = Sx(p, wx); if (x < -40 || x > W + 40) continue; float dy = 0, rot = 0;
          if (wx + TW > front) { if (st == null) continue; float ft; if (!st.fallT.TryGetValue(i, out ft)) { ft = T; st.fallT[i] = ft; } float tt = T - ft; dy = tt * tt * 700; rot = tt * (i % 2 == 1 ? 2 : -2); if (dy > 130) continue; }
          else if (st != null && st.trig && wx + TW > front - 70) dy = (Rnd() - .5f) * 3;
          float th = dy > 0 ? 62 : VH - gy + 12; Gfx.Save(); Gfx.Translate(x + TW / 2, gy + dy); Gfx.Rotate(rot);
          Gfx.FillRect(-TW / 2 - .5f, 0, TW + 1, th, X("#3b1410")); Gfx.FillRect(-TW / 2 - .5f, -2, TW + 1, 7, X("#efe3c8"));
          if (st != null && st.trig) Gfx.FillRect(TW / 2 - 1, 4, 1.5f, th, X("#1a0806")); Gfx.Restore();
        }
        foreach (var c in d.cols) {
          float x = Sx(p, G.ColX(c)); if (x < -100 || x > W + 100) continue;
          Gfx.Image(Art.heatCol, 0, 0, 64, 128, Mathf.Round(x - c.w * .7f), top, Mathf.Round(c.w * 1.4f), gy + 20 - top);
          for (int k = 0; k < 5; k++) { float ph = JMod(T * 110 + k * 70, gy + 40 - top), r = 14 + ph * .07f; Gfx.FillCircle(x + Mathf.Sin(T * 2 + k + c.ph) * 16, gy + 20 - ph, r, (k & 1) == 1 ? Rgba(210, 200, 190, .32f) : Rgba(170, 160, 150, .28f)); }
          for (int k = 0; k < 4; k++) {
            float yy = gy - JMod(T * 150 + k * 67, gy - top), xx = x - c.w * .3f + Hash(k, c.ph) * c.w * .6f + Mathf.Sin(T * 3 + k) * 6;
            Gfx.Alpha = .75f * (1 - (gy - yy) / (gy - top)); Gfx.FillCircle(xx, yy, 2.5f, X("#ffd27a"));
          }
          Gfx.Alpha = 1;
        }
        foreach (var o in d.obs) {
          float x = Sx(p, o.x); if (x < -80 || x > W + 80) continue;
          if (o.k == "jet") {
            var s = G.Jet(o);
            if (s.s == "warn") {
              for (int k = 0; k < 4; k++) Gfx.FillCircle(x - 15 + k * 10, gy + 20 - JMod(T * 40 + k * 5, 8), 4, X("#ffc04a"));
              Gfx.Alpha = .18f + .1f * Mathf.Sin(T * 12); Flame(x, gy + 22, o.w * 1.6f, o.h + 24, o.ph); Gfx.Alpha = 1;
            } else if (s.s == "on") {
              float hh = o.h * Mathf.Min(1, s.k * 5) * (s.k > .85f ? (1 - s.k) / .15f : 1);
              if (hh > 2) { Flame(x, gy + 22, o.w * 1.6f, hh + 24, o.ph); Flame(x - o.w * .35f, gy + 22, o.w * .9f, (hh + 24) * .55f, o.ph + 3); Flame(x + o.w * .35f, gy + 22, o.w * .9f, (hh + 24) * .6f, o.ph + 5); }
            }
          } else DrawCascade(x, gy - o.yb, top, o.w, o.x * .013f, o.x);
        }
        break;
      }
      case "riviere": {
        for (int i = 0; i < d.stones.Count; i++) {
          var s = d.stones[i]; float x = Sx(p, s.x); if (x < -90 || x > W + 90) continue;
          float k = G.StoneDepth(s, G.t), wn = G.StoneWarn(s, G.t), sh = wn > 0 ? Mathf.Sin(T * 55 + i) * 2.2f * wn : 0;
          float y = gy + 4 + s.dy + k * 26;
          // halo de chaleur autour de la pierre (plus fort quand elle va s'enfoncer)
          Gfx.FillEllipse(x, gy + 10 + s.dy, 46 + wn * 8, 11, Rgba(255, 150, 40, .18f + wn * .3f + k * .25f));
          var rt = Tex.rocher[RIV_ROCK[i % RIV_ROCK.Length]];
          if (rt) {
            // rocher de la créa qui s'enfonce dans la lave (on ne dessine que la partie émergée)
            float dw = 104, dh = dw * rt.height / rt.width, surf = gy + 44, top0 = gy - 6 + s.dy * .5f, top = Mathf.Lerp(top0, surf, k), vis = surf - top;
            if (vis > 1) {
              float frac = Mathf.Min(1, vis / dh); Gfx.Tint = Color.Lerp(Color.white, new Color(1, .72f, .55f), Mathf.Max(wn, k));
              Gfx.Image(rt, 0, 0, rt.width, rt.height * frac, x - dw / 2 + sh, top, dw, dh * frac, (i & 1) == 1); Gfx.Tint = Color.white;
              Gfx.FillEllipse(x + sh, surf, dw * .42f, 5, Rgba(255, 170, 70, .85f));
            }
          } else if (k < .98f) {
            Gfx.Save(); Gfx.Alpha = 1 - k * .5f;
            Gfx.FillEllipse(x + sh, y + 12, 38, 8, Rgba(0, 0, 0, .35f));
            Color body = Color.Lerp(X("#4a3026"), X("#8a2a12"), Mathf.Max(wn, k)), top = Color.Lerp(X("#6b4a3a"), X("#ff7a2a"), Mathf.Max(wn * .8f, k));
            Gfx.Poly(new[] { x - 36 + sh, y + 8, x - 24 + sh, y - 9, x + 8 + sh, y - 13, x + 34 + sh, y - 2, x + 32 + sh, y + 10 }, body);
            Gfx.Poly(new[] { x - 24 + sh, y - 9, x + 8 + sh, y - 13, x + 2 + sh, y + 2, x - 18 + sh, y + 4 }, top);
            if (wn > 0) for (int q = 0; q < 3; q++) Gfx.Line(x - 18 + q * 16 + sh, y - 6, x - 12 + q * 16 + sh, y + 6, Rgba(255, 200, 80, wn), 2); // fissures incandescentes
            Gfx.Restore(); Gfx.Alpha = 1;
          }
          // bulles de lave quand la pierre est dessous / s'enfonce
          if (k > 0 || wn > .3f) for (int q = 0; q < 4; q++) {
            float ph = (T * 1.6f + q * .27f + i * .13f) % 1, bx = x - 26 + q * 17 + Mathf.Sin(T * 3 + q) * 3;
            Gfx.Alpha = 1 - ph; Gfx.FillCircle(bx, gy + 10 - ph * 14, 2.5f + (1 - ph) * 3 * Mathf.Max(k, wn), X("#ffb04a")); Gfx.Alpha = 1;
          }
          if (k >= .98f) Gfx.StrokeEllipse(x, gy + 10 + s.dy, 30 + Mathf.Sin(T * 4 + i) * 3, 6, Rgba(255, 190, 70, .55f), 2);
        }
        break;
      }
      case "pluie": DrawZones(p, m, st, false); break;
      case "tourbillon": {
        foreach (var wx in d.pools) {
          float x = Sx(p, wx); if (x < -300 || x > W + 300) continue;
          for (int r = 0; r < 6; r++) {
            Gfx.Begin(); float rad = 30 + r * 34;
            for (float a = 0; a < Mathf.PI * 1.6f; a += .15f) { float ang = a - T * (3 - r * .3f) + r; Gfx.LineTo(x + Mathf.Cos(ang) * rad * (1 + a * .08f), gy + 16 + Mathf.Sin(ang) * rad * .22f); }
            Gfx.Stroke(r % 2 == 1 ? Rgba(232, 246, 253, .75f) : Rgba(14, 65, 126, .6f), 4 - r * .4f);
          }
          Gfx.FillEllipse(x, gy + 16, 26, 7, Rgba(8, 30, 60, .7f));
        }
        break;
      }
      case "nenuphars": DrawPads(p, m, st, false); break;
      case "couloir": {
        float c0 = Sx(p, d.c0), c1 = Sx(p, d.c1);
        if (c1 > 0 && c0 < W) for (int k = 0; k < 14; k++) {
          float y = 30 + k * 16, xx = JMod(JMod(Hash(k, 3) * W * 2 - T * 700, W + 300) + W + 300, W + 300) - 150;
          Gfx.Line(Mathf.Max(c0, xx), gy - y, Mathf.Min(c1, xx + 120), gy - y - 2, Rgba(236, 230, 214, .35f), 2);
        }
        foreach (var r in d.rings) {
          float x = Sx(p, r.x); if (x < -80 || x > W + 80) continue; bool got = st != null && st.got.Contains(r.x);
          if (!ObCenter("anneau-air-arriere_" + Frame4(), x, gy - r.y, 88, 0, got ? .35f : 1)) Gfx.StrokeEllipse(x, gy - r.y, 22, 42, X("#4dbae7"), 6);
        }
        if (st != null) foreach (var pr in st.proj) {
          float x = Sx(p, pr.x), h = pr.k == "branche" ? 46 : pr.k.StartsWith("caillou") ? 34 : 30;
          if (!ObCenter(pr.k, x, gy - pr.y, h, pr.r)) Gfx.FillCircle(x, gy - pr.y, 14, X("#7a5b3c"));
        }
        break;
      }
      case "debris": {
        foreach (var o in d.low) { float x = Sx(p, o.x); if (x < -120 || x > W + 40) continue; var sz = OBS_SIZE[o.k]; if (!ObFit(o.k, x, gy + 3, sz.x)) Gfx.FillRect(x, gy - sz.y, sz.x, sz.y, X("#4a3026")); }
        if (st != null) foreach (var f in st.fly) {
          float x = Sx(p, f.x); var sz = OBS_SIZE[f.k]; Gfx.FillEllipse(x + sz.x / 2, gy + 3, sz.x / 2, 5, Rgba(0, 0, 0, .2f));
          if (!ObFit(f.k, x, gy - HIGH_Y, sz.x, Mathf.Sin(T * 20 + f.x) * .05f)) Gfx.FillRect(x, gy - HIGH_Y - sz.y, sz.x, sz.y, X("#8a6038"));
          for (int k = 0; k < 3; k++) Gfx.Line(x + sz.x + 6, gy - HIGH_Y - sz.y / 2 - 8 + k * 8, x + sz.x + 40 + k * 10, gy - HIGH_Y - sz.y / 2 - 8 + k * 8, Rgba(236, 230, 214, .6f), 2);
        }
        break;
      }
    }
  }
  static readonly int[] RIV_ROCK = { 2, 4, 3, 2, 4 }; // rochers plats (3, 5, 4) pour les pierres de la rivière
  // cascade de lave qui tombe d'un surplomb rocheux
  static readonly List<Vector2> tmpL = new List<Vector2>(), tmpR = new List<Vector2>();
  static void DrawCascade(float x, float yb, float top, float w, float sd, float ox) {
    float t = T;
    System.Action<float, int, List<Vector2>> edge = (dx, side, pts) => {
      pts.Clear(); for (float yy = top + 16; yy <= yb - 6; yy += 18) { float u = (yy - top) / (yb - top + 1); pts.Add(new Vector2(x + side * (w / 2 + dx) * (1 - u * .18f) + Mathf.Sin(yy * .05f - t * 6 + sd + side) * 3.5f, yy)); }
    };
    System.Action<float> shape = dx => {
      edge(dx, -1, tmpL); edge(dx, 1, tmpR); tmpR.Reverse(); float r = w * .46f + dx, by = yb + 4 + Mathf.Sin(t * 5 + sd) * 3;
      Gfx.Begin(); Gfx.MoveTo(x - w / 2 - dx, top + 14); foreach (var q in tmpL) Gfx.LineTo(q.x, q.y);
      Gfx.BezierTo(x - r, by - r * .2f, x - r * .7f, by + r * .9f, x, by + r * .95f);
      var r0 = tmpR.Count > 0 ? tmpR[0] : new Vector2(x + w / 2, yb);
      Gfx.BezierTo(x + r * .7f, by + r * .9f, x + r, by - r * .2f, r0.x, r0.y); foreach (var q in tmpR) Gfx.LineTo(q.x, q.y); Gfx.LineTo(x + w / 2 + dx, top + 14); Gfx.ClosePath();
    };
    Gfx.FillEllipse(x, yb + 16, w * .9f, w * .5f, Rgba(255, 110, 40, .25f));
    shape(5); Gfx.Fill(X("#7a1508"));
    shape(0); Gfx.FillPattern(Art.lavaFall, Mathf.Round(x - w / 2), Mathf.Round(top + (t * 150 + ox) % 128), w, 128, Color.white);
    Gfx.FillEllipse(x - w * .1f, yb + 8 + Mathf.Sin(t * 5 + sd) * 3, w * .2f, w * .24f, X("#ffc75a"));
    for (int q = 0; q < 2; q++) { float ph = (t * 1.4f + q * .5f + sd) % 1; Gfx.Alpha = 1 - ph * .8f; Gfx.FillCircle(x + (q == 1 ? w * .18f : -w * .14f), yb + w * .5f + ph * ph * 90, 4.5f - ph * 2, X("#ff9a2e")); }
    Gfx.Alpha = 1;
    Gfx.FillEllipse(x, top + 20, w * .62f, 7, X("#ff8a2a"));
    Gfx.Poly(new[] { x - w / 2 - 30, top - 4, x + w / 2 + 30, top - 4, x + w / 2 + 22, top + 10, x + w / 2 + 8, top + 22, x + w * .15f, top + 17, x - w * .2f, top + 24, x - w / 2 - 10, top + 19, x - w / 2 - 24, top + 9 }, X("#2a0907"));
    Gfx.Poly(new[] { x - w / 2 - 30, top - 4, x + w / 2 + 30, top - 4, x + w / 2 + 18, top + 5, x - w / 2 - 20, top + 6 }, X("#4a1810"));
  }
  static void MgFront(Player p, MG m, MS st) {
    var d = m.data; float gy = Sy(p, 0);
    switch (m.id) {
      case "pluie": DrawZones(p, m, st, true); break;
      case "nenuphars": DrawPads(p, m, st, true); break;
      case "riviere": {
        // repère sur la prochaine pierre : vert = saute maintenant, orange = attends
        if (st == null || p.state != "run" || p.form != "grenouille" || st.hop != null || st.on == -2) return;
        bool ready = st.on >= 0 || p.x >= d.bankEnd - 170; if (!ready) return;
        int n = st.on + 1; float wx = n < d.stones.Count ? d.stones[n].x : d.far + 50, lx = Sx(p, wx), ly = gy - 14 + (n < d.stones.Count ? d.stones[n].dy : 0);
        bool ok = G.RivSafe(d, n, p.x, G.t); Color col = ok ? X("#9dff8a") : X("#ffae3a"); float b = Mathf.Abs(Mathf.Sin(T * (ok ? 9 : 5)));
        Gfx.StrokeEllipse(lx, ly + 14, 40 + b * 4, 11, Rgba(20, 11, 9, .7f), 7); Gfx.StrokeEllipse(lx, ly + 14, 40 + b * 4, 11, col, 3.5f);
        float ay = ly - 58 - b * 8; Gfx.Poly(new[] { lx - 15, ay - 4, lx + 15, ay - 4, lx, ay + 16 }, X("#140b09")); Gfx.Poly(new[] { lx - 10, ay - 1, lx + 10, ay - 1, lx, ay + 11 }, col);
        if (ok && p.bot == null) { Gfx.Alpha = .7f + .3f * b; TxO("ACTION !", lx, ay - 12, 18, col, Gfx.Center, X("#140b09"), 5); Gfx.Alpha = 1; }
        break;
      }
      case "paquets": {
        if (st == null || p.form != "bateau") return;
        if (st.warn) DrawPour(Sx(p, p.x), Sy(p, p.y), gy, Clamp(st.warnT / .6f, 0, 1), 0);
        else if (st.splashT > 0) DrawPour(Sx(p, p.x), Sy(p, p.y), gy, 1, 1 - st.splashT / .5f);
        break;
      }
      case "couloir": foreach (var r in d.rings) { float x = Sx(p, r.x); if (x < -80 || x > W + 80) continue; ObCenter("anneau-air-avant_" + Frame4(), x, gy - r.y, 88, 0, st != null && st.got.Contains(r.x) ? .35f : 1); } break;
      case "crete": {
        if (st == null || !st.g) return; float t = st.gT, a = t < .7f ? t / .7f * .5f : t > 1.5f ? (1.75f - t) / .25f : 1; string n = "rafales_" + Frame4(12);
        Texture2D tx; float[] o; if (Tex.ob.TryGetValue(n, out tx) && AssetData.Obstacles.TryGetValue(n, out o)) {
          Gfx.Save(); Gfx.Alpha = a; float s = W * 1.1f / o[0], off = t < .7f ? (1 - t / .7f) * 300 : -((t - .7f) * 900 % 300);
          Gfx.Image(tx, off - 60, 20, o[0] * s, o[1] * s * .9f); Gfx.Restore();
        }
        break;
      }
    }
  }
  // paquet de mer : une trombe d'eau (cascade de la créa) tombe du ciel sur le bateau, puis éclabousse
  // k : approche (0 → 1), s : temps écoulé après l'impact (0 → 1)
  static void DrawPour(float bx, float by, float gy, float k, float s) {
    var c = Tex.cascade; if (!c) { DrawBreaker(bx, gy, k); return; }
    float e = k * k, cw = 120, ch = cw * c.height / c.width, land = by - 20;
    // ombre qui grossit sur le bateau
    Gfx.FillEllipse(bx, gy + 6, 30 + 40 * e, 7, Rgba(6, 30, 64, .35f * (1 - s)));
    if (s <= 0) {
      float bot = Mathf.Lerp(-30, land, e), top = bot - ch;
      Gfx.Image(c, bx - cw / 2 + 8, top, cw, ch);
      if (k < .85f) { Gfx.Alpha = 1 - k / .85f; TxO("!", bx, Mathf.Max(30, land - 90), 34, X("#ffde59"), Gfx.Center, X("#140b09"), 6); Gfx.Alpha = 1; }
    } else {
      // la colonne se vide vers le bas et s'efface, l'éclaboussure s'ouvre autour du bateau
      float fr = Mathf.Min(1, s * 1.6f), cut = ch * fr;
      Gfx.Alpha = 1 - s; Gfx.Image(c, 0, c.height * fr, c.width, c.height * (1 - fr), bx - cw / 2 + 8, land - ch + cut, cw, ch - cut); Gfx.Alpha = 1;
      var sp = Tex.splash; if (sp) { float sw = 150 + 160 * BackOut(Mathf.Min(1, s * 2.5f)), shh = sw * sp.height / sp.width; Gfx.Alpha = Mathf.Min(1, (1 - s) * 1.6f); Gfx.Image(sp, bx - sw / 2, land - shh * .75f - s * 20, sw, shh); Gfx.Alpha = 1; }
    }
  }
  // ancienne vague déferlante (secours si l'image manque)
  static Color WaveCol(float u) {
    Color sea = X("#3197d6"), deep = X("#145fa6"), light = X("#9fe2f2");
    return u < .45f ? Color.Lerp(sea, deep, u / .45f) : Color.Lerp(deep, light, (u - .45f) / .55f);
  }
  static Vector2 Bz(Vector2 a, Vector2 b, Vector2 c, float u) { float v = 1 - u; return v * v * a + 2 * v * u * b + u * u * c; }
  static void DrawBreaker(float cx, float gy, float k) {
    float e = k * k * (3 - 2 * k), sea = gy + 6, H = 40 + 125 * e, crestX = cx + 250 - 215 * e, lip = 18 + 78 * e;
    float backX = crestX + 260, frontBase = crestX - 30 - 40 * e;
    // ombre portée sur l'eau devant la vague
    Gfx.FillEllipse((cx + crestX) / 2, sea + 4, 40 + 90 * e, 8, Rgba(6, 30, 64, .32f * e));
    Gfx.Begin();
    Gfx.MoveTo(backX + 90, sea + 3);
    Gfx.BezierTo(backX - 60, sea - 4, crestX + 110, sea - H * .55f, crestX + 25, sea - H);
    Gfx.BezierTo(crestX - 10, sea - H - 16, crestX - lip * .8f, sea - H - 8, crestX - lip, sea - H * .62f);
    Gfx.QuadTo(crestX - lip * .55f, sea - H * .56f, crestX - lip * .35f, sea - H * .7f);
    Gfx.BezierTo(crestX - 4, sea - H * .6f, crestX - 6, sea - H * .18f, frontBase, sea);
    Gfx.LineTo(frontBase - 20, sea + 3); Gfx.ClosePath();
    float ty0 = Gfx.Tf(0, sea).y, ty1 = Gfx.Tf(0, sea - H).y;
    Gfx.FillPaint(Color.white, (px, py) => { var c = WaveCol(Clamp((py - ty0) / (ty1 - ty0), 0, 1)); c.a = .97f; return c; });
    // eau fine et lumineuse sous la crête (la lumière passe à travers)
    Gfx.Begin(); Gfx.MoveTo(crestX + 70, sea - H * .8f); Gfx.QuadTo(crestX + 10, sea - H - 10, crestX - lip, sea - H * .62f);
    Gfx.QuadTo(crestX - lip * .3f, sea - H * .8f, crestX + 70, sea - H * .8f); Gfx.ClosePath(); Gfx.Fill(Rgba(170, 236, 248, .45f));
    // creux du rouleau
    Gfx.FillEllipse(crestX - lip * .35f, sea - H * .36f, lip * .42f + 8, H * .2f, Rgba(4, 28, 58, .3f * e));
    // stries d'écume sur le dos de la vague
    for (int q = 0; q < 4; q++) {
      float u = .25f + q * .17f, x0 = Mathf.Lerp(crestX + 30, backX, u), y0 = sea - H * (1 - u) * .9f - 4;
      Gfx.Line(x0, y0 + Mathf.Sin(T * 3 + q) * 2, x0 + 40 - q * 6, y0 + 10, Rgba(232, 246, 253, .35f), 2.5f);
    }
    // écume sur la crête et la lèvre
    Vector2 a = new Vector2(crestX + 90, sea - H * .82f), b = new Vector2(crestX - 5, sea - H - 18), c2 = new Vector2(crestX - lip, sea - H * .62f);
    for (int q = 0; q <= 12; q++) {
      float u = q / 12f; var pt = Bz(a, b, c2, u); float r = (4 + 5 * Mathf.Sin(u * Mathf.PI)) * (.6f + .4f * e) + Mathf.Sin(T * 9 + q * 1.7f) * 1.2f;
      Gfx.FillCircle(pt.x + Mathf.Sin(T * 6 + q) * 1.5f, pt.y, r, Rgba(240, 250, 255, .92f));
    }
    // embruns qui s'échappent de la lèvre
    for (int q = 0; q < 9; q++) {
      float ph = (T * 1.7f + q * .11f) % 1, sx = c2.x - ph * (30 + q * 4) + 8, sy = c2.y - 8 * Mathf.Sin(ph * 3) + ph * ph * 70;
      Gfx.Alpha = (1 - ph) * (.4f + .6f * e); Gfx.FillCircle(sx, sy, 2.8f * (1 - ph) + 1, Rgba(232, 246, 253, 1)); Gfx.Alpha = 1;
    }
    // bourrelet d'écume au pied de la vague
    Gfx.FillEllipse(frontBase + 30, sea + 2, 34 + 40 * e, 5 + 2 * e, Rgba(232, 246, 253, .75f));
    if (k < .8f) { Gfx.Alpha = 1 - k / .8f; Tx("!", crestX + 10, sea - H - 30, 26, X("#ffde59")); Gfx.Alpha = 1; }
  }
  static void DrawZones(Player p, MG m, MS st, bool front) {
    if (st == null) return; float gy = Sy(p, 0);
    foreach (var b in st.balls) foreach (var l in b.ls) {
      if (front != (l > p.lane + .01f)) continue; float x = Sx(p, b.x), yy = gy + LaneY(l), w = b.w * (1 + (l - 1) * .08f), k = b.t / b.T;
      Gfx.Alpha = .4f + .5f * k; Gfx.Begin(); Gfx.Ellipse(x, yy + 4, w / 2, 9, 0, 0, Mathf.PI * 2); Gfx.ClosePath(); Gfx.Stroke(X("#ff5028"), 3, 8, 6); Gfx.Alpha = 1;
      Gfx.FillEllipse(x, yy + 4, w / 2 * k, 9 * k, Rgba(40, 10, 6, .35f)); Tx("!", x, yy - 8, 26, X("#ffde59"));
    }
    foreach (var b in st.balls) {
      float k = b.t / b.T; int l = b.ls[0]; if (front != (l > p.lane + .01f)) continue; float x = Sx(p, b.x) + 90 * (1 - k), yy = Lerp(-60, gy + LaneY(l), k * k);
      float ang = Mathf.Atan2(-Mathf.Max(70, 2 * k * (gy + LaneY(l) + 60)), 90);
      if (Tex.boule) Tex.Boule(x, yy, ang, 100); // boule de feu de la créa
      else { Gfx.Save(); Gfx.Translate(Mathf.Round(x), Mathf.Round(yy)); Gfx.Rotate(ang); Gfx.Image(Art.fireball, -32, -32, 170, 64); Gfx.Restore(); }
    }
    foreach (var z in st.zones) foreach (var l in z.ls) {
      if (front != (l > p.lane + .01f)) continue; float x = Sx(p, z.x); if (x < -200 || x > W + 200) continue;
      float yy = gy + LaneY(l), w = z.w * (1 + (l - 1) * .08f), fade = Mathf.Min(1, z.life / .4f);
      Gfx.Alpha = fade; Gfx.FillEllipse(x, yy + 4, w / 2, 10, Rgba(40, 10, 6, .55f));
      if (Tex.lave) { float lw = w * 1.15f, lh = lw * Tex.lave.height / Tex.lave.width * .42f; Gfx.Image(Tex.lave, x - lw / 2, yy + 6 - lh * .62f, lw, lh, ((int)z.x & 1) == 1); }
      for (int q = 0; q < 3; q++) { float fx = x - w / 2 + 22 + q * (w - 44) / 2; Flame(fx, yy + 6, 30, 30 + (q & 1) * 10, q * 2.3f + z.x * .01f); }
      float age = T - z.born; if (age < .25f) { Gfx.Alpha = 1 - age * 4; Gfx.FillCircle(x, yy, 40 + age * 200, X("#ffdc78")); }
      Gfx.Alpha = 1;
    }
  }
  static void DrawPads(Player p, MG m, MS st, bool front) {
    var d = m.data; float gy = Sy(p, 0);
    for (int ci = 0; ci < d.pads.Count; ci++) {
      var c = d.pads[ci]; float x = Sx(p, c.x); if (x < -80 || x > W + 80) continue;
      for (int l = 0; l < 3; l++) {
        string pad = c.pads[l]; if (pad == null || front != (l > p.lane + .01f)) continue; bool dry = pad == "sec";
        float yy = gy + LaneY(l) + 6, bob = Mathf.Sin(T * 2 + ci + l) * 2, sc = 1 + (l - 1) * .08f;
        Gfx.Begin(); Gfx.Ellipse(x, yy + bob, 42 * sc, 12 * sc, 0, .35f, Mathf.PI * 2); Gfx.LineTo(x, yy + bob); Gfx.Fill(dry ? X("#5cc46f") : X("#2d4f45"));
        Gfx.Begin(); Gfx.Ellipse(x, yy + bob + 2, 35 * sc, 7 * sc, 0, .4f, Mathf.PI * 2 - .2f); Gfx.LineTo(x, yy + bob + 2); Gfx.Fill(dry ? X("#3f9a55") : X("#21382f"));
        if (dry) Gfx.FillCircle(x + 14 * sc, yy + bob - 3, 4, X("#f6b8c8"));
        else for (int q = 0; q < 3; q++) Gfx.FillCircle(x - 16 + q * 16, yy + bob - 4 - JMod(T * 20 + q * 7, 10), 2.5f, Rgba(168, 227, 238, .85f));
        if (st != null && st.hop == null && st.on == ci - 1 && Mathf.RoundToInt(p.laneT) == l) Gfx.StrokeEllipse(x, yy + bob, 48 * sc, 16 * sc, dry ? X("#ffde59") : X("#ff7a6a"), 3);
      }
    }
  }

  // ---------- menaces ----------
  static readonly Color[] TH_FIRE = { Gfx.Hex("#5c1410"), Gfx.Hex("#b8321a"), Gfx.Hex("#e5641e"), Gfx.Hex("#ffc04a") };
  static readonly Color[] TH_WATER = { Gfx.Hex("#0e417e"), Gfx.Hex("#0b59a6"), Gfx.Hex("#1975c0"), Gfx.Hex("#4dbae7") };
  static void DrawThreat(Player p) {
    if (p.state == "trans") return; string bm = G.CurMG(p).biome; float tx = Sx(p, p.tx); if (tx < -260) return; float gy = Sy(p, 0), t = T;
    if (bm == "fire" && Tex.coulee) {
      // coulée de lave de la créa (lave.svg) : le front avance en ondulant, une 2e coulée plus sombre suit, le corps de lave remplit derrière
      var cl = Tex.coulee; float th = 300, tw = th * cl.width / cl.height, sw = 1 + .03f * Mathf.Sin(t * 2.6f), bob = Mathf.Sin(t * 1.9f) * 5;
      float right = tx + 40 + Mathf.Sin(t * 2.2f) * 6, bot = gy + 26;
      for (int l = 0; l < 3; l++) {
        Gfx.Begin(); Gfx.MoveTo(-10, VH); float ex = right - tw * .78f - l * 30, y0 = gy - 120 + l * 34; Gfx.LineTo(-10, y0);
        for (float y = y0; y <= VH; y += 14) Gfx.LineTo(ex + Mathf.Sin(y * .05f + t * (4 + l)) * 12 + Mathf.Sin(y * .13f - t * 3) * 7, y);
        Gfx.LineTo(-10, VH); Gfx.Fill(TH_FIRE[l]);
      }
      float bh = th * .92f * (2 - sw); Gfx.Tint = new Color(.78f, .7f, .68f); Gfx.Image(cl, right - tw * 1.55f, bot - bh - bob * .6f, tw * .95f, bh); Gfx.Tint = Color.white;
      Gfx.Image(cl, right - tw, bot - th * sw + bob, tw, th * sw);
      if (Rnd() < .4f) p.parts.Add(new Part { x = p.tx - Rnd() * 60, y = Rnd() * 120, vx = -30 + Rnd() * 60, vy = 120 + Rnd() * 120, l = .8f, c = X("#ffb04a"), sz = 3 });
    } else if (bm == "fire") {
      for (int l = 0; l < 4; l++) {
        Gfx.Begin(); Gfx.MoveTo(-10, VH); float ex = tx - l * 26; Gfx.LineTo(-10, gy - 150 + l * 30);
        for (float y = gy - 150 + l * 30; y <= VH; y += 14) Gfx.LineTo(ex + Mathf.Sin(y * .05f + t * (5 + l)) * 14 + Mathf.Sin(y * .13f - t * 3) * 8 + (y > gy ? 18 : 0), y);
        Gfx.LineTo(-10, VH); Gfx.Fill(TH_FIRE[l]);
      }
      if (Rnd() < .4f) p.parts.Add(new Part { x = p.tx - Rnd() * 40, y = Rnd() * 120, vx = -30 + Rnd() * 60, vy = 120 + Rnd() * 120, l = .8f, c = X("#ffb04a"), sz = 3 });
    } else if (bm == "water" && Tex.tsunami) {
      // raz-de-marée de la créa : la vague avance, se balance, et se répète vers la gauche
      var ts = Tex.tsunami; float th = VH + 30, tw = th * ts.width / ts.height, bob = Mathf.Sin(t * 2.2f) * 7, sw = 1 + .025f * Mathf.Sin(t * 3.1f);
      float right = tx + 50, top = VH - th * sw + 16 + bob;
      Gfx.FillRect(-10, top + 40, Mathf.Max(0, right - tw + 30), VH, X("#164f93"));
      for (int k = 0; k < 3; k++) { float x1 = right - k * (tw - 60); if (x1 < -10) break; Gfx.Image(ts, x1 - tw * sw, top + k * 14, tw * sw, th * sw, false); }
      for (int k = 0; k < 7; k++) { float ph = (t * .9f + k * .14f) % 1; Gfx.Alpha = 1 - ph; Gfx.FillCircle(right - 40 + ph * 50 + Mathf.Sin(k * 3.1f) * 20, top + 70 + k * 11 - ph * 30, 3 + 3 * (1 - ph), X("#e8f6fd")); }
      Gfx.Alpha = 1;
    } else if (bm == "water") {
      for (int l = 0; l < 4; l++) {
        Gfx.Begin(); float ex = tx - l * 22; Gfx.MoveTo(-10, VH); Gfx.LineTo(-10, -10); Gfx.LineTo(ex - 140, -10 + l * 12);
        Gfx.QuadTo(ex + 70 + Mathf.Sin(t * 3) * 10, 40 + l * 20, ex + 20, 130 + l * 16); Gfx.QuadTo(ex - 20, 90 + l * 10, ex - 40 + l * 4, 150 + l * 20); Gfx.QuadTo(ex + 10 + Mathf.Sin(t * 5 + l) * 8, gy - 40, ex + 10, VH); Gfx.Fill(TH_WATER[l]);
      }
      for (int k = 0; k < 8; k++) Gfx.FillCircle(tx - 60 + k * 12 + Mathf.Sin(t * 5 + k) * 4, 40 + k * 12 + Mathf.Cos(t * 4 + k) * 6, 5, X("#e8eef7"));
    } else ObCenter("tornade-de-fond_" + Frame4(10), tx - 110, gy - 120, 430, Mathf.Sin(t * 3) * .04f);
    Gfx.Alpha = 1;
  }
  static void DrawThreatPointer(Player p) {
    if (p.state != "run" || G.CurMG(p).id == "intro") return; float d = p.x - p.tx, tx = Sx(p, p.tx); if (tx > 0) return; var bm = BIOME[G.CurMG(p).biome];
    Gfx.Alpha = .9f; Gfx.Poly(new[] { 8, VH / 2, 26, VH / 2 - 14, 26, VH / 2 + 14 }, bm.accent == X("#46524f") ? X("#323b39") : bm.accent); Gfx.Alpha = 1;
    Gfx.Text(bm.threat + " " + Mathf.Round(d / 10) + " m", 32, VH / 2 + 4, 12, Color.white);
  }

  // ---------- aides à l'écran ----------
  static void Tx(string t, float x, float y, float size, Color fill, int align = Gfx.Center) { Gfx.Text(t, x, y, size, fill, align); }
  static void TxO(string t, float x, float y, float size, Color fill, int align, Color stroke, float lw) { Gfx.TextOutlined(t, x, y, size, fill, align, stroke, lw); }
  static void MashMeter(Player p, string label, string key, float k) {
    float x = Sx(p, p.x), y = Sy(p, 0) - 122, pul = 1 + .12f * Mathf.Max(0, Mathf.Sin(T * 24));
    Gfx.Save(); Gfx.Translate(x, y); Gfx.Scale(pul, pul); Gfx.FillRect(-80, -16, 160, 36, Rgba(20, 11, 9, .8f)); Tx(label + " " + G.CtrlTxt(p, key), 0, 4, 18, X("#ffde59")); Gfx.Restore();
    Gfx.FillRect(x - 60, y + 24, 120, 8, Rgba(20, 11, 9, .8f)); Gfx.FillRect(x - 60, y + 24, 120 * Clamp(k, 0, 1), 8, k >= 1 ? X("#9dff8a") : X("#ffde59"));
  }
  static void FillMeter(Player p, float f) {
    float x = Sx(p, p.x) + 70, y = Sy(p, 0) - 110; Gfx.FillRect(x, y, 18, 70, Rgba(20, 11, 9, .8f)); Gfx.FillRect(x + 3, y + 3 + 64 * (1 - f), 12, 64 * f, f > .7f ? X("#e03a24") : X("#4dbae7"));
    Gfx.Text("EAU", x - 1, y - 4, 10, X("#efe3c8"));
    if (f > .05f) { bool s = Mathf.Sin(T * 20) > 0; Tx((s ? "◄ " : "   ") + "SECOUE" + (s ? "   " : " ►"), Sx(p, p.x), Sy(p, 0) - 118, 18, X("#ffde59")); }
  }
  static void GustWarn(float t) { if (t > .7f) return; Gfx.Alpha = .6f + .4f * Mathf.Sin(T * 20); Tx("RAFALE ! ◄◄", W / 2 + 200, 200, 30, X("#ffde59")); Gfx.Alpha = 1; }
  // ---------- panneau de la borne ----------
  // 2 rangées de 3 boutons à droite du joystick : colonne de gauche = ACTION, carré de droite = les 4 formes
  // (grenouille, avion en haut ; bateau, renard en bas). Voir Arcade.FORM_BTN.
  public static readonly int[] FORM_COL = { 1, 2, 1, 2 }, FORM_ROW = { 0, 0, 1, 1 };
  // cartes de forme du HUD, placées comme les boutons
  const float CARD_W = 60, CARD_H = 46, CARD_G = 5, ACT_W = 24;
  static Vector2 CardPos(int k) { float gx = W - 10 - CARD_W * 2 - CARD_G, gy = VH - 8 - CARD_H * 2 - CARD_G; return new Vector2(gx + (FORM_COL[k] - 1) * (CARD_W + CARD_G), gy + FORM_ROW[k] * (CARD_H + CARD_G)); }
  // schéma du panneau : (x, y) = bouton ACTION du haut, sp = écart, r = rayon ; lit = forme à mettre en avant (-1 : aucune)
  // litAct : boutons ACTION en avant ; down : boutons enfoncés (index 0-5 = B1..B6) ; joy : dessine le joystick ; spr : icônes de forme
  public static void Panel(float x, float y, float sp, float r, int lit, bool litAct = false, bool joy = false, bool spr = false, string skin = "J1", bool[] down = null) {
    float jw = joy ? sp * 1.15f : 0, px0 = x - r - 7 - jw, pw = sp * 2 + r * 2 + 14 + jw, ph = sp + r * 2 + 14;
    Gfx.FillRect(px0 + 3, y - r - 4, pw, ph, Rgba(0, 0, 0, .35f)); Gfx.FillRect(px0, y - r - 7, pw, ph, X("#24160f"));
    if (joy) { float jx = x - sp * 1.1f, jy = y + sp * .55f; Gfx.FillEllipse(jx, jy + r * .35f, r * .8f, r * .45f, X("#3a2a20")); Gfx.Line(jx, jy + r * .3f, jx, jy - r * .55f, X("#8a7a66"), Mathf.Max(2, r * .18f)); Gfx.FillCircle(jx, jy - r * .7f, r * .5f, X("#c8321f")); }
    for (int c = 0; c < 3; c++) for (int rw = 0; rw < 2; rw++) {
      float bx = x + c * sp, by = y + rw * sp; int k = -1; for (int q = 0; q < 4; q++) if (FORM_COL[q] == c && FORM_ROW[q] == rw) k = q;
      int bi = c == 0 ? (rw == 0 ? 3 : 0) : Arcade.FORM_BTN[k] - 1; bool pr = down != null && down[bi];
      bool hi = (k >= 0 && k == lit) || (c == 0 && litAct);
      if (hi) { float g = Mathf.Abs(Mathf.Sin(T * 7)); Gfx.FillCircle(bx, by, r + 3 + g * 3, Rgba(255, 222, 89, .35f + .3f * g)); }
      Color fill = c == 0 ? X("#c8321f") : hi ? X("#ffde59") : lit >= 0 ? X("#6b5a48") : X("#efe3c8");
      Gfx.FillCircle(bx, by + Mathf.Max(1.5f, r * .12f), r, Rgba(0, 0, 0, .45f)); Gfx.FillCircle(bx, by + (pr ? 2 : 0), r, pr ? Color.Lerp(fill, Color.white, .45f) : fill);
      if (spr && k >= 0) { string f = FORMS[k]; int[] cc; if (Spr(skin, f, "pose", BASE[f], out cc)) Blit(cc, f, bx, by + (pr ? 2 : 0) + (f == "avion" ? r * .12f : r * .62f), r / 56f, 0, 1, 1, lit >= 0 && !hi ? .45f : 1); }
      if (pr) Gfx.StrokeEllipse(bx, by + 2, r + 2, r + 2, Color.white, 2.5f);
    }
  }
  static void FormCallout(Player p) {
    var m = G.CurMG(p); if (p.state != "run" || p.form == m.form || m.id == "intro") return; int k = System.Array.IndexOf(FORMS, m.form); float b = Mathf.Abs(Mathf.Sin(T * 8));
    var c = CardPos(k); float x = c.x + CARD_W / 2, top = CardPos(0).y;
    Gfx.StrokeRect(c.x - 4, c.y - 4 - (6 + b * 6), CARD_W + 8, CARD_H + 8, Rgba(255, 222, 89, .5f + .5f * b), 4);
    TxO("▼ " + FLabel(m.form).ToUpper(), Mathf.Min(x, W - 70), top - 20 - b * 4, 20, X("#ffde59"), Gfx.Center, X("#140b09"), 5);
  }
  public static void Padlock(float x, float y, Color c) {
    Gfx.Begin(); Gfx.Arc(x, y - 4, 7, Mathf.PI, Mathf.PI * 2); Gfx.Stroke(c, 3);
    Gfx.FillRect(x - 10, y - 4, 20, 15, c); Gfx.FillCircle(x, y + 2, 2.5f, X("#140b09")); Gfx.FillRect(x - 1, y + 2, 2, 5, X("#140b09"));
  }
  // bulle au-dessus du personnage : la forme à prendre (et son bouton) tant qu'on n'est pas dans la bonne
  static void FormBubble(Player p) {
    var m = G.CurMG(p); if (p.state != "run" || p.form == m.form || m.id == "intro" || G.phase != "run") return;
    float b = Mathf.Abs(Mathf.Sin(T * 7)), x = Sx(p, p.x), y = Sy(p, p.y) + LaneY(p.lane) - 150 - b * 6;
    Gfx.Poly(new[] { x - 10, y + 54, x + 10, y + 54, x, y + 68 }, X("#ffde59"));
    Gfx.FillRect(x - 40, y - 6, 80, 62, X("#ffde59")); Gfx.FillRect(x - 36, y - 2, 72, 54, X("#efe3c8"));
    int[] c; if (Spr(p.skin, m.form, "pose", BASE[m.form], out c)) Blit(c, m.form, x, y + (m.form == "avion" ? 24 : 42), .5f);
    if (p.bot != null) return; int fk = System.Array.IndexOf(FORMS, m.form);
    // au clavier : la touche ; à la borne : mini-panneau avec le bon bouton allumé
    if (Arcade.Keyboard) { Gfx.FillCircle(x + 38, y - 4, 14, X("#8e1b12")); Gfx.Text(G.FormKey(p, fk), x + 38, y + 2, 16, X("#efe3c8"), Gfx.Center); }
    else Panel(x + 36, y - 12, 13, 5, fk);
  }
  static void FuelBar(Player p, float x, float y) {
    if (p.fuel >= .999f && p.form != "avion") return; if (p.form != "avion" && p.fuel > .98f) return; float w = 46;
    Gfx.FillRect(x - w / 2 - 2, y - 2, w + 4, 9, Rgba(20, 11, 9, .8f)); Gfx.FillRect(x - w / 2, y, w * p.fuel, 5, p.fuel < .25f ? X("#e03a24") : X("#7fe0ff"));
    Gfx.Text("SOUFFLE", x, y - 4, 9, X("#efe3c8"), Gfx.Center);
  }

  // ---------- personnages ----------
  public static readonly Dictionary<string, Vector2> ANCHOR = new Dictionary<string, Vector2> { { "renard", new Vector2(92, 139) }, { "grenouille", new Vector2(110, 140) }, { "bateau", new Vector2(100, 131) }, { "avion", new Vector2(100, 72) } };
  static readonly Vector2 PAG_PIVOT = new Vector2(101, 104); const float SPR_S = .5f;
  public static readonly Dictionary<string, string> BASE = new Dictionary<string, string> { { "renard", "course" }, { "grenouille", "attente" }, { "bateau", "flotte" }, { "avion", "vol-plane" } };
  static bool Spr(string sk, string f, string k, string n, out int[] c) { return AssetData.Sprites.TryGetValue(sk + "/" + f + "/" + k + "/" + n, out c); }
  public static void Blit(int[] c, string form, float x, float y, float s, float rot = 0, float sx = 1, float sy = 1, float alpha = 1, float clipSide = 0) {
    var a = ANCHOR[form]; Gfx.Save(); Gfx.Alpha *= alpha; Gfx.Translate(x, y); if (rot != 0) Gfx.Rotate(rot);
    Gfx.Scale(SPR_S * s * sx / .625f, SPR_S * s * sy / .625f);
    Gfx.Image(Tex.atlas, c[0], c[1], AssetData.CellW, AssetData.CellH, -a.x * .625f, -a.y * .625f, AssetData.CellW, AssetData.CellH, false, clipSide);
    Gfx.Restore();
  }
  static bool DrawBoat(string sk, float x, float y, float rot, float sx, float sy, bool onWater, float t, bool onG) {
    int[] hull, pag, eau; if (!Spr(sk, "bateau", "cal", "1_bateau", out hull) || !Spr(sk, "bateau", "cal", "2_pagaie", out pag) || !Spr(sk, "bateau", "cal", "3_eau", out eau)) return false;
    Gfx.Save(); Gfx.Translate(x, y); if (rot != 0) Gfx.Rotate(rot); Gfx.Scale(sx, sy);
    Blit(hull, "bateau", 0, 0, 1);
    var a = ANCHOR["bateau"]; float px = (PAG_PIVOT.x - a.x) * SPR_S, py = (PAG_PIVOT.y - a.y) * SPR_S;
    float ang = !onG ? .25f : onWater ? Mathf.Sin(t * 7) * .45f : Mathf.Sin(t * 11) * .6f;
    Gfx.Save(); Gfx.Translate(px, py); Gfx.Rotate(ang); Gfx.Translate(-px, -py); Blit(pag, "bateau", 0, 0, 1); Gfx.Restore();
    if (onWater) { Gfx.Save(); Gfx.Translate(Mathf.Sin(t * 2.2f) * 3, Mathf.Sin(t * 3.1f) * 1.5f); Blit(eau, "bateau", 0, 0, 1); Gfx.Restore(); }
    Gfx.Restore(); return true;
  }
  static void DrawForm(Player p, string form, string pose, float x, float y, float rot, float sx, float sy, bool onWater, float alpha = 1) {
    if (form == "bateau" && pose == "flotte" && DrawBoat(p.skin, x, y, rot, sx, sy, onWater, p.animT, p.onG)) return;
    int[] c; if (Spr(p.skin, form, "pose", pose, out c)) Blit(c, form, x, y, 1, rot, sx, sy, alpha);
  }
  static void DrawDeath(Player p, float x, float y) {
    float t = 1.05f - p.deadT, k = Clamp((t - .3f) / .75f, 0, 1); int[] c;
    bool ok = p.dk == "coule" ? Spr(p.skin, "bateau", "pose", "coule", out c) : Spr(p.skin, p.form, "deg", p.dk, out c);
    if (!ok) return;
    float sh = t < .3f ? (Rnd() - .5f) * 7 : 0, pop = t < .1f ? 1 + t * 2.5f : Mathf.Max(1, 1.25f - t * .5f);
    if (p.dk == "dechire") {
      foreach (int side in new[] { -1, 1 }) { Gfx.Save(); Gfx.Translate(x + sh + side * k * 46, y - k * 24 + k * k * 70); Gfx.Rotate(side * k * .9f); Blit(c, p.form, 0, 0, pop, 0, 1, 1, 1 - k * k, side); Gfx.Restore(); }
    } else if (p.dk == "brule") {
      Blit(c, p.form, x + sh, y + k * 10, pop * (1 - .3f * k), 0, 1, 1 - .35f * k, 1 - k);
      if (Rnd() < .5f) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 50, y = p.y + 10 + Rnd() * 30, vx = (Rnd() - .5f) * 40, vy = 60 + Rnd() * 80, l = .6f, c = Rnd() < .5f ? X("#ffb04a") : X("#2b2220"), sz = 3 + Rnd() * 3 });
    } else if (p.dk == "detrempe") {
      Blit(c, p.form, x + sh, y + k * 26, pop, 0, 1 + .18f * k, 1 - .45f * k, 1 - k * .9f);
      if (Rnd() < .4f) p.parts.Add(new Part { x = p.x + (Rnd() - .5f) * 40, y = p.y + 4, vy = -40, l = .4f, c = X("#4dbae7"), sz = 3 });
    } else Blit(c, "bateau", x + sh, y + k * 42, 1, k * .35f, 1, 1, 1 - k);
  }
  static void DrawPlayer(Player p) {
    float x = Sx(p, p.x), y = Sy(p, p.y) + LaneY(p.lane), ls = 1 + (p.lane - 1) * .06f; if (p.state == "out") return;
    if (p.state == "dead") { DrawDeath(p, x, y); return; }
    if (p.inv > 0 && Mathf.FloorToInt(T * 14) % 2 == 1) Gfx.Alpha = .45f;
    string sp = G.SpanAt(p.x).k; float t = p.animT, yy = y, rot = p.spin, fs = 1, crease = 0; string form = p.form;
    if (p.morph > 0 && p.prevForm != null) { float m = 1 - p.morph / .22f; crease = Mathf.Sin(m * Mathf.PI); if (m < .5f) { form = p.prevForm; fs = Mathf.Max(.05f, 1 - m * 2); } else fs = Mathf.Max(.05f, BackOut((m - .5f) * 2)); yy -= crease * 10; }
    string pose = G.PoseOf(p, form);
    if (p.onG && p.stun <= 0) {
      if (form == "renard") { yy -= Mathf.Abs(Mathf.Sin(t * 14)) * 3; rot = Mathf.Sin(t * 14) * .04f; }
      else if (form == "grenouille" && pose == "attente") { float h = Mathf.Abs(Mathf.Sin(t * 8)); yy -= h * 7; rot = -h * .08f; }
      else if (form == "bateau" && IsWater(sp)) { yy += Mathf.Sin(T * 4) * 2; rot += Mathf.Sin(T * 3) * .06f; }
      else if (form == "bateau") { yy -= Mathf.Abs(Mathf.Sin(t * 11)) * 2; rot = Mathf.Sin(t * 11) * .05f; }
    }
    if (p.onG && IsWater(sp) && form != "bateau") yy += p.wet * 14;
    if (form == "avion" && !p.onG) { rot = Clamp(-p.vy / 1600, -.18f, .18f); yy += Mathf.Sin(T * 5) * 2; }
    if (form == "grenouille" && !p.onG) rot = Clamp(-p.vy / 2400, -.25f, .25f);
    if (p.stun > 0) rot += Mathf.Sin(T * 40) * .08f;
    if (p.onG || p.y < 40) Gfx.FillEllipse(x, Sy(p, 0) + LaneY(p.lane) + 3, 30 * (1 - Clamp(p.y / 200, 0, .6f)), 5, Rgba(0, 0, 0, .25f));
    DrawForm(p, form, pose, x, yy, rot, fs * p.sx * ls, p.sy * (1 + crease * .12f) * ls, IsWater(sp) && p.onG);
    if (crease > .05f) Gfx.Line(x, yy - 58, x, yy + 4, new Color(1, 1, 1, crease * .9f), 3);
    if (p.wet > .05f) { Gfx.FillRect(x - 22, yy - 66, 44, 5, Rgba(14, 65, 126, .85f)); Gfx.FillRect(x - 22, yy - 66, 44 * p.wet, 5, X("#4dbae7")); }
    FuelBar(p, x, yy - (p.form == "avion" ? 52 : 78));
    Gfx.Alpha = 1;
  }
  static void DrawParts(Player p) {
    foreach (var q in p.parts) {
      Gfx.Alpha = Clamp(q.l * 2, 0, 1); Gfx.Save(); Gfx.Translate(Sx(p, q.x), Sy(p, q.y)); Gfx.Rotate(q.r); Gfx.FillRect(-q.sz / 2, -q.sz / 2, q.sz, q.sz * .7f, q.c); Gfx.Restore();
    }
    Gfx.Alpha = 1;
  }
  static void Ambient(Player p) {
    if (G.lite) return; string b = G.BiomeAtX(p.camX).id; float t = T;
    if (b == "fire") {
      for (int k = 0; k < 26; k++) {
        float xx = JMod(Hash(k, 1) * W * 1.5f - (t * 40 + p.camX * .6f) * (.5f + Hash(k, 2)), W), X0 = JMod(xx + W, W), Y = VH - JMod(t * (30 + Hash(k, 3) * 50) + Hash(k, 4) * VH, VH);
        Gfx.Alpha = .5f + .5f * Mathf.Sin(t * 5 + k); Gfx.FillRect(X0, Y, 3, 3, X("#ffb04a"));
      }
    } else if (b == "water") {
      Gfx.Begin();
      for (int k = 0; k < 30; k++) { float X0 = JMod(JMod(Hash(k, 1) * W - p.camX * .9f - t * 80, W) + W, W), Y = JMod(t * 380 + Hash(k, 2) * VH, VH); Gfx.MoveTo(X0, Y); Gfx.LineTo(X0 - 4, Y + 12); }
      Gfx.Stroke(Rgba(232, 238, 247, .5f), 1.2f);
    } else {
      Gfx.Begin();
      for (int k = 0; k < 12; k++) { float X0 = JMod(JMod(Hash(k, 1) * W * 2 - t * 900 - p.camX, W + 400) + W + 400, W + 400) - 200, Y = Hash(k, 2) * VH * .8f; Gfx.MoveTo(X0, Y); Gfx.LineTo(X0 + 80 + Hash(k, 3) * 80, Y - 4); }
      Gfx.Stroke(Rgba(236, 230, 214, .6f), 2);
    }
    Gfx.Alpha = 1;
  }

  // ---------- HUD ----------
  static void DrawHearts(Player p) {
    bool panic = p.lives == 1 && p.state == "run" && !G.infinite;
    for (int k = 0; k < 3; k++) {
      bool alive = G.infinite || k < p.lives; float x = 128 + k * 32, y = 30;
      if (p.heartFx != null && p.heartFx.k == k) continue;
      float sw = Mathf.Sin(T * 2.4f + k * 1.3f), pul = alive && panic && k == 0 ? 1 + .3f * Mathf.Max(0, Mathf.Sin(T * Mathf.PI * 3.2f)) : 1;
      Gfx.Save(); Gfx.Translate(x + sw * 2.5f, y); Gfx.Rotate(sw * .12f); Gfx.Scale(pul, pul); Gfx.Image(alive ? Tex.heart : (Tex.heartEmpty ? Tex.heartEmpty : Tex.heart), -15, -13, 30, 25); Gfx.Restore();
    }
    if (p.heartFx != null && Tex.heart && Art.heartBall) {
      var h = p.heartFx; float u = 1 - h.t / 1.3f, x = 128 + h.k * 32, y = 30;
      if (u < .28f) {
        float c = u / .28f; Gfx.Save(); Gfx.Translate(x + (Rnd() - .5f) * 5 * c, y); Gfx.Rotate(Mathf.Sin(u * 60) * .3f * c); Gfx.Scale(1 - .5f * c + Mathf.Sin(u * 50) * .07f, 1 - .55f * c);
        Gfx.Image(Tex.heart, -15, -13, 30, 25); Gfx.Alpha = c; Gfx.Image(Art.heartBall, -11, -11, 22, 22); Gfx.Restore();
      } else {
        float v = (u - .28f) / .72f, tt = v * 1.3f; Gfx.Save(); Gfx.Alpha = Mathf.Max(0, 1 - v * v); Gfx.Translate(x + tt * 70, y - 70 * tt + 300 * tt * tt); Gfx.Rotate(tt * 10); Gfx.Image(Art.heartBall, -11, -11, 22, 22); Gfx.Restore();
      }
    }
  }
  static void Hud(Player p) {
    var col = p.col;
    Gfx.FillRect(12, 10, 210, 40, Rgba(20, 11, 9, .72f)); Gfx.FillRect(12, 10, 6, 40, col.tag);
    Gfx.Text(p.name, 26, 26, 13, X("#efe3c8")); Gfx.Text(Fmt(p.time), 26, 42, 11, X("#bfb194"), Gfx.Left, false);
    DrawHearts(p);
    if (p.streak >= 2 && p.state == "run") Gfx.Text("SÉRIE x" + p.streak, 26, 64, 11, X("#ffde59"));
    if (G.infinite) Gfx.Text("∞", 210, 26, 10, X("#bfb194"));
    var m = G.CurMG(p); int idx = G.C.mgs.IndexOf(m); string label = p.state == "trans" ? "TRANSITION" : ("ÉPREUVE " + (idx + 1) + "/" + G.C.mgs.Count + " · " + m.name.ToUpper());
    float tw = Gfx.Measure(label, 12) + 28; Gfx.FillRect(W / 2 - tw / 2, 10, tw, 24, Rgba(20, 11, 9, .72f)); Gfx.Text(label, W / 2, 27, 12, X("#efe3c8"), Gfx.Center);
    // cartes de forme disposées comme les boutons de la borne (carré 2×2, colonne ACTION à gauche)
    if (p.bot == null && !Arcade.Keyboard) {
      var c0 = CardPos(0); float ax = c0.x - CARD_G - ACT_W, ah = CARD_H * 2 + CARD_G;
      Gfx.FillRect(ax, c0.y, ACT_W, ah, Rgba(20, 11, 9, .7f));
      for (int rw = 0; rw < 2; rw++) { float cy = c0.y + CARD_H / 2 + rw * (CARD_H + CARD_G); bool dn = p.inp.held; Gfx.FillCircle(ax + ACT_W / 2, cy + 1.5f, 8, Rgba(0, 0, 0, .5f)); Gfx.FillCircle(ax + ACT_W / 2, cy + (dn ? 1.5f : 0), 8, dn ? X("#ff6a4a") : X("#c8321f")); }
      Gfx.Save(); Gfx.Translate(ax + ACT_W / 2 + 4, c0.y + ah / 2); Gfx.Rotate(-Mathf.PI / 2); Gfx.Text("ACTION", 0, 0, 9, X("#efe3c8"), Gfx.Center); Gfx.Restore();
    }
    for (int k = 0; k < 4; k++) {
      string f = FORMS[k]; bool on = p.form == f, locked = !G.FormAllowed(p, f) && !on, target = !locked && !on;
      var cp = CardPos(k); float x = cp.x, y = cp.y - (on ? Mathf.Sin(Clamp(p.cardBounce / .25f, 0, 1) * Mathf.PI) * 12 : 0);
      bool refused = p.lockF == k && p.lockT > 0; if (refused) x += Mathf.Sin(T * 70) * 7 * (p.lockT / .45f);
      if (target && G.Locked(p)) y -= 6 + Mathf.Abs(Mathf.Sin(T * 8)) * 6;
      Gfx.FillRect(x, y, CARD_W, CARD_H, on ? X("#efe3c8") : target && G.Locked(p) ? X("#3a2a14") : Rgba(20, 11, 9, locked ? .5f : .7f));
      Gfx.StrokeRect(x, y, CARD_W, CARD_H, refused ? X("#ff4a3a") : on ? col.tag : Rgba(239, 227, 200, locked ? .12f : .25f), on || refused ? 3 : 1);
      int[] c; if (Spr(p.skin, f, "pose", BASE[f], out c)) Blit(c, f, x + CARD_W / 2, y + (f == "avion" ? 26 : 40), .48f, 0, 1, 1, on ? 1 : locked ? .16f : .6f);
      // lettre (bot) ou touche du clavier ; à la borne, la place de la carte suffit (elle est celle du bouton)
      string lb = p.bot != null ? FLabel(f).Substring(0, 1) : Arcade.Keyboard ? G.FormKey(p, k) : "";
      if (lb != "") Gfx.Text(lb, x + 5, y + 13, 11, on ? X("#24160f") : X("#efe3c8"));
      if (locked) Padlock(x + CARD_W / 2, y + 24, refused ? X("#ff6a4a") : Rgba(239, 227, 200, .55f));
    }
    FormCallout(p);
    if (p.state == "run") {
      var st = p.ms;
      switch (m.id) {
        case "tourbillon": if (p.form == "bateau" && IsWater(G.SpanAt(p.x).k)) MashMeter(p, "MARTÈLE", "{A}", G.MashRate(p) / 6.5f); break;
        case "paquets": if (p.form == "bateau" && IsWater(G.SpanAt(p.x).k)) FillMeter(p, st.fill); break;
        case "crete": if (st.g) { GustWarn(st.gT); if (p.form == "renard") MashMeter(p, "MARTÈLE", "{A}", G.MashRate(p) / 6); } break;
      }
    }
    if (p.banner != null) {
      var b = p.banner; float a = Clamp(Mathf.Min(b.d * 3, (b.max - b.d) * 6), 0, 1); Gfx.Save(); Gfx.Translate(150, 0); float ag = b.max - b.d, e = ag < .35f ? BackOut(ag / .35f) : 1;
      Gfx.Translate(W / 2, 120); Gfx.Scale(e, e); Gfx.Rotate((1 - Mathf.Min(1, ag / .35f)) * -.08f); Gfx.Translate(-W / 2, -120);
      Gfx.Alpha = a; Gfx.FillRect(W / 2 - 300, 80, 600, b.s != null ? 86 : 60, Rgba(20, 11, 9, .78f));
      Tx(b.t, W / 2, 122, 38, b.col); if (b.s != null) Gfx.Text(b.s, W / 2, 150, 15, X("#bfb194"), Gfx.Center, false); Gfx.Restore();
    }
    if (p.state == "dead") { Tx(p.reason, W / 2, 200, 46, X("#e5641e")); Gfx.Text(G.infinite ? "Retour au checkpoint" : "−1 vie · retour au checkpoint", W / 2, 228, 16, X("#efe3c8"), Gfx.Center); }
    if (p.state == "trans") TransCard(p);
    DrawThreatPointer(p);
  }
  static void TransCard(Player p) {
    var Tr = p.trans; float a = Clamp(Mathf.Min(Tr.t * 4, (5 - Tr.t) * 4), 0, 1); var n = G.C.mgs.First(q => q.biome == Tr.to); var bm = BIOME[Tr.to];
    Gfx.Alpha = a; float x = W / 2 - 300, y = 66; Gfx.FillRect(x + 8, y + 8, 600, 176, Rgba(0, 0, 0, .3f)); Gfx.FillRect(x, y, 600, 176, X("#efe3c8"));
    Gfx.Text("PROCHAINE ZONE · " + (5 - Tr.t).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s", x + 20, y + 26, 11, X("#8e1b12"));
    Tx(bm.name, x + 20, y + 66, 40, X("#24160f"), Gfx.Left);
    float fx = x + 20, fy = y + 84; Gfx.FillRect(fx, fy, 150, 74, X("#24160f"));
    int[] c; if (Spr(p.skin, n.form, "pose", BASE[n.form], out c)) Blit(c, n.form, fx + 75, fy + (n.form == "avion" ? 40 : 62), .7f);
    int nk = System.Array.IndexOf(FORMS, n.form);
    Gfx.Text(FLabel(n.form).ToUpper() + (p.bot != null || !Arcade.Keyboard ? "" : " · touche " + G.FormKey(p, nk)), fx + 6, fy + 14, 11, X("#ffde59"));
    if (p.bot == null && !Arcade.Keyboard) Panel(fx + 118, fy + 12, 12, 4.5f, nk);
    Gfx.Text("Épreuve : " + n.name, fx + 168, fy + 18, 15, X("#24160f"));
    Gfx.TextWrap(G.CtrlTxt(p, n.ctrl), fx + 168, fy + 40, 400, 18, 13, X("#4a3426"));
    Gfx.Alpha = 1;
  }
  static void PanicFx(Player p) {
    if (p.lives != 1 || p.state != "run" || G.infinite) return; float a = .18f + .14f * Mathf.Max(0, Mathf.Sin(T * Mathf.PI * 2 * 1.6f));
    if (G.lite) { Color c = Rgba(180, 10, 0, a); Gfx.FillRect(0, 0, W, 14, c); Gfx.FillRect(0, VH - 14, W, 14, c); Gfx.FillRect(0, 0, 14, VH, c); Gfx.FillRect(W - 14, 0, 14, VH, c); return; }
    float r0 = VH * .4f, r1 = W * .62f;
    Gfx.FillRectPaint(0, 0, W, VH, 16, 6, (px, py) => { float d = new Vector2(px - W / 2, py - VH / 2).magnitude; return Rgba(180, 10, 0, a * Clamp((d - r0) / (r1 - r0), 0, 1)); });
  }
  static void DangerFx(Player p) {
    if (p.state != "run") return; float d = p.x - p.tx; if (d > 150) return; float a = (1 - d / 150) * .35f;
    Gfx.FillRectPaint(0, 0, 320, VH, 1, 1, (px, py) => Rgba(255, 60, 0, a * (1 - px / 320)));
  }
  static void DrawTrail(Player p) {
    if (G.lite) return; int n = p.trail.Count;
    for (int i = 0; i < n; i++) { var t = p.trail[i]; Gfx.Alpha = .07f + .12f * (i / (float)n); DrawForm(p, t.f, t.pose ?? BASE[t.f], Sx(p, t.x), Sy(p, t.y) + LaneY(t.lane), t.r, 1, 1, false); }
    Gfx.Alpha = 1;
  }
  static void DrawFx(Player p) {
    foreach (var f in p.fx) {
      float a = Clamp(f.l / f.max, 0, 1);
      if (f.k == "splash") {
        var sp = Tex.splash; if (!sp) continue; float u = 1 - a, w = (f.big ? 200 : 130) * (.55f + .6f * BackOut(Mathf.Min(1, u * 2.2f))), h = w * sp.height / sp.width;
        Gfx.Alpha = Mathf.Min(1, a * 2); Gfx.Image(sp, Sx(p, f.x) - w / 2, Sy(p, f.y) - h * .8f - u * 14, w, h); Gfx.Alpha = 1;
      } else if (f.k == "ring") {
        float r = (1 - a) * 80 + 12, X0 = Sx(p, f.x), Y0 = Sy(p, f.y); Gfx.Alpha = a;
        Gfx.Save(); Gfx.Translate(X0, Y0); Gfx.Rotate((1 - a) * 1.6f); Gfx.StrokeRect(-r * .72f, -r * .72f, r * 1.44f, r * 1.44f, Color.white, 7 * a + 1); Gfx.Restore();
        Gfx.StrokeEllipse(X0, Y0, r, r, Color.white, 7 * a + 1);
      } else {
        float ag = f.max - f.l, e = ag < .22f ? BackOut(ag / .22f) : 1; Gfx.Save(); Gfx.Translate(Sx(p, p.x), Sy(p, f.y + ag * 60)); Gfx.Scale(e, e); Gfx.Rotate(-.07f); Gfx.Alpha = Mathf.Min(1, f.l * 3);
        TxO(f.t, 0, 0, f.big ? 42 : 30, f.c, Gfx.Center, X("#140b09"), 7); Gfx.Restore();
      }
    }
    Gfx.Alpha = 1;
  }
  static void SpeedLines(Player p) {
    if (G.lite) return; float s = 0;
    if (p.state == "trans") s = 1; else if (p.state == "run") { if (p.form == "renard" && p.onG && p.stun <= 0 && G.SpanAt(p.x).k == "ground") s = .75f; else if (p.form == "avion" && !p.onG) s = .6f; }
    if (s == 0) return;
    Gfx.Begin();
    for (int k = 0; k < 12; k++) { float y = 10 + Hash(k, 9) * VH * .5f, len = 80 + Hash(k, 8) * 180, x = W + 200 - JMod(T * (1300 + Hash(k, 7) * 900) + Hash(k, 6) * W * 2, W * 2 + 400); Gfx.MoveTo(x, y); Gfx.LineTo(x + len, y); }
    Gfx.Stroke(new Color(1, 1, 1, .2f * s), 2);
  }

  // ---------- vue d'un joueur ----------
  public static void DrawView(Player p, float oy) {
    try { DrawView0(p, oy); }
    catch (System.Exception e) { Debug.LogException(e); Gfx.Begin(); Gfx.Alpha = 1; }
    Gfx.ResetAll(); Gfx.Clip(0, 0, W, H);
  }
  static void DrawView0(Player p, float oy) {
    worldOff = p.camX - PX;
    Gfx.ResetAll(); Gfx.Clip(0, oy, W, VH); Gfx.Translate(0, oy);
    bool panic = p.lives == 1 && p.state == "run" && !G.infinite; float dd = p.x - p.tx, rumble = p.state == "run" && dd < 120 ? (1 - dd / 120) * 4 : 0;
    float sh = (p.shake > 0 ? 14 * p.shake : 0) + (panic ? 2 : 0) + rumble;
    Gfx.Save(); if (sh > 0) Gfx.Translate(Mathf.Round((Rnd() - .5f) * sh), Mathf.Round((Rnd() - .5f) * sh)); Gfx.Translate(0, Mathf.Round(p.kick));
    float z = G.lite ? 1 : 1 + p.punch * .4f; if (z > 1.001f) { float px = Sx(p, p.x), py = Sy(p, p.y + 20); Gfx.Translate(px, py); Gfx.Scale(z, z); Gfx.Translate(-px, -py); }
    Background(p); Ambient(p); DrawSpans(p); DrawFireRocks(p); DrawFlags(p); DrawMGs(p, false); DrawTrail(p); DrawPlayer(p); DrawMGs(p, true); DrawDecorFront(p); DrawParts(p); DrawThreat(p); DrawFx(p); FormBubble(p);
    Gfx.Restore(); SpeedLines(p); DangerFx(p); PanicFx(p);
    if (!G.lite && Art.paper) { Gfx.Begin(); Gfx.RectPath(0, 0, W, VH); Gfx.FillPattern(Art.paper, 0, 0, 256, 256, new Color(1, 1, 1, .05f)); }
    if (p.flash > 0) Gfx.FillRect(0, 0, W, VH, new Color(p.flashC.r, p.flashC.g, p.flashC.b, p.flash * .5f));
    Hud(p); // (le compte à rebours est dessiné par-dessus les deux écrans, dans Main)
  }
  public static void ProgressBand() {
    float y = VH; Gfx.FillRect(0, y, W, BAND, X("#140b09")); float x0 = 60, x1 = W - 60, len = G.C.finish;
    foreach (var b in G.C.biomes) Gfx.FillRect(x0 + (b.x0 / len) * (x1 - x0), y + 6, ((b.x1 - b.x0) / len) * (x1 - x0), 4, b.id == "fire" ? X("#b8321a") : b.id == "water" ? X("#4f6fb5") : X("#8e9b95"));
    foreach (var m in G.C.mgs) Gfx.FillRect(x0 + (m.x1 / len) * (x1 - x0) - 1, y + 3, 2, 10, X("#efe3c8"));
    for (int i = 0; i < G.players.Length; i++) {
      var p = G.players[i]; float f = Clamp(p.x / len, 0, 1), x = x0 + f * (x1 - x0);
      float[] tri = i == 0 ? new[] { x, y + 8, x - 6, y, x + 6, y } : new[] { x, y + 8, x - 6, y + 16, x + 6, y + 16 };
      Gfx.Poly(tri, p.col.b); Gfx.Begin(); Gfx.MoveTo(tri[0], tri[1]); Gfx.LineTo(tri[2], tri[3]); Gfx.LineTo(tri[4], tri[5]); Gfx.ClosePath(); Gfx.Stroke(Color.black, 1.5f);
    }
    Gfx.Text("DÉPART", 8, y + 12, 10, X("#bfb194")); Gfx.Text("ARRIVÉE", W - 6, y + 12, 10, X("#bfb194"), Gfx.Right);
  }
  // écran titre : la course défile derrière le menu
  public static void DrawViewStatic(Player p) {
    p.parts.Clear();
    for (int v = 0; v < 2; v++) {
      float oy = v * (VH + BAND); worldOff = p.camX - PX;
      Gfx.ResetAll(); Gfx.Clip(0, oy, W, VH); Gfx.Translate(0, oy);
      try { Background(p); Ambient(p); DrawSpans(p); DrawMGs(p, false); } catch (System.Exception e) { Debug.LogException(e); }
    }
    Gfx.ResetAll(); Gfx.Clip(0, 0, W, H); Gfx.FillRect(0, VH, W, BAND, X("#140b09"));
  }
}
