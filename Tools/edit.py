# Applies exact text replacements to a file and stops when one does not fit: import edit; edit.go(path, [(old, new[, count]), ...])
def go(path, subs):
    raw = open(path, encoding='utf8', newline='').read(); s = raw.replace('\r\n', '\n'); bad = 0
    for x in subs:
        old, new = x[0], x[1]; want = x[2] if len(x) > 2 else 1; n = s.count(old)
        if n != want and not (want == 0 and n > 0): print(path, 'expected', want, 'found', n, ':', old[:90]); bad += 1; continue
        s = s.replace(old, new)
    if bad: raise SystemExit(1)
    open(path, 'w', encoding='utf8', newline='').write(s.replace('\n', '\r\n') if '\r\n' in raw else s)
