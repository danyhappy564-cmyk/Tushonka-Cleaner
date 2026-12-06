# 원작 odt1/SPT-EngineFixes 갱신을 투숀카로 옮긴다(3방향 병합).
# 원작의 옛 커밋(base)과 새 커밋(new)을 투숀카와 똑같이 바꾼 뒤(이름공간·머리 주석), 투숀카 파일 위에 git merge-file로 합친다.
# 투숀카에서 손댄 부분(양보·잠금 등)은 남고, 원작에서 바뀐 부분만 들어온다. 겹치면 충돌 표시를 남기고 목록에 적는다.
# 사용: python tools/ef-update.py <원작 클론> <base 커밋> <new 커밋> [--write]
#   --write 없으면 무엇이 바뀌는지만 보여 준다. 네이티브 DLL은 복사하지 않는다(native/EngineFixes/build.ps1로 다시 빌드).
import os
import re
import subprocess
import sys
import tempfile

sys.stdout.reconfigure(encoding='utf-8')
up, base, new = sys.argv[1], sys.argv[2], sys.argv[3]
WRITE = '--write' in sys.argv
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EF = os.path.join(REPO, 'src', 'Tushonka.Cleaner.Client', 'EngineFixes')
NS = 'Tushonka.Cleaner.Client.EngineFixes'


def target(p):
    """원작 경로 → 투숀카 경로. 옮기지 않는 파일은 None."""
    if p == 'Client/Plugin.cs':
        return os.path.join(EF, 'Original', 'Plugin.cs')
    m = re.match(r'Client/(Config|Core|NativePatches|Systems)/(.+\.cs)$', p)
    if m:
        return os.path.join(EF, m.group(1), m.group(2))
    if p == 'Tests/EngineFixes.Tests/Program.cs':
        return os.path.join(REPO, 'tests', 'EngineFixes.Tests', 'Program.cs')
    m = re.match(r'Native/(.+\.c)$', p)
    if m:
        return os.path.join(REPO, 'native', 'EngineFixes', m.group(1))
    return None


def show(rev, p):
    r = subprocess.run(['git', '-C', up, 'show', f'{rev}:{p}'], capture_output=True)
    return r.stdout.decode('utf-8') if r.returncode == 0 else None


def rename(text):
    text = re.sub(r'(?<![\w.])EngineFixes\.(Config|Core|NativePatches|Systems|Tests)\b', NS + r'.\1', text)
    text = re.sub(r'^namespace EngineFixes;', f'namespace {NS};', text, flags=re.M)
    text = re.sub(r'^namespace EngineFixes\b(?!\.)', f'namespace {NS}', text, flags=re.M)
    return text


def header_of(ours, base_body):
    """투숀카 파일에서 원작 본문 앞에 붙인 머리 줄들."""
    first = next((l for l in base_body.split('\n') if l.strip()), '')
    lines = ours.split('\n')
    for i, l in enumerate(lines[:12]):
        if l.rstrip('\r') == first.rstrip('\r'):
            return '\n'.join(lines[:i]) + ('\n' if i else '')
    return None


changed = subprocess.run(['git', '-C', up, 'diff', '--name-only', base, new], capture_output=True, text=True).stdout.split()
new7 = subprocess.run(['git', '-C', up, 'rev-parse', '--short=7', new], capture_output=True, text=True).stdout.strip()
base7 = base[:7]
skip, added, clean, conflict, same = [], [], [], [], []
for p in changed:
    t = target(p)
    if not t:
        skip.append(p); continue
    b, n = show(base, p), show(new, p)
    if n is None:
        skip.append(p + ' (원작에서 지움 — 손으로 확인)'); continue
    b_t, n_t = (rename(b) if b else None), rename(n)
    if not os.path.exists(t):
        # 원작은 프로젝트 전체 nullable, 투숀카는 파일마다 켬(12-07: 안 붙이면 경고 78개)
        hdr = f'// Copyright (c) 2026 ODT - MIT License (see NOTICE.md).\n// From odt1/SPT-EngineFixes {new7} {p}; namespace renamed for Tushonka Cleaner, logic unchanged.\n#nullable enable\n'
        if not p.endswith('.cs'):
            hdr = ''
        added.append(os.path.relpath(t, REPO))
        if WRITE:
            open(t, 'w', encoding='utf-8', newline='').write(hdr + n_t)
        continue
    # 작업 폴더는 autocrlf로 CRLF, 원작은 LF → 그대로 비교하면 줄마다 달라 전체 충돌(12-07). LF로 맞춰 합치고 LF로 쓴다(커밋 때 git이 맞춤).
    ours = open(t, encoding='utf-8-sig', newline='').read().replace('\r\n', '\n')
    if b_t is None:
        conflict.append(os.path.relpath(t, REPO) + ' (투숀카에 있는데 원작 base에 없음)'); continue
    hdr = header_of(ours, b_t)   # .c도 머리 주석 2줄이 붙어 있음(12-07 patchmem.c 전체 충돌)
    if hdr is None:
        conflict.append(os.path.relpath(t, REPO) + ' (머리 줄을 못 찾음)'); continue
    if ours == hdr + b_t:
        same.append(os.path.relpath(t, REPO))
    new_hdr = hdr.replace(base7, new7)
    with tempfile.TemporaryDirectory() as d:
        fo, fb, fn = (os.path.join(d, x) for x in ('ours', 'base', 'new'))
        open(fo, 'w', encoding='utf-8', newline='').write(ours.replace(base7, new7, 1) if hdr else ours)
        open(fb, 'w', encoding='utf-8', newline='').write(new_hdr + b_t)
        open(fn, 'w', encoding='utf-8', newline='').write(new_hdr + n_t)
        r = subprocess.run(['git', 'merge-file', '-p', '-L', 'tushonka', '-L', f'upstream {base7}', '-L', f'upstream {new7}', fo, fb, fn], capture_output=True)
        out = r.stdout.decode('utf-8')
    (clean if r.returncode == 0 else conflict).append(os.path.relpath(t, REPO) + ('' if r.returncode == 0 else f' (충돌 {r.returncode}곳)'))
    if WRITE:
        open(t, 'w', encoding='utf-8', newline='').write(out)

print(f'원작 {base7} → {new7}, 바뀐 파일 {len(changed)}개')
print('새 파일:', *added, sep='\n  ')
print('깨끗이 합침:', *clean, sep='\n  ')
print('  (그중 투숀카가 원작과 똑같던 파일', len(same), '개)')
print('충돌:', *conflict, sep='\n  ')
print('옮기지 않음:', *skip, sep='\n  ')
if not WRITE:
    print('미리보기 — --write로 실제 반영')
