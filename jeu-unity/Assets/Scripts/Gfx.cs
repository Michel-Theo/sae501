// Rendu 2D immédiat (équivalent du canvas 2D du prototype) : chemins, dégradés, images, texte.
// Tout est dessiné avec GL dans OnPostRender, en coordonnées logiques 1280×720 (y vers le bas).
using System.Collections.Generic;
using UnityEngine;

public static class Gfx {
  public const float W = 1280, H = 720;

  // ---------- transformation affine : x' = a x + c y + e ; y' = b x + d y + f ----------
  struct Mat { public float a, b, c, d, e, f; }
  static Mat m = Ident();
  static float alpha = 1;
  static readonly Stack<Mat> mStack = new Stack<Mat>();
  static readonly Stack<float> aStack = new Stack<float>();
  static Mat Ident() { return new Mat { a = 1, d = 1 }; }
  public static float Alpha { get { return alpha; } set { alpha = value; } }
  public static void Save() { mStack.Push(m); aStack.Push(alpha); }
  public static void Restore() { if (mStack.Count > 0) { m = mStack.Pop(); alpha = aStack.Pop(); } }
  public static void ResetAll() { mStack.Clear(); aStack.Clear(); m = Ident(); alpha = 1; }
  public static void Translate(float x, float y) { m.e += m.a * x + m.c * y; m.f += m.b * x + m.d * y; }
  public static void Scale(float sx, float sy) { m.a *= sx; m.b *= sx; m.c *= sy; m.d *= sy; }
  public static void Rotate(float r) {
    float cs = Mathf.Cos(r), sn = Mathf.Sin(r);
    float a = m.a * cs + m.c * sn, b = m.b * cs + m.d * sn, c = -m.a * sn + m.c * cs, d = -m.b * sn + m.d * cs;
    m.a = a; m.b = b; m.c = c; m.d = d;
  }
  static Vector2 T(float x, float y) { return new Vector2(m.a * x + m.c * y + m.e, m.b * x + m.d * y + m.f); }
  public static Vector2 Tf(float x, float y) { return T(x, y); }
  public static float ScaleX { get { return Mathf.Sqrt(m.a * m.a + m.b * m.b); } }

  // ---------- matériaux et lots GL ----------
  static Material matColor, matFont;
  static readonly Dictionary<Texture, Material> texMats = new Dictionary<Texture, Material>();
  static Material cur;
  static Shader texShader;
  public static Font font;
  static bool inFrame;
  public static Rect screenRect; // zone 16:9 en pixels écran (origine en bas à gauche)

  public static void Init() {
    if (matColor != null) return;
    matColor = new Material(Resources.Load<Shader>("Shaders/OrigamiColor"));
    texShader = Resources.Load<Shader>("Shaders/OrigamiTex");
    matFont = new Material(Resources.Load<Shader>("Shaders/OrigamiFont"));
    font = Resources.Load<Font>("LiberationSans");
  }
  static Material TexMat(Texture t) {
    Material mt;
    if (!texMats.TryGetValue(t, out mt)) { mt = new Material(texShader); mt.mainTexture = t; texMats[t] = mt; }
    return mt;
  }
  static void Use(Material mt) {
    if (cur == mt) return;
    if (cur != null) GL.End();
    cur = mt; mt.SetPass(0); GL.Begin(GL.TRIANGLES);
  }
  public static void Flush() { if (cur != null) { GL.End(); cur = null; } }

  public static void BeginFrame() {
    inFrame = true; ResetAll();
    float s = Mathf.Min(Screen.width / W, Screen.height / H);
    float w = W * s, h = H * s;
    screenRect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
    GL.PushMatrix();
    Clip(0, 0, W, H);
  }
  public static void EndFrame() { Flush(); GL.PopMatrix(); inFrame = false; }
  // découpe : seule la zone (x,y,w,h) du canvas logique est dessinée
  public static void Clip(float x, float y, float w, float h) {
    Flush();
    float s = screenRect.width / W;
    GL.Viewport(new Rect(screenRect.x + x * s, screenRect.y + (H - y - h) * s, w * s, h * s));
    GL.LoadPixelMatrix(x, x + w, y + h, y);
  }
  public static float PixelScale { get { return screenRect.width / W; } }

  // ---------- couleurs ----------
  static readonly Dictionary<string, Color> hexCache = new Dictionary<string, Color>();
  public static Color Hex(string h) {
    Color c;
    if (hexCache.TryGetValue(h, out c)) return c;
    // lecture manuelle (#rgb ou #rrggbb) : utilisable partout, même dans les initialiseurs statiques
    string x = h.TrimStart('#'); if (x.Length == 3) x = "" + x[0] + x[0] + x[1] + x[1] + x[2] + x[2];
    int v = 0; for (int i = 0; i < 6 && i < x.Length; i++) { char ch = x[i]; int d = ch >= '0' && ch <= '9' ? ch - '0' : ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 : ch >= 'A' && ch <= 'F' ? ch - 'A' + 10 : 0; v = v * 16 + d; }
    c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1);
    hexCache[h] = c; return c;
  }
  public static Color Rgba(float r, float g, float b, float a) { return new Color(r / 255f, g / 255f, b / 255f, a); }
  public static Color WithA(Color c, float a) { c.a = a; return c; }

  static void Vtx(Vector2 p, Color c) { GL.Color(c); GL.Vertex3(p.x, p.y, 0); }
  static void VtxUV(Vector2 p, float u, float v, Color c) { GL.Color(c); GL.TexCoord2(u, v); GL.Vertex3(p.x, p.y, 0); }
  static Color A(Color c) { c.a *= alpha; return c; }

  // ---------- rectangles ----------
  public static void FillRect(float x, float y, float w, float h, Color c) {
    c = A(c); if (c.a <= 0.002f) return;
    Use(matColor);
    Vector2 p0 = T(x, y), p1 = T(x + w, y), p2 = T(x + w, y + h), p3 = T(x, y + h);
    Vtx(p0, c); Vtx(p1, c); Vtx(p2, c); Vtx(p0, c); Vtx(p2, c); Vtx(p3, c);
  }
  // rectangle dont la couleur dépend de la position (dégradés linéaires, radiaux) : grille nx × ny
  public delegate Color Paint(float x, float y);
  public static void FillRectPaint(float x, float y, float w, float h, int nx, int ny, Paint paint) {
    Use(matColor);
    for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) {
      float x0 = x + w * i / nx, x1 = x + w * (i + 1) / nx, y0 = y + h * j / ny, y1 = y + h * (j + 1) / ny;
      Color c0 = A(paint(x0, y0)), c1 = A(paint(x1, y0)), c2 = A(paint(x1, y1)), c3 = A(paint(x0, y1));
      Vector2 p0 = T(x0, y0), p1 = T(x1, y0), p2 = T(x1, y1), p3 = T(x0, y1);
      Vtx(p0, c0); Vtx(p1, c1); Vtx(p2, c2); Vtx(p0, c0); Vtx(p2, c2); Vtx(p3, c3);
    }
  }
  public static void StrokeRect(float x, float y, float w, float h, Color c, float lw) {
    Begin(); MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); ClosePath(); Stroke(c, lw);
  }

  // ---------- chemins ----------
  class Sub { public List<Vector2> pts = new List<Vector2>(); public bool closed; }
  static readonly List<Sub> subs = new List<Sub>();
  static readonly Stack<Sub> pool = new Stack<Sub>();
  static Sub curSub;
  static Vector2 lastLocal;
  public static void Begin() {
    foreach (var s in subs) { s.pts.Clear(); s.closed = false; pool.Push(s); }
    subs.Clear(); curSub = null;
  }
  public static void MoveTo(float x, float y) {
    curSub = pool.Count > 0 ? pool.Pop() : new Sub();
    subs.Add(curSub); curSub.pts.Add(T(x, y)); lastLocal = new Vector2(x, y);
  }
  public static void LineTo(float x, float y) {
    if (curSub == null) { MoveTo(x, y); return; }
    curSub.pts.Add(T(x, y)); lastLocal = new Vector2(x, y);
  }
  public static void ClosePath() { if (curSub != null) curSub.closed = true; }
  public static void QuadTo(float cx, float cy, float x, float y) {
    Vector2 p0 = lastLocal; int n = 10;
    for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; LineTo(u * u * p0.x + 2 * u * t * cx + t * t * x, u * u * p0.y + 2 * u * t * cy + t * t * y); }
  }
  public static void BezierTo(float c1x, float c1y, float c2x, float c2y, float x, float y) {
    Vector2 p0 = lastLocal; int n = 12;
    for (int i = 1; i <= n; i++) {
      float t = i / (float)n, u = 1 - t;
      LineTo(u * u * u * p0.x + 3 * u * u * t * c1x + 3 * u * t * t * c2x + t * t * t * x, u * u * u * p0.y + 3 * u * u * t * c1y + 3 * u * t * t * c2y + t * t * t * y);
    }
  }
  public static void Ellipse(float cx, float cy, float rx, float ry, float rot, float a0, float a1) {
    float span = a1 - a0; if (span > Mathf.PI * 2) span = Mathf.PI * 2;
    float sc = ScaleX;
    int n = Mathf.Clamp((int)(Mathf.Abs(span) * Mathf.Max(rx, ry) * sc / 5f), 8, 64);
    float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot);
    for (int i = 0; i <= n; i++) {
      float a = a0 + span * i / n, ex = Mathf.Cos(a) * rx, ey = Mathf.Sin(a) * ry;
      LineTo(cx + ex * cr - ey * sr, cy + ex * sr + ey * cr);
    }
  }
  public static void Arc(float cx, float cy, float r, float a0, float a1) { Ellipse(cx, cy, r, r, 0, a0, a1); }
  public static void RectPath(float x, float y, float w, float h) { MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); ClosePath(); }
  public static void Poly(float[] xy, Color c) { Begin(); MoveTo(xy[0], xy[1]); for (int i = 2; i < xy.Length; i += 2) LineTo(xy[i], xy[i + 1]); ClosePath(); Fill(c); }

  // remplissage : triangulation par oreilles de chaque sous-chemin
  public static void Fill(Color c) { FillPaint(c, null); }
  public static void FillPaint(Color c, Paint paint) {
    if (paint == null) { c = A(c); if (c.a <= 0.002f) return; }
    Use(matColor);
    foreach (var s in subs) { if (s.pts.Count < 3) continue; Triangulate(s.pts, c, paint); }
  }
  // remplissage par une texture qui se répète (motif) ; ox, oy = origine du motif en coordonnées écran logiques
  public static void FillPattern(Texture tex, float ox, float oy, float pw, float ph, Color tint) {
    tint = A(tint); Use(TexMat(tex));
    patTex = true; patO = T(ox, oy); patS = new Vector2(pw * m.a, ph * m.d);
    foreach (var s in subs) { if (s.pts.Count < 3) continue; Triangulate(s.pts, tint, null); }
    patTex = false;
  }
  static bool patTex; static Vector2 patO, patS;
  static readonly List<int> idx = new List<int>();
  static readonly Matrix4x4 dummy = Matrix4x4.identity;
  static void Emit(Vector2 p, Color c, Paint paint) {
    if (paint != null) { c = A(paint(p.x, p.y)); }
    if (patTex) VtxUV(p, (p.x - patO.x) / patS.x, -(p.y - patO.y) / patS.y, c);
    else Vtx(p, c);
  }
  static float Cross(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }
  static void Triangulate(List<Vector2> pts, Color c, Paint paint) {
    int n = pts.Count;
    // dernier point = premier point : on l'ignore
    if (n > 3 && (pts[n - 1] - pts[0]).sqrMagnitude < 0.0001f) n--;
    if (n < 3) return;
    float area = 0;
    for (int i = 0, j = n - 1; i < n; j = i++) area += (pts[j].x - pts[i].x) * (pts[j].y + pts[i].y);
    idx.Clear();
    if (area > 0) for (int i = 0; i < n; i++) idx.Add(i); else for (int i = n - 1; i >= 0; i--) idx.Add(i);
    // orientation : on veut des triangles « positifs » selon Cross
    float sign = 0;
    { // déterminer le signe convexe en testant l'orientation globale
      float A2 = 0; for (int i = 0; i < idx.Count; i++) { var p = pts[idx[i]]; var q = pts[idx[(i + 1) % idx.Count]]; A2 += p.x * q.y - q.x * p.y; }
      sign = A2 >= 0 ? 1 : -1;
    }
    int guard = 0;
    while (idx.Count > 3 && guard < 4 * n) {
      guard++;
      bool found = false;
      int cnt = idx.Count;
      for (int i = 0; i < cnt; i++) {
        int ia = idx[(i + cnt - 1) % cnt], ib = idx[i], ic = idx[(i + 1) % cnt];
        Vector2 a = pts[ia], b = pts[ib], cc = pts[ic];
        float cr = Cross(a, b, cc) * sign;
        if (cr < 0) continue;
        if (cr < 1e-6f) { idx.RemoveAt(i); found = true; break; } // point aligné
        bool inside = false;
        for (int k = 0; k < cnt; k++) {
          int ik = idx[k]; if (ik == ia || ik == ib || ik == ic) continue;
          Vector2 p = pts[ik];
          if (Cross(a, b, p) * sign >= 0 && Cross(b, cc, p) * sign >= 0 && Cross(cc, a, p) * sign >= 0) { inside = true; break; }
        }
        if (inside) continue;
        Emit(a, c, paint); Emit(b, c, paint); Emit(cc, c, paint);
        idx.RemoveAt(i); found = true; break;
      }
      if (!found) break;
    }
    // reste (forme dégénérée ou auto-intersectée) : éventail
    for (int i = 1; i + 1 < idx.Count; i++) { Emit(pts[idx[0]], c, paint); Emit(pts[idx[i]], c, paint); Emit(pts[idx[i + 1]], c, paint); }
  }

  // trait : un quadrilatère par segment, prolongé pour couvrir les angles ; pointillés possibles
  public static void Stroke(Color c, float lw, float dash = 0, float gap = 0) {
    c = A(c); if (c.a <= 0.002f) return;
    Use(matColor);
    float hw = lw * ScaleX / 2f;
    foreach (var s in subs) {
      int n = s.pts.Count; if (n < 2) continue;
      int segs = s.closed ? n : n - 1;
      float dashPos = 0; bool on = true; float dashLeft = dash;
      for (int i = 0; i < segs; i++) {
        Vector2 p = s.pts[i], q = s.pts[(i + 1) % n];
        if (dash <= 0) { Seg(p, q, hw, c, true); continue; }
        float len = (q - p).magnitude; if (len < 0.001f) continue;
        Vector2 dir = (q - p) / len; float t = 0;
        while (t < len) {
          float step = Mathf.Min(dashLeft, len - t);
          if (on) Seg(p + dir * t, p + dir * (t + step), hw, c, false);
          t += step; dashLeft -= step; dashPos += step;
          if (dashLeft <= 0.0001f) { on = !on; dashLeft = on ? dash : gap; }
        }
      }
    }
  }
  static void Seg(Vector2 p, Vector2 q, float hw, Color c, bool ext) {
    Vector2 d = q - p; float len = d.magnitude; if (len < 0.0001f) return;
    d /= len; Vector2 nrm = new Vector2(-d.y, d.x) * hw;
    if (ext) { p -= d * hw * .5f; q += d * hw * .5f; }
    Vtx(p + nrm, c); Vtx(q + nrm, c); Vtx(q - nrm, c); Vtx(p + nrm, c); Vtx(q - nrm, c); Vtx(p - nrm, c);
  }
  public static void Line(float x0, float y0, float x1, float y1, Color c, float lw) { Begin(); MoveTo(x0, y0); LineTo(x1, y1); Stroke(c, lw); }

  // formes courantes
  public static void FillEllipse(float cx, float cy, float rx, float ry, Color c) { Begin(); Ellipse(cx, cy, rx, ry, 0, 0, Mathf.PI * 2); Fill(c); }
  public static void FillCircle(float cx, float cy, float r, Color c) { FillEllipse(cx, cy, r, r, c); }
  public static void StrokeEllipse(float cx, float cy, float rx, float ry, Color c, float lw) { Begin(); Ellipse(cx, cy, rx, ry, 0, 0, Mathf.PI * 2); ClosePath(); Stroke(c, lw); }

  // ---------- images ----------
  public static Color Tint = Color.white; // teinte multipliée aux images (remise à blanc après usage)
  // dessine la zone (sx,sy,sw,sh) de la texture (en pixels, origine en haut à gauche) dans (dx,dy,dw,dh)
  public static void Image(Texture tex, float sx, float sy, float sw, float sh, float dx, float dy, float dw, float dh, bool flip = false, float clipSide = 0) {
    if (tex == null) return;
    Color c = new Color(Tint.r, Tint.g, Tint.b, alpha * Tint.a); if (c.a <= 0.002f) return;
    float tw = tex.width, th = tex.height;
    // découpe à gauche / à droite de x = 0 (repère local) : animation « déchiré »
    if (clipSide != 0) {
      if (clipSide < 0) { if (dx >= 0) return; if (dx + dw > 0) { float k = (0 - dx) / dw; if (!flip) sw *= k; else { sx += sw * (1 - k); sw *= k; } dw = -dx; } }
      else { if (dx + dw <= 0) return; if (dx < 0) { float k = (0 - dx) / dw; if (!flip) { sx += sw * k; sw *= (1 - k); } else sw *= (1 - k); dw = dx + dw; dx = 0; } }
    }
    float u0 = sx / tw, u1 = (sx + sw) / tw, v0 = 1 - sy / th, v1 = 1 - (sy + sh) / th;
    if (flip) { float t = u0; u0 = u1; u1 = t; }
    Use(TexMat(tex));
    Vector2 p0 = T(dx, dy), p1 = T(dx + dw, dy), p2 = T(dx + dw, dy + dh), p3 = T(dx, dy + dh);
    VtxUV(p0, u0, v0, c); VtxUV(p1, u1, v0, c); VtxUV(p2, u1, v1, c);
    VtxUV(p0, u0, v0, c); VtxUV(p2, u1, v1, c); VtxUV(p3, u0, v1, c);
  }
  public static void Image(Texture tex, float dx, float dy, float dw, float dh, bool flip = false) {
    if (tex == null) return; Image(tex, 0, 0, tex.width, tex.height, dx, dy, dw, dh, flip);
  }

  // ---------- texte ----------
  public const int Left = 0, Center = 1, Right = 2;
  static int ReqSize(float size) {
    float px = size * PixelScale * ScaleX;
    int s = px <= 14 ? 14 : px <= 20 ? 20 : px <= 28 ? 28 : px <= 40 ? 40 : px <= 56 ? 56 : px <= 80 ? 80 : 120;
    return s;
  }
  public static void Prewarm(string chars) {
    foreach (int s in new[] { 14, 20, 28, 40, 56, 80, 120 }) {
      font.RequestCharactersInTexture(chars, s, FontStyle.Bold);
      font.RequestCharactersInTexture(chars, s, FontStyle.Normal);
    }
  }
  public static float Measure(string s, float size, bool bold = true) {
    if (string.IsNullOrEmpty(s)) return 0;
    int rs = ReqSize(size); var st = bold ? FontStyle.Bold : FontStyle.Normal;
    font.RequestCharactersInTexture(s, rs, st);
    float w = 0; CharacterInfo ci;
    foreach (char ch in s) if (font.GetCharacterInfo(ch, out ci, rs, st)) w += ci.advance;
    return w * size / rs;
  }
  // texte posé sur sa ligne de base en (x,y)
  public static void Text(string s, float x, float y, float size, Color col, int align = Left, bool bold = true) {
    if (string.IsNullOrEmpty(s)) return;
    col = A(col); if (col.a <= 0.002f) return;
    int rs = ReqSize(size); var st = bold ? FontStyle.Bold : FontStyle.Normal;
    font.RequestCharactersInTexture(s, rs, st);
    float k = size / rs;
    float w = 0; CharacterInfo ci;
    if (align != Left) { foreach (char ch in s) if (font.GetCharacterInfo(ch, out ci, rs, st)) w += ci.advance; w *= k; }
    float cx = align == Center ? x - w / 2 : align == Right ? x - w : x;
    matFont.mainTexture = font.material.mainTexture;
    Use(matFont);
    foreach (char ch in s) {
      if (!font.GetCharacterInfo(ch, out ci, rs, st)) continue;
      float x0 = cx + ci.minX * k, x1 = cx + ci.maxX * k, yt = y - ci.maxY * k, yb = y - ci.minY * k;
      Vector2 p0 = T(x0, yt), p1 = T(x1, yt), p2 = T(x1, yb), p3 = T(x0, yb);
      VtxUV(p0, ci.uvTopLeft.x, ci.uvTopLeft.y, col); VtxUV(p1, ci.uvTopRight.x, ci.uvTopRight.y, col); VtxUV(p2, ci.uvBottomRight.x, ci.uvBottomRight.y, col);
      VtxUV(p0, ci.uvTopLeft.x, ci.uvTopLeft.y, col); VtxUV(p2, ci.uvBottomRight.x, ci.uvBottomRight.y, col); VtxUV(p3, ci.uvBottomLeft.x, ci.uvBottomLeft.y, col);
      cx += ci.advance * k;
    }
  }
  // texte décoratif (gros, avec contour éventuel)
  public static void TextOutlined(string s, float x, float y, float size, Color fill, int align, Color stroke, float lw) {
    if (lw > 0) {
      float r = lw / 2f;
      for (int a = 0; a < 8; a++) Text(s, x + Mathf.Cos(a * Mathf.PI / 4) * r, y + Mathf.Sin(a * Mathf.PI / 4) * r, size, stroke, align);
    }
    Text(s, x, y, size, fill, align);
  }
  // texte à la ligne automatique ; "\n" sépare des paragraphes (un peu d'espace entre eux). Renvoie le y sous le texte.
  public static float TextWrap(string t, float x, float y, float maxW, float lh, float size, Color c, bool bold = false, int align = Left) {
    float ax = align == Center ? x + maxW / 2 : align == Right ? x + maxW : x;
    foreach (var para in t.Split('\n')) {
      string[] words = para.Split(' '); string line = "";
      foreach (var w in words) {
        string test = line.Length > 0 ? line + " " + w : w;
        if (Measure(test, size, bold) > maxW && line.Length > 0) { Text(line, ax, y, size, c, align, bold); line = w; y += lh; } else line = test;
      }
      if (line.Length > 0) Text(line, ax, y, size, c, align, bold);
      y += lh * 1.35f;
    }
    return y;
  }
}
