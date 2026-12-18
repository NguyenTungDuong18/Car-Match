"""Tao toan bo hieu ung am thanh (WAV 44.1kHz mono 16-bit) bang numpy, khong dung file am thanh ben ngoai.
Chay: python Art/Audio/make_sfx.py   -> ghi Assets/Resources/Audio/Sfx/*.wav
Moi am = vai "nhac cu" don gian: sine/chuong (tong cac hoa am), tieng ro-ro (noise loc), quet tan so (sweep), nhan voi duong bao (envelope).
Ten file = ten enum Sfx trong AudioManager.cs (CamelCase -> snake_case)."""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Audio", "Sfx")
rng = np.random.default_rng(7)


def t_(d): return np.arange(int(SR * d)) / SR


def hz(m): return 440.0 * 2 ** ((m - 69) / 12.0)          # so MIDI -> Hz


def env(t, attack=0.004, decay=8.0):                       # vao nhanh, tat dan theo luy thua
    return np.minimum(1, t / attack) * np.exp(-t * decay)


def sweep(f0, f1, d):                                      # sine quet tan so f0 -> f1 (tich phan pha)
    t = t_(d); f = np.linspace(f0, f1, t.size)
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def bell(f, d, decay=6.0, parts=((1, 1.0), (2.76, 0.35), (5.4, 0.15))):   # chuong: hoa am khong nguyen
    t = t_(d)
    return sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * decay * (1 + 0.4 * i)) for i, (r, a) in enumerate(parts)) * np.minimum(1, t / 0.003)


def marimba(f, d=0.4, decay=7.0):                          # go: co ban + hoa am 4 tat nhanh
    t = t_(d)
    return (np.sin(2 * np.pi * f * t) * np.exp(-t * decay) + 0.35 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * decay * 4)) * np.minimum(1, t / 0.003)


def noise_band(d, lo, hi):                                 # noise loc dai [lo,hi] Hz bang FFT
    n = rng.standard_normal(int(SR * d)); S = np.fft.rfft(n); fr = np.fft.rfftfreq(n.size, 1 / SR)
    S[(fr < lo) | (fr > hi)] = 0
    return np.fft.irfft(S, n.size)


def put(buf, sig, at=0.0):                                 # cong sig vao buf tai thoi diem at (giay)
    i = int(SR * at); buf[i:i + sig.size] += sig[: max(0, buf.size - i)]


def mix(d): return np.zeros(int(SR * d))


def save(name, x, peak=0.8, fade=0.004):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    n = int(SR * fade); x[-n:] *= np.linspace(1, 0, n)      # tat 4ms cuoi: khong tach
    x[:8] *= np.linspace(0, 1, 8)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def whoosh(d, lo, hi, peak_at=0.4):
    t = t_(d); x = noise_band(d, lo, hi)
    return x * np.sin(np.pi * np.clip(t / d, 0, 1) ** peak_at * 1.0) ** 2


os.makedirs(OUT, exist_ok=True)

# xe chay ra: tieng "vroom" quet len + gio
t = t_(0.32)
save("tap_exit", sweep(150, 460, 0.32) * np.minimum(1, t / 0.02) * np.exp(-t * 4) + 0.5 * whoosh(0.32, 400, 2500, 0.6) * 0.5, 0.75)
# bi chan: "bup bup" tram, di xuong
x = mix(0.3); put(x, sweep(240, 190, 0.12) * env(t_(0.12), 0.003, 14)); put(x, sweep(190, 130, 0.16) * env(t_(0.16), 0.003, 12), 0.1)
save("blocked", np.tanh(x * 2.5), 0.7)
# xe dung vat chan: tieng "thud" + tick
t = t_(0.22); save("hit", sweep(130, 45, 0.22) * env(t, 0.002, 16) + 0.4 * noise_band(0.22, 300, 3000) * env(t, 0.001, 70), 0.85)
# vao o bai: "pop" nhe
t = t_(0.14); save("park", sweep(520, 300, 0.14) * env(t, 0.002, 22) + 0.15 * noise_band(0.14, 1500, 6000) * env(t, 0.001, 90), 0.6)
# ghep 3 no: arpeggio C5 E5 G5 C6 + lap lanh
x = mix(0.8)
for i, m in enumerate([72, 76, 79, 84]): put(x, marimba(hz(m), 0.5, 6) + 0.3 * bell(hz(m + 12), 0.5, 9), i * 0.07)
save("match", x, 0.8)
# rao mo: tieng "nang len" (sweep + whoosh) roi 2 not chuong
x = mix(0.8); put(x, sweep(180, 700, 0.35) * np.sin(np.pi * t_(0.35) / 0.35) * 0.6); put(x, whoosh(0.35, 300, 2000) * 0.4)
put(x, bell(hz(79), 0.5, 7), 0.28); put(x, bell(hz(86), 0.5, 7), 0.4)
save("barrier_open", x, 0.8)
# xe dam rao: keng kim loai
t = t_(0.45); x = sum(a * np.sin(2 * np.pi * 330 * r * t) * np.exp(-t * d) for r, a, d in [(1, 1, 7), (2.76, 0.6, 9), (5.4, 0.4, 14), (8.9, 0.25, 20)])
save("barrier_hit", x + 0.5 * noise_band(0.45, 800, 6000) * env(t, 0.001, 80), 0.8)
# bam nut: "tok" ngan
t = t_(0.07); save("ui_click", np.sin(2 * np.pi * 920 * t) * env(t, 0.001, 55) + 0.3 * np.sin(2 * np.pi * 1840 * t) * env(t, 0.001, 90), 0.55)
# bam man khoa: 2 nhip tram
x = mix(0.25); put(x, sweep(210, 190, 0.09) * env(t_(0.09), 0.002, 25)); put(x, sweep(190, 165, 0.12) * env(t_(0.12), 0.002, 20), 0.09)
save("ui_locked", np.tanh(x * 2), 0.5)
# mo bang: "voosh" + pop
x = mix(0.35); put(x, whoosh(0.3, 500, 3500, 0.5) * 0.6); put(x, sweep(380, 700, 0.18) * env(t_(0.18), 0.01, 12) * 0.7, 0.05)
save("panel_open", x, 0.65)
# lat trang: tieng giay
save("page", whoosh(0.18, 1200, 7000, 0.7), 0.5)
# mat sao: 2 nhot di xuong buon
x = mix(0.55); put(x, marimba(hz(67), 0.3, 6)); put(x, marimba(hz(62), 0.4, 5), 0.16)
save("star_fail", x, 0.75)
# bai cho sap day: 2 bip
x = mix(0.35)
for a in (0, 0.15): put(x, np.sin(2 * np.pi * 880 * t_(0.09)) * env(t_(0.09), 0.003, 18) * 1.0, a)
save("warn", np.tanh(x * 1.5), 0.6)
# loi khen / combo: chuong lap lanh di len
x = mix(0.7)
for i, m in enumerate([76, 79, 84, 88]): put(x, bell(hz(m), 0.4, 8), i * 0.06)
save("combo", x, 0.7)
# sao bat len: "ting" (AudioManager doi pitch tang dan)
save("star_pop", bell(hz(84), 0.6, 5.5) + 0.3 * bell(hz(96), 0.6, 12), 0.8)
# thang: fanfare C5 E5 G5 C6 roi hop am C-E-G-C keo dai
x = mix(2.0)
for i, m in enumerate([72, 76, 79, 84]): put(x, marimba(hz(m), 0.5, 5) + 0.4 * bell(hz(m + 12), 0.5, 7), i * 0.13)
for m in (72, 76, 79, 84, 91): put(x, 0.6 * marimba(hz(m), 1.3, 2.6) + 0.35 * bell(hz(m), 1.3, 3), 0.55)
save("win", x, 0.85)
# thua: 4 nhot di xuong "wah"
x = mix(1.5)
for i, (a, b) in enumerate([(65, 64), (64, 63), (62, 61), (60, 55)]):
    d = 0.3 if i < 3 else 0.7; tt = t_(d)
    put(x, sweep(hz(a), hz(b), d) * env(tt, 0.01, 4) * 0.8 + 0.2 * sweep(hz(a) * 2, hz(b) * 2, d) * env(tt, 0.01, 6), i * 0.28)
save("lose", x, 0.75)
# thanh tuu: 2 nhot chuong diu
x = mix(0.9); put(x, bell(hz(79), 0.8, 4), 0); put(x, bell(hz(84), 0.8, 4), 0.16)
save("toast", x, 0.7)
print("ok", sorted(os.listdir(OUT)))
