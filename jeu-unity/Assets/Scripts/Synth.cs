// Sons et musique synthétisés (comme le WebAudio du prototype) : les clips sont calculés au démarrage.
using System.Collections.Generic;
using UnityEngine;

public class Synth : MonoBehaviour {
  public static Synth I;
  const int SR = 44100;
  AudioSource sfx;
  readonly List<AudioSource> voices = new List<AudioSource>();
  int voice;
  public bool musicOn;
  public float bpm = 132;
  public string biome = "fire";
  public bool muted;
  int step; double next;
  readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
  readonly Dictionary<int, AudioClip> bass = new Dictionary<int, AudioClip>(), lead = new Dictionary<int, AudioClip>();
  AudioClip[] check = new AudioClip[7];

  static readonly Dictionary<string, int[]> SCALES = new Dictionary<string, int[]> {
    { "fire", new[] { 50, 53, 55, 56, 58, 60, 62 } }, { "water", new[] { 45, 47, 48, 50, 52, 53, 55 } }, { "wind", new[] { 52, 54, 55, 57, 59, 61, 62 } } };
  static float Mtof(int m) { return 440f * Mathf.Pow(2, (m - 69) / 12f); }

  void Awake() {
    I = this;
    sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false;
    for (int i = 0; i < 12; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; voices.Add(a); }
    muted = PlayerPrefs.GetInt("origami-mute", 0) == 1;
    Build();
  }

  // ----- synthèse -----
  class Buf { public float[] d; public Buf(float dur) { d = new float[Mathf.Max(1, (int)(dur * SR))]; } }
  static void Tone(Buf b, string type, float f0, float f1, float dur, float vol, float at = 0) {
    int s0 = (int)(at * SR), n = (int)(dur * SR); float ph = 0;
    for (int i = 0; i < n && s0 + i < b.d.Length; i++) {
      float t = i / (float)SR, k = t / dur;
      float f = f1 > 0 ? f0 * Mathf.Pow(f1 / f0, k) : f0;
      ph += f / SR; ph -= Mathf.Floor(ph);
      float v;
      switch (type) {
        case "square": v = ph < .5f ? 1 : -1; break;
        case "sawtooth": v = ph * 2 - 1; break;
        case "triangle": v = 1 - 4 * Mathf.Abs(ph - .5f); break;
        default: v = Mathf.Sin(ph * Mathf.PI * 2); break;
      }
      float g = vol * Mathf.Pow(.0001f / vol, k);
      b.d[s0 + i] += v * g;
    }
  }
  static void Noise(Buf b, float dur, float vol, float freq, float q, float at = 0, int seed = 1) {
    int s0 = (int)(at * SR), n = (int)(dur * SR);
    // filtre passe-bande (biquad, gain de crête constant)
    float w0 = 2 * Mathf.PI * freq / SR, al = Mathf.Sin(w0) / (2 * q), cs = Mathf.Cos(w0);
    float b0 = al, b2 = -al, a0 = 1 + al, a1 = -2 * cs, a2 = 1 - al;
    float x1 = 0, x2 = 0, y1 = 0, y2 = 0; var R = new System.Random(seed);
    for (int i = 0; i < n && s0 + i < b.d.Length; i++) {
      float x = (float)R.NextDouble() * 2 - 1;
      float y = (b0 * x + b2 * x2 - a1 * y1 - a2 * y2) / a0;
      x2 = x1; x1 = x; y2 = y1; y1 = y;
      float k = i / (float)n, g = vol * Mathf.Pow(.0001f / vol, k);
      b.d[s0 + i] += y * g;
    }
  }
  static AudioClip Clip(string name, Buf b) {
    var c = AudioClip.Create(name, b.d.Length, 1, SR, false); c.SetData(b.d, 0); return c;
  }
  void Build() {
    Buf b;
    b = new Buf(.16f); Tone(b, "sine", 300, 700, .14f, .18f); clips["jump"] = Clip("jump", b);
    b = new Buf(.14f); Noise(b, .09f, .4f, 420, 1); Tone(b, "sine", 130, 55, .12f, .3f); clips["land"] = Clip("land", b);
    b = new Buf(.24f); Noise(b, .22f, .32f, 2600, .6f); Tone(b, "sine", 500, 1400, .18f, .06f); clips["swoosh"] = Clip("swoosh", b);
    b = new Buf(.12f); Noise(b, .07f, .35f, 3200, 2); Noise(b, .05f, .25f, 1800, 3, .04f, 2); clips["fold"] = Clip("fold", b);
    b = new Buf(.2f); Noise(b, .18f, .5f, 300, 1); Tone(b, "square", 140, 70, .15f, .12f); clips["hit"] = Clip("hit", b);
    b = new Buf(.52f); Tone(b, "sawtooth", 440, 110, .5f, .16f); Noise(b, .3f, .3f, 900, .7f); clips["lose"] = Clip("lose", b);
    b = new Buf(.3f); Tone(b, "sine", 70, 45, .12f, .5f); Tone(b, "sine", 70, 45, .12f, .38f, .16f); clips["beat"] = Clip("beat", b);
    b = new Buf(.32f); Tone(b, "square", 523, 1046, .3f, .15f); clips["go"] = Clip("go", b);
    b = new Buf(.1f); Tone(b, "square", 440, 0, .08f, .12f); clips["tick"] = Clip("tick", b);
    b = new Buf(.16f); Tone(b, "square", 120, 95, .07f, .14f); Tone(b, "square", 120, 95, .07f, .12f, .08f); clips["lock"] = Clip("lock", b);
    b = new Buf(.72f); Noise(b, .7f, .45f, 110, .5f); clips["rumble"] = Clip("rumble", b);
    b = new Buf(.32f); Noise(b, .3f, .4f, 900, .6f); clips["splash"] = Clip("splash", b);
    b = new Buf(.08f); Noise(b, .06f, .15f, 2200, 1); clips["scoop"] = Clip("scoop", b);
    b = new Buf(.3f); Noise(b, .2f, .35f, 2600, 1.2f); Noise(b, .14f, .3f, 4300, 1.5f, .12f, 3); clips["crumple"] = Clip("crumple", b);
    b = new Buf(.06f); Noise(b, .04f, .1f, 7000, 1); clips["hat"] = Clip("hat", b);
    b = new Buf(.06f); Noise(b, .04f, .18f, 7000, 1); clips["hatP"] = Clip("hatP", b);
    b = new Buf(.18f); Tone(b, "sine", 150, 40, .16f, .55f); clips["kick"] = Clip("kick", b);
    for (int n = 0; n < 7; n++) {
      float m = Mathf.Pow(1.122f, n); b = new Buf(.5f);
      Tone(b, "triangle", 660 * m, 0, .12f, .18f); Tone(b, "triangle", 990 * m, 0, .2f, .18f, .09f); if (n >= 2) Tone(b, "triangle", 1320 * m, 0, .25f, .16f, .18f);
      check[n] = Clip("check" + n, b);
    }
    foreach (var sc in SCALES.Values) foreach (int nn in sc) {
      if (!bass.ContainsKey(nn - 12)) { b = new Buf(.19f); Tone(b, "triangle", Mtof(nn - 12), 0, .18f, .22f); bass[nn - 12] = Clip("b" + nn, b); }
      if (!lead.ContainsKey(nn + 12)) { b = new Buf(.08f); Tone(b, "square", Mtof(nn + 12), 0, .07f, .04f); lead[nn + 12] = Clip("l" + nn, b); }
    }
  }

  // ----- lecture -----
  float Master { get { return muted ? 0 : .5f; } }
  public void Play(string n, float pitch = 1) {
    AudioClip c; if (!clips.TryGetValue(n, out c)) return;
    if (pitch == 1) sfx.PlayOneShot(c, Master);
    else Voice(c, Master, pitch);
  }
  public void Check(int n) { sfx.PlayOneShot(check[Mathf.Clamp(n, 0, 6)], Master); }
  void Voice(AudioClip c, float vol, float pitch = 1) {
    var a = voices[voice]; voice = (voice + 1) % voices.Count;
    a.Stop(); a.clip = c; a.volume = vol; a.pitch = pitch; a.Play();
  }
  public void Jump() { Play("jump", .88f + Random.value * .26f); }
  public void SetMute(bool m) { muted = m; PlayerPrefs.SetInt("origami-mute", m ? 1 : 0); }

  readonly List<KeyValuePair<float, string>> later = new List<KeyValuePair<float, string>>();
  public void PlayLater(string n, float delay) { later.Add(new KeyValuePair<float, string>(Time.unscaledTime + delay, n)); }

  void Update() {
    for (int i = later.Count - 1; i >= 0; i--) if (Time.unscaledTime >= later[i].Key) { Play(later[i].Value); later.RemoveAt(i); }
    if (!musicOn) { next = 0; return; }
    double now = AudioSettings.dspTime;
    if (next < now - .2) next = now;
    int guard = 0;
    while (next <= now + .01 && guard++ < 4) {
      int st = step % 16; int[] sc; if (!SCALES.TryGetValue(biome, out sc)) sc = SCALES["fire"];
      bool panic = bpm > 140;
      if (st % 4 == 0) Voice(clips["kick"], Master);
      if (st % 4 == 2) Voice(clips[panic ? "hatP" : "hat"], Master);
      if (st % 2 == 0) { int n = sc[new[] { 0, 0, 4, 0, 3, 0, 4, 5 }[st / 2]] - 12; AudioClip c; if (bass.TryGetValue(n, out c)) Voice(c, Master); }
      if (st % 2 == 1 || panic) { int n = sc[(step * 3 + step / 16) % sc.Length] + 12; AudioClip c; if (lead.TryGetValue(n, out c)) Voice(c, Master); }
      step++; next += 60.0 / bpm / 4;
    }
  }
}
