"""Score local QA clips. Do not publish audio or assume speaker-independent accuracy."""
from pathlib import Path
from statistics import median
import re
import unicodedata
import wave

def distance(a, b):
    costs = list(range(len(b)+1))
    for i, x in enumerate(a, 1):
        nxt = [i]
        for j, y in enumerate(b, 1):
            nxt.append(min(nxt[-1]+1, costs[j]+1, costs[j-1]+int(x != y)))
        costs = nxt
    return costs[-1]

def normalize(text):
    return ' '.join(''.join(c for c in unicodedata.normalize("NFC", text.casefold())
                             if not unicodedata.category(c).startswith('P')).split())

def score(root):
    labels = {}
    for line in (root/'voice.txt').read_text('utf-8-sig').splitlines():
        n, prompt = re.fullmatch(r"fixture=(\d+).*?expected=(.+)", line).groups()
        labels[int(n)] = normalize(prompt)
    samples = {}
    for line in (root/'listen.txt').read_text('utf-8-sig').splitlines():
        n, ms, mb, answer = re.fullmatch(r"fixture=(\d+) ms=(\d+) peak_mb=(\d+).*?transcript=(.*)", line).groups()
        key = int(n)
        ref = labels[{5: 1, 6: 2}.get(key, key)]
        hyp = normalize(answer)
        with wave.open(str(root/f'input-{key}.wav'), 'rb') as f:
            duration = f.getnframes()/f.getframerate()
        expected, actual = ref.replace(' ', ''), hyp.replace(' ', '')
        samples[key] = (distance(ref.split(), hyp.split()), len(ref.split()),
                        distance(expected, actual), len(expected), int(ms), duration, int(mb))
    assert set(samples) == set(range(7))
    for name, ids in [('English', [0, 1, 5]), ('Bengali', [2, 3, 6]), ('Mixed', [4]), ('All', range(7))]:
        rows = [samples[i] for i in ids]
        w, n, c, total, elapsed, seconds, _ = map(sum, zip(*rows))
        print(f'{name}: WER {w}/{n}={w/n:.2%} CER {c}/{total}={c/total:.2%} '
              f'final median {median(r[4] for r in rows)} ms RTF {elapsed/1000/seconds:.2f} '
              f'peak {max(r[6] for r in rows)} MiB')

if __name__ == '__main__':
    score(Path(__file__).resolve().parents[1]/'build')
