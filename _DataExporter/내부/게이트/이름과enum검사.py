# -*- coding: utf-8 -*-
import os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
os.chdir(ROOT)
import openpyxl, glob, os, re, io
CHECK={'Cd','Cdr','Dmg','Dps','Mul','Mult','Frac','Spd','Sec','Amp','Sup','Rof','Emp','Grav','Int','Orb',
       'Lv','Xp','Def','Bhole','Escf','Msl','Cnt','Idx','Num','Val','Cfg','Btn','Img','Vfx','Sfx','Prev','Cur','Tmp','Var','Obj','Elem'}
def words(n): return re.findall(r'[A-Z][a-z0-9]*|[a-z0-9]+', n)

# 색 — WARNING 은 노랑, ERROR 는 빨강. 윈도우 콘솔은 VT 를 켜 줘야 먹는다.
import sys
COLOR_ON = ((sys.stdout.isatty() or bool(os.environ.get('FORCE_COLOR')))
            and not os.environ.get('NO_COLOR'))
if COLOR_ON and os.name == 'nt':
    try:
        import ctypes
        h = ctypes.windll.kernel32.GetStdHandle(-11)
        mode = ctypes.c_ulong()
        if ctypes.windll.kernel32.GetConsoleMode(h, ctypes.byref(mode)):
            ctypes.windll.kernel32.SetConsoleMode(h, mode.value | 0x0004)
    except Exception:
        COLOR_ON = False
YELLOW = '\x1b[93m' if COLOR_ON else ''
RED = '\x1b[91m' if COLOR_ON else ''
GREEN = '\x1b[92m' if COLOR_ON else ''
OFF = '\x1b[0m' if COLOR_ON else ''
HERE = os.path.dirname(os.path.abspath(__file__))

# UnityEngine/UnityEditor/System/TMPro 직속 타입과 같은 이름을 enum 에 쓰면
# 그 타입이 Game.* 전 파일에서 가려진다 (namespace Game 바로 아래에 나므로).
# 런타임 어셈블리는 멀쩡하고 에디터 어셈블리만 깨져서 늦게 발견된다.
# 목록은 unity타입목록/ 이 만든다 — 다시 만들려면 그 폴더에서 dotnet run --project unity타입목록
RESERVED_PATH = os.path.join(HERE, 'unity_type_names.txt')
reserved = set()
if os.path.exists(RESERVED_PATH):
    with io.open(RESERVED_PATH, encoding='utf-8') as f:
        for line in f:
            line = line.strip()
            if line and not line.startswith('#'):
                reserved.add(line)
# 내보내기가 걷는 접두사와 같게 맞춘다 — 걸러지는 이름에는 명명 규칙을 적용하지 않는다.
COMMENT_PREFIX = ('~', '#')
EXCL_PREFIX = ('_',) + COMMENT_PREFIX
enums={}
# enum 정의는 첫 글자로 파일이 갈린다 (_Enum/_EnumA ... _EnumW) — 폴더째 재귀로 전수를 읽는다
for ep in sorted(glob.glob('_DataExporter/GameData/**/_Enum*.xlsx', recursive=True)):
    if os.path.basename(ep).startswith(COMMENT_PREFIX): continue
    ws=openpyxl.load_workbook(ep,read_only=True).active
    it=ws.iter_rows(values_only=True); hdr=list(next(it)); rows=list(it)
    for j,h in enumerate(hdr):
        if not h or str(h).startswith(COMMENT_PREFIX): continue
        enums[str(h)]=[str(r[j]) for r in rows if j<len(r) and r[j] and not str(r[j]).startswith(COMMENT_PREFIX)]
bad=[]
reserved_hit=[]
if not reserved:
    reserved_hit.append('예약 이름 목록이 없다 — unity_type_names.txt 를 다시 만든다')
for name,ms in enums.items():
    if name in reserved: reserved_hit.append('예약 이름 '+name+' (UnityEngine/UnityEditor/System/TMPro 직속 타입과 겹친다)')
for name,ms in enums.items():
    if not name.endswith('Type'): bad.append('접미 '+name)
    if len(name)>1 and name[0]=='E' and name[1].isupper(): bad.append('E접두 '+name)
    for m in ms:
        if m[0].islower(): bad.append('소문자 '+name+'.'+m)
        for w in words(m):
            if w in CHECK: bad.append('줄임말 '+name+'.'+m+' <'+w+'>')
sheets=[]; files=[]; mismatch=[]
EXCL_DIR='ShipExclusive'
for q in glob.glob('_DataExporter/GameData/**/*.xlsx',recursive=True):
    b=os.path.basename(q)
    if b.startswith(EXCL_PREFIX): continue
    stem=os.path.splitext(b)[0]
    if stem[0].islower(): files.append('소문자 '+q)
    if '_' in stem and not re.match(r'^\d\d_', stem): files.append('snake '+q)
    if EXCL_DIR not in q:
        for w in words(stem):
            if w in CHECK: files.append('줄임말 '+w+' '+q)
    try: wb=openpyxl.load_workbook(q,read_only=True); ws=wb.active
    except Exception: continue
    t=ws.title
    if t!='Enum' and not t.startswith(EXCL_PREFIX):
        if t[0].islower(): sheets.append('소문자 '+t)
        if '_' in t: sheets.append('snake '+t)
        for w in words(t):
            if w in CHECK: sheets.append('줄임말 '+w+' '+t)
    it2=ws.iter_rows(values_only=True)
    try: h=[str(x) if x else '' for x in next(it2)]; ty=list(next(it2))
    except StopIteration: continue
    data=[r for r in it2 if r and r[0] not in (None,'')]
    for i,c in enumerate(h):
        if not c or c.startswith(EXCL_PREFIX): continue
        tt=str(ty[i]) if i<len(ty) and ty[i] else ''
        base=tt.rstrip('!').replace('Array','')
        if base in enums:
            for r in data:
                v=r[i] if i<len(r) else None
                if v in (None,''): continue
                parts=str(v).split(',') if 'Array' in tt else [str(v)]
                for part in parts:
                    part=part.strip()
                    if part and part not in enums[base]:
                        mismatch.append(t+'.'+c+' = '+part+' (enum '+base+')')
    wb.close()
# 내보내기는 이 검사보다 앞에 이미 끝났다 — 여기서 걸려도 JSON 은 뽑혀 있다.
# 그래서 「안 뽑힌다」가 아니라 「뽑혔지만 이걸 고쳐야 한다」로 적는다.
OUTCOME = {
    '예약 이름 충돌': ('error',
                  'JSON 은 뽑혔다. 그대로 두면 유니티 에디터 어셈블리가 깨진다 — 엑셀에서 이름을 바꿔라'),
    'enum 정의 위반': ('warn', 'JSON 은 뽑혔다. enum 정의를 한 곳에 모아라'),
    '시트명 위반': ('warn', 'JSON 은 뽑혔다. 시트명이 테이블명이라 그 이름 그대로 박힌다'),
    '파일명 위반': ('warn', 'JSON 은 뽑혔다. 파일명이 FilePath 로 박힌다'),
    'enum 값 불일치': ('warn', 'JSON 은 뽑혔다. 없는 멤버는 런타임에 파싱이 실패한다'),
}
for n,items in [('예약 이름 충돌',reserved_hit),('enum 정의 위반',bad),('시트명 위반',sheets),('파일명 위반',files),('enum 값 불일치',mismatch)]:
    count = len(set(items))
    kind, note = OUTCOME[n]
    if count == 0:
        print('%s## %s 0%s' % (GREEN, n, OFF))
        continue
    color = RED if kind == 'error' else YELLOW
    print('%s## %s %d — %s%s' % (color, n, count, note, OFF))
    for x in sorted(set(items))[:30]: print('%s   %s%s' % (color, x, OFF))

# 예약 이름 충돌만 종료 코드로 낸다 - 내보내기 bat 이 이 코드로 판정한다.
# (나머지 항목은 결과 파일로만 본다.)
if reserved_hit:
    import sys
    sys.exit(1)
