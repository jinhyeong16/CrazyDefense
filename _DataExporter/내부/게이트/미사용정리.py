# -*- coding: utf-8 -*-
import os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
os.chdir(ROOT)
import openpyxl, glob, io, re, sys
sys.stdout.reconfigure(errors='replace')

GAMEDATA = '_DataExporter/GameData'
JSONOUT = 'Assets/GameData'
GENOUT = 'Assets/Scripts/DataLoader/Generated'
SCRIPTS = 'Assets/Scripts'

# 색 — 걸린 항목 줄만 노랑. 개수 머리줄은 그대로 둔다.
COLOR_ON = ((sys.stdout.isatty() or bool(os.environ.get('FORCE_COLOR')))
            and not os.environ.get('NO_COLOR'))
if COLOR_ON and os.name == 'nt':
    try:
        import ctypes
        _handle = ctypes.windll.kernel32.GetStdHandle(-11)
        _mode = ctypes.c_ulong()
        if ctypes.windll.kernel32.GetConsoleMode(_handle, ctypes.byref(_mode)):
            ctypes.windll.kernel32.SetConsoleMode(_handle, _mode.value | 0x0004)
    except Exception:
        COLOR_ON = False
YELLOW = '\x1b[93m' if COLOR_ON else ''
OFF = '\x1b[0m' if COLOR_ON else ''


def paint(line):
    if line.startswith('   ') and line.strip():
        return YELLOW + line + OFF
    return line


APPLY = '--apply' in sys.argv
WANT_JSON = '--json' in sys.argv or '--cs' not in sys.argv
WANT_CS = '--cs' in sys.argv or '--json' not in sys.argv

# 익스포터의 출력 이름 규칙을 그대로 쓴다 (smart_exporter.js)
#   enum 정의 파일(_Enum*) → _Enum/_Enum.json · flushEnumJson (파일이 몇 개든 출력은 하나고
#                                              유니티 GameEnumGenerator 가 그 폴더를 읽는다)
#   그 밖의 파일          → 시트명.json      · createJsonFiles
#   데이터 클래스(.cs) 는 시트명만 나온다 (enum 파일은 CS 를 안 만든다)
ENUM_OUTPUT = '_Enum'
ENUM_DIR = os.path.join(JSONOUT, ENUM_OUTPUT)

json_expected = {}
cs_expected = set()
for q in glob.glob(GAMEDATA + '/**/*.xlsx', recursive=True):
    b = os.path.basename(q)
    if b.startswith('~$'):
        continue
    base = b[:-5]
    if '_enum' in base.lower():
        continue
    try:
        wb = openpyxl.load_workbook(q, read_only=True)
    except Exception:
        continue
    for s in wb.sheetnames:
        if '~' in s:
            continue
        json_expected.setdefault(s, q)
        cs_expected.add(s)
    wb.close()

lines = []
todo = []

# ── JSON — 코드가 이름으로만 찾으므로 참조 검사가 필요 없다 ─────────
if WANT_JSON:
    bylower = {}
    for k in json_expected:
        bylower.setdefault(k.lower(), []).append(k)

    keep, recase, unused, enum_held = [], [], [], []
    # enum 출력은 GameEnumGenerator 의 유일한 입력이다 (파일명에 _Enum 이 들어간 것을 다 읽는다).
    # 지운 뒤 디스크에 enum 출력이 하나도 안 남으면 GameEnum.cs 생성 입력이 0 이 된다 — 그건 막는다.
    # 엑셀에 후속 파일이 있느냐가 아니라 '디스크에 남느냐' 가 조건이다 (내보내기 전이면 아직 없다).
    # enum 출력의 진짜 자리는 하위 폴더다. 거기 있으면 루트의 옛 파일은 지워도 된다.
    enum_in_dir = glob.glob(os.path.join(ENUM_DIR, '*.json'))
    for p in sorted(glob.glob(JSONOUT + '/*.json')):
        name = os.path.basename(p)[:-5]
        if name in json_expected:
            keep.append(name)
        elif bylower.get(name.lower()):
            recase.append((name, bylower[name.lower()][0]))
        elif '_enum' in name.lower() and len(enum_in_dir) == 0:
            enum_held.append(name)
        else:
            unused.append(name)

    lines.append('## JSON — 엑셀 출력 이름 %d · 파일 %d'
                 % (len(json_expected), len(keep) + len(recase) + len(unused) + len(enum_held)))
    lines.append('## 정상 %d · 대소문자 교정 %d · 미사용 %d · 보류 %d'
                 % (len(keep), len(recase), len(unused), len(enum_held)))
    for a, b in recase:
        lines.append('   교정 대상  %s.json → %s.json'
                     '   (윈도는 같은 파일로 보고 내용만 덮으므로 개명이 안 먹힌다)' % (a, b))
        todo.append(('recase-json', a, b))
    for a in unused:
        lines.append('   미사용     %s.json' % a)
        todo.append(('del-json', a, None))
    for a in enum_held:
        lines.append('   보류       %s.json  — enum 출력인데 %s 에 대신할 것이 없다 '
                     '(지우면 GameEnum.cs 생성 입력이 0 이 된다). 내보내기를 먼저 돌린다'
                     % (a, ENUM_DIR.replace(chr(92), '/')))
    lines.append('')

# ── 생성 C# — 손으로 쓴 코드가 참조할 수 있어 규칙이 다르다 ─────────
if WANT_CS:
    others = []
    for f in glob.glob(SCRIPTS + '/**/*.cs', recursive=True):
        if os.sep + 'Generated' + os.sep in f:
            continue
        others.append(io.open(f, encoding='utf-8-sig', errors='ignore').read())
    blob = '\n'.join(others)

    unused_cs, held = [], []
    for f in sorted(glob.glob(GENOUT + '/*.cs')):
        name = os.path.basename(f)[:-3]
        if name == 'Containers.Generated' or name in cs_expected:
            continue
        hits = len(re.findall(r'\b' + re.escape(name) + r'\b', blob))
        if hits == 0:
            unused_cs.append(name)
        else:
            held.append((name, hits))

    lines.append('## 생성 C# — 엑셀 시트 %d · 클래스 %d'
                 % (len(cs_expected), len(glob.glob(GENOUT + '/*.cs')) - 1))
    lines.append('## 미사용 %d · 참조가 남아 보류 %d' % (len(unused_cs), len(held)))
    for a in unused_cs:
        lines.append('   미사용     %s.cs' % a)
        todo.append(('del-cs', a, None))
    for a, n in held:
        lines.append('   보류       %s.cs  — Generated 밖에서 %d번 등장한다 '
                     '(주석이라도 남으면 안 지운다)' % (a, n))
    lines.append('')

# ── 실행 ────────────────────────────────────────────────────────────
done = []
if APPLY:
    for kind, a, b in todo:
        if kind == 'recase-json':
            for ext in ('.json', '.json.meta'):
                src, dst = os.path.join(JSONOUT, a + ext), os.path.join(JSONOUT, b + ext)
                if os.path.exists(src):
                    tmp = src + '.recase'
                    os.rename(src, tmp)
                    os.rename(tmp, dst)
                    done.append('교정 ' + b + ext)
        elif kind == 'del-json':
            for ext in ('.json', '.json.meta'):
                p = os.path.join(JSONOUT, a + ext)
                if os.path.exists(p):
                    os.remove(p)
                    done.append('삭제 ' + a + ext)
        elif kind == 'del-cs':
            for ext in ('.cs', '.cs.meta'):
                p = os.path.join(GENOUT, a + ext)
                if os.path.exists(p):
                    os.remove(p)
                    done.append('삭제 ' + a + ext)
    lines.append('## 실행 결과 %d건' % len(done))
    for d in done:
        lines.append('   ' + d)
else:
    lines.append('## 목록만 냈다 — 실제로 지우려면 --apply 를 붙인다.'
                 ' JSON 은 이미 뽑혔고 이 단계는 지우기만 한다')

print(chr(10).join(paint(line) for line in lines))
