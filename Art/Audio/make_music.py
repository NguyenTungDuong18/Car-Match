"""Tao nhac nen vong lap cho Car Match bang numpy (khong mau am thanh co san).
Chay: python Art/Audio/make_music.py  -> Assets/Resources/Audio/Music/bgm.wav (WAV 44.1kHz mono 16-bit), ban ukulele (RMS ~ -24 dBFS)
Preset (--preset): ukulele (mac dinh, dang dung, --gain-db -4 so voi chuan -20 dBFS) | classic (marimba cu, mo ta ben duoi) | lofi | musicbox
  | all (ghi 3 ban thu ukulele/lofi/musicbox vao Art/Audio/preview, gain 0). --out doi file ra; --gain-db chinh to/nho (dB, mac dinh -4).
Doi ban nhac: python Art/Audio/make_music.py --preset lofi (hoac musicbox/classic) roi mo Unity de import lai.
Ban classic - cau truc: 104 BPM, Do truong (C), 20 o nhip = 5 doan x 4 o nhip. Moi doan co 1 tien hop am (CHORDS) va 1 giai dieu (MELODY) viet tay.
Nhac cu: marimba (giai dieu + rai hop am 4 not), bass sine mem, shaker/tick/kick rat nhe va thua.
Noi vong: render dai hon vong 2s roi gap phan duoi len dau => doan cuoi tron vao doan dau, khong co tieng tach."""
import os, wave, argparse
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ap = argparse.ArgumentParser()
ap.add_argument("--preset", default="ukulele", help="ukulele (mac dinh, bgm.wav dang dung) | classic (marimba cu) | lofi | musicbox | all (3 ban thu vao Art/Audio/preview)")
ap.add_argument("--gain-db", type=float, default=-4.0, help="chinh to/nho sau khi chuan hoa RMS -20 dBFS (mac dinh -4 => ~ -24 dBFS; bo qua voi classic va all)")
ap.add_argument("--out", default=None, help="duong dan WAV ra (mac dinh: bgm.wav cho default, Art/Audio/preview/<ten>.wav cho ban thu)")
ARGS = ap.parse_args()

SR = 44100
BPM = 104
BEAT = 60.0 / BPM
BARS = 20
N = int(round(SR * BEAT * 4 * BARS))
TAIL = SR * 2
SWING = 0.06                                   # not le (.5 beat) tre 6% beat: tao cam giac nay nay
OUT = ARGS.out or os.path.join(HERE, "..", "..", "Assets", "Resources", "Audio", "Music", "bgm.wav")
rng = np.random.default_rng(11)
NOTE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):                                # "E5" -> 76, "Bb3", "F#4"
    return 12 * (int(name[-1]) + 1) + NOTE[name[0]] + {"#": 1, "b": -1}.get(name[1:-1], 0)


def hz(m): return 440.0 * 2 ** ((m - 69) / 12.0)


def tt(d): return np.arange(int(SR * d)) / SR


def marimba(f, d, decay=6.5):
    t = tt(d)
    return (np.sin(2 * np.pi * f * t) * np.exp(-t * decay) + 0.15 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * decay * 4.5)) * np.minimum(1, t / 0.012)


def bass(f, d):
    t = tt(d)
    return (np.sin(2 * np.pi * f * t) + 0.15 * np.sin(2 * np.pi * f * 2 * t)) * np.minimum(1, t / 0.02) * np.exp(-t * 3.2)


def put(buf, sig, beat, gain):
    i = int(SR * (beat * BEAT + (SWING * BEAT if abs(beat % 1 - 0.5) < 1e-6 else 0)))
    j = min(buf.size, i + sig.size)
    if i < buf.size: buf[i:j] += sig[: j - i] * gain


# ===================== BAN THU (--preset lofi|ukulele|musicbox|all) =====================
# Cau truc A-A'-B-A (hoac A-A'-B-B'-A): chu "A" = cau hoi (ket treo), "a" = A' = cau dap (ket ve chu), B = doan tuong phan.
# Moi o nhip = chuoi "NOTE/do_dai" noi tiep, "r" la nghi; tong moi o nhip phai = 4 beat.
def bar(s):
    out, b = [], 0.0
    for tok in s.split():
        n, d = tok.split("/"); d = float(d)
        if n != "r": out.append((b, n, d))
        b += d
    assert abs(b - 4) < 1e-9, s
    return out


def lowpass(x, fc, order=4):                   # loc thong thap pha-0 (FFT), do doc mem ~24 dB/oct o fc
    fr = np.fft.rfftfreq(x.size, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (fr / fc) ** (2 * order)), x.size)


def band(x, lo, hi):
    fr = np.fft.rfftfreq(x.size, 1 / SR); X = np.fft.rfft(x); X[(fr < lo) | (fr > hi)] = 0
    return np.fft.irfft(X, x.size)


def fade_out(sig, d): return sig * np.minimum(1, (len(sig) / SR - np.arange(len(sig)) / SR) / d)


def rhodes(f, d):                              # piano dien: sine + hoa am nhe + "tine" ngan + tremolo cham 3Hz
    t = tt(d)
    s = (np.sin(2 * np.pi * f * t) + .30 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 3) + .10 * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t * 5)
         + .06 * np.sin(2 * np.pi * 7 * f * t) * np.exp(-t * 14))
    return fade_out(s * np.exp(-t * 1.4) * np.minimum(1, t / .008) * (1 + .12 * np.sin(2 * np.pi * 3.0 * t)), .15)


def sbass(f, d, dec=2.5):                      # bass sine tron
    t = tt(d)
    return fade_out((np.sin(2 * np.pi * f * t) + .22 * np.sin(2 * np.pi * 2 * f * t)) * np.minimum(1, t / .015) * np.exp(-t * dec), .05)


def pizz(f, d=.5):                             # bass pizzicato: sine + hoa am 2, tat nhanh
    t = tt(d)
    return fade_out((np.sin(2 * np.pi * f * t) + .35 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 12)) * np.minimum(1, t / .004) * np.exp(-t * 7), .04)


def glock(f, d=1.2):                           # glockenspiel: sine + hoa am 4 rat ngan
    t = tt(d)
    return fade_out((np.sin(2 * np.pi * f * t) * np.exp(-t * 4.5) + .22 * np.sin(2 * np.pi * 4 * f * t) * np.exp(-t * 16)) * np.minimum(1, t / .003), .05)


def musicbox(f, d=1.8):                        # hop nhac: hoa am 2,3 + vang kim loai rat nhe
    t = tt(d)
    return fade_out((np.sin(2 * np.pi * f * t) * np.exp(-t * 2.8) + .35 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 6)
                     + .12 * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t * 9) + .05 * np.sin(2 * np.pi * 5.4 * f * t) * np.exp(-t * 22)) * np.minimum(1, t / .004), .08)


def celesta(f, d=1.4):
    t = tt(d)
    return fade_out((np.sin(2 * np.pi * f * t) + .15 * np.sin(2 * np.pi * 4 * f * t) * np.exp(-t * 9)) * np.exp(-t * 3.8) * np.minimum(1, t / .004), .06)


def padv(f, d):                                # pad mem: 3 sine lech nhe + hoa am 2, vao/ra cham
    t = tt(d)
    s = sum(np.sin(2 * np.pi * f * (1 + c) * t + ph) for c, ph in ((0, 0), (.0035, 1.3), (-.0035, 2.1))) / 3 + .25 * np.sin(2 * np.pi * 2 * f * t)
    return s * np.minimum(1, t / .7) * np.minimum(1, (d - t) / .9)


_ks = {}
def pluck(m, d=1.3):                           # ukulele: Karplus-Strong theo khoi (vector hoa), chinh cao do bang noi suy
    if m in _ks: return _ks[m]
    f = hz(m); L = int(round(SR / f - .5)); n = int(SR * d); off = L + 1
    pp = max(2, int(L * .22)); x0 = np.interp(np.arange(L), [0, pp, L - 1], [0, 1, 0])      # day keo len tai 22% chieu dai => co ban chac
    x0 = x0 + .25 * (lambda r: (r + np.roll(r, 1)) / 2)(np.random.default_rng(m).uniform(-1, 1, L)); x0 -= x0.mean()   # + chut nhieu, bo DC
    y = np.zeros(off + n + L); y[off:off + L] = x0
    for a in range(off + L, y.size, L):
        b = min(a + L, y.size); y[a:b] = .996 * .5 * (y[a - L:b - L] + y[a - L - 1:b - L - 1])
    y = y[off:off + n]; sp = f / (SR / (L + .5))
    y = np.interp(np.arange(int((n - 1) / sp)) * sp, np.arange(n), y)
    y = y / np.max(np.abs(y)) * np.exp(-np.arange(len(y)) / SR * 2.2) * np.minimum(1, np.arange(len(y)) / (SR * .002))
    _ks[m] = fade_out(y, .1); return _ks[m]


# --- du lieu 3 ban thu ---
UKE = {"C": ("C3", ["G4", "C4", "E4", "C5"]), "Am": ("A2", ["A4", "C4", "E4", "A4"]), "F": ("F2", ["A4", "C4", "F4", "A4"]),
       "G": ("G2", ["G4", "D4", "G4", "B4"]), "Dm": ("D3", ["A4", "D4", "F4", "A4"])}
LOFI = {"Fmaj7": ("F2", ["A3", "C4", "E4", "G4"]), "Dm9": ("D3", ["F3", "A3", "C4", "E4"]), "Gm7": ("G2", ["F3", "Bb3", "D4", "G4"]),
        "C9": ("C3", ["E3", "Bb3", "D4", "G4"]), "C7": ("C3", ["E3", "Bb3", "D4", "G4"]),
        "Bbmaj7": ("Bb2", ["A3", "C4", "D4", "F4"]), "Am7": ("A2", ["G3", "C4", "E4", "A3"])}
BOX = {"G": ("G2", ["G3", "B3", "D4"]), "Em": ("E2", ["G3", "B3", "E4"]), "C": ("C3", ["G3", "C4", "E4"]),
       "D": ("D3", ["F#3", "A3", "D4"]), "Am": ("A2", ["A3", "C4", "E4"])}
PRESETS = {
    "lofi": dict(file="A_lofi_cafe.wav", bpm=80, swing=.14, fc=2300, form="AaBA", ch=LOFI,
        chords={"A": ["Fmaj7", "Dm9", "Gm7", "C9"], "a": ["Fmaj7", "Dm9", "Gm7 C7", "Fmaj7"], "B": ["Bbmaj7", "Am7", "Gm7", "C7"]},
        mel={"A": [bar("r/1 A4/.5 C5/1 A4/.5 G4/1"), bar("F4/1.5 A4/.5 E5/1 r/1"), bar("D5/1 Bb4/.5 D5/1.5 r/1"), bar("C5/.5 Bb4/.5 G4/2 r/1")],
             "a": [bar("r/1 A4/.5 C5/1 A4/.5 G4/1"), bar("F4/1.5 A4/.5 D5/1 C5/1"), bar("Bb4/1 A4/.5 G4/.5 E4/1 G4/1"), bar("F4/2.5 r/1.5")],
             "B": [bar("D5/1.5 C5/.5 Bb4/1 A4/1"), bar("C5/1 E5/1.5 D5/.5 C5/1"), bar("Bb4/1 D5/1 G5/1.5 r/.5"), bar("F5/1 E5/1 C5/1 r/1")]}),
    "ukulele": dict(file="B_ukulele_sunny.wav", bpm=100, swing=.05, fc=3300, form="AaBbA", ch=UKE,
        chords={"A": ["C", "Am", "F", "G"], "a": ["C", "Am", "F", "G"], "B": ["F", "C", "Dm", "G"], "b": ["F", "C", "Dm", "G"]},
        mel={"A": [bar("E5/1 G5/.5 E5/.5 C5/1 r/1"), bar("C5/1 E5/.5 C5/.5 A4/1 r/1"), bar("F5/1 A5/.5 F5/.5 E5/1 D5/1"), bar("D5/1.5 B4/.5 D5/2")],
             "a": [bar("E5/1 G5/.5 E5/.5 C5/1 r/1"), bar("C5/1 E5/.5 C5/.5 A4/1 r/1"), bar("F5/1 A5/.5 F5/.5 E5/1 C5/1"), bar("D5/1 B4/1 G4/2")],
             "B": [bar("A5/1 C6/.5 A5/.5 F5/1 A5/1"), bar("G5/1 E5/.5 G5/.5 C6/2"), bar("A5/1 F5/.5 D5/.5 F5/1 A5/1"), bar("G5/.5 F5/.5 E5/.5 D5/.5 B4/2")],
             "b": [bar("A5/1 C6/.5 A5/.5 F5/1 A5/1"), bar("G5/1 E5/.5 G5/.5 E5/1 D5/1"), bar("A5/1 F5/.5 D5/.5 E5/1 F5/1"), bar("G5/1 B5/1 D6/2")]}),
    "musicbox": dict(file="C_music_box_soft.wav", bpm=90, swing=0, fc=3300, form="AaBA", ch=BOX,
        chords={"A": ["G", "Em", "C", "D"], "a": ["G", "Em", "C", "D"], "B": ["C", "G", "Am", "D"]},
        mel={"A": [bar("B4/1 D5/1 G5/2"), bar("E5/1.5 D5/.5 B4/2"), bar("C5/1 E5/1 G5/1 E5/1"), bar("F#5/1.5 E5/.5 D5/2")],
             "a": [bar("B4/1 D5/1 G5/2"), bar("E5/1.5 D5/.5 B4/2"), bar("C5/1 E5/1 A5/1 G5/1"), bar("F#5/1 A5/1 G5/2")],
             "B": [bar("E5/1 G5/1 C6/2"), bar("B5/1.5 A5/.5 G5/2"), bar("A5/1 C6/1 B5/1 A5/1"), bar("A5/1.5 F#5/.5 D5/2")]}),
}
FILES = {"lofi": "A_lofi_cafe.wav", "ukulele": "B_ukulele_sunny.wav", "musicbox": "C_music_box_soft.wav"}


def write_wav(path, x):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())


def render_preset(name, out, gain_db=0.0):
    P = PRESETS[name]; beat = 60.0 / P["bpm"]; sw = P["swing"]; ch = P["ch"]
    chs = [c for ph in P["form"] for c in P["chords"][ph]]; mel = [b for ph in P["form"] for b in P["mel"][ph]]
    N = int(round(SR * beat * 4 * len(chs))); tail = SR * 2
    rg = np.random.default_rng(7)
    mx = {k: np.zeros(N + tail) for k in ("lead", "harm", "bass", "perc")}

    def put(layer, sig, bt, gain, off=0.0):
        i = int(SR * ((bt + (sw if abs(bt % 1 - .5) < 1e-6 else 0)) * beat + off)); buf = mx[layer]; j = min(buf.size, i + sig.size)
        if 0 <= i < buf.size: buf[i:j] += sig[:j - i] * gain

    def tz(n): return np.arange(n) / SR
    nb = int(SR * .25); brush = band(rg.standard_normal(nb), 300, 2500) * np.exp(-tz(nb) * 16) * np.minimum(1, np.arange(nb) / (SR * .012)); brush /= np.max(np.abs(brush))
    nk = int(SR * .22); kick = np.sin(2 * np.pi * np.cumsum(np.linspace(95, 45, nk)) / SR) * np.exp(-tz(nk) * 13) * np.minimum(1, np.arange(nk) / (SR * .004))
    ns = int(SR * .06); shk = band(rg.standard_normal(ns), 1800, 3500) * np.exp(-tz(ns) * 55); shk /= np.max(np.abs(shk))
    nc = int(SR * .12); clp = band(rg.standard_normal(nc), 900, 3000) * np.exp(-tz(nc) * 32); clp /= np.max(np.abs(clp))

    for k, (cs, mb) in enumerate(zip(chs, mel)):
        b0 = k * 4; names = cs.split()
        for ci, cn in enumerate(names):
            cb = ci * 4 / len(names); span = 4 / len(names); root, v = ch[cn]
            if name == "lofi":
                put("bass", sbass(hz(midi(root)), beat * span * .95, 1.6), b0 + cb, .55)
                if span == 4: put("bass", sbass(hz(midi(root) + 7), beat * 1.2, 3), b0 + 2.5, .35)
                for q, n in enumerate(v):
                    put("harm", rhodes(hz(midi(n)), beat * span * 1.05), b0 + cb, .13, q * .014)
                    if span == 4: put("harm", rhodes(hz(midi(n)), beat * 1.3), b0 + 2.5, .08, q * .014)
            elif name == "ukulele":
                put("bass", pizz(hz(midi(root))), b0 + cb, .50)
                put("bass", pizz(hz(midi(root) + (7 if span == 4 else 12))), b0 + cb + 2 * span / 4, .36)
                for bt, dn, g in [(0, 1, 1.0), (1, 1, .6), (1.5, 0, .55), (2.5, 0, .6), (3, 1, .75), (3.5, 0, .5)]:
                    if bt >= span: continue
                    seq = v if dn else v[::-1]
                    for q, n in enumerate(seq): put("harm", pluck(midi(n)), b0 + cb + bt, .20 * g, q * .011)
            else:
                put("bass", sbass(hz(midi(root)), beat * 3.6, .9), b0 + cb, .22)
                for n in v: put("harm", padv(hz(midi(n)), beat * 4.5), b0 + cb, .16)
                for q, bt in enumerate((0, 1, 2, 3)):
                    put("harm", celesta(hz(midi(v[[0, 1, 2, 1][q]]) + 12)), b0 + cb + bt, .07)
        for (bt, n, d) in mb:
            f = hz(midi(n))
            if name == "lofi": put("lead", rhodes(f, min(d * beat * 1.3 + .4, 2.6)), b0 + bt, .50)
            elif name == "ukulele": put("lead", glock(f), b0 + bt, .50)
            else: put("lead", musicbox(f, min(d * beat * 1.0 + .9, 2.4)), b0 + bt, .50)
        if name == "lofi":
            put("perc", kick, b0, .24); put("perc", kick, b0 + 2.5, .15)
            put("perc", brush, b0 + 1, .10); put("perc", brush, b0 + 3, .10)
        elif name == "ukulele":
            for q in range(8): put("perc", shk, b0 + q * .5, .045 if q % 2 else .03)
            put("perc", clp, b0 + 1, .04); put("perc", clp, b0 + 3, .04)

    x = lowpass(np.tanh(sum(mx.values())), P["fc"])
    loop = x[:N].copy(); loop[:tail] += x[N:N + tail]                 # gap duoi len dau => noi vong khong tach
    f = int(SR * .004); loop[:f] *= np.linspace(0, 1, f); loop[-f:] *= np.linspace(1, 0, f)
    loop -= loop.mean(); loop *= .10 / np.sqrt(np.mean(loop ** 2))     # ~ -20 dBFS RMS (giong bgm.wav de so cong bang)
    loop *= 10 ** (gain_db / 20)
    pk = np.max(np.abs(loop))
    if pk > .9: loop *= .9 / pk
    write_wav(out, loop)
    print("%s: %s len %.2fs peak %.3f rms %.1f dBFS" % (name, out, N / SR, np.max(np.abs(loop)), 20 * np.log10(np.sqrt(np.mean(loop ** 2)))))


if ARGS.preset != "classic":
    if ARGS.preset == "all":
        for nm, fn in FILES.items(): render_preset(nm, os.path.join(HERE, "preview", fn))
    else:
        render_preset(ARGS.preset, OUT, ARGS.gain_db)
    raise SystemExit

# --- hop am cua tung doan (4 o nhip = 4 hop am), moi hop am = (not goc bass, [3 not rai]) ---
C = ("C3", ["C4", "E4", "G4"]); Am = ("A2", ["A3", "C4", "E4"]); F = ("F2", ["F3", "A3", "C4"]); G = ("G2", ["G3", "B3", "D4"])
Em = ("E2", ["E3", "G3", "B3"]); Dm = ("D3", ["D4", "F4", "A4"])
CHORDS = [[C, Am, F, G], [C, Am, F, G], [F, G, Em, Am], [F, G, C, Am], [C, Am, Dm, G]]

# --- giai dieu: moi doan = 4 o nhip, moi o nhip = list (beat trong o nhip, ten not, do dai beat) ---
A1 = [[(0, "E5", .5), (.5, "G5", .5), (1, "C6", 1), (2, "B5", .5), (2.5, "G5", .5), (3, "E5", 1)],
      [(0, "E5", .5), (.5, "A5", .5), (1, "C6", 1), (2, "B5", .5), (2.5, "A5", .5), (3, "E5", 1)],
      [(0, "F5", .5), (.5, "A5", .5), (1, "C6", 1), (2, "A5", .5), (2.5, "F5", .5), (3, "A5", 1)],
      [(0, "G5", .5), (.5, "B5", .5), (1, "D6", 1), (2, "B5", .5), (2.5, "A5", .5), (3, "G5", .5)]]
A2 = [[(0, "G5", .5), (.5, "E5", .5), (1, "G5", .5), (1.5, "C6", .5), (2, "E6", 1), (3, "D6", 1)],
      [(0, "C6", .5), (.5, "A5", .5), (1, "C6", 1), (2, "B5", .5), (2.5, "A5", .5), (3, "E5", 1)],
      [(0, "A5", .5), (.5, "C6", .5), (1, "F6", 1), (2, "E6", .5), (2.5, "D6", .5), (3, "C6", 1)],
      [(0, "B5", .5), (.5, "D6", .5), (1, "B5", 1), (2, "G5", 1)]]
B1 = [[(0, "C6", 1), (1, "A5", .5), (1.5, "C6", .5), (2, "A5", 1), (3, "G5", 1)],
      [(0, "B5", 1), (1, "G5", .5), (1.5, "B5", .5), (2, "D6", 1), (3, "B5", 1)],
      [(0, "G5", .5), (.5, "B5", .5), (1, "E6", 1), (2, "D6", .5), (2.5, "B5", .5), (3, "G5", 1)],
      [(0, "A5", .5), (.5, "C6", .5), (1, "E6", 1), (2, "C6", .5), (2.5, "A5", .5), (3, "E5", 1)]]
B2 = [[(0, "A5", .5), (.5, "C6", .5), (1, "F6", 1), (2, "E6", .5), (2.5, "C6", .5), (3, "A5", 1)],
      [(0, "B5", .5), (.5, "D6", .5), (1, "G6", 1), (2, "F6", .5), (2.5, "D6", .5), (3, "B5", 1)],
      [(0, "C6", .5), (.5, "E6", .5), (1, "G6", 1), (2, "E6", .5), (2.5, "C6", .5), (3, "G5", 1)],
      [(0, "A5", .5), (.5, "C6", .5), (1, "E6", 1), (2, "D6", .5), (2.5, "C6", .5), (3, "A5", 1)]]
END = [A1[0], A1[1],
       [(0, "D6", .5), (.5, "A5", .5), (1, "F6", 1), (2, "E6", .5), (2.5, "D6", .5), (3, "A5", 1)],
       [(0, "G5", .5), (.5, "B5", .5), (1, "D6", .5), (1.5, "B5", .5), (2, "G5", 1)]]
MELODY = [A1, A2, B1, B2, END]

buf = np.zeros(N + TAIL)
mel, arp, bas, per = np.zeros_like(buf), np.zeros_like(buf), np.zeros_like(buf), np.zeros_like(buf)
shaker_hit = (rng.standard_normal(int(SR * 0.05)))
S = np.fft.rfft(shaker_hit); fr = np.fft.rfftfreq(shaker_hit.size, 1 / SR); S[fr < 5000] = 0
shaker_hit = np.fft.irfft(S, shaker_hit.size) * np.exp(-tt(0.05) * 70)
tick = np.sin(2 * np.pi * 1500 * tt(0.04)) * np.exp(-tt(0.04) * 90)
kick = np.sin(2 * np.pi * np.cumsum(np.linspace(110, 48, int(SR * 0.16))) / SR) * np.exp(-tt(0.16) * 20)

for ph in range(5):
    for bar in range(4):
        b0 = (ph * 4 + bar) * 4                                    # beat dau o nhip
        root, notes = CHORDS[ph][bar]
        for (bt, name, dur) in MELODY[ph][bar]:
            put(mel, marimba(hz(midi(name)), 0.55 if dur < 1 else 0.9), b0 + bt, 0.50)
        for k, n in enumerate([notes[0], notes[1], notes[2], notes[1]]):   # rai 4 not/o nhip (thua, nhe)
            put(arp, marimba(hz(midi(n)), 0.4, 7), b0 + k, 0.10)
        put(bas, bass(hz(midi(root)), 1.4), b0, 0.42)               # beat 1: nhac goc
        put(bas, bass(hz(midi(root) + 7), 1.0), b0 + 2, 0.30)       # beat 3: quang nam
        put(per, kick, b0, 0.18)                                    # chi 1 trong tram nhe moi o nhip
        put(per, tick, b0 + 3, 0.05)                                # 1 tick rat khe o beat 4
        for k in range(4): put(per, shaker_hit, b0 + k + 0.5, 0.05)   # shaker chi o nua beat le

x = mel + arp + bas + per
x = np.tanh(x * 1.0)                                               # chan dinh mem
a = 0.30                                                           # loc thong thap 2 cuc (~2.5kHz moi cuc): cat cao the, nghe am va diu
for _ in range(2):
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x): acc += a * (v - acc); y[i] = acc
    x = y
loop = x[:N].copy(); loop[:TAIL] += x[N:N + TAIL]                  # gap duoi len dau => noi vong
f = int(SR * 0.004); loop[:f] *= np.linspace(0, 1, f); loop[-f:] *= np.linspace(1, 0, f)
loop -= loop.mean()
loop *= 0.10 / np.sqrt(np.mean(loop ** 2))                         # ~ -20 dBFS RMS
peak = np.max(np.abs(loop))
if peak > 0.9: loop *= 0.9 / peak
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with wave.open(OUT, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((loop * 32767).astype("<i2").tobytes())
print("len %.2fs peak %.3f rms %.1f dBFS first %.4f last %.4f" % (N / SR, np.max(np.abs(loop)), 20 * np.log10(np.sqrt(np.mean(loop ** 2))), loop[0], loop[-1]))
