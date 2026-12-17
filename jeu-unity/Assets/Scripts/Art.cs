// Visuels calculés une seule fois au démarrage (flammes, boule de feu, air chaud, cascade de lave,
// boulette de papier du cœur, texture papier) : petit rasteriseur logiciel avec anticrénelage.
using System;
using System.Collections.Generic;
using UnityEngine;

public class SoftCanvas {
  public readonly int w, h;
  public readonly Color[] px; // ligne 0 = haut de l'image
  public SoftCanvas(int w, int h) { this.w = w; this.h = h; px = new Color[w * h]; }

  // ----- chemin (un seul sous-chemin) -----
  public readonly List<Vector2> path = new List<Vector2>();
  Vector2 last;
  public void Begin() { path.Clear(); }
  public void MoveTo(float x, float y) { path.Clear(); path.Add(new Vector2(x, y)); last = new Vector2(x, y); }
  public void LineTo(float x, float y) { path.Add(new Vector2(x, y)); last = new Vector2(x, y); }
  public void Quad(float cx, float cy, float x, float y) {
    var p0 = last; for (int i = 1; i <= 16; i++) { float t = i / 16f, u = 1 - t; LineTo(u * u * p0.x + 2 * u * t * cx + t * t * x, u * u * p0.y + 2 * u * t * cy + t * t * y); }
  }
  public void Bezier(float ax, float ay, float bx, float by, float x, float y) {
    var p0 = last; for (int i = 1; i <= 20; i++) { float t = i / 20f, u = 1 - t; LineTo(u * u * u * p0.x + 3 * u * u * t * ax + 3 * u * t * t * bx + t * t * t * x, u * u * u * p0.y + 3 * u * u * t * ay + 3 * u * t * t * by + t * t * t * y); }
  }
  public void Circle(float cx, float cy, float r) { path.Clear(); for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; path.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); } }

  public void Blend(int x, int y, Color c, float cov) {
    if (x < 0 || y < 0 || x >= w || y >= h) return;
    float sa = c.a * cov; if (sa <= 0) return;
    int i = y * w + x; Color d = px[i];
    float oa = sa + d.a * (1 - sa);
    if (oa <= 0) return;
    px[i] = new Color((c.r * sa + d.r * d.a * (1 - sa)) / oa, (c.g * sa + d.g * d.a * (1 - sa)) / oa, (c.b * sa + d.b * d.a * (1 - sa)) / oa, oa);
  }

  // remplissage pair-impair du chemin courant, 4 sous-lignes par pixel, couverture horizontale exacte
  readonly List<float> xs = new List<float>();
  public void Fill(Func<float, float, Color> paint) {
    if (path.Count < 3) return;
    float ymin = float.MaxValue, ymax = float.MinValue;
    foreach (var p in path) { ymin = Mathf.Min(ymin, p.y); ymax = Mathf.Max(ymax, p.y); }
    int y0 = Mathf.Max(0, Mathf.FloorToInt(ymin)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(ymax));
    float[] cov = new float[w];
    for (int y = y0; y <= y1; y++) {
      Array.Clear(cov, 0, w); int xa = w, xb = -1;
      for (int s = 0; s < 4; s++) {
        float sy = y + (s + .5f) / 4f; xs.Clear();
        for (int i = 0, j = path.Count - 1; i < path.Count; j = i++) {
          Vector2 a = path[j], b = path[i];
          if ((a.y <= sy && b.y > sy) || (b.y <= sy && a.y > sy)) xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
        }
        xs.Sort();
        for (int k = 0; k + 1 < xs.Count; k += 2) {
          float l = Mathf.Max(0, xs[k]), r = Mathf.Min(w, xs[k + 1]); if (r <= l) continue;
          int il = (int)l, ir = Mathf.Min(w - 1, (int)r);
          xa = Math.Min(xa, il); xb = Math.Max(xb, ir);
          if (il == ir) { cov[il] += (r - l) * .25f; continue; }
          cov[il] += (il + 1 - l) * .25f;
          for (int x = il + 1; x < ir; x++) cov[x] += .25f;
          if (ir < w) cov[ir] += (r - ir) * .25f;
        }
      }
      for (int x = Math.Max(0, xa); x <= Math.Min(w - 1, xb); x++) if (cov[x] > 0) Blend(x, y, paint(x + .5f, y + .5f), Mathf.Min(1, cov[x]));
    }
  }
  public void Fill(Color c) { Fill((x, y) => c); }

  // segment épais (bouts arrondis) ; onlyOnInk : ne dessine que là où il y a déjà de l'encre (découpe)
  public void Seg(float x0, float y0, float x1, float y1, float lw, Color c, bool onlyOnInk = false) {
    float hw = lw / 2f;
    int bx0 = Mathf.Max(0, (int)(Mathf.Min(x0, x1) - hw - 1)), bx1 = Mathf.Min(w - 1, (int)(Mathf.Max(x0, x1) + hw + 1));
    int by0 = Mathf.Max(0, (int)(Mathf.Min(y0, y1) - hw - 1)), by1 = Mathf.Min(h - 1, (int)(Mathf.Max(y0, y1) + hw + 1));
    Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), ab = b - a; float l2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
    for (int y = by0; y <= by1; y++) for (int x = bx0; x <= bx1; x++) {
      Vector2 p = new Vector2(x + .5f, y + .5f);
      float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
      float d = (p - (a + ab * t)).magnitude;
      float cv = Mathf.Clamp01(hw + .5f - d); if (cv <= 0) continue;
      if (onlyOnInk) { float ink = px[y * w + x].a; if (ink <= 0) continue; cv *= ink; }
      Blend(x, y, c, cv);
    }
  }
  public void StrokePath(float lw, Color c, bool closed, bool onlyOnInk = false) {
    for (int i = 0; i + 1 < path.Count; i++) Seg(path[i].x, path[i].y, path[i + 1].x, path[i + 1].y, lw, c, onlyOnInk);
    if (closed && path.Count > 2) Seg(path[path.Count - 1].x, path[path.Count - 1].y, path[0].x, path[0].y, lw, c, onlyOnInk);
  }

  public Texture2D ToTexture(TextureWrapMode wrap, string name) {
    var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
    var flipped = new Color[w * h];
    for (int y = 0; y < h; y++) Array.Copy(px, y * w, flipped, (h - 1 - y) * w, w);
    // couleur des pixels transparents = couleur voisine (pas de liseré sombre au filtrage)
    for (int i = 0; i < flipped.Length; i++) if (flipped[i].a <= 0) flipped[i] = new Color(1, .5f, .2f, 0);
    t.SetPixels(flipped); t.wrapMode = wrap; t.filterMode = FilterMode.Bilinear; t.name = name; t.Apply(false, true);
    return t;
  }
}

public static class Art {
  public const int FL_W = 64, FL_H = 112, FL_N = 8;
  public static Texture2D flames, fireball, heatCol, lavaFall, heartBall, paper;

  static Color Lerp(Color a, Color b, float t) { return Color.Lerp(a, b, Mathf.Clamp01(t)); }
  static Color Stops(float t, float[] at, Color[] cs) {
    if (t <= at[0]) return cs[0];
    for (int i = 1; i < at.Length; i++) if (t <= at[i]) return Lerp(cs[i - 1], cs[i], (t - at[i - 1]) / (at[i] - at[i - 1]));
    return cs[cs.Length - 1];
  }
  static Color H(string s) { return Gfx.Hex(s); }

  public static void Build(Texture2D heart) {
    // ----- flammes : 8 images d'une langue de feu qui ondule -----
    var g = new SoftCanvas(FL_W * FL_N, FL_H);
    Action<float, float, float, float, float, Func<float, float, Color>> tongue = (cx, bs, bw, Hh, sw, paint) => {
      g.MoveTo(cx - bw / 2, bs);
      g.Bezier(cx - bw * .62f, bs - Hh * .42f, cx + sw * .3f - bw * .28f, bs - Hh * .74f, cx + sw, bs - Hh);
      g.Bezier(cx + sw * .3f + bw * .32f, bs - Hh * .7f, cx + bw * .62f, bs - Hh * .38f, cx + bw / 2, bs);
      g.Quad(cx, bs + bw * .28f, cx - bw / 2, bs);
      g.Fill(paint);
    };
    for (int f = 0; f < FL_N; f++) {
      float a = f / (float)FL_N * Mathf.PI * 2, cx = f * FL_W + FL_W / 2f, bs = FL_H - 14, sw = Mathf.Sin(a) * 10, st = 1 + Mathf.Sin(a * 2) * .07f;
      float bb = bs;
      tongue(cx, bs, FL_W * .84f, (FL_H - 18) * st, sw, (x, y) => Lerp(H("#c8301a"), H("#ff6a2a"), (bb - y) / FL_H));
      Color c1 = H("#ff7a24");
      tongue(cx - 12 + Mathf.Sin(a + 1) * 2, bs, FL_W * .36f, FL_H * .5f * (1 + Mathf.Sin(a + 2) * .15f), sw * .6f - 6, (x, y) => c1);
      tongue(cx + 12, bs, FL_W * .34f, FL_H * .42f * (1 + Mathf.Cos(a) * .15f), sw * .6f + 5, (x, y) => c1);
      Color c2 = H("#ff9a2e"), c3 = H("#ffd25a"), c4 = H("#fff1b8");
      tongue(cx, bs, FL_W * .58f, (FL_H - 18) * .68f * st, sw * .75f, (x, y) => c2);
      tongue(cx, bs, FL_W * .32f, (FL_H - 18) * .4f * st, sw * .45f, (x, y) => c3);
      tongue(cx, bs + 2, FL_W * .14f, (FL_H - 18) * .18f, sw * .3f, (x, y) => c4);
    }
    flames = g.ToTexture(TextureWrapMode.Clamp, "flammes");

    // ----- boule de feu avec sa traînée -----
    var b = new SoftCanvas(170, 64);
    b.MoveTo(30, 12); b.Quad(100, 20, 168, 32); b.Quad(100, 44, 30, 52);
    b.Fill((x, y) => Lerp(Gfx.Rgba(255, 120, 40, .95f), Gfx.Rgba(255, 70, 20, 0), (x - 30) / 138f));
    b.MoveTo(30, 22); b.Quad(80, 27, 120, 32); b.Quad(80, 37, 30, 42);
    b.Fill((x, y) => Lerp(Gfx.Rgba(255, 214, 100, .95f), Gfx.Rgba(255, 170, 60, 0), (x - 30) / 90f));
    b.Circle(32, 32, 22);
    var rs = new[] { 0f, .35f, .75f, 1f }; var rc = new[] { H("#fff3c0"), H("#ffc04a"), H("#ff6a24"), Gfx.Rgba(200, 40, 20, 0) };
    b.Fill((x, y) => Stops((new Vector2(x - 29.5f, y - 30.5f).magnitude - 2) / 21f, rs, rc));
    fireball = b.ToTexture(TextureWrapMode.Clamp, "boule");

    // ----- colonne d'air chaud -----
    var hc = new SoftCanvas(64, 128);
    for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++) {
      float u = (x + .5f) / 64f, k = 1 - Mathf.Abs(u - .5f) * 2;
      Color c = Lerp(Gfx.Rgba(255, 170, 90, 0), Gfx.Rgba(255, 190, 110, .26f), k);
      float v = (y + .5f) / 128f; c.a *= Mathf.Clamp01(v / .3f);
      hc.px[y * 64 + x] = c;
    }
    heatCol = hc.ToTexture(TextureWrapMode.Clamp, "airchaud");

    // ----- cascade de lave (motif qui se répète vers le bas) -----
    var cl = new SoftCanvas(64, 128);
    var gs = new[] { 0f, .2f, .5f, .8f, 1f }; var gc = new[] { H("#b52a16"), H("#e5521c"), H("#ff8a2a"), H("#e5521c"), H("#b52a16") };
    for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++) cl.px[y * 64 + x] = Stops((x + .5f) / 64f, gs, gc);
    float[,] lines = { { 14, 7, 0, 5, 0 }, { 34, 10, 1, 6, 2 }, { 50, 6, 0, 4, 4 }, { 26, 3, 2, 4, 1 }, { 42, 2.5f, 2, 3, 3 }, { 8, 4, 3, 3, 5 }, { 58, 3, 3, 3, 2 } };
    Color[] lc = { H("#ffb347"), H("#ffc75a"), H("#fff0b0"), H("#8e1f14") };
    for (int l = 0; l < lines.GetLength(0); l++) {
      float x0 = lines[l, 0], lw = lines[l, 1], amp = lines[l, 3], ph = lines[l, 4]; Color c = lc[(int)lines[l, 2]];
      for (int y = 0; y < 128; y++) {
        float yy = y + .5f, arg = yy / 128f * Mathf.PI * 4 + ph, xx = x0 + Mathf.Sin(arg) * amp, slope = Mathf.Cos(arg) * amp * Mathf.PI * 4 / 128f;
        float n = Mathf.Sqrt(1 + slope * slope);
        for (int x = 0; x < 64; x++) { float d = Mathf.Abs(x + .5f - xx) / n; float cv = Mathf.Clamp01(lw / 2 + .5f - d); if (cv > 0) cl.Blend(x, y, c, cv); }
      }
    }
    lavaFall = cl.ToTexture(TextureWrapMode.Repeat, "cascade");

    // ----- boulette de papier (cœur froissé) -----
    if (heart != null) {
      var hb = new SoftCanvas(64, 64); var R = new Mulberry(9);
      hb.Begin(); var poly = new List<Vector2>();
      for (int k = 0; k < 15; k++) { float a = k / 15f * Mathf.PI * 2, r = 23 + R.Next() * 8; poly.Add(new Vector2(32 + Mathf.Cos(a) * r, 32 + Mathf.Sin(a) * r)); }
      hb.path.AddRange(poly);
      Color[] hp = null; int hw = heart.width, hh = heart.height;
      try { hp = heart.GetPixels(); } catch (Exception) { hp = null; }
      hb.Fill((x, y) => {
        if (hp == null) return H("#e03a24");
        float sx = 30 + x / 64f * 70, sy = 22 + y / 64f * 62;
        int ix = Mathf.Clamp((int)sx, 0, hw - 1), iy = Mathf.Clamp(hh - 1 - (int)sy, 0, hh - 1);
        Color c = hp[iy * hw + ix]; if (c.a < .5f) c = H("#e03a24"); c.a = 1; return c;
      });
      for (int k = 0; k < 10; k++) {
        float x = 8 + R.Next() * 48, y = 8 + R.Next() * 48, xa = x + (R.Next() - .5f) * 30, ya = y + (R.Next() - .5f) * 30, xb = xa + (R.Next() - .5f) * 30, yb = ya + (R.Next() - .5f) * 30;
        hb.Seg(x, y, xa, ya, 1.6f, Gfx.Rgba(40, 0, 0, .6f), true); hb.Seg(xa, ya, xb, yb, 1.6f, Gfx.Rgba(40, 0, 0, .6f), true);
      }
      for (int k = 0; k < 6; k++) { float x = 10 + R.Next() * 44, y = 10 + R.Next() * 44; hb.Seg(x, y, x + (R.Next() - .5f) * 20, y + (R.Next() - .5f) * 20, 1.6f, Gfx.Rgba(255, 190, 190, .4f), true); }
      hb.path.Clear(); hb.path.AddRange(poly); hb.StrokePath(2, Gfx.Rgba(30, 5, 5, .85f), true);
      heartBall = hb.ToTexture(TextureWrapMode.Clamp, "boulette");
    }

    // ----- texture papier -----
    var pp = new SoftCanvas(256, 256); var Rp = new Mulberry(3);
    for (int i = 0; i < pp.px.Length; i++) { float v = (200 + Rp.Next() * 55) / 255f; pp.px[i] = new Color(v, v, v, 1); }
    for (int i = 0; i < 70; i++) {
      float x = Rp.Next() * 256, y = Rp.Next() * 256, cx = x + Rp.Next() * 30 - 15, cy = y + Rp.Next() * 30 - 15, ex = x + Rp.Next() * 50 - 25, ey = y + Rp.Next() * 50 - 25;
      pp.MoveTo(x, y); pp.Quad(cx, cy, ex, ey); pp.StrokePath(.8f, Gfx.Rgba(90, 70, 50, .25f), false);
    }
    paper = pp.ToTexture(TextureWrapMode.Repeat, "papier");
  }
}

// générateur pseudo-aléatoire du prototype (mulberry32), pour retrouver les mêmes parcours
public class Mulberry {
  uint a;
  public Mulberry(long seed) { a = (uint)seed; }
  public float Next() {
    unchecked {
      a = a + 0x6D2B79F5u;
      uint t = a;
      t = (uint)((int)(t ^ (t >> 15)) * (int)(1 | t));
      t = (t + (uint)((int)(t ^ (t >> 7)) * (int)(61 | t))) ^ t;
      float r = (float)((t ^ (t >> 14)) / 4294967296.0);
      return r >= 1f ? 0.9999999f : r;
    }
  }
}
