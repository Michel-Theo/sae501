// Boucle principale : écrans de la créa (titre, joueurs, options, commandes), compte à rebours, course,
// pause, saisie du nom, écrans de fin, scores (Anatidae + scores locaux) et tutoriel.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static K;

// ---------- entrées de la borne (Input Manager du toolkit Anatidae) + clavier du prototype ----------
public static class Arcade {
  static string P(int i) { return i == 0 ? "P1" : "P2"; }
  static float Ax(string n) { try { return Input.GetAxisRaw(n); } catch (System.Exception) { return 0; } }
  static bool Bt(string n) { try { return Input.GetButton(n); } catch (System.Exception) { return false; } }
  static bool BtD(string n) { try { return Input.GetButtonDown(n); } catch (System.Exception) { return false; } }
  static readonly KeyCode[][] FORMK = { new[] { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 }, new[] { KeyCode.U, KeyCode.I, KeyCode.O, KeyCode.P } };
  // joystick : x droite = +1, y bas = +1 (comme le prototype)
  public static float JX(int i) {
    float v = Ax(P(i) + "_Horizontal");
    if (i == 0) { if (Input.GetKey(KeyCode.Q)) v = -1; } // ZQSD (clavier français)
    return Mathf.Abs(v) > .5f ? Mathf.Sign(v) : 0;
  }
  public static float JY(int i) {
    float v = -Ax(P(i) + "_Vertical");
    if (i == 0 && Input.GetKey(KeyCode.Z)) v = -1;
    return Mathf.Abs(v) > .5f ? Mathf.Sign(v) : 0;
  }
  // Panneau de la borne (scène InputTester du toolkit Anatidae), pour chaque joueur :
  //     joystick    B4 B5 B6    ← rangée du haut
  //                 B1 B2 B3    ← rangée du bas
  // Colonne de gauche (B1 / B4, sous l'index, à côté du joystick) = ACTION.
  // Carré de droite = les 4 formes, dans l'ordre de lecture : grenouille (B5), avion (B6) / bateau (B2), renard (B3).
  public static readonly int[] FORM_BTN = { 5, 6, 2, 3 };
  // vrai si la dernière entrée vient du clavier (1-4, Espace…) : on affiche alors les touches ; sinon le schéma de la borne
  public static bool Keyboard;
  static readonly KeyCode[] KB_KEYS = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.U, KeyCode.I, KeyCode.O, KeyCode.P, KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter };
  static readonly KeyCode[] BORNE_KEYS = { KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.R, KeyCode.T, KeyCode.Y, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5, KeyCode.Keypad6 };
  public static void Poll() {
    if (!Input.anyKeyDown) return;
    foreach (var k in KB_KEYS) if (Input.GetKeyDown(k)) { Keyboard = true; return; }
    foreach (var k in BORNE_KEYS) if (Input.GetKeyDown(k)) { Keyboard = false; return; }
    for (int b = 0; b < 12; b++) if (Input.GetKeyDown(KeyCode.JoystickButton0 + b)) { Keyboard = false; return; }
  }
  public static int FormDown(int i) {
    for (int k = 0; k < 4; k++) if (BtD(P(i) + "_B" + FORM_BTN[k]) || Input.GetKeyDown(FORMK[i][k])) return k;
    return -1;
  }
  public static bool Act(int i) {
    return Bt(P(i) + "_B1") || Bt(P(i) + "_B4") || (i == 0 ? Input.GetKey(KeyCode.Space) : (Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.Keypad0)));
  }
  public static bool ActDown(int i) {
    return BtD(P(i) + "_B1") || BtD(P(i) + "_B4") || (i == 0 ? Input.GetKeyDown(KeyCode.Space) : (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Keypad0)));
  }
  // boutons enfoncés B1..B6 (pour le schéma de l'écran des commandes), clavier compris
  public static bool[] Held(int i) {
    var d = new bool[6]; for (int b = 0; b < 6; b++) d[b] = Bt(P(i) + "_B" + (b + 1));
    for (int k = 0; k < 4; k++) if (Input.GetKey(FORMK[i][k])) d[FORM_BTN[k] - 1] = true;
    if (Act(i)) { d[0] = true; d[3] = true; }
    return d;
  }
  // valider dans les menus : action ou Start
  public static bool OkDown(int i) { return ActDown(i) || BtD(P(i) + "_Start") || (i == 0 && Input.GetKeyDown(KeyCode.Alpha1)); }
  public static bool StartDown(int i) { return BtD(P(i) + "_Start") || (i == 0 && Input.GetKeyDown(KeyCode.X)); }
  public static bool AnyOk() { return OkDown(0) || OkDown(1) || Input.GetKeyDown(KeyCode.Return); }
  // revenir en arrière dans les menus : bouton 2, Échap ou Retour arrière
  public static bool BackDown() { return BtD("P1_B2") || BtD("P2_B2") || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace); }
  public static bool AnyInput() {
    if (AnyOk() || BackDown()) return true;
    for (int i = 0; i < 2; i++) if (JX(i) != 0 || JY(i) != 0 || FormDown(i) >= 0) return true;
    return Input.anyKeyDown;
  }
}

[System.Serializable] public class LocalScore { public string id, name, date; public bool finished, demo; public float time, progress; public int lives, mode; }
[System.Serializable] class LocalScores { public List<LocalScore> a = new List<LocalScore>(); }

public class Main : MonoBehaviour {
  public const string GAME_NAME = "CourseOrigami";
  // repère de joystick pour les menus (fronts + répétition)
  class Nav { public float rep; public int dir; }
  readonly Nav[] navX = { new Nav(), new Nav() }, navY = { new Nav(), new Nav() };
  int[] stickX = new int[2], stickY = new int[2];

  void Awake() {
    Application.targetFrameRate = 60;
    QualitySettings.vSyncCount = 0;
    Anatidae.HighscoreManager.GameName = GAME_NAME;
    Gfx.Init(); Tex.Load(); Art.Build(Tex.heart); Ui.Preload(UiData.Box.Keys);
    Gfx.Prewarm("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'’-–—·/%()×∞−◄►▼▲+#&\"ÀÂÄÇÉÈÊËÎÏÔÖÙÛÜàâäçéèêëîïôöùûüœ");
    if (!GetComponent<Synth>()) gameObject.AddComponent<Synth>();
    G.ReadHuman = ReadHuman;
    G.C = G.BuildCourse(7, new[] { "fire", "water", "wind" });
    G.players = new[] { G.MakePlayer(0, false), G.MakePlayer(1, true) };
    G.mode = Mathf.Clamp(PlayerPrefs.GetInt("origami-mode", 1), 1, 2); G.botLvl = Mathf.Clamp(PlayerPrefs.GetInt("origami-bot", 1), 0, 2); G.infinite = PlayerPrefs.GetInt("origami-inf", 0) == 1;
    G.phase = "title";
    StartCoroutine(Fetch());
  }
  // test : l'adresse ...#fin=victoire|brule|detrempe|dechire ouvre directement l'écran de fin (ajouter &j2 pour la version 2 joueurs)
  void Start() {
    string url = Application.absoluteURL ?? ""; int k = url.IndexOf("fin="); if (k < 0) return;
    string kind = url.Substring(k + 4).Split('&')[0]; if (url.Contains("&j2")) G.mode = 2;
    G.C = G.BuildCourse(9, new[] { "fire", "water", "wind" }); G.players = new[] { G.MakePlayer(0, false), G.MakePlayer(1, G.mode == 1) };
    foreach (var p in G.players) {
      p.x = G.C.finish * .62f; p.time = 61.3f; p.endForm = p.i == 0 ? "grenouille" : "bateau";
      if (kind == "victoire") { p.state = "finished"; p.finishT = 72.45f + p.i * 3; } else { p.state = "out"; p.endBiome = kind == "detrempe" ? "water" : kind == "dechire" ? "wind" : "fire"; }
    }
    G.infinite = true; ShowResults();
  }
  IEnumerator Fetch() { fetching = true; yield return Anatidae.HighscoreManager.FetchHighscores(); fetching = false; }
  bool fetching;

  // ---------- entrées ----------
  void ReadHuman(Player p) {
    if (G.tuto) { // tutoriel : un seul joueur, les deux manettes le pilotent
      p.joyX = Arcade.JX(0) != 0 ? Arcade.JX(0) : Arcade.JX(1); p.joyY = Arcade.JY(0) != 0 ? Arcade.JY(0) : Arcade.JY(1); p.inp.held = Arcade.Act(0) || Arcade.Act(1); return;
    }
    p.joyX = Arcade.JX(p.i); p.joyY = Arcade.JY(p.i); p.inp.held = Arcade.Act(p.i);
  }
  void PollRaceInput() {
    foreach (var p in G.players) {
      if (p.bot != null) continue;
      int f = Arcade.FormDown(p.i); if (f < 0 && G.tuto) f = Arcade.FormDown(1); if (f >= 0) p.inp.form = FORMS[f];
      if (Arcade.ActDown(p.i) || (G.tuto && Arcade.ActDown(1))) p.inp.act = true;
    }
  }
  int NavStep(Nav n, int v, float dt) {
    if (v == 0) { n.dir = 0; return 0; }
    if (n.dir != v) { n.dir = v; n.rep = .35f; return v; }
    n.rep -= dt; if (n.rep <= 0) { n.rep = .11f; return v; }
    return 0;
  }
  void PollNav(float dt) {
    for (int i = 0; i < 2; i++) {
      int jx = (int)Arcade.JX(i), jy = (int)Arcade.JY(i);
      if (i == 0) { if (Input.GetKey(KeyCode.LeftArrow)) jx = -1; if (Input.GetKey(KeyCode.RightArrow)) jx = 1; if (Input.GetKey(KeyCode.UpArrow)) jy = -1; if (Input.GetKey(KeyCode.DownArrow)) jy = 1; }
      stickX[i] = NavStep(navX[i], jx, dt); stickY[i] = NavStep(navY[i], jy, dt);
    }
  }
  int DX() { return stickX[0] != 0 ? stickX[0] : stickX[1]; }
  int DY() { return stickY[0] != 0 ? stickY[0] : stickY[1]; }
  static void Snd(string n) { if (Synth.I) Synth.I.Play(n); }

  // ---------- flux ----------
  public static bool READY = true;
  float phaseT; // temps passé dans l'écran courant (évite de valider deux écrans d'un coup)
  void Go(string ph) { G.phase = ph; phaseT = 0; }
  void StartRace() {
    G.tuto = false; G.infinite = PlayerPrefs.GetInt("origami-inf", 0) == 1;
    if (Synth.I) { Synth.I.musicOn = true; }
    G.C = G.BuildCourse((long)(Random.value * 1e9), G.Shuffle(new[] { "fire", "water", "wind" }, Rnd));
    G.players = new[] { G.MakePlayer(0, false), G.MakePlayer(1, G.mode == 1) };
    foreach (var p in G.players) G.EnterMG(p, true);
    // test : l'adresse ...#mg=paquets démarre directement à cette épreuve
    string url = Application.absoluteURL ?? ""; int ui = url.IndexOf("mg=");
    if (ui >= 0) {
      string id = url.Substring(ui + 3).Split('&')[0]; int k = G.C.mgs.FindIndex(q => q.id == id);
      if (k >= 0) foreach (var p in G.players) { p.mg = k; p.x = G.C.mgs[k].x0 + 90; p.camX = p.x; p.tx = p.x - TH_MAX; G.EnterMG(p, true); }
    }
    Go("count"); G.count = 3; G.endT = 0; G.paused = false;
    foreach (var p in G.players) { var mp = G.CurMG(p); G.SetBanner(p, FLabel(mp.form).ToUpper() + " !", mp.name + " · " + G.CtrlTxt(p, mp.ctrl), 3.4f, Gfx.Hex("#ffde59")); }
    if (Synth.I) Synth.I.biome = G.C.order[0];
  }
  void ToTitle() {
    G.tuto = false; G.infinite = PlayerPrefs.GetInt("origami-inf", 0) == 1;
    Go("title"); G.paused = false; lesson = null; if (Synth.I) Synth.I.musicOn = false; neQ.Clear(); neCur = null; idleT = 0; StartCoroutine(Fetch());
  }

  // ---------- boucle ----------
  float qAcc; int qN; int qLevel;
  static readonly HashSet<string> MENUS = new HashSet<string> { "title", "players", "options", "controls", "scores", "name", "results", "bravo" };
  void Update() {
    float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
    G.t += dt; phaseT += dt; if (G.slowT > 0) G.slowT -= dt; float sdt = G.slowT > 0 ? dt * .3f : dt;
    Arcade.Poll(); PollNav(dt);
    if (Input.GetKeyDown(KeyCode.M) && Synth.I) Synth.I.SetMute(!Synth.I.muted);
    if (MENUS.Contains(G.phase)) {
      if (phaseT < .2f) return;
      switch (G.phase) {
        case "title": TitleInput(dt); break;
        case "players": PlayersInput(); break;
        case "options": OptionsInput(); break;
        case "controls": ControlsInput(); break;
        case "scores": ScoresInput(); break;
        case "name": NameInput(dt); break;
        case "results": ResultsInput(dt); break;
        case "bravo": BravoInput(); break;
      }
      return;
    }
    if ((Arcade.StartDown(0) || Arcade.StartDown(1) || Input.GetKeyDown(KeyCode.Escape)) && (G.phase == "run" || G.phase == "count") && lesson == null) { G.paused = !G.paused; pauseRow = 0; if (Synth.I) Synth.I.musicOn = !G.paused; return; }
    if (G.paused) { PauseInput(); return; }
    if (G.tuto && TutoUpdate(dt)) return;
    PollRaceInput();
    if (G.phase == "count") {
      int prev = Mathf.CeilToInt(G.count); G.count -= dt; int n = Mathf.CeilToInt(G.count);
      if (n != prev && n > 0) Snd("tick");
      if (G.count <= 0 && prev > 0) { Snd("go"); foreach (var p in G.players) { p.shake = .35f; p.sx = .7f; p.sy = 1.35f; } }
      if (G.count <= -.6f) Go("run");
      if (G.count <= 0) G.StepPlayers(dt);
      else foreach (var p in G.players) { if (p.bot == null) ReadHuman(p); p.inp.act = false; if (p.inp.form != null) { G.TryForm(p, p.inp.form); p.inp.form = null; } }
    } else if (G.phase == "run") {
      G.StepPlayers(sdt); WatchQ(dt);
      var P = G.players;
      if (G.tuto) { if (P[0].state == "finished") { G.endT += dt; if (G.endT > 1.6f) { Go("bravo"); bravoRow = 0; if (Synth.I) { Synth.I.musicOn = false; Synth.I.Check(0); } } } }
      else if (P.All(p => p.state == "finished" || p.state == "out") || (G.mode == 1 && (P[0].state == "out" || P[0].state == "finished") && P[1].state != "run")) { G.endT += dt; if (G.endT > 2.2f) ShowResults(); }
      else if (G.mode == 1 && P[0].state != "run" && P[0].state != "dead" && P[0].state != "trans") { G.endT += dt; if (G.endT > 4) ShowResults(); }
    }
    foreach (var p in G.players) {
      var cm = G.CurMG(p); float ty = p.state == "run" && cm.id == "couloir" ? 0 : Mathf.Max(0, (p.y - 140) * .65f);
      p.camY = Lerp(p.camY, ty, Mathf.Min(1, dt * 5)); if (p.state != "trans") p.camX = Lerp(p.camX, p.x, Mathf.Min(1, dt * 10));
    }
    var hum = G.players.Where(p => p.bot == null).ToArray(); bool panic = hum.Any(p => p.lives == 1 && p.state == "run" && !G.infinite);
    if (Synth.I) {
      Synth.I.bpm = Lerp(Synth.I.bpm, panic ? 172 : 132, Mathf.Min(1, dt * 2));
      foreach (var p in hum) if (p.lives == 1 && p.state == "run" && !G.infinite) { p.beatT -= dt; if (p.beatT <= 0) { p.beatT = .62f; Synth.I.Play("beat"); } }
      var lead = hum.Length > 0 ? hum[0] : G.players[0]; Synth.I.biome = G.BiomeAtX(lead.x).id;
    }
  }
  // qualité automatique : si la borne n'arrive plus à suivre, on passe à 30 images/s puis on allège le décor
  void WatchQ(float dt) {
    if (qLevel >= 2) return; qAcc += dt; qN++;
    if (qAcc >= 2) { float ms = qAcc / qN * 1000; qAcc = 0; qN = 0; if (ms > 24) { qLevel++; if (qLevel == 1) Application.targetFrameRate = 30; else G.lite = true; } }
  }

  // ---------- écran titre ----------
  int titleRow; float idleT; bool attract;
  void TitleInput(float dt) {
    idleT += dt; if (Arcade.AnyInput()) idleT = 0;
    int dx = DX() != 0 ? DX() : DY(); if (dx != 0) { int r = Mathf.Clamp(titleRow + dx, 0, 1); if (r != titleRow) { titleRow = r; Snd("tick"); } }
    if (Arcade.AnyOk()) { Snd("fold"); if (titleRow == 0) { Go("players"); } else StartTuto(); return; }
    if (idleT > 25) { idleT = 0; attract = true; Go("scores"); } // écran d'attente : les meilleurs scores
  }
  // ---------- nombre de joueurs ----------
  void PlayersInput() {
    int dx = DX(); if (dx != 0) { int m = Mathf.Clamp(G.mode + dx, 1, 2); if (m != G.mode) { G.mode = m; SavePrefs(); Snd("fold"); } }
    if (Arcade.BackDown()) { Snd("tick"); Go("title"); return; }
    if (Arcade.AnyOk()) { Snd("fold"); optRow = G.mode == 1 ? 0 : 1; Go("options"); }
  }
  // ---------- options : 0 niveau du bot (1 joueur), 1 vies, 2 continuer ----------
  int optRow; float optPick;
  void SavePrefs() { PlayerPrefs.SetInt("origami-mode", G.mode); PlayerPrefs.SetInt("origami-bot", G.botLvl); PlayerPrefs.SetInt("origami-inf", G.infinite ? 1 : 0); PlayerPrefs.Save(); }
  void OptionsInput() {
    int dy = DY(), dx = DX(), first = G.mode == 1 ? 0 : 1;
    if (dy != 0) { int r = Mathf.Clamp(optRow + dy, first, 2); if (r != optRow) { optRow = r; Snd("tick"); } }
    if (dx != 0 && optRow < 2) {
      if (optRow == 0) { int v = Mathf.Clamp(G.botLvl + dx, 0, 2); if (v != G.botLvl) { G.botLvl = v; optPick = .25f; Snd("fold"); } }
      else { bool v = dx > 0; if (v != G.infinite) { G.infinite = v; optPick = .25f; Snd("fold"); } }
      SavePrefs();
    }
    if (Arcade.BackDown()) { Snd("tick"); Go("players"); return; }
    if (Arcade.AnyOk()) { if (optRow == 2) { Snd("fold"); ctrlRow = 1; Go("controls"); } else { optRow++; Snd("tick"); } }
  }
  // ---------- commandes : RETOUR / C'EST PARTI ----------
  int ctrlRow = 1;
  void ControlsInput() {
    int dx = DX(); if (dx != 0) { int r = Mathf.Clamp(ctrlRow + dx, 0, 1); if (r != ctrlRow) { ctrlRow = r; Snd("tick"); } }
    if (Arcade.BackDown()) { Snd("tick"); Go("options"); return; }
    if (Arcade.StartDown(0) || Arcade.StartDown(1)) { if (READY) StartRace(); return; }
    if (Arcade.AnyOk()) { if (ctrlRow == 1) { if (READY) StartRace(); } else { Snd("tick"); Go("options"); } }
  }
  // ---------- scores ----------
  void ScoresInput() {
    if (attract) { if (Arcade.AnyInput() || phaseT > 14) { attract = false; Go("title"); idleT = 0; } return; }
    if (Arcade.AnyOk() || Arcade.BackDown() || phaseT > 40) { Snd("tick"); Go("title"); idleT = 0; }
  }

  int pauseRow;
  void PauseInput() {
    int dy = DY(); if (dy != 0) { int r = Mathf.Clamp(pauseRow + dy, 0, 2); if (r != pauseRow) { pauseRow = r; Snd("tick"); } }
    if (Arcade.ActDown(0) || Arcade.ActDown(1) || Arcade.OkDown(0) || Arcade.OkDown(1) || Input.GetKeyDown(KeyCode.Return)) {
      if (pauseRow == 0) { G.paused = false; if (Synth.I) Synth.I.musicOn = true; }
      else if (pauseRow == 1) { G.paused = false; if (G.tuto) StartTuto(); else StartRace(); }
      else ToTitle();
    }
  }

  // ---------- scores ----------
  const string SKEY = "origami-scores-v1";
  List<LocalScore> LoadScores() { try { var j = PlayerPrefs.GetString(SKEY, ""); if (j == "") return new List<LocalScore>(); return JsonUtility.FromJson<LocalScores>(j).a ?? new List<LocalScore>(); } catch (System.Exception) { return new List<LocalScore>(); } }
  void SaveScores(List<LocalScore> a) { try { PlayerPrefs.SetString(SKEY, JsonUtility.ToJson(new LocalScores { a = a })); PlayerPrefs.Save(); } catch (System.Exception) { } }
  static int Cmp(LocalScore a, LocalScore b) {
    if (a.demo != b.demo) return a.demo ? 1 : -1; if (a.finished != b.finished) return a.finished ? -1 : 1;
    if (a.finished) return a.time.CompareTo(b.time); return b.progress.CompareTo(a.progress);
  }
  void AddScore(LocalScore s) { var a = LoadScores(); a.Add(s); a.Sort(Cmp); if (a.Count > 200) a.RemoveRange(200, a.Count - 200); SaveScores(a); }
  // score Anatidae (plus grand = meilleur) : arrivée = 100000 − centièmes, sinon progression en dix-millièmes
  public static int ArcadeScore(bool finished, float time, float progress) { return finished ? Mathf.Max(10001, 100000 - Mathf.RoundToInt(time * 100)) : Mathf.Clamp(Mathf.RoundToInt(progress * 10000), 0, 10000); }
  public static string ScoreText(int s) { return s > 10000 ? Fmt((100000 - s) / 100f) : "Déchiré · " + Mathf.RoundToInt(s / 100f) + " %"; }

  // ---------- saisie du nom (3 lettres, au joystick du joueur concerné) ----------
  const string CHARS = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-"; const int NLEN = 3;
  readonly Queue<Player> neQ = new Queue<Player>();
  Player neCur; char[] neChars = new char[NLEN]; int nePos; Player[] nePs; readonly List<string> neIds = new List<string>(); readonly List<string> sentKeys = new List<string>();
  void ShowResults() {
    if (G.phase == "results" || G.phase == "name") return; if (Synth.I) Synth.I.musicOn = false;
    nePs = G.players.OrderBy(p => p.state == "finished" ? 0 : 1).ThenBy(p => p.state == "finished" ? p.finishT : -p.x).ToArray();
    neIds.Clear(); sentKeys.Clear(); neQ.Clear();
    // vies infinies : course d'entraînement, pas de nom ni de score
    if (!G.infinite) foreach (var p in G.players) if (p.bot == null) neQ.Enqueue(p);
    NextName();
  }
  void NextName() {
    if (neQ.Count == 0) { neCur = null; Go("results"); resRow = 0; if (Synth.I && G.players.Any(p => p.bot == null && p.state == "finished")) Synth.I.Check(0); return; }
    Go("name"); neCur = neQ.Dequeue(); string last = PlayerPrefs.GetString("origami-name-" + neCur.i, "").ToUpper();
    for (int k = 0; k < NLEN; k++) { char c = k < last.Length ? last[k] : 'A'; neChars[k] = CHARS.IndexOf(c) >= 0 ? c : 'A'; }
    nePos = last.Trim().Length > 0 ? NLEN : 0;
  }
  void NameInput(float dt) {
    if (neCur == null) return; int i = neCur.i;
    if (stickY[i] != 0 && nePos < NLEN) { int ci = CHARS.IndexOf(neChars[nePos]); neChars[nePos] = CHARS[(ci - stickY[i] + CHARS.Length) % CHARS.Length]; Snd("tick"); }
    if (stickX[i] != 0) nePos = Mathf.Clamp(nePos + stickX[i], 0, NLEN);
    // clavier : taper directement les lettres
    foreach (char ch in Input.inputString) { char u = char.ToUpperInvariant(ch); if (CHARS.IndexOf(u) >= 0 && nePos < NLEN) { neChars[nePos] = u; nePos = Mathf.Min(nePos + 1, NLEN); } else if (ch == '\b' && nePos > 0) nePos--; }
    bool ok = Arcade.ActDown(i) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || (i == 0 ? Input.GetButtonDown("P1_B1") : Input.GetButtonDown("P2_B1"));
    if (Arcade.StartDown(i)) NeConfirm();
    else if (ok) { if (nePos >= NLEN) NeConfirm(); else nePos++; }
  }
  void NeConfirm() {
    var p = neCur; if (p == null) return; string name = new string(neChars).Trim(); if (name == "") name = "J" + (p.i + 1);
    PlayerPrefs.SetString("origami-name-" + p.i, name);
    var s = new LocalScore { id = System.DateTime.Now.Ticks.ToString("x") + Random.Range(0, 9999), name = name, finished = p.state == "finished", time = p.state == "finished" ? p.finishT : 0,
      progress = Clamp(p.x / G.C.finish, 0, 1), lives = p.lives, mode = G.mode, demo = G.infinite, date = System.DateTime.Now.ToString("yyyy-MM-dd") };
    AddScore(s); neIds.Add(s.id); p.entry = name; if (Synth.I) Synth.I.Check(2);
    // score envoyé à la borne (pas en vies infinies)
    if (!G.infinite) { int sc = ArcadeScore(s.finished, s.time, s.progress); sentKeys.Add(name + "|" + sc); StartCoroutine(Submit(name, sc)); }
    NextName();
  }
  IEnumerator Submit(string name, int score) { fetching = true; yield return Anatidae.HighscoreManager.SetHighscore(name, score); fetching = false; }

  // ---------- écrans de fin ----------
  int resRow;
  Player[] Humans() { return G.players.Where(p => p.bot == null).ToArray(); }
  static string EndKind(Player p) { return p.state == "finished" ? "victoire" : p.endBiome == "water" ? "detrempe" : p.endBiome == "wind" ? "dechire" : "brule"; }
  string[] ResButtons() {
    var h = Humans(); if (h.Length > 1) return new[] { "rejouer", "menu" };
    return h[0].state == "finished" ? new[] { "rejouer", "scores" } : new[] { "reessayer", "menu" };
  }
  void ResultsInput(float dt) {
    int dx = DX(); if (dx != 0) { int r = Mathf.Clamp(resRow + dx, 0, 1); if (r != resRow) { resRow = r; Snd("tick"); } }
    if (phaseT < .6f) return;
    if (Arcade.BackDown() || phaseT > 60) { ToTitle(); return; }
    if (Arcade.AnyOk()) {
      string b = ResButtons()[resRow];
      if (b == "rejouer" || b == "reessayer") StartRace(); else if (b == "scores") { attract = false; Go("scores"); } else ToTitle();
    }
  }

  // ---------- tutoriel ----------
  string lesson; float lessonT; readonly HashSet<string> seen = new HashSet<string>(); bool sawDeath; int bravoRow;
  void StartTuto() {
    G.tuto = true; G.infinite = true; G.introDone = false; G.tutoJump = false; G.tutoTried.Clear(); seen.Clear(); sawDeath = false;
    G.C = G.BuildCourse(4242, new[] { "fire", "water", "wind" }, true);
    var p = G.MakePlayer(0, false); p.name = "TOI"; G.players = new[] { p }; G.EnterMG(p, true);
    Go("run"); G.count = 0; G.endT = 0; G.paused = false; if (Synth.I) { Synth.I.musicOn = true; Synth.I.biome = "fire"; }
    OpenLesson("bienvenue");
  }
  void OpenLesson(string id) { lesson = id; lessonT = 0; seen.Add(id); Snd("fold"); }
  // renvoie vrai quand la course est figée par une fiche de leçon
  bool TutoUpdate(float dt) {
    var p = G.players[0];
    if (lesson != null) {
      lessonT += dt;
      if (lessonT > .45f && (Arcade.AnyOk() || Arcade.StartDown(0) || Arcade.StartDown(1))) {
        Snd("fold"); string was = lesson; lesson = null;
        p.tx = Mathf.Min(p.tx, p.x - TH_MAX); p.inp.act = false; p.inp.form = null;
        if (was == "bienvenue") OpenLesson("intro");
      }
      return true;
    }
    var m = G.CurMG(p);
    if (!G.introDone && G.tutoTried.Count >= 4 && G.tutoJump) {
      G.introDone = true; G.SetBanner(p, "PARFAIT !", "Le passage est ouvert : file vers le drapeau", 2.6f, Gfx.Hex("#9dff8a")); if (Synth.I) Synth.I.Check(1);
    }
    if (p.state == "dead") sawDeath = true;
    if (p.state == "trans" && !seen.Contains("trans")) { OpenLesson("trans"); return true; }
    if (p.state == "run" && sawDeath && !seen.Contains("mort")) { OpenLesson("mort"); return true; }
    if (p.state == "run" && !seen.Contains(m.id)) { OpenLesson(m.id); return true; }
    return false;
  }
  void BravoInput() {
    int dx = DX(); if (dx != 0) { int r = Mathf.Clamp(bravoRow + dx, 0, 1); if (r != bravoRow) { bravoRow = r; Snd("tick"); } }
    if (phaseT < .6f) return;
    if (Arcade.BackDown()) { ToTitle(); return; }
    if (Arcade.AnyOk()) { G.tuto = false; G.infinite = PlayerPrefs.GetInt("origami-inf", 0) == 1; Snd("fold"); if (bravoRow == 0) Go("players"); else ToTitle(); }
  }
  // fiches du tutoriel : titre, forme montrée (ou null), texte
  static readonly Dictionary<string, string[]> LESSONS = new Dictionary<string, string[]> {
    { "bienvenue", new[] { "BIENVENUE !", null, "Tu es un origami lancé dans une course folle à travers 3 zones : le volcan, l’océan et la tempête.\nUne menace te poursuit (la lave, le tsunami, la tornade). Si elle te rattrape, tu perds une vie et tu repars du dernier drapeau.\nChaque épreuve demande une forme : dans la bonne forme, tu vas plus vite que la menace.\nIci tes vies sont infinies : prends le temps d’apprendre !" } },
    { "intro", new[] { "ÉCHAUFFEMENT", "renard", "À la borne, les 4 boutons de droite plient ton origami : en haut grenouille et avion, en bas bateau et renard.\nLes 2 boutons rouges de gauche, à côté du joystick, sont les boutons ACTION : sauter, monter, pagayer…\n(Au clavier : 1 à 4 et Espace.)\nEssaie les 4 formes et fais un saut : le passage s’ouvrira." } },
    { "gouffre", new[] { "GOUFFRE DE LAVE", "avion", "À partir d’ici, chaque épreuve n’accepte QUE sa forme : les autres sont cadenassées. La bulle au-dessus de toi et la carte dorée en bas à droite montrent laquelle prendre. Une fois pliée, tu restes dans cette forme jusqu’au drapeau.\nEn AVION : maintiens ACTION pour monter (ton souffle se vide, il se recharge au sol et dans les colonnes d’air chaud), joystick bas pour descendre. Évite les jets de flammes !" } },
    { "riviere", new[] { "RIVIÈRE DE LAVE", "grenouille", "En GRENOUILLE : un appui sur ACTION = un bond vers la pierre suivante.\nLes pierres s’enfoncent dans la lave à tour de rôle. Saute quand le repère au-dessus de la pierre est VERT ; s’il est orange, attends.\nUne pierre qui tremble va couler : ne reste pas dessus !" } },
    { "pluie", new[] { "PLUIE DE FEU", "renard", "En RENARD : des boules de feu tombent du ciel et leur point de chute est marqué au sol.\nJoystick haut / bas pour changer de couloir et esquiver les zones marquées et les flaques de lave." } },
    { "tourbillon", new[] { "TOURBILLON", "bateau", "En BATEAU : le courant t’aspire vers le fond.\nMartèle ACTION le plus vite possible pour pagayer et t’arracher au tourbillon." } },
    { "nenuphars", new[] { "NÉNUPHARS", "grenouille", "En GRENOUILLE : vise un nénuphar sec (vert clair) avec le joystick haut / bas, puis ACTION pour sauter.\nLes nénuphars sombres sont imbibés d’eau : ils coulent sous ton poids !" } },
    { "paquets", new[] { "PAQUETS DE MER", "bateau", "En BATEAU : des trombes d’eau s’abattent sur toi (un « ! » prévient juste avant).\nSecoue le joystick gauche / droite pour écoper avant que le bateau ne soit rempli." } },
    { "couloir", new[] { "COULOIR DE VENT", "avion", "En AVION : le vent souffle fort et projette des débris.\nJoystick haut / bas pour les esquiver, et passe dans les anneaux pour recharger ton souffle." } },
    { "crete", new[] { "CRÊTE ÉTROITE", "renard", "En RENARD sur la crête : quand « RAFALE ! » s’affiche, martèle ACTION pour t’agripper, sinon le vent t’emporte." } },
    { "debris", new[] { "DÉBRIS RASANTS", "grenouille", "En GRENOUILLE : des débris rasent le sol.\nMaintiens ACTION pour t’aplatir sous ceux qui volent, relâche pour sauter par-dessus ceux qui roulent au sol." } },
    { "mort", new[] { "AÏE !", null, "Quand la menace te rattrape ou que tu tombes, tu perds une vie et tu repars du dernier drapeau.\nEn course, tu as 3 vies (ou des vies infinies si tu le choisis dans les options)." } },
    { "trans", new[] { "CHANGEMENT DE ZONE", "avion", "Entre deux zones, ton origami plane tout seul.\nRegarde la fiche qui s’affiche : elle annonce la prochaine épreuve et la forme à prendre." } },
  };

  // ---------- rendu ----------
  void OnPostRender() {
    Gfx.BeginFrame();
    try {
      if (MENUS.Contains(G.phase)) {
        Gfx.ResetAll(); Gfx.Clip(0, 0, W, H); Gfx.FillRect(0, 0, W, H, X("#1a0d0a"));
        switch (G.phase) {
          case "title": DrawTitle(); break;
          case "players": DrawPlayers(); break;
          case "options": DrawOptions(); break;
          case "controls": DrawControls(); break;
          case "scores": DrawScores(); break;
          case "name": DrawName(); break;
          case "results": DrawResults(); break;
          case "bravo": DrawBravo(); break;
        }
      } else {
        Rd.DrawView(G.players[0], 0); Rd.ProgressBand();
        if (G.tuto) DrawCoach(); else Rd.DrawView(G.players[1], VH + BAND);
        Gfx.ResetAll(); Gfx.Clip(0, 0, W, H);
        if (G.phase == "count") DrawCount();
        if (G.tuto && lesson != null) DrawLesson();
        if (G.paused) DrawPause();
      }
    } catch (System.Exception e) { Debug.LogException(e); }
    Gfx.EndFrame();
  }
  static Color X(string h) { return Gfx.Hex(h); }
  static readonly Color PAPER = Gfx.Hex("#efe3c8"), INK = Gfx.Hex("#140b09"), RED = Gfx.Hex("#8e1b12"), BROWN = Gfx.Hex("#4a3426"), GOLD = Gfx.Hex("#ffde59"), MUTED = Gfx.Hex("#bfb194"), ORANGE = Gfx.Hex("#e5641e");
  static void Hint(string s, float y = 704) { Gfx.Text(s, 641, y + 1, 14, Gfx.Rgba(0, 0, 0, .6f), Gfx.Center, false); Gfx.Text(s, 640, y, 14, PAPER, Gfx.Center, false); }
  static void Sprite(string form, float x, float y, float s, string skin = "J1") { int[] c; if (AssetData.Sprites.TryGetValue(skin + "/" + form + "/pose/" + Rd.BASE[form], out c)) Rd.Blit(c, form, x, y + (form == "avion" ? -20 * s : 0), s); }

  void DrawTitle() {
    Ui.Draw("bg_titre");
    Ui.Btn("jouer", titleRow == 0, 470, 621); Ui.Btn("tutoriel", titleRow == 1, 810, 621);
    Hint("Joystick ◄ ► : choisir  ·  ACTION / START : valider", 694);
  }
  void DrawPlayers() {
    Ui.Draw(G.mode == 1 ? "bg_joueurs1" : "bg_joueurs2");
    float cx = G.mode == 1 ? 401 : 880, b = Mathf.Abs(Mathf.Sin(G.t * 6));
    Gfx.Poly(new[] { cx - 16, 182 - b * 6, cx + 16, 182 - b * 6, cx, 200 - b * 6 }, RED);
    Ui.Steps(0, 3); Gfx.Text("◄ ► choisir · ACTION valider · bouton bas-milieu / Échap : retour", 30, 706, 13, Gfx.WithA(PAPER, .8f), Gfx.Left, false);
  }
  static readonly string[] BOT_DESC = { "Le bot hésite et rate souvent : idéal pour découvrir.", "Un adversaire honnête qui fait quelques erreurs.", "Rapide et précis : il faudra une course parfaite !" };
  void DrawOptions() {
    optPick = Mathf.Max(0, optPick - Time.unscaledDeltaTime);
    Ui.Draw("bg_options");
    bool one = G.mode == 1; float y0 = one ? 232 : 300;
    if (one) OptRow(0, y0, "txt_bot", new[] { "facile", "normal", "difficile" }, G.botLvl, 196, BOT_DESC[G.botLvl]);
    OptRow(1, one ? y0 + 150 : y0, "txt_vies", new[] { "limitees", "infinies" }, G.infinite ? 1 : 0, 250,
      G.infinite ? "Vies infinies : course d’entraînement, le score n’est pas enregistré." : "3 vies : si la menace te rattrape 3 fois, la course s’arrête.");
    Ui.Btn("continuer", optRow == 2, 640, 576);
    Ui.Steps(1, 3); Gfx.Text("▲ ▼ ligne · ◄ ► changer · ACTION valider · bouton bas-milieu / Échap : retour", 30, 706, 13, Gfx.WithA(PAPER, .8f), Gfx.Left, false);
  }
  void OptRow(int r, float y, string label, string[] ids, int sel, float chipW, string desc) {
    bool on = optRow == r;
    if (on) { Gfx.FillRect(170, y - 50, 940, 128, Gfx.Rgba(142, 27, 18, .07f)); Gfx.Poly(new[] { 182f, y - 12, 182, y + 12, 200, y }, RED); }
    var ls = Ui.Size(label); Ui.DrawC(label, 640, y - 30);
    float gap = 18, tot = ids.Length * chipW + (ids.Length - 1) * gap, x0 = 640 - tot / 2 + chipW / 2;
    for (int i = 0; i < ids.Length; i++) {
      bool s = i == sel; float lift = s && on ? 2 + optPick * 14 : 0;
      Ui.DrawC("btn_" + ids[i] + (s ? "_on" : "_off"), x0 + i * (chipW + gap), y + 16 - lift, s && on ? 1 + .02f * Mathf.Sin(G.t * 6) : 1);
    }
    Gfx.Text(desc, 640, y + 66, 15, BROWN, Gfx.Center, false);
  }
  void DrawControls() {
    Ui.Draw("bg_touches");
    Ui.Btn("retour", ctrlRow == 0, 245, 601); Ui.Btn("parti", ctrlRow == 1, 1000, 601);
    // à la borne : schéma du panneau, les boutons s'allument quand on appuie (pour vérifier sur la borne)
    var h0 = Arcade.Held(0); var h1 = Arcade.Held(1); var hd = new bool[6]; for (int b = 0; b < 6; b++) hd[b] = h0[b] || h1[b];
    Rd.Panel(482, 586, 42, 17, -1, false, true, true, "J1", hd);
    Gfx.Text("À LA BORNE", 604, 584, 14, RED, Gfx.Left); Gfx.Text("Rouges : ACTION", 604, 605, 15, BROWN, Gfx.Left, false); Gfx.Text("Les 4 autres : les formes", 604, 625, 15, BROWN, Gfx.Left, false); Gfx.Text("START : pause", 604, 645, 15, BROWN, Gfx.Left, false);
    Ui.Steps(2, 3); Gfx.Text("◄ ► choisir · ACTION valider · bouton bas-milieu / Échap : retour", 30, 706, 13, Gfx.WithA(PAPER, .8f), Gfx.Left, false);
  }
  void DrawScores() {
    Ui.Draw("bg_scores"); DrawBoard(170, 160, 700, 440, neIds); AvisQr(1010, 400, 4.5f);
    Hint(attract ? "Appuie sur un bouton pour jouer !" : "ACTION : retour au menu", 694);
  }
  // tableau des scores sur le papier (borne Anatidae si disponible, sinon scores de cette machine)
  void DrawBoard(float x, float y, float w, float h, List<string> hl) {
    var hs = Anatidae.HighscoreManager.HasFetchedHighscores ? Anatidae.HighscoreManager.Highscores : null;
    float ry = y + 30; int maxR = 10; float rh = (h - 20) / maxR;
    Gfx.Text(hs != null ? "Borne Anatidae" : fetching ? "Connexion à la borne…" : "Scores de cette machine", x + w, y + h + 22, 12, BROWN, Gfx.Right, false);
    if (hs != null) {
      var rows = hs.OrderByDescending(e => e.score).Take(maxR).ToList();
      if (rows.Count == 0) Gfx.Text("Aucun score pour l’instant. Sois le premier !", x + w / 2, ry + 40, 20, BROWN, Gfx.Center, false);
      for (int i = 0; i < rows.Count; i++) {
        bool me = sentKeys.Contains(rows[i].name + "|" + rows[i].score); BoardRow(x, ry, w, rh, i, rows[i].name, ScoreText(rows[i].score), me); ry += rh;
      }
      return;
    }
    var a = LoadScores().Take(maxR).ToList();
    if (a.Count == 0) Gfx.Text("Aucun score pour l’instant. Termine une course pour inscrire le premier nom !", x + w / 2, ry + 40, 18, BROWN, Gfx.Center, false);
    for (int i = 0; i < a.Count; i++) {
      var s = a[i]; BoardRow(x, ry, w, rh, i, s.name + (s.demo ? " ∞" : ""), s.finished ? Fmt(s.time) : "Déchiré · " + Mathf.RoundToInt(s.progress * 100) + " %", hl != null && hl.Contains(s.id)); ry += rh;
    }
  }
  void BoardRow(float x, float y, float w, float rh, int i, string name, string val, bool me) {
    if (me) Gfx.FillRect(x - 10, y - rh * .62f, w + 20, rh * .9f, Gfx.Rgba(255, 222, 89, .45f));
    else if (i % 2 == 0) Gfx.FillRect(x - 10, y - rh * .62f, w + 20, rh * .9f, Gfx.Rgba(120, 80, 40, .06f));
    Gfx.Text((i + 1).ToString(), x + 20, y, 20, i == 0 ? RED : BROWN, Gfx.Center); Gfx.Text(name, x + 70, y, 22, INK); Gfx.Text(val, x + w - 10, y, 20, INK, Gfx.Right);
  }
  void DrawName() {
    Ui.Draw("bg_nom"); var p = neCur; if (p == null) return;
    int i = System.Array.IndexOf(nePs, p); string kind = EndKind(p);
    Gfx.Text(p.name, 640, 196, 30, p.col.tag, Gfx.Center);
    string sub = p.state == "finished" ? (i == 0 ? "1er" : (i + 1) + "e") + " · " + Fmt(p.finishT) : "Déchiré à " + Mathf.RoundToInt(Clamp(p.x / G.C.finish, 0, 1) * 100) + " % du parcours";
    Gfx.Text(sub, 640, 230, 20, BROWN, Gfx.Center, false);
    for (int k = 0; k <= NLEN; k++) {
      float w = k == NLEN ? 130 : 96, sx = 640 - 220 + k * 116 - (k == NLEN ? 0 : 0), sy = 290; bool on = nePos == k;
      Gfx.FillRect(sx + 4, sy + 6, w, 116, Gfx.Rgba(0, 0, 0, .18f)); Gfx.FillRect(sx, sy, w, 116, on ? RED : Gfx.Hex("#e2d2ae"));
      if (!on) Gfx.StrokeRect(sx, sy, w, 116, INK, 2.5f);
      if (k < NLEN) {
        Gfx.Text(neChars[k].ToString(), sx + w / 2, sy + 82, 64, on ? PAPER : INK, Gfx.Center);
        if (on) { float b = Mathf.Abs(Mathf.Sin(G.t * 6)) * 4; Gfx.Text("▲", sx + w / 2, sy - 10 - b, 20, RED, Gfx.Center); Gfx.Text("▼", sx + w / 2, sy + 142 + b, 20, RED, Gfx.Center); }
      } else Gfx.Text("OK", sx + w / 2, sy + 74, 40, on ? PAPER : INK, Gfx.Center);
    }
    Gfx.Text("Joystick ▲ ▼ : lettre  ·  ◄ ► : case  ·  ACTION : valider", 640, 520, 16, BROWN, Gfx.Center, false);
    if (G.mode == 2) Gfx.Text("C’est au tour de " + (p.i == 0 ? "J1 (manette de gauche)" : "J2 (manette de droite)"), 640, 556, 16, p.col.tag, Gfx.Center);
  }
  // écran de fin d'un joueur (coordonnées de la maquette 1280×720)
  void DrawEnd(Player p) {
    string kind = EndKind(p); Ui.Draw("fin_" + kind);
    string form = FORMS.Contains(p.endForm) ? p.endForm : "renard";
    Ui.Draw("perso_" + kind + "_" + form + "_" + (p.i == 0 ? "J1" : "J2"));
    if (kind == "victoire") {
      int rank = System.Array.IndexOf(nePs, p);
      Val(Fmt(p.finishT), 450); Val(G.infinite ? "∞" : p.lives.ToString(), 640); Val(rank == 0 ? "1er" : (rank + 1) + "e", 830);
    } else { Val(Mathf.RoundToInt(Clamp(p.x / G.C.finish, 0, 1) * 100) + " %", 500); Val(Fmt(p.time), 780); }
    if (G.mode == 2) { Gfx.FillRect(300, 96, 150, 38, p.col.tag); Gfx.Text(p.entry ?? p.name, 375, 123, 20, Color.white, Gfx.Center); }
  }
  static void Val(string s, float cx) { Gfx.Text(s, cx, 522, 26, INK, Gfx.Center); }
  // QR code vers la page d'avis https://mmi24f05.mmi-troyes.fr/origami/avis/ (version 3-L, généré hors ligne et relu pour vérification)
  static readonly string[] QR_AVIS = {
    "11111110001011001001101111111",
    "10000010101000111110001000001",
    "10111010000010110010101011101",
    "10111010111011110100101011101",
    "10111010010001001111101011101",
    "10000010110110011100101000001",
    "11111110101010101010101111111",
    "00000000011100101000100000000",
    "11111011110101010101010101010",
    "10000101101011001101001010001",
    "11001110001001111010100000000",
    "01000000100010110000010011010",
    "11111111111011100101000101100",
    "00010000100000001011111010001",
    "01110010110110010000100111100",
    "11000100001100100000111000010",
    "01100110100101111101010001100",
    "10101101001010101001101110101",
    "10010010110001111110110110100",
    "10110100101010001000110100010",
    "10110010111011100111111110111",
    "00000000110001001110100011111",
    "11111110111110011101101011100",
    "10000010001100101011100010010",
    "10111010110111100100111110101",
    "10111010100010100010110001111",
    "10111010100001010101101111110",
    "10000010111100100010100111010",
    "11111110101111011100000100100",
  };
  // carte « TON AVIS ? » avec le QR code ; m = taille d'un module (marge blanche de 4 modules autour)
  static void AvisQr(float cx, float cy, float m) {
    int n = QR_AVIS.Length; float q = (n + 8) * m, head = 30, foot = 26, h = head + q + foot, x = cx - q / 2, y = cy - h / 2;
    Gfx.FillRect(x + 5, y + 7, q, h, Gfx.Rgba(0, 0, 0, .28f)); Gfx.FillRect(x, y, q, h, PAPER);
    Gfx.FillRect(x, y, q, head, RED); Gfx.Text("TON AVIS ?", cx, y + 22, 18, PAPER, Gfx.Center);
    Gfx.FillRect(x, y + head, q, q, Color.white);
    float ox = x + 4 * m, oy = y + head + 4 * m;
    for (int r = 0; r < n; r++) {
      string row = QR_AVIS[r];
      for (int c = 0; c < n;) { if (row[c] != '1') { c++; continue; } int c0 = c; while (c < n && row[c] == '1') c++; Gfx.FillRect(ox + c0 * m, oy + r * m, (c - c0) * m, m, Color.black); }
    }
    Gfx.Text("Scanne avec ton téléphone", cx, y + head + q + 18, 12, BROWN, Gfx.Center, false);
  }
  void DrawResults() {
    var h = Humans(); var bt = ResButtons();
    if (h.Length == 1) { DrawEnd(h[0]); if (EndKind(h[0]) == "victoire") Confetti(28, .9f); AvisQr(1135, 360, 5); Ui.Btn(bt[0], resRow == 0, 490, 583); Ui.Btn(bt[1], resRow == 1, 800, 583); }
    else {
      var w = nePs[0]; string title = w.state == "finished" ? (w.entry ?? w.name) + " GAGNE !" : "TOUT LE MONDE EST DÉCHIRÉ";
      Gfx.Text(title, 640, 92, 40, GOLD, Gfx.Center);
      for (int i = 0; i < 2; i++) { Gfx.Save(); Gfx.Translate(i * 640, 130); Gfx.Scale(.5f, .5f); DrawEnd(G.players[i]); Gfx.Restore(); }
      AvisQr(640, 330, 5);
      Ui.Btn(bt[0], resRow == 0, 490, 600); Ui.Btn(bt[1], resRow == 1, 800, 600);
    }
    Hint("◄ ► choisir  ·  ACTION : valider", 700);
  }
  void DrawBravo() {
    Ui.Draw("bg_bravo"); Confetti(24, .85f);
    Gfx.TextWrap("Tu connais maintenant les 3 zones, les 9 épreuves et les 4 formes de l’origami.\nÀ toi de jouer pour de vrai : choisis le nombre de joueurs, le niveau du bot et tes vies, puis bats les meilleurs temps de la borne !", 260, 250, 760, 30, 22, BROWN, false, Gfx.Center);
    for (int k = 0; k < 4; k++) { string f = FORMS[k]; Sprite(f, 400 + k * 160, 470 + Mathf.Sin(G.t * 3 + k) * 6, .7f); }
    Ui.Btn("jouer", bravoRow == 0, 490, 590); Ui.Btn("menu", bravoRow == 1, 800, 590);
  }
  void DrawPause() {
    Gfx.FillRect(0, 0, W, H, Gfx.Rgba(0, 0, 0, .55f));
    Ui.Draw("pause_carte");
    Ui.Btn("reprendre", pauseRow == 0, 640, 419); Ui.Btn("recommencer", pauseRow == 1, 640, 491); Ui.Btn("menu_principal", pauseRow == 2, 640, 563);
  }
  // compte à rebours de la créa (au centre des deux écrans) + confettis
  void DrawCount() {
    int n = Mathf.CeilToInt(G.count); float fr = n > 0 ? 1 - (G.count - (n - 1)) : Clamp(-G.count / .6f, 0, 1);
    string name = n > 0 ? "compte_" + Mathf.Min(3, n) : "compte_go";
    float sc = n > 0 ? (fr < .22f ? BackOut(fr / .22f) : 1 - (fr - .22f) * .08f) : 1 + fr * .5f;
    Confetti(36, n > 0 ? .9f : 1 - fr);
    Gfx.Alpha = n > 0 ? 1 : 1 - fr; Ui.DrawC(name, 640, 360, .72f * sc, n > 0 ? (n % 2 == 1 ? -.04f : .04f) : 0); Gfx.Alpha = 1;
  }
  // confettis : bandes de papier déchiré de la créa, teintées, qui tombent en tournoyant
  static readonly Color[] CONF = { Gfx.Hex("#ffffff"), Gfx.Hex("#ffe27a"), Gfx.Hex("#ffb07a"), Gfx.Hex("#9fe0ff"), Gfx.Hex("#c9f2a8"), Gfx.Hex("#ff8f8f") };
  static void Confetti(int n, float alpha) {
    var cf = Tex.confetti;
    for (int k = 0; k < n; k++) {
      float sp = 150 + Hash(k, 1) * 140, x = 640 + (Hash(k, 2) - .5f) * 1150 + Mathf.Sin(G.t * 2 + k) * 24, y = (G.t * sp + Hash(k, 3) * 780) % 780 - 30;
      Gfx.Save(); Gfx.Translate(x, y); Gfx.Rotate(G.t * (1.5f + Hash(k, 4) * 2.5f) + k); Gfx.Alpha = alpha;
      if (cf) { float w = 26 + Hash(k, 5) * 12, hh = w * cf.height / cf.width * Mathf.Abs(Mathf.Cos(G.t * (3 + Hash(k, 6) * 4) + k)) + 3; Gfx.Tint = CONF[k % CONF.Length]; Gfx.Image(cf, -w / 2, -hh / 2, w, hh); Gfx.Tint = Color.white; }
      else Gfx.Poly(new[] { -7f, -5, 7, -5, 0, 7 }, CONF[k % CONF.Length]);
      Gfx.Restore();
    }
    Gfx.Alpha = 1;
  }
  // tutoriel : fiche de leçon (la course est figée derrière)
  void DrawLesson() {
    string[] L; if (!LESSONS.TryGetValue(lesson, out L)) return;
    float a = Mathf.Min(1, lessonT * 5), e = BackOut(Mathf.Min(1, lessonT / .3f));
    Gfx.FillRect(0, 0, W, H, Gfx.Rgba(10, 6, 5, .62f * a));
    if (lesson == "bienvenue") {
      Gfx.Alpha = a; Ui.Draw("bg_tuto");
      Gfx.TextWrap(L[2], 220, 200, 840, 28, 21, BROWN, false, Gfx.Center);
      for (int k = 0; k < 4; k++) Sprite(FORMS[k], 400 + k * 160, 500 + Mathf.Sin(G.t * 3 + k) * 5, .95f);
    } else {
      Gfx.Save(); Gfx.Translate(640, 360); Gfx.Scale(e, e); Gfx.Translate(-640, -360); Gfx.Alpha = a;
      float x = 170, y = 80, w = 940, h = 540; PaperCard(x, y, w, h);
      Gfx.Text(lesson == "mort" || lesson == "trans" ? "BON À SAVOIR" : "NOUVELLE ÉPREUVE", x + 40, y + 46, 15, RED);
      Gfx.Text(L[0], x + 40, y + 96, 40, INK); Gfx.FillRect(x + 40, y + 110, 90, 5, RED);
      float tx = x + 40, tw = w - 80;
      if (lesson == "intro") {
        // les boutons de la borne : ACTION à gauche, les 4 formes à droite (au clavier : leur touche)
        Gfx.Text(Arcade.Keyboard ? "TES TOUCHES" : "TES BOUTONS", x + 160, y + 168, 18, RED, Gfx.Center);
        Rd.Panel(x + 82, y + 236, 74, 32, -1, false, false, true, "J1", Arcade.Held(0));
        Gfx.Text("ACTION", x + 82, y + 372, 13, BROWN, Gfx.Center);
        if (Arcade.Keyboard) for (int k = 0; k < 4; k++) { float fx = x + 82 + Rd.FORM_COL[k] * 74 + 24, fy = y + 236 + Rd.FORM_ROW[k] * 74 - 24; Gfx.FillCircle(fx, fy, 11, RED); Gfx.Text((k + 1).ToString(), fx, fy + 5, 13, PAPER, Gfx.Center); }
        tx = x + 330; tw = w - 370;
      } else if (L[1] != null) {
        int k = System.Array.IndexOf(FORMS, L[1]); float fx = x + 160, fy = y + 300;
        Gfx.FillRect(x + 40, y + 150, 240, 250, X("#24160f")); Sprite(L[1], fx, fy + 40, 1.05f);
        Gfx.Text(FLabel(L[1]).ToUpper(), fx, y + 186, 22, GOLD, Gfx.Center);
        if (Arcade.Keyboard) { Gfx.FillCircle(fx, y + 362, 20, RED); Gfx.Text((k + 1).ToString(), fx, y + 370, 22, PAPER, Gfx.Center); Gfx.Text("touche", fx - 26, y + 370, 13, PAPER, Gfx.Right, false); }
        else Rd.Panel(fx - 16, y + 356, 22, 8, k);
        tx = x + 310; tw = w - 350;
      }
      Gfx.TextWrap(L[2], tx, y + 172, tw, 27, 19, BROWN, false);
      Gfx.Restore();
    }
    if (lessonT > .45f) Ui.Btn("compris", true, 640, 600);
    Gfx.Alpha = 1;
  }
  // carte en papier plié (coin replié en haut à droite)
  static void PaperCard(float x, float y, float w, float h, float fold = 34) {
    Gfx.FillRect(x + 8, y + 10, w, h, Gfx.Rgba(0, 0, 0, .38f));
    Gfx.Poly(new[] { x, y, x + w - fold, y, x + w, y + fold, x + w, y + h, x, y + h }, PAPER);
    Gfx.Poly(new[] { x + w - fold, y, x + w - fold, y + fold, x + w, y + fold }, X("#d3bf98"));
    Gfx.Line(x, y + h * .58f, x + w, y + h * .42f, Gfx.Rgba(120, 80, 40, .07f), 2);
  }
  // tutoriel : moitié basse de l'écran = le coach (leçon en cours, ce qu'il faut faire, progression)
  void DrawCoach() {
    var p = G.players[0]; var m = G.CurMG(p); float y0 = VH + BAND;
    Gfx.ResetAll(); Gfx.Clip(0, y0, W, H - y0); Gfx.FillRect(0, y0, W, H - y0, X("#1a0d0a"));
    PaperCard(24, y0 + 14, W - 48, H - y0 - 34);
    int idx = G.C.mgs.IndexOf(m), N = G.C.mgs.Count;
    bool trans = p.state == "trans";
    Gfx.Text(trans ? "TRANSITION" : "ÉTAPE " + (idx + 1) + " / " + N, 56, y0 + 52, 14, RED);
    Gfx.Text(trans ? "Changement de zone" : m.name, 56, y0 + 90, 30, INK);
    string form = trans ? "avion" : m.form; int fk = System.Array.IndexOf(FORMS, form);
    Gfx.FillRect(56, y0 + 110, 200, 180, X("#24160f"));
    if (m.id == "intro" && !trans) for (int k = 0; k < 4; k++) Sprite(FORMS[k], 106 + (k % 2) * 100, y0 + 200 + (k / 2) * 70, .42f);
    else Sprite(form, 156, y0 + 240, .8f);
    Gfx.Text(m.id == "intro" ? "TOUTES LES FORMES" : FLabel(form).ToUpper(), 156, y0 + 136, 15, GOLD, Gfx.Center);
    if (m.id != "intro" && !trans) { if (Arcade.Keyboard) { Gfx.FillCircle(236, y0 + 272, 15, RED); Gfx.Text(G.FormKey(p, fk), 236, y0 + 278, 17, PAPER, Gfx.Center); } else Rd.Panel(204, y0 + 256, 18, 6.5f, fk); }
    // ce qu'il faut faire
    float cx = 290, cw = 560;
    Gfx.Text("À TOI DE JOUER", cx, y0 + 52, 14, RED);
    if (m.id == "intro" && !trans) {
      string[] nm = Arcade.Keyboard ? new[] { "1 · Grenouille", "2 · Avion", "3 · Bateau", "4 · Renard" } : new[] { "Grenouille (haut milieu)", "Avion (haut droite)", "Bateau (bas milieu)", "Renard (bas droite)" };
      for (int k = 0; k < 4; k++) Check(cx + (k % 2) * 270, y0 + 96 + (k / 2) * 46, nm[k], G.tutoTried.Contains(FORMS[k]));
      Check(cx, y0 + 188, "Saute avec ACTION", G.tutoJump);
      Gfx.Text(G.introDone ? "Bravo ! Continue vers le drapeau →" : "Essaie les 4 formes et saute pour ouvrir le passage.", cx, y0 + 250, 17, G.introDone ? X("#2c7a3a") : BROWN, Gfx.Left, false);
    } else {
      float yy = Gfx.TextWrap(trans ? "Ton origami plane tout seul jusqu’à la prochaine zone. Prépare-toi à changer de forme !" : G.CtrlTxt(p, m.ctrl), cx, y0 + 92, cw, 26, 19, INK, false);
      if (!trans) {
        bool good = p.form == m.form;
        Gfx.Text(good ? "Bonne forme ! Garde-la jusqu’au drapeau." : "Prends la forme " + FLabel(m.form).ToUpper() + " : " + G.FormHint(p, fk), cx, Mathf.Max(yy + 10, y0 + 210), 18, good ? X("#2c7a3a") : RED, Gfx.Left);
        Gfx.Text("Les autres formes sont cadenassées pendant l’épreuve.", cx, Mathf.Max(yy + 40, y0 + 240), 15, BROWN, Gfx.Left, false);
      }
    }
    // progression
    float lx = 880; Gfx.Text("PROGRESSION", lx, y0 + 52, 14, RED);
    for (int i = 0; i < N; i++) {
      var q = G.C.mgs[i]; float ry = y0 + 80 + i * 25; bool done = i < p.mg, cur = i == p.mg && !trans;
      if (cur) Gfx.FillRect(lx - 8, ry - 17, 360, 24, Gfx.Rgba(255, 222, 89, .55f));
      Box(lx + 6, ry - 6, done); Gfx.Text(q.name, lx + 26, ry, 15, done ? Gfx.WithA(BROWN, .55f) : INK, Gfx.Left, cur);
    }
    Gfx.Text("START / Échap : pause (quitter le tutoriel)", W - 48, H - 30, 12, BROWN, Gfx.Right, false);
  }
  static void Box(float x, float y, bool on) {
    Gfx.StrokeRect(x - 7, y - 7, 14, 14, INK, 2);
    if (on) { Gfx.Begin(); Gfx.MoveTo(x - 5, y); Gfx.LineTo(x - 1, y + 5); Gfx.LineTo(x + 7, y - 7); Gfx.Stroke(X("#2c7a3a"), 3); }
  }
  static void Check(float x, float y, string s, bool on) { Box(x + 10, y - 6, on); Gfx.Text(s, x + 30, y, 19, on ? X("#2c7a3a") : INK, Gfx.Left, on); }
}
