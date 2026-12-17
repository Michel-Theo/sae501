// Simulation sans rendu : des bots jouent des courses entières pour vérifier les épreuves (morts, temps).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class OrigamiSim {
  const float DT = 1f / 120; static int shown;

  static void Run(Player[] ps, float maxT, System.Action<Player, string, string> onDeath) {
    G.players = ps; G.t = 0; G.phase = "run";
    foreach (var p in ps) G.EnterMG(p, true);
    var prev = ps.Select(p => p.state).ToArray();
    for (float tt = 0; tt < maxT; tt += DT) {
      G.t += DT;
      foreach (var p in ps) G.UpdPlayer(p, DT);
      for (int i = 0; i < ps.Length; i++) {
        if (prev[i] == "run" && ps[i].state == "dead") { onDeath(ps[i], G.CurMG(ps[i]).id, ps[i].reason + (G.CurMG(ps[i]).id == "riviere" ? " " + G.dbg : "")); G.dbg = ""; }
        prev[i] = ps[i].state;
      }
      if (ps.All(p => p.state == "finished" || p.state == "out")) break;
    }
  }

  public static void Bots() {
    G.infinite = true;
    foreach (int lvl in new[] { 0, 1, 2 }) {
      G.botLvl = lvl; var deaths = new Dictionary<string, int>(); var times = new List<float>(); int unfinished = 0;
      for (int s = 0; s < 30; s++) {
        G.C = G.BuildCourse(1000 + s, G.Shuffle(new[] { "fire", "water", "wind" }, () => Random.value));
        var ps = new[] { G.MakePlayer(0, true), G.MakePlayer(1, true) };
        Run(ps, 300, (p, id, why) => { string k = id + " (" + why + ")"; deaths[k] = deaths.TryGetValue(k, out int n) ? n + 1 : 1; });
        foreach (var p in ps) { if (p.state == "finished") times.Add(p.finishT); else unfinished++; }
      }
      Debug.Log("SIM bot " + lvl + " : temps moyen " + (times.Count > 0 ? times.Average() : 0).ToString("0.0") + " s, non finis " + unfinished + "/60");
      foreach (var kv in deaths.OrderByDescending(k => k.Value)) Debug.Log("SIM   " + kv.Key + " : " + kv.Value);
    }
    // joueur qui martèle le saut sans viser aux nénuphars : il doit tomber sur les nénuphars imbibés
    int falls = 0, passes = 0;
    for (int s = 0; s < 30; s++) {
      G.C = G.BuildCourse(2000 + s, new[] { "water", "fire", "wind" });
      int k = G.C.mgs.FindIndex(m => m.id == "nenuphars"); var p = G.MakePlayer(0, false);
      p.mg = k; p.x = G.C.mgs[k].x0 + 90; p.tx = p.x - K.TH_MAX; p.form = "grenouille"; int f = 0;
      G.ReadHuman = q => { q.joyX = 0; q.joyY = 0; q.inp.held = false; if (++f % 10 == 0) q.inp.act = true; };
      bool died = false;
      G.players = new[] { p }; G.t = 0; G.EnterMG(p, true);
      for (float tt = 0; tt < 30 && p.mg == k; tt += DT) { G.t += DT; G.UpdPlayer(p, DT); if (p.state == "dead") { died = true; break; } }
      if (died) falls++; else passes++;
    }
    Debug.Log("SIM nénuphars en sautant vite sans viser : " + falls + " chutes / " + passes + " passages");
    // rivière simplifiée : un joueur qui saute dès que le repère est vert doit toujours passer ; un joueur qui martèle doit couler
    foreach (bool mash in new[] { false, true }) {
      int ok = 0, ko = 0; var tt0 = new List<float>();
      for (int s = 0; s < 40; s++) {
        G.C = G.BuildCourse(3000 + s, new[] { "fire", "water", "wind" });
        int k = G.C.mgs.FindIndex(m => m.id == "riviere"); var p = G.MakePlayer(0, false);
        p.mg = k; p.x = G.C.mgs[k].x0 + 90; p.tx = p.x - K.TH_MAX; p.form = "grenouille"; int f = 0; float react = .15f + (s % 5) * .05f, seenT = -1;
        G.ReadHuman = q => {
          q.joyX = 0; q.joyY = 0; q.inp.held = false; var d = G.CurMG(q).data; var st = q.ms;
          if (mash) { if (++f % 36 == 0) q.inp.act = true; return; }
          bool ready = st.hop == null && st.on != -2 && (st.on >= 0 || q.x >= d.bankEnd - 170);
          if (ready && G.RivSafe(d, st.on + 1, q.x, G.t)) { if (seenT < 0) seenT = G.t; if (G.t - seenT >= react && G.RivSafe(d, st.on + 1, q.x, G.t)) { q.inp.act = true; seenT = -1; } } else seenT = -1;
        };
        bool died = false; G.players = new[] { p }; G.t = 0; G.EnterMG(p, true); float t0 = 0;
        for (float tt = 0; tt < 40 && p.mg == k; tt += DT) { G.t += DT; t0 = tt; G.UpdPlayer(p, DT); if (p.state == "dead") { died = true; break; } }
        if (died) ko++; else { ok++; tt0.Add(t0); }
      }
      Debug.Log("SIM rivière " + (mash ? "en martelant" : "en sautant au vert (réaction .15–.35 s)") + " : " + ok + " passages / " + ko + " chutes" + (tt0.Count > 0 ? ", " + tt0.Average().ToString("0.0") + " s en moyenne" : ""));
    }
    // verrou des formes : dans une épreuve, une autre forme est refusée ; la bonne est acceptée puis verrouillée
    {
      G.C = G.BuildCourse(5000, new[] { "fire", "water", "wind" }); var p = G.MakePlayer(0, false); G.players = new[] { p };
      int k = G.C.mgs.FindIndex(m => m.id == "pluie"); p.mg = k; p.x = G.C.mgs[k].x0 + 90; p.form = "bateau"; G.EnterMG(p, true);
      G.TryForm(p, "avion"); string a = p.form; G.TryForm(p, "renard"); string b = p.form; G.TryForm(p, "grenouille"); string c = p.form;
      Debug.Log("SIM verrou : bateau→avion = " + a + ", →renard = " + b + ", puis →grenouille = " + c + (a == "bateau" && b == "renard" && c == "renard" ? " (OK)" : " (ÉCHEC)"));
    }
    // tutoriel : parcours complet joué par un bot (échauffement compris)
    {
      G.tuto = true; G.introDone = true; G.C = G.BuildCourse(4242, new[] { "fire", "water", "wind" }, true);
      var ps = new[] { G.MakePlayer(0, true) }; var dd = new Dictionary<string, int>();
      Run(ps, 400, (p, id, why) => { dd[id] = dd.TryGetValue(id, out int n) ? n + 1 : 1; });
      Debug.Log("SIM tutoriel : " + G.C.mgs.Count + " étapes, état final " + ps[0].state + " en " + ps[0].finishT.ToString("0.0") + " s, chutes " + string.Join(", ", dd.Select(kv => kv.Key + "×" + kv.Value)));
      G.tuto = false;
    }
    if (Application.isBatchMode) EditorApplication.Exit(0);
  }
}
