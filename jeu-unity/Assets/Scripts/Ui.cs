// Images d'interface de la créa (Resources/ui) : écrans, boutons, personnages des écrans de fin.
using System.Collections.Generic;
using UnityEngine;

public static class Ui {
  static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
  public static Texture2D Get(string n) {
    Texture2D t; if (cache.TryGetValue(n, out t)) return t;
    t = Resources.Load<Texture2D>("ui/" + n); cache[n] = t; return t;
  }
  public static void Preload(IEnumerable<string> names) { foreach (var n in names) Get(n); }
  static float Sc(string n) { float[] d; return UiData.Box.TryGetValue(n, out d) ? d[2] : 1.5f; }
  public static Vector2 Size(string n) { var t = Get(n); if (!t) return Vector2.zero; float s = Sc(n); return new Vector2(t.width / s, t.height / s); }
  // à sa place dans la maquette (écrans plein cadre, découpes)
  public static void Draw(string n) {
    var t = Get(n); float[] d; if (!t || !UiData.Box.TryGetValue(n, out d)) return;
    Gfx.Image(t, d[0], d[1], t.width / d[2], t.height / d[2]);
  }
  // à sa place, mise à l'échelle autour de (cx, cy)
  public static void DrawAround(string n, float cx, float cy, float s, float rot = 0) {
    var t = Get(n); float[] d; if (!t || !UiData.Box.TryGetValue(n, out d)) return;
    Gfx.Save(); Gfx.Translate(cx, cy); if (rot != 0) Gfx.Rotate(rot); Gfx.Scale(s, s); Gfx.Translate(-cx, -cy);
    Gfx.Image(t, d[0], d[1], t.width / d[2], t.height / d[2]); Gfx.Restore();
  }
  // centrée sur (cx, cy)
  public static void DrawC(string n, float cx, float cy, float s = 1, float rot = 0) {
    var t = Get(n); if (!t) return; float sc = Sc(n), w = t.width / sc * s, h = t.height / sc * s;
    Gfx.Save(); Gfx.Translate(cx, cy); if (rot != 0) Gfx.Rotate(rot); Gfx.Image(t, -w / 2, -h / 2, w, h); Gfx.Restore();
  }
  // bouton de la maquette (rouge = sélectionné) ; il se soulève et pulse quand il est choisi
  public static void Btn(string id, bool on, float cx, float cy, float s = 1) {
    float lift = on ? 3 + Mathf.Sin(G.t * 6) * 1.5f : 0, pul = on ? 1 + .025f * Mathf.Sin(G.t * 6) : 1;
    DrawC("btn_" + id + (on ? "_on" : "_off"), cx, cy - lift, s * pul);
  }
  // pastilles d'étapes du menu (comme la maquette : losange jaune = étape courante)
  public static void Steps(int cur, int n) {
    float x0 = 640 - (n - 1) * 40;
    for (int i = 0; i < n; i++) {
      float x = x0 + i * 80, y = 686;
      if (i < n - 1) { Gfx.Begin(); Gfx.MoveTo(x + 24, y); Gfx.LineTo(x + 56, y); Gfx.Stroke(Gfx.Rgba(239, 227, 200, .4f), 3, 6, 5); }
      bool c = i == cur; float r = 18;
      Gfx.Poly(new[] { x, y - r, x + r, y, x, y + r, x - r, y }, c ? Gfx.Hex("#ffde59") : Gfx.Rgba(239, 227, 200, .35f));
      Gfx.Text((i + 1).ToString(), x, y + 6, 15, Gfx.Hex("#140b09"), Gfx.Center);
    }
  }
}
