import math, random, struct, wave, os
SR = 44100
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Game', 'Audio')
random.seed(3)

def write(name, data):
    peak = max(1e-6, max(abs(x) for x in data))
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, x / peak * 0.85)) * 32767)) for x in data))

def buf(seconds): return [0.0] * int(SR * seconds)

def ping(data, at, freqs, decay, amp):
    start = int(at * SR)
    for i in range(start, len(data)):
        t = (i - start) / SR
        e = math.exp(-t * decay)
        if e < 0.001: break
        data[i] += amp * e * sum(math.sin(2 * math.pi * f * t) / (k + 1) for k, f in enumerate(freqs))

def click(data, at, length, amp, tone):
    start = int(at * SR)
    prev = 0.0
    for i in range(start, min(len(data), start + int(length * SR))):
        t = (i - start) / SR
        e = math.exp(-t / length * 6)
        n = random.uniform(-1, 1)
        prev = prev + tone * (n - prev)
        data[i] += amp * e * prev

coin = buf(0.55)
ping(coin, 0.0, [2637, 3951, 5274], 14, 0.9)
ping(coin, 0.07, [3136, 4698], 18, 0.7)
click(coin, 0.0, 0.01, 0.6, 0.9)
click(coin, 0.21, 0.03, 0.5, 0.25)
ping(coin, 0.21, [420, 660], 30, 0.5)
write('capsule_coin', coin)

crank = buf(0.85)
for k in range(11):
    at = 0.03 + k * 0.072
    click(crank, at, 0.018, 0.9, 0.55)
    ping(crank, at, [900 + (k % 3) * 60, 1900], 90, 0.35)
write('capsule_crank', crank)

rattle = buf(0.9)
for k in range(26):
    at = random.uniform(0.0, 0.6) ** 1.3
    amp = random.uniform(0.3, 1.0) * (1 - at)
    click(rattle, at, 0.012, amp, 0.7)
    ping(rattle, at, [random.uniform(1500, 2600), random.uniform(3200, 4200)], 110, amp * 0.5)
write('capsule_rattle', rattle)

drop = buf(0.6)
for at, amp in ((0.0, 1.0), (0.16, 0.55), (0.27, 0.3), (0.34, 0.15)):
    click(drop, at, 0.02, amp * 0.7, 0.35)
    ping(drop, at, [310, 520, 1240], 45, amp)
write('capsule_drop', drop)
