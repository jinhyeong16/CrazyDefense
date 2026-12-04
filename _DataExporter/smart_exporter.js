const fs = require('fs');
const path = require('path');
const XLSX = require('xlsx');
const { generateDataClass, generateContainersFile, findKeyColumn, normalizeEnumName, setKnownEnums } = require('./class_generator');

// 색 — WARNING 은 노랑, ERROR 는 빨강. 파이프로 넘기거나 NO_COLOR 면 끈다.
const COLOR_ON = (process.stdout.isTTY === true || !!process.env.FORCE_COLOR)
    && !process.env.NO_COLOR;
const PAINT = {
    yellow: COLOR_ON ? '\x1b[93m' : '',
    red: COLOR_ON ? '\x1b[91m' : '',
    green: COLOR_ON ? '\x1b[92m' : '',
    off: COLOR_ON ? '\x1b[0m' : ''
};
const STRIP_COLOR = /\x1b\[[0-9;]*m/g;

class SmartExcelExporter {
    constructor(options = {}) {
        // Side-project friendly defaults
        this.gamedataPath = options.gamedataPath || path.join(process.cwd(), 'gamedata');
        this.jsonOutputPath = options.jsonOutputPath || path.join(process.cwd(), 'jsondata');
        this.configPath = options.configPath || path.join(process.cwd(), 'config.json');
        this.csOutputPath = options.csOutputPath || null;
        this.csOnly = options.csOnly || false;
        this.pruneContainers = options.pruneContainers || false;
        this.allSchemas = {};
        this.verbose = options.verbose || false;

        // 시트별 컬럼 스키마(이름/자료형) — C# 클래스 생성용
        this.schemas = {};

        // 하위 폴더 조각들을 시트명으로 모아 두는 곳. 파일 순회가 끝나면 한 테이블로 낸다.
        this.mergedSheets = {};

        // 자료형 매핑 (배열은 '<자료형>array' 형태만 허용, json 금지)
        this.typeMap = {
            'int': 'number',
            'float': 'number',
            'double': 'number',
            'number': 'number',
            'string': 'string',
            'text': 'string',
            'bool': 'boolean',
            'boolean': 'boolean',
            'intarray': 'intarray',
            'floatarray': 'floatarray',
            'stringarray': 'stringarray',
            'stringarray|': 'stringarray',
            'null': 'null'
        };

        // enum 정의(_Enum)에서 수집: enum명 -> 멤버(소문자) Set. 타입행에 enum명만 적으면 enum으로 인식한다.
        this.enumDefs = new Map();

        // enum 정의 파일은 여러 개(_EnumA, _EnumB ...)여도 출력은 _Enum.json 하나다.
        // 파일별 조각을 여기 모아 두고 flushEnumJson 이 전수를 한 번에 쓴다.
        this.enumFileTables = new Map();
        this.enumNameViolations = new Set();
        this.enumJsonDirty = false;

        // 이름 앞에 붙이면 내보내기에서 빠지는 접두사 — 파일·폴더·시트·컬럼·enum 이름 공통이다.
        // '~' 는 Excel 임시 파일(~$...)도 같이 걷는다. '_' 는 config 의 Exclude*Prefix 가 따로 갖는다
        // (enum 정의 파일 `_Enum` 이 예외라 규칙이 다르다).
        this.excludeNamePrefixes = ['~', '#'];

        // 제외 패턴 — 이름 전체로 재는 것만 남긴다
        this.excludePatterns = [
            /\.tmp$/,
            /^\.git/,
            /^Thumbs\.db$/,
            /^\.DS_Store$/
        ];

        this.loadConfig();
        this.initializeExcludePatterns();
        this.loadEnumDefinitions();
    }

    /**
     * enum 정의 파일(_Enum 등)에서 enum명/멤버를 미리 수집한다.
     * 타입행에 'CurrencyType'처럼 enum명만 적으면 enum으로 파싱하기 위한 사전 정보.
     */
    loadEnumDefinitions() {
        if (!fs.existsSync(this.gamedataPath)) {
            return;
        }

        // 파일명 순서가 곧 _Enum.json 의 항목 순서다 (GameEnum.cs 의 enum 선언 순서가 된다).
        // ⚠ 재귀로 훑는다 — enum 정의를 폴더로 묶어도(`GameData/_Enum/_EnumA.xlsx`) 찾아야 한다.
        const enumFiles = this.collectExcelFilesRecursive(this.gamedataPath, '')
            .filter(file => !this.isExcluded(file))
            .filter(file => this.isEnumFile(file))
            .sort();

        for (const filename of enumFiles) {
            try {
                const workbook = XLSX.readFile(path.join(this.gamedataPath, filename), {
                    cellStyles: false,
                    cellFormulas: false,
                    sheetStubs: false
                });

                const collected = this.collectEnumEntries(workbook, filename);
                this.enumFileTables.set(filename, collected);
                for (const entry of collected.entries) {
                    if (!this.enumDefs.has(entry.Enum)) {
                        this.enumDefs.set(entry.Enum, new Set());
                    }
                    this.enumDefs.get(entry.Enum).add(entry.Value.toLowerCase());
                }
            } catch (error) {
                this.log(`enum 정의 로드 실패 (${filename}): ${error.message}`, 'warning');
            }
        }

        setKnownEnums([...this.enumDefs.keys()]);
        if (this.enumDefs.size > 0) {
            this.log(`enum 정의 로드 완료: ${this.enumDefs.size}개 (${[...this.enumDefs.keys()].join(', ')})`, 'debug');
        }
    }

    /**
     * enum 정의 워크북 하나를 {Enum, Value} 항목 배열로 읽는다.
     * 열 하나 = enum 하나 (헤더 셀 = enum 이름, 아래 셀들 = 멤버)
     * 멤버 순서가 곧 enum 값이므로 시트에 적힌 순서를 그대로 지킨다.
     */
    collectEnumEntries(workbook, filename) {
        const entries = [];
        const sheets = [];

        for (const sheetName of workbook.SheetNames) {
            // 제외 접두사 시트만 걷는다 ('_' 접두사 시트 제외 규칙은 적용하지 않음)
            if (this.hasExcludedNamePrefix(sheetName)) {
                continue;
            }

            const rows = XLSX.utils.sheet_to_json(workbook.Sheets[sheetName], { header: 1, defval: null });
            if (rows.length < 2) {
                continue;
            }

            const headerRow = rows[0];
            let sheetEntryCount = 0;

            for (let col = 0; col < headerRow.length; col++) {
                const rawEnumName = headerRow[col] == null ? '' : String(headerRow[col]).trim();
                if (rawEnumName === '' || this.hasExcludedNamePrefix(rawEnumName)) {
                    continue;
                }

                // enum 네이밍 컨벤션 강제: E접두사 제거 + 'Type' 접미사 필수
                const enumName = normalizeEnumName(rawEnumName);
                if (enumName !== rawEnumName) {
                    this.enumNameViolations.add(`${filename}: '${rawEnumName}' -> '${enumName}'`);
                }

                for (let row = 1; row < rows.length; row++) {
                    const cell = rows[row] ? rows[row][col] : null;
                    const member = cell == null ? '' : String(cell).trim();
                    if (member === '' || this.hasExcludedNamePrefix(member)) {
                        continue;
                    }
                    entries.push({ Enum: enumName, Value: member });
                    sheetEntryCount++;
                }
            }

            if (sheetEntryCount > 0) {
                sheets.push(sheetName);
            }
        }

        return { entries: entries, sheets: sheets };
    }

    /** enum 정의 파일이 몇 개든 출력은 이 이름 하나다 */
    enumJsonBaseName() {
        const pattern = this.enumFilePatterns && this.enumFilePatterns.length > 0
            ? this.enumFilePatterns[0] : '_Enum';
        return pattern.replace(/\*/g, '');
    }

    /**
     * 타입행 값이 enum 표기인지 판별해 enum명을 돌려준다 (아니면 null).
     * - 'CurrencyType'  : enum 정의에 있으면 enum (권장 표기)
     * - 'enum:XxxType'  : 폐기된 표기, 경고 후 호환 처리
     */
    resolveEnumType(baseType) {
        const t = String(baseType || '').trim();
        if (t.toLowerCase().startsWith('enum:')) {
            return normalizeEnumName(t.slice('enum:'.length));
        }
        if (this.enumDefs.has(t)) {
            return t;
        }
        const normalized = normalizeEnumName(t);
        if (/^E?[A-Z]/.test(t) && this.enumDefs.has(normalized)) {
            return normalized;
        }
        return null;
    }

    /**
     * 설정 파일 로드
     */
    loadConfig() {
        try {
            if (fs.existsSync(this.configPath)) {
                const config = JSON.parse(fs.readFileSync(this.configPath, 'utf8'));
                this.config = config;
                this.log(`설정 파일 로드 완료: ${this.configPath}`, 'success');
            } else {
                this.config = {};
                this.log(`설정 파일이 없습니다. 기본 설정 사용: ${this.configPath}`, 'warning');
            }
        } catch (error) {
            this.log(`설정 파일 로드 실패: ${error.message}`, 'stop');
            this.config = {};
        }
    }

    /**
     * 제외 패턴 초기화
     */
    initializeExcludePatterns() {
        // 컬럼 제외 패턴
        this.excludeColumnPrefix = this.config.ExcludeColumnPrefix || '_';
        this.excludeColumnPatterns = this.config.ExcludeColumnPatterns || ['_*'];

        // 시트 제외 패턴
        this.excludeSheetPrefix = this.config.ExcludeSheetPrefix || '_';
        this.excludeSheetPatterns = this.config.ExcludeSheetPatterns || ['_*'];

        // enum 정의 파일 패턴 — '_' 접두사 제외 규칙의 예외.
        // 파일명에 패턴이 포함되면 enum 정의 파일로 취급한다 (JSON만 생성, CS 미생성).
        this.enumFilePatterns = this.config.EnumFilePatterns || ['_Enum'];

        this.log(`컬럼 제외 접두사: ${this.excludeColumnPrefix}`, 'debug');
        this.log(`시트 제외 접두사: ${this.excludeSheetPrefix}`, 'debug');
    }

    /**
     * 이름이 제외 접두사로 시작하는지 확인 (파일·폴더·시트·컬럼·enum 공통)
     */
    hasExcludedNamePrefix(name) {
        if (!name) return false;

        return this.excludeNamePrefixes.some(prefix => name.startsWith(prefix));
    }

    /**
     * 패턴 매칭 확인
     */
    isMatchPattern(name, patterns) {
        if (!name || !patterns) return false;

        return patterns.some(pattern => {
            // 와일드카드 패턴 처리
            if (pattern.includes('*')) {
                const regex = new RegExp('^' + pattern.replace(/\*/g, '.*') + '$', 'i');
                return regex.test(name);
            }
            // 정확한 매칭
            return name === pattern;
        });
    }

    /**
     * 컬럼 제외 여부 확인
     */
    isColumnExcluded(columnName) {
        if (!columnName) return true;

        // 제외 접두사('~' · '#')로 시작하는 컬럼은 기본적으로 제외
        if (this.hasExcludedNamePrefix(columnName)) {
            return true;
        }

        // 접두사로 제외
        if (this.excludeColumnPrefix && columnName.startsWith(this.excludeColumnPrefix)) {
            return true;
        }

        // 패턴으로 제외
        if (this.isMatchPattern(columnName, this.excludeColumnPatterns)) {
            return true;
        }

        return false;
    }

    /**
     * 시트 제외 여부 확인
     */
    isSheetExcluded(sheetName) {
        if (!sheetName) return true;

        // 제외 접두사('~' · '#')로 시작하는 시트는 기본적으로 제외
        if (this.hasExcludedNamePrefix(sheetName)) {
            return true;
        }

        // 접두사로 제외
        if (this.excludeSheetPrefix && sheetName.startsWith(this.excludeSheetPrefix)) {
            return true;
        }

        // 패턴으로 제외
        if (this.isMatchPattern(sheetName, this.excludeSheetPatterns)) {
            return true;
        }

        return false;
    }

    /**
     * enum 정의 파일 여부 확인 ('_' 접두사 제외 규칙의 예외)
     */
    isEnumFile(filename) {
        const baseName = path.basename(filename, '.xlsx');
        return this.enumFilePatterns.some(pattern =>
            baseName.toLowerCase().includes(pattern.toLowerCase()));
    }

    /**
     * 로그 출력
     */
    /** 성공 로그를 삼키고 실행한다 — 실패·경고는 그대로 통과시킨다 */
    runQuiet(action) {
        const original = console.log;
        console.log = (line) => {
            const text = String(line).replace(STRIP_COLOR, '');
            if (text.indexOf('[ERROR]') === 0 || text.indexOf('[STOP]') === 0
                || text.indexOf('[WARN]') === 0) { original(line); }
        };
        try { return action(); } finally { console.log = original; }
    }

    /**
     * 로그 한 줄. 색과 「뽑히나」가 종류에서 나온다.
     *   warning 노랑 → 그 값을 두거나 채워서 뽑는다
     *   error   빨강 → 그 표는 안 뽑힌다
     *   stop    빨강 → 내보내기 전체가 멈춘다
     * outcome=false 는 개수 요약처럼 꼬리말이 어울리지 않는 줄에 쓴다.
     */
    log(message, type = 'info', outcome = true) {
        const style = {
            'info': { prefix: '[INFO]', color: '', tail: '' },
            'success': { prefix: '[OK]', color: PAINT.green, tail: '' },
            'warning': { prefix: '[WARN]', color: PAINT.yellow, tail: ' → 그래도 뽑는다' },
            'error': { prefix: '[ERROR]', color: PAINT.red, tail: ' → 이 표는 안 뽑는다' },
            'stop': { prefix: '[STOP]', color: PAINT.red, tail: ' → 내보내기를 멈춘다' },
            'debug': { prefix: '[DEBUG]', color: '', tail: '' }
        }[type] || { prefix: '[INFO]', color: '', tail: '' };

        // verbose가 아닐 때 debug 로그는 숨김
        if (type === 'debug' && !this.verbose) return;

        const tail = outcome ? style.tail : '';
        const body = `${style.prefix} ${message}${tail}`;
        console.log(style.color ? `${style.color}${body}${PAINT.off}` : body);
    }

    /**
     * 파일이 제외 패턴에 해당하는지 확인
     */
    isExcluded(filename) {
        const baseName = path.basename(filename);
        if (this.hasExcludedNamePrefix(baseName)) {
            return true;
        }

        return this.excludePatterns.some(pattern => pattern.test(baseName));
    }

    /**
     * 엑셀 파일 목록 가져오기 (LoadDataFile에 정의된 파일들 제외)
     */
    getExcelFiles() {
        if (!fs.existsSync(this.gamedataPath)) {
            this.log(`입력 폴더가 없습니다: ${this.gamedataPath}`, 'stop');
            return [];
        }

        const files = this.collectExcelFilesRecursive(this.gamedataPath, '');
        const allExcelFiles = files
            .filter(file => file.endsWith('.xlsx'))
            .filter(file => !this.isExcluded(file))
            .filter(file => {
                // enum 정의 파일(_Enum 등)은 '_' 접두사 제외 규칙의 예외
                if (this.isEnumFile(file)) {
                    return true;
                }
                // 시트/컬럼과 동일하게 '_' 접두사 파일은 export 대상에서 제외 (하위 폴더도 같다)
                if (this.excludeSheetPrefix && path.basename(file).startsWith(this.excludeSheetPrefix)) {
                    this.log(`파일 제외됨 (접두사 '${this.excludeSheetPrefix}'): ${file}`, 'debug');
                    return false;
                }
                return true;
            });

        // LoadDataFile에 정의된 파일들을 제외하기 위해 먼저 LoadDataFile 정보 확인
        const loadDataFiles = this.getLoadDataFileList();

        return allExcelFiles.filter(file => {
            const baseName = path.basename(file, '.xlsx');
            // LoadDataFile에 정의된 파일들은 개별 처리에서 제외
            return !loadDataFiles.includes(baseName);
        });
    }

    /**
     * 키 컬럼은 세이브 키다. 겹치거나 비면 내보내기를 실패로 떨군다 —
     * 다시 매기면 세이브가 **조용히 다른 행**을 가리킨다.
     * 어느 컬럼이 키인지는 class_generator 의 findKeyColumn 이 정한다 —
     * `Id` 가 없으면 첫 컬럼이다 (`ConstantData.ConstantKey` 처럼 순번이 필요 없는 표).
     */
    assertUniqueKeys(sheetName, rows) {
        const keyColumn = findKeyColumn(this.schemas[sheetName] || []);
        if (keyColumn === null) {
            return;
        }
        const keyName = keyColumn.name;
        const seen = new Map();
        const blanks = [];
        const dups = [];
        rows.forEach((row, index) => {
            const key = row[keyName];
            if (key === undefined || key === null || key === '') {
                blanks.push(index + 1);
                return;
            }
            if (seen.has(key)) {
                dups.push(`${key}(행 ${seen.get(key)}·${index + 1})`);
                return;
            }
            seen.set(key, index + 1);
        });
        if (blanks.length === 0 && dups.length === 0) {
            return;
        }
        const parts = [];
        if (blanks.length > 0) {
            parts.push(`${keyName} 이 빈 행 ${blanks.length}개 (행 ${blanks.slice(0, 8).join(', ')})`);
        }
        if (dups.length > 0) {
            parts.push(`${keyName} 중복 ${dups.length}건 (${dups.slice(0, 8).join(', ')})`);
        }
        throw new Error(`${sheetName}: ${parts.join(' · ')} — ${keyName} 은 테이블 키라 다시 매기지 않는다. 엑셀에서 고쳐라`);
    }

    flushMergedSheets() {
        const sheetNames = Object.keys(this.mergedSheets);
        if (sheetNames.length === 0) {
            return;
        }

        for (const sheetName of sheetNames) {
            const merged = this.mergedSheets[sheetName];
            // 정렬하지 않는다 — 폴더 트리 순회 순서(01_, 02_ 접두 순)가 곧 표의 순서다.

            // 키 컬럼은 세이브 키다 (세이브가 그 값으로 행을 가리킨다).
            // 겹치거나 비면 다시 매기지 않는다 — 다시 매기면 세이브가 조용히 다른 행을 가리킨다.
            this.assertUniqueKeys(sheetName, merged.rows);


            this.createJsonFiles(sheetName, { [sheetName]: merged.rows }, false);
            this.log(`${sheetName}: 조각 ${merged.sources.length}개 -> ${merged.rows.length}행 병합`, 'success');
        }
        this.mergedSheets = {};
    }

    /**
     * 조용히 깨지는 것들을 잡는다 — export 는 성공하는데 게임에서 안 보이는 부류다.
     *  · 시트명·폴더명에 비ASCII (테이블명·소속 식별자가 된다)
     *  · 마스터가 가리키는 파일이 없음 / 적어 둔 시트명이 실제와 다름
     */
    /**  같은 정렬 번호가 붙은 폴더를 찾아 준다 */
    resolveNumbered(root, segments) {
        let current = root;
        for (const seg of segments) {
            if (fs.existsSync(path.join(current, seg))) { current = path.join(current, seg); continue; }
            const hit = fs.readdirSync(current).find(e => e.replace(/^\d+_/, '') === seg);
            if (!hit) { return null; }
            current = path.join(current, hit);
        }
        return current;
    }

    validate(excelFiles) {
        const problems = [];
        const XLSX_ = require('xlsx');

        const sheetsOf = (relative) => {
            try {
                return XLSX_.readFile(path.join(this.gamedataPath, relative), { bookSheets: true }).SheetNames || [];
            } catch (e) {
                return [];
            }
        };
        const ascii = (t) => /^[ -~]*$/.test(t);

        for (const relative of excelFiles) {
            for (const seg of relative.split('/').slice(0, -1)) {
                if (ascii(seg) === false) {
                    problems.push(`폴더명에 비ASCII — ${relative} (폴더는 FolderPath 가 되므로 영문이어야 한다)`);
                    break;
                }
            }
            const fileName = relative.split('/').pop();
            if (ascii(fileName) === false) {
                problems.push(`파일명에 비ASCII — ${relative} (파일명이 FilePath 가 되므로 영문이어야 한다)`);
            }
            for (const name of sheetsOf(relative)) {
                if (this.isSheetExcluded(name)) {
                    continue;
                }
                if (ascii(name) === false) {
                    problems.push(`시트명에 비ASCII — ${relative} / ${name} (시트명이 테이블명이라 영문이어야 한다)`);
                }
            }
        }

        // 마스터가 적어 둔 경로·시트명 대조
        for (const relative of excelFiles) {
            if (relative.indexOf('MasterData') < 0) {
                continue;
            }
            let rows;
            try {
                const wb = XLSX_.readFile(path.join(this.gamedataPath, relative));
                const ws = wb.Sheets['HangarMasterData'];
                if (!ws) { continue; }
                rows = XLSX_.utils.sheet_to_json(ws, { header: 1 });
            } catch (e) { continue; }
            if (!rows || rows.length < 3) { continue; }

            const head = rows[0].map(String);
            const iPath = head.indexOf('Path');
            const iSheet = head.indexOf('SheetName');
            if (iPath < 0) { continue; }

            for (let r = 2; r < rows.length; r++) {
                const target = rows[r][iPath];
                if (!target) { continue; }
                // Path 는 GameData 루트 기준이다 — 특정 폴더(Hangar) 를 가정하지 않는다
                const under = String(target);
                let abs = path.join(this.gamedataPath, under);
                if (fs.existsSync(abs) === false) {
                    // 폴더에는 정렬용 번호(01_)가 붙어 있고 경로에는 없다 — 번호를 붙여 한 번 더 본다
                    abs = this.resolveNumbered(this.gamedataPath, under.split('/'));
                }
                if (abs === null || fs.existsSync(abs) === false) {
                    problems.push(`마스터가 가리키는 대상이 없다 — ${relative} → ${target}`);
                    continue;
                }
                const want = iSheet >= 0 ? rows[r][iSheet] : null;
                if (want && abs.endsWith('.xlsx')) {
                    const have = sheetsOf(path.relative(this.gamedataPath, abs).split(path.sep).join('/'));
                    if (have.indexOf(String(want)) < 0) {
                        problems.push(`시트명이 다르다 — ${target} : 적힌 값 '${want}' · 실제 [${have.join(', ')}]`);
                    }
                }
            }
        }
        return problems;
    }

    /**
     * GameData 하위를 전부 훑는다. 돌려주는 것은 gamedataPath 기준 상대경로다
     * (`격납고/스킬/전투/01_포격 통제/포격 통제.xlsx`). 엑셀 임시파일(`~$`)은 뺀다.
     */
    collectExcelFilesRecursive(absoluteDir, relativeDir) {
        const found = [];
        for (const entry of fs.readdirSync(absoluteDir, { withFileTypes: true })) {
            if (this.hasExcludedNamePrefix(entry.name)) {
                continue;
            }
            const relative = relativeDir ? `${relativeDir}/${entry.name}` : entry.name;
            if (entry.isDirectory()) {
                found.push(...this.collectExcelFilesRecursive(path.join(absoluteDir, entry.name), relative));
                continue;
            }
            if (entry.name.endsWith('.xlsx')) {
                found.push(relative);
            }
        }
        return found;
    }

    /**
     * 파일이 놓인 폴더가 곧 소속이다 — `격납고/스킬/전투/01_포격 통제/x.xlsx` → `격납고/스킬/전투/포격 통제`.
     * 폴더 이름 앞의 정렬용 번호(`01_`)는 뗀다. 최상위에 놓인 파일은 소속이 없다(null).
     */
    folderCodeOf(relativePath) {
        const parts = relativePath.split('/');
        parts.pop();
        if (parts.length === 0) {
            return null;
        }
        return parts.map(seg => seg.replace(/^\d+_/, '')).join('/');
    }

    filePathOf(relativePath) {
        return relativePath
            .replace(/\.xlsx$/i, '')
            .split('/')
            .map(seg => seg.replace(/^\d+_/, ''))
            .join('/');
    }

    /**
     * LoadDataFile에 정의된 파일 목록 가져오기
     */
    getLoadDataFileList() {
        const loadDataFilePath = path.join(this.gamedataPath, 'LoadDataFile.xlsx');

        if (!fs.existsSync(loadDataFilePath)) {
            return [];
        }

        try {
            const workbook = XLSX.readFile(loadDataFilePath, {
                cellStyles: false,
                cellFormulas: false,
                cellDates: true,
                cellNF: false,
                sheetStubs: false
            });

            const loadDataFiles = new Set();

            for (const sheetName of workbook.SheetNames) {
                // 제외 패턴 시트는 건너뛰기
                if (this.isSheetExcluded(sheetName)) {
                    continue;
                }

                const worksheet = workbook.Sheets[sheetName];
                const data = this.processWorksheet(worksheet, sheetName);
                if (data === null) {
                    continue;
                }

                for (const row of data) {
                    const loadDataFileName = row.LoadDataFileName;

                    if (loadDataFileName) {
                        // 문자열 또는 배열 처리
                        let fileNameString = '';

                        if (typeof loadDataFileName === 'string') {
                            fileNameString = loadDataFileName;
                        } else if (Array.isArray(loadDataFileName)) {
                            fileNameString = loadDataFileName.join(',');
                        } else {
                            continue;
                        }

                        // 쉼표로 구분된 파일명들 추가
                        const fileNames = fileNameString.split(',').map(name => name.trim());
                        fileNames.forEach(fileName => {
                            if (fileName) {
                                loadDataFiles.add(fileName);
                            }
                        });
                    }
                }
            }

            return Array.from(loadDataFiles);

        } catch (error) {
            this.log(`LoadDataFile.xlsx 파일 목록 추출 실패: ${error.message}`, 'warning');
            return [];
        }
    }

    /**
     * 자료형에 따라 값 변환
     */
    convertValue(value, type, columnName) {
        // 자료형에서 필수 여부(!) 확인
        const isRequired = type.endsWith('!');
        let baseType = type;

        if (isRequired) {
            baseType = type.slice(0, -1);
        }

        // 빈 값 처리
        const isEmpty = value === null || value === undefined || value === '';

        if (isEmpty) {
            if (isRequired) {
                this.log(`필수 컬럼에 빈 값 발견 (${columnName}): 자료형 '${type}'은 값이 필수인데 비어 있다`
                    + ` — 기본값 ${JSON.stringify(this.getDefaultValueForType(baseType))} 로 채운다`, 'warning');
                return this.getDefaultValueForType(baseType);
            }
            return null;
        }

        // 문자열로 변환 후 처리
        const strValue = String(value).trim();

        // 빈 문자열 재처리
        if (strValue === '') {
            if (isRequired) {
                this.log(`필수 컬럼에 빈 문자열 발견 (${columnName}): 자료형 '${type}'은 값이 필수인데 비어 있다`
                    + ` — 기본값 ${JSON.stringify(this.getDefaultValueForType(baseType))} 로 채운다`, 'warning');
                return this.getDefaultValueForType(baseType);
            }
            return null;
        }

        // enum 컬럼: 멤버 이름 문자열 그대로 내보냄 (C# 역직렬화 시 enum 파싱)
        // 타입행에는 enum명만 적는다 (예: 'CurrencyType'). 'enum:' 접두 표기는 폐기.
        // enum 배열: '<enum명>Array' + 쉼표 구분. 요소마다 멤버 검사를 태운다.
        if (baseType.endsWith('Array')) {
            const elementEnum = this.resolveEnumType(baseType.slice(0, -'Array'.length));
            if (elementEnum !== null) {
                const elementMembers = this.enumDefs.get(elementEnum);
                const enumArrayVal = strValue.split(',').map(item => {
                    const one = item.trim();
                    if (elementMembers && elementMembers.size > 0 && elementMembers.has(one.toLowerCase()) === false) {
                        this.log(`enum 멤버가 아닌 값 (${columnName}): '${one}' 는 ${elementEnum} 정의에 없습니다`, 'warning');
                    }
                    return one;
                });
                return enumArrayVal.length > 0 ? enumArrayVal : (isRequired ? [] : null);
            }
        }

        const enumName = this.resolveEnumType(baseType);
        if (enumName !== null) {
            if (baseType.toLowerCase().startsWith('enum:')) {
                this.log(`'enum:' 접두 표기는 폐기되었습니다 (${columnName}): 자료형을 '${enumName}'로만 적으세요`, 'warning');
            }
            const members = this.enumDefs.get(enumName);
            if (members && members.size > 0 && members.has(strValue.toLowerCase()) === false) {
                this.log(`enum 멤버가 아닌 값 (${columnName}): '${strValue}' 는 ${enumName} 정의에 없습니다`, 'warning');
            }
            return strValue;
        }

        switch (baseType.toLowerCase()) {
            case 'int':
            case 'integer': {
                // 천 단위 구분자(쉼표) 제거
                const cleanIntString = strValue.replace(/,/g, '');
                const intVal = parseInt(cleanIntString, 10);
                if (isNaN(intVal)) {
                    this.log(`정수 변환 실패 (${columnName}): '${strValue}' -> 기본값 0 사용`, 'warning');
                    return isRequired ? 0 : null;
                }
                return intVal;
            }

            case 'float':
            case 'double':
            case 'number': {
                // 천 단위 구분자(쉼표) 제거
                const cleanNumString = strValue.replace(/,/g, '');
                const numVal = parseFloat(cleanNumString);
                if (isNaN(numVal)) {
                    this.log(`숫자 변환 실패 (${columnName}): '${strValue}' -> 기본값 0 사용`, 'warning');
                    return isRequired ? 0 : null;
                }
                return numVal;
            }

            case 'bool':
            case 'boolean': {
                if (strValue.toLowerCase() === 'true' || strValue === '1') return true;
                if (strValue.toLowerCase() === 'false' || strValue === '0') return false;
                const boolVal = Boolean(strValue);
                if (isRequired && !boolVal) {
                    this.log(`필수 불린 컬럼에 거짓 값 (${columnName}): '${strValue}' -> true 사용`, 'warning');
                    return true;
                }
                return boolVal;
            }

            // 배열은 항상 '<자료형>array' 이름 + 쉼표 구분 셀만 허용.
            // 요소에 쉼표가 들어가야 하는 데이터는 배열이 아니라 1:N 시트로 정규화한다.
            case 'intarray': {
                const intArrayVal = strValue.split(',').map(item => {
                    const intVal = parseInt(item.trim(), 10);
                    if (isNaN(intVal)) {
                        this.log(`정수 배열 요소 변환 실패 (${columnName}): '${item.trim()}' -> 0 사용`, 'warning');
                        return 0;
                    }
                    return intVal;
                });
                return intArrayVal.length > 0 ? intArrayVal : (isRequired ? [] : null);
            }

            case 'floatarray': {
                const floatArrayVal = strValue.split(',').map(item => {
                    const numVal = parseFloat(item.trim());
                    if (isNaN(numVal)) {
                        this.log(`실수 배열 요소 변환 실패 (${columnName}): '${item.trim()}' -> 0 사용`, 'warning');
                        return 0;
                    }
                    return numVal;
                });
                return floatArrayVal.length > 0 ? floatArrayVal : (isRequired ? [] : null);
            }

            case 'stringarray': {
                const stringArrayVal = strValue.split(',').map(item => item.trim());
                return stringArrayVal.length > 0 ? stringArrayVal : (isRequired ? [] : null);
            }

            // '|' 구분 배열은 폐기됐다. 배열 자료형은 '<자료형>Array' + 쉼표 구분만 허용한다.
            case 'stringarray|':
            case 'intarray|':
            case 'floatarray|':
                throw new Error(`'|' 구분 배열 자료형은 사용할 수 없습니다 (${columnName}): 요소에 쉼표가 들어가는 데이터는 1:N 시트로 정규화하세요`);

            case 'array':
                throw new Error(`'array' 자료형은 사용할 수 없습니다 (${columnName}): intarray/floatarray/stringarray 중 하나를 사용하세요`);

            case 'json':
                throw new Error(`'json' 자료형은 사용할 수 없습니다 (${columnName}): 기본 자료형·enum으로 정규화하세요`);

            case 'null':
                return null;

            case 'string':
            case 'text':
            default:
                return strValue;
        }
    }

    /**
     * 자료형에 따른 기본값 반환
     */
    getDefaultValueForType(type) {
        switch (type.toLowerCase()) {
            case 'int':
            case 'integer':
            case 'float':
            case 'double':
            case 'number':
                return 0;
            case 'bool':
            case 'boolean':
                return false;
            case 'intarray':
            case 'floatarray':
            case 'stringarray':
            case 'stringarray|':
                return [];
            case 'string':
            case 'text':
            default:
                return '';
        }
    }

    /**
     * 워크시트에서 데이터 추출 및 변환
     */
    processWorksheet(worksheet, sheetName) {
        const jsonData = XLSX.utils.sheet_to_json(worksheet, {
            header: 1,
            raw: false,
            defval: ''
        });

        // null 은 표가 아닌 시트, [] 는 행을 다 지운 표다. 빈 표도 [] 로 써야 옛 JSON 이 남지 않는다
        if (jsonData.length < 2) {
            this.log(`시트에 충분한 데이터가 없습니다: ${sheetName}`, 'warning');
            return null;
        }

        const headerRow = jsonData[0];    // 첫 번째 행: 컬럼명
        const typeRow = jsonData[1];      // 두 번째 행: 자료형
        let dataRows = jsonData.slice(2); // 세 번째 행부터: 실제 데이터

        // 자료형이 정의된 컬럼만 유효한 데이터 컬럼으로 처리
        const validColumnCount = this.getValidColumnCount(typeRow);

        // 테이블 범위 밖 데이터 제거
        dataRows = this.removeDataOutsideTable(dataRows, validColumnCount);

        // 컬럼 정보 구성 (자료형이 정의된 컬럼만 처리)
        const columns = [];
        let excludedColumnCount = 0;

        for (let i = 0; i < validColumnCount; i++) {
            const type = typeRow[i] || 'string';
            const name = headerRow[i] || `Column${i}`;

            // 자료형이 비어있으면 제외
            if (!type || type.trim() === '') {
                continue;
            }

            if (name && !this.isColumnExcluded(name)) {
                columns.push({
                    index: i,
                    name: name,
                    type: type
                });
            } else if (name && this.isColumnExcluded(name)) {
                excludedColumnCount++;
                this.log(`컬럼 제외됨: ${name}`, 'debug');
            }
        }

        if (excludedColumnCount > 0) {
            this.log(`${sheetName}: ${excludedColumnCount}개 컬럼이 제외되었습니다`, 'info');
        }

        if (columns.length === 0) {
            this.log(`시트에 자료형 행이 없습니다: ${sheetName}`, 'warning');
            return null;
        }

        this.schemas[sheetName] = columns;

        // 데이터 변환
        const result = [];
        for (let rowIndex = 0; rowIndex < dataRows.length; rowIndex++) {
            const row = dataRows[rowIndex];
            const item = {};
            let hasData = false;

            for (const column of columns) {
                const rawValue = row[column.index];
                const convertedValue = this.convertValue(rawValue, column.type, column.name);

                item[column.name] = convertedValue;

                if (convertedValue !== null && convertedValue !== undefined && convertedValue !== '') {
                    hasData = true;
                }
            }

            // 빈 행은 제외
            if (hasData) {
                result.push(item);
            }
        }

        this.log(`${sheetName}: ${result.length}개 행 처리 완료`, 'success');
        return result;
    }

    /**
     * 자료형이 정의된 유효한 컬럼 수 계산
     */
    getValidColumnCount(typeRow) {
        let validCount = 0;
        for (let i = 0; i < typeRow.length; i++) {
            const type = typeRow[i];
            if (type && type.trim() !== '') {
                validCount = i + 1; // 마지막 유효 컬럼 위치 + 1
            }
        }
        return validCount;
    }

    /**
     * 테이블 범위 밖 데이터 제거 (유효 컬럼 수 기준)
     */
    removeDataOutsideTable(dataRows, validColumnCount) {
        const result = [];
        let consecutiveEmptyRows = 0;
        const maxConsecutiveEmptyRows = 3; // 연속된 빈 행이 3개 이상이면 중단

        for (let i = 0; i < dataRows.length; i++) {
            const row = dataRows[i];

            // 유효한 컬럼 범위 내에서 데이터가 있는지 확인
            let hasValidData = false;
            for (let j = 0; j < validColumnCount; j++) {
                const cellValue = row[j];
                if (cellValue !== null && cellValue !== undefined && cellValue !== '') {
                    hasValidData = true;
                    break;
                }
            }

            if (hasValidData) {
                consecutiveEmptyRows = 0;
                result.push(row);
            } else {
                consecutiveEmptyRows++;
                if (consecutiveEmptyRows >= maxConsecutiveEmptyRows) {
                    this.log(`연속된 빈 행 ${consecutiveEmptyRows}개 발견, 테이블 범위 밖으로 판단하여 중단`, 'debug');
                    break;
                }
            }
        }

        return result;
    }

    /**
     * 단일 엑셀 파일 처리
     */
    processExcelFile(filename) {
        const filePath = path.join(this.gamedataPath, filename);
        const baseName = path.basename(filename, '.xlsx');

        this.log(`처리 시작: ${filename}`, 'info');

        try {
            // 엑셀 파일 읽기
            const workbook = XLSX.readFile(filePath, {
                cellStyles: false,
                cellFormulas: false,
                cellDates: true,
                cellNF: false,
                sheetStubs: false
            });

            // LoadDataFile.xlsx 특별 처리
            if (baseName === 'LoadDataFile') {
                return this.processLoadDataFile(workbook, filename);
            }

            // enum 정의 파일 특별 처리
            if (this.isEnumFile(filename)) {
                return this.processEnumFile(workbook, filename);
            }

            // 일반 엑셀 파일 처리
            const results = {};
            let excludedSheetCount = 0;

            // 모든 시트 처리
            for (const sheetName of workbook.SheetNames) {
                // 설정에서 제외된 시트는 건너뛰기
                if (this.config.ExceptCheckEmptySheet &&
                    this.config.ExceptCheckEmptySheet.includes(sheetName)) {
                    this.log(`시트 제외됨 (설정): ${sheetName}`, 'debug');
                    continue;
                }

                // 제외 패턴에 해당하는 시트는 건너뛰기
                if (this.isSheetExcluded(sheetName)) {
                    excludedSheetCount++;
                    this.log(`시트 제외됨 (패턴): ${sheetName}`, 'debug');
                    continue;
                }

                const worksheet = workbook.Sheets[sheetName];
                const data = this.processWorksheet(worksheet, sheetName);

                if (data !== null) {
                    results[sheetName] = data;
                }
            }

            if (excludedSheetCount > 0) {
                this.log(`${filename}: ${excludedSheetCount}개 시트가 제외되었습니다`, 'info');
            }

            // 하위 폴더에 놓인 파일은 「한 테이블의 조각」이다 — 바로 쓰지 않고 모아 둔다.
            // 행의 신원은 출처 파일이다 — 엑셀에 FilePath/FolderPath 컬럼을 두지 않고
            // 병합할 때 파이프라인이 출처를 실어 준다 (한 파일 = 한 행 규칙이 이걸 성립시킨다).
            const folderCode = this.folderCodeOf(filename);
            if (folderCode !== null) {
                const filePath = this.filePathOf(filename);
                for (const [sheetName, rows] of Object.entries(results)) {
                    for (const row of rows) {
                        row.FilePath = filePath;
                        row.FolderPath = folderCode;
                    }
                    if (!this.mergedSheets[sheetName]) {
                        this.mergedSheets[sheetName] = { rows: [], sources: [] };
                    }
                    this.mergedSheets[sheetName].rows.push(...rows);
                    this.mergedSheets[sheetName].sources.push(filename);
                }
                return {
                    success: true,
                    filename: filename,
                    sheets: Object.keys(results),
                    totalRecords: Object.values(results).reduce((sum, data) => sum + data.length, 0),
                    merged: true
                };
            }

            // JSON 파일 생성 (각 시트별로 개별 파일)
            this.createJsonFiles(baseName, results, false);

            return {
                success: true,
                filename: filename,
                sheets: Object.keys(results),
                totalRecords: Object.values(results).reduce((sum, data) => sum + data.length, 0)
            };

        } catch (error) {
            this.log(`파일 처리 실패 (${filename}): ${error.message}`, 'error');
            return {
                success: false,
                filename: filename,
                error: error.message
            };
        }
    }

    /**
     * LoadDataFile.xlsx 특별 처리
     */
    processLoadDataFile(workbook, filename) {
        this.log('LoadDataFile.xlsx 특별 처리 시작', 'info');

        try {
            // LoadDataFile에서 파일 정보 추출
            const loadDataInfo = this.extractLoadDataInfo(workbook);

            if (Object.keys(loadDataInfo).length === 0) {
                this.log('LoadDataFile.xlsx에서 유효한 데이터를 찾을 수 없습니다.', 'warning');
                return { success: true, filename: filename, sheets: [], totalRecords: 0 };
            }

            // FileType별로 파일들을 합쳐서 처리
            const results = {};

            for (const [fileType, info] of Object.entries(loadDataInfo)) {
                this.log(`FileType '${fileType}' 처리 시작 - 파일들: [${info.files.join(', ')}]`, 'info');

                const combinedData = [];
                let expectedColumns = null;

                // 각 파일을 순서대로 처리
                const allFilesToProcess = [...info.files]; // 기존 파일들

                // FileType과 같은 이름의 파일도 추가 (만약 존재한다면)
                if (!allFilesToProcess.includes(fileType)) {
                    const fileTypePath = path.join(this.gamedataPath, `${fileType}.xlsx`);
                    if (fs.existsSync(fileTypePath)) {
                        allFilesToProcess.unshift(fileType); // 맨 앞에 추가 (메인 파일)
                        this.log(`FileType 메인 파일 추가: ${fileType}.xlsx`, 'debug');
                    }
                }

                for (const fileName of allFilesToProcess) {
                    const filePath = path.join(this.gamedataPath, `${fileName}.xlsx`);

                    if (!fs.existsSync(filePath)) {
                        this.log(`파일을 찾을 수 없습니다: ${fileName}.xlsx`, 'warning');
                        continue;
                    }

                    this.log(`처리 중: ${fileName}.xlsx (경로: ${filePath})`, 'info');

                    try {
                        const fileData = this.processExcelFileForCombine(filePath, fileName);

                        if (fileData.length === 0) {
                            this.log(`${fileName}.xlsx에서 데이터를 찾을 수 없습니다.`, 'warning');
                            continue;
                        }

                        // 첫 번째 파일의 컬럼 구조를 기준으로 설정
                        if (expectedColumns === null) {
                            expectedColumns = Object.keys(fileData[0]);
                        } else {
                            // 컬럼 구조 검증
                            const currentColumns = Object.keys(fileData[0]);
                            if (!this.compareColumns(currentColumns, expectedColumns)) {
                                throw new Error(
                                    `FileType '${fileType}'의 파일들 간 컬럼 구조가 일치하지 않습니다.\n` +
                                    `기준 컬럼: [${expectedColumns.join(', ')}]\n` +
                                    `${fileName}.xlsx 컬럼: [${currentColumns.join(', ')}]\n` +
                                    `모든 파일의 컬럼명과 순서가 완전히 동일해야 합니다.`
                                );
                            }
                        }

                        // 데이터 합치기
                        combinedData.push(...fileData);
                        this.log(`${fileName}.xlsx: ${fileData.length}개 행 추가 (총 ${combinedData.length}개 행)`, 'info');

                        if (this.verbose && fileData.length > 0) {
                            this.log(`${fileName}.xlsx 샘플 데이터: ${JSON.stringify(fileData[0], null, 2)}`, 'debug');
                        }

                    } catch (error) {
                        this.log(`${fileName}.xlsx 처리 실패: ${error.message}`, 'error');
                        throw error;
                    }
                }

                if (combinedData.length > 0) {
                    results[fileType] = combinedData;
                    this.log(`FileType '${fileType}': 총 ${combinedData.length}개 행 합쳐짐`, 'success');
                } else {
                    this.log(`FileType '${fileType}': 합칠 데이터가 없습니다.`, 'warning');
                }
            }

            // JSON 파일 생성 (FileType별로 개별 파일)
            this.createJsonFiles('LoadDataFile', results, true);

            return {
                success: true,
                filename: filename,
                sheets: Object.keys(results),
                totalRecords: Object.values(results).reduce((sum, data) => sum + data.length, 0)
            };

        } catch (error) {
            this.log(`LoadDataFile.xlsx 처리 실패: ${error.message}`, 'error');
            return {
                success: false,
                filename: filename,
                error: error.message
            };
        }
    }

    // 전량 실행이 끝난 뒤 한 번만 부른다. 시트를 없앤 뒤 베이스 클래스가 남아 컴파일이 깨지는 걸 막는다.
    // 파일마다 부르면 안 된다 — createJsonFiles 는 xlsx 한 장씩 돌아서 마지막 것만 남는다.
    finalizeContainers() {
        if (this.csOutputPath == null || this.pruneContainers !== true) {
            return;
        }
        const count = Object.keys(this.allSchemas).length;
        if (count === 0) {
            return;
        }
        if (generateContainersFile(this.csOutputPath, this.allSchemas, true)) {
            this.log(`CS 정리 완료: Containers.Generated.cs (테이블 ${count}개만 남김)`, 'success');
        }
    }

    /**
     * LoadDataFile.xlsx에서 파일 정보 추출
     */
    extractLoadDataInfo(workbook) {
        const loadDataInfo = {};

        for (const sheetName of workbook.SheetNames) {
            // 설정에서 제외된 시트는 건너뛰기
            if (this.config.ExceptCheckEmptySheet &&
                this.config.ExceptCheckEmptySheet.includes(sheetName)) {
                this.log(`시트 제외됨: ${sheetName}`, 'debug');
                continue;
            }

            // 제외 패턴에 해당하는 시트는 건너뛰기
            if (this.isSheetExcluded(sheetName)) {
                this.log(`시트 제외됨 (패턴): ${sheetName}`, 'debug');
                continue;
            }

            const worksheet = workbook.Sheets[sheetName];
            const data = this.processWorksheet(worksheet, sheetName);
            if (data === null) {
                continue;
            }

            for (const row of data) {
                const fileType = row.FileType;
                const loadDataFileName = row.LoadDataFileName;

                if (!fileType || !loadDataFileName) {
                    continue;
                }

                // loadDataFileName이 문자열 또는 배열인지 확인하여 처리
                let fileNameString = '';

                if (typeof loadDataFileName === 'string') {
                    fileNameString = loadDataFileName;
                } else if (Array.isArray(loadDataFileName)) {
                    // 배열인 경우 쉼표로 연결
                    fileNameString = loadDataFileName.join(',');
                    this.log(`LoadDataFileName이 배열로 읽힘 (FileType: ${fileType}): 문자열로 변환`, 'debug');
                } else {
                    this.log(`LoadDataFileName이 예상치 못한 타입 (FileType: ${fileType}): ${typeof loadDataFileName}`, 'warning');
                    continue;
                }

                if (!loadDataInfo[fileType]) {
                    loadDataInfo[fileType] = {
                        files: [],
                        sheets: []
                    };
                }

                // LoadDataFileName을 쉼표로 분리
                const fileNames = fileNameString.split(',').map(name => name.trim());

                for (const fileName of fileNames) {
                    if (fileName && !loadDataInfo[fileType].files.includes(fileName)) {
                        loadDataInfo[fileType].files.push(fileName);
                        this.log(`LoadDataFile에서 발견: FileType='${fileType}', LoadDataFileName='${fileName}'`, 'debug');
                    }
                }

                if (!loadDataInfo[fileType].sheets.includes(sheetName)) {
                    loadDataInfo[fileType].sheets.push(sheetName);
                }
            }
        }

        return loadDataInfo;
    }

    /**
     * 합치기를 위한 엑셀 파일 처리 (모든 시트 처리 후 병합)
     */
    processExcelFileForCombine(filePath, fileName) {
        try {
            const workbook = XLSX.readFile(filePath, {
                cellStyles: false,
                cellFormulas: false,
                cellDates: true,
                cellNF: false,
                sheetStubs: false
            });

            let combinedData = [];
            let expectedColumns = null;

            // 모든 시트를 처리하고 병합
            for (const sheetName of workbook.SheetNames) {
                // 제외 패턴에 해당하는 시트는 건너뛰기
                if (this.isSheetExcluded(sheetName)) {
                    this.log(`시트 제외됨 (패턴): ${sheetName}`, 'debug');
                    continue;
                }

                const worksheet = workbook.Sheets[sheetName];
                const sheetData = this.processWorksheet(worksheet, sheetName);

                if (sheetData === null || sheetData.length === 0) {
                    this.log(`${fileName}의 ${sheetName} 시트에서 데이터를 찾을 수 없습니다.`, 'debug');
                    continue;
                }

                // 첫 번째 시트의 컬럼 구조를 기준으로 설정
                if (expectedColumns === null) {
                    expectedColumns = Object.keys(sheetData[0]);
                    this.log(`${fileName}의 기준 컬럼 구조 설정: [${expectedColumns.join(', ')}]`, 'debug');
                } else {
                    // 컬럼 구조 검증 (선택적)
                    const currentColumns = Object.keys(sheetData[0]);
                    if (!this.compareColumns(currentColumns, expectedColumns)) {
                        this.log(
                            `${fileName}의 ${sheetName} 시트 컬럼 구조가 다릅니다.\n` +
                            `기준: [${expectedColumns.join(', ')}]\n` +
                            `현재: [${currentColumns.join(', ')}]\n` +
                            `데이터를 그대로 추가합니다.`,
                            'warning'
                        );
                    }
                }

                // 데이터 병합
                combinedData.push(...sheetData);
                this.log(`${fileName}의 ${sheetName} 시트: ${sheetData.length}개 행 추가`, 'debug');
            }

            this.log(`${fileName} 총 ${combinedData.length}개 행 병합 완료`, 'info');
            return combinedData;

        } catch (error) {
            this.log(`파일 읽기 실패 (${fileName}): ${error.message}`, 'error');
            throw error;
        }
    }

    /**
     * 컬럼 구조 비교 (순서와 이름 모두 동일해야 함)
     */
    compareColumns(columns1, columns2) {
        if (columns1.length !== columns2.length) {
            return false;
        }

        for (let i = 0; i < columns1.length; i++) {
            if (columns1[i] !== columns2[i]) {
                return false;
            }
        }

        return true;
    }

    /**
     * enum 정의 파일 처리
     * - 파일이 여러 개(_EnumA, _EnumB ...)여도 출력은 _Enum.json 하나다.
     *   여기서는 「이번에 갱신해야 한다」만 표시하고 쓰기는 flushEnumJson 이 한다.
     * - 데이터 클래스(CS)는 생성하지 않는다
     */
    processEnumFile(workbook, filename) {
        let collected = this.enumFileTables.get(filename);
        if (collected === undefined) {
            collected = this.collectEnumEntries(workbook, filename);
            this.enumFileTables.set(filename, collected);
        }

        if (collected.entries.length === 0) {
            this.log(`${filename}: enum 정의를 찾지 못했습니다 (헤더 셀 = enum 이름, 아래 셀들 = 멤버)`, 'warning');
            return { success: true, filename: filename, sheets: [], totalRecords: 0 };
        }

        this.enumJsonDirty = true;

        return {
            success: true,
            filename: filename,
            sheets: collected.sheets,
            totalRecords: collected.entries.length
        };
    }

    /**
     * enum 정의 파일 전수를 _Enum.json 하나로 쓴다.
     * ⚠ 처리된 파일이 아니라 GameData 의 _Enum* 전수를 쓴다 —
     *   modified 모드에서 한 파일만 고쳤을 때 나머지 파일의 enum 이 사라지면 안 된다.
     *
     * _Enum.json 은 런타임 소비처가 없는 enum 코드젠 입력이다.
     * Unity 의 GameEnumAutoGenerator 가 이 파일 임포트를 보고 GameEnum.cs 를 만들므로
     * code 모드(Ctrl+G)에서도 갱신한다. 다른 테이블 JSON 과 성격이 다르다.
     */
    flushEnumJson() {
        if (this.enumJsonDirty === false) {
            return;
        }
        this.enumJsonDirty = false;

        const entries = [];
        const owners = new Map();
        for (const filename of [...this.enumFileTables.keys()].sort()) {
            for (const entry of this.enumFileTables.get(filename).entries) {
                entries.push(entry);
                if (!owners.has(entry.Enum)) {
                    owners.set(entry.Enum, new Set());
                }
                owners.get(entry.Enum).add(filename);
            }
        }

        if (entries.length === 0) {
            return;
        }

        for (const violation of this.enumNameViolations) {
            this.log(`enum 이름 컨벤션 위반: ${violation} 로 정규화됨. 엑셀 헤더를 수정하세요.`, 'warning');
        }

        // 같은 enum 이 여러 열·여러 파일로 흩어진 것을 잡는다 — 파일이 갈리면 사람 눈에 안 보인다.
        const blocks = new Map();
        let previous = null;
        for (const entry of entries) {
            if (entry.Enum !== previous) {
                blocks.set(entry.Enum, (blocks.get(entry.Enum) || 0) + 1);
                previous = entry.Enum;
            }
        }
        for (const [enumName, count] of blocks) {
            if (count > 1) {
                this.log(`enum '${enumName}' 이 ${count}곳에 나뉘어 있다 — 한 곳에 모아라 (${[...owners.get(enumName)].join(', ')})`, 'warning');
            }
        }

        if (!fs.existsSync(this.jsonOutputPath)) {
            fs.mkdirSync(this.jsonOutputPath, { recursive: true });
        }

        // 유니티 GameEnumGenerator 가 `Assets/GameData/_Enum/` 폴더를 읽는다 — 그 자리에 쓴다.
        const enumBase = this.enumJsonBaseName();
        const outputFileName = `${enumBase}.json`;
        const outputDir = path.join(this.jsonOutputPath, enumBase);
        if (!fs.existsSync(outputDir)) {
            fs.mkdirSync(outputDir, { recursive: true });
        }
        const outputPath = path.join(outputDir, outputFileName);
        fs.writeFileSync(outputPath, JSON.stringify(entries, null, 4), 'utf8');
        this.log(`JSON 생성 완료: ${outputFileName} (파일 ${this.enumFileTables.size}개 · enum ${owners.size}종 · 멤버 ${entries.length}개, CS 생성 안 함)`, 'success');

        if (this.config.GenerateMetaFiles !== false) {
            fs.writeFileSync(outputPath + '.meta', this.generateMetaFile(), 'utf8');
        }
    }

    /**
     * JSON 파일 생성
     */
    createJsonFiles(baseName, results, isLoadDataFile = false) {
        // 출력 디렉토리 확인/생성
        if (this.csOnly === false && !fs.existsSync(this.jsonOutputPath)) {
            fs.mkdirSync(this.jsonOutputPath, { recursive: true });
        }

        // 이번에 처리된 시트들의 컨테이너 베이스를 Containers.Generated.cs 한 파일에 병합 생성
        const processedSchemas = {};

        for (const [key, data] of Object.entries(results)) {
            if (isLoadDataFile === false && Array.isArray(data)) {
                this.assertUniqueKeys(key, data);
            }
            // 파일명 결정
            let outputFileName;
            if (isLoadDataFile) {
                // LoadDataFile의 경우 FileType 이름으로 파일 생성
                outputFileName = `${key}.json`;
            } else {
                // 일반 파일의 경우 시트명으로 파일 생성
                outputFileName = `${key}.json`;
            }

            const outputPath = path.join(this.jsonOutputPath, outputFileName);

            try {
                if (this.csOnly === false) {
                    // JSON 파일 생성 (들여쓰기 4칸)
                    fs.writeFileSync(outputPath, JSON.stringify(data, null, 4), 'utf8');
                    this.log(`JSON 생성 완료: ${outputFileName} (${data.length}개 레코드)`, 'success');

                    // Unity용 .meta 파일 생성 (옵션)
                    if (this.config.GenerateMetaFiles !== false) {
                        const metaPath = outputPath + '.meta';
                        const metaContent = this.generateMetaFile();
                        fs.writeFileSync(metaPath, metaContent, 'utf8');
                    }
                }

                if (this.csOutputPath && this.schemas[key]) {
                    if (generateDataClass(key, this.schemas[key], this.csOutputPath)) {
                        processedSchemas[key] = this.schemas[key];
                        this.log(`CS 생성 완료: ${key}.cs`, 'success');
                    }
                }

            } catch (error) {
                this.log(`생성 실패 (${outputFileName}): ${error.message}`, 'error');
            }
        }

        Object.assign(this.allSchemas, processedSchemas);
        if (this.csOutputPath && generateContainersFile(this.csOutputPath, processedSchemas, false)) {
            this.log(`CS 생성 완료: Containers.Generated.cs (${Object.keys(processedSchemas).length}개 테이블 갱신)`, 'success');
        }
    }

    /**
     * Unity용 .meta 파일 생성
     */
    generateMetaFile() {
        const guid = this.generateGuid();
        return `fileFormatVersion: 2
guid: ${guid}
TextScriptImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`;
    }

    /**
     * GUID 생성
     */
    generateGuid() {
        return 'xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx'.replace(/[x]/g, function () {
            return (Math.random() * 16 | 0).toString(16);
        });
    }

    /**
     * 모든 엑셀 파일 처리
     */
    exportAll() {
        const results = [];
        let successCount = 0;
        let errorCount = 0;

        // 액션 스크립트(.js)는 굽지 않는다 — 클라가 Resources 에서 직접 읽는다. 이 배치는 엑셀만 굽는다.

        // 1. 먼저 LoadDataFile.xlsx 처리
        const loadDataFilePath = path.join(this.gamedataPath, 'LoadDataFile.xlsx');
        if (fs.existsSync(loadDataFilePath)) {
            this.log('LoadDataFile.xlsx 처리 시작', 'info');
            const result = this.processExcelFile('LoadDataFile.xlsx');
            results.push(result);

            if (result.success) successCount++;
            else errorCount++;
        }

        // 2. 나머지 개별 파일들 처리 (LoadDataFile에 정의된 파일들 제외)
        const excelFiles = this.getExcelFiles();

        if (excelFiles.length === 0 && !fs.existsSync(loadDataFilePath)) {
            this.log('처리할 엑셀 파일이 없습니다.', 'warning');
            return { success: true, results: [] };
        }

        const quiet = this.verbose === false;
        for (const filename of excelFiles) {
            const result = quiet ? this.runQuiet(() => this.processExcelFile(filename))
                                 : this.processExcelFile(filename);
            results.push(result);
            if (result.success) { successCount++; } else { errorCount++; }
        }

        if (quiet) {
            this.runQuiet(() => { this.flushMergedSheets(); this.flushEnumJson(); });
        } else {
            this.flushMergedSheets();
            this.flushEnumJson();
        }

        const problems = this.validate(excelFiles);

        console.log('');
        if (errorCount === 0 && problems.length === 0) {
            this.log(`DB ${results.length}개 · 성공 ${successCount} — 전부 뽑았다`, 'success', false);
        } else {
            this.log(`DB ${results.length}개 · 성공 ${successCount}`
                + ` · 못 뽑음 ${errorCount} · 이름 위반 ${problems.length}`,
                errorCount > 0 ? 'error' : 'warning', false);
        }

        if (errorCount > 0) {
            console.log('');
            results.filter(r => !r.success).forEach(r => this.log(`${r.filename} — ${r.error}`, 'error'));
        }
        if (problems.length > 0) {
            console.log('');
            this.log('아래는 뽑히긴 했는데 이름이 규약에 어긋난다'
                + ' — FilePath·FolderPath·테이블명이 그 이름 그대로 박힌다', 'warning', false);
            problems.forEach(m => this.log(m, 'warning'));
        }

        return {
            success: errorCount === 0,
            results: results,
            summary: {
                total: results.length,
                success: successCount,
                error: errorCount
            }
        };
    }

    /**
     * 특정 파일들만 처리
     */
    exportFiles(filenames) {
        const results = [];
        let successCount = 0;
        let errorCount = 0;
        let fileIndex = 0;

        for (const filename of filenames) {
            if (!filename.endsWith('.xlsx')) {
                this.log(`엑셀 파일이 아닙니다: ${filename}`, 'warning');
                continue;
            }

            fileIndex++;
            console.log('');
            this.log(`[${fileIndex}/${filenames.length}] ${filename}`, 'info');

            const filePath = path.join(this.gamedataPath, filename);
            if (!fs.existsSync(filePath)) {
                this.log(`파일이 없습니다: ${filename}`, 'error');
                results.push({
                    success: false,
                    filename: filename,
                    error: '파일이 존재하지 않습니다'
                });
                errorCount++;
                continue;
            }

            const result = this.processExcelFile(filename);
            results.push(result);

            if (result.success) {
                successCount++;
                this.log(`[${fileIndex}/${filenames.length}] ${filename} 완료 - 시트 ${result.sheets.length}개 / ${result.totalRecords}개 레코드`, 'success');
            } else {
                errorCount++;
                this.log(`[${fileIndex}/${filenames.length}] ${filename} 실패 - ${result.error}`, 'error');
            }
        }

        this.flushMergedSheets();
        this.flushEnumJson();

        console.log('');
        this.log('=== 처리 완료 ===', 'info');
        this.log(`성공: ${successCount}개`, 'success');
        this.log(`실패: ${errorCount}개`, errorCount > 0 ? 'error' : 'info', false);

        if (errorCount > 0) {
            this.log('실패한 파일:', 'error');
            results.filter(r => !r.success).forEach(r => {
                this.log(`  - ${r.filename}: ${r.error}`, 'error');
            });
        }

        return { success: errorCount === 0, results: results };
    }

    /**
     * (보강) 수정된 파일만 처리
     * - 기존 구현은 "baseName.json"만 비교했는데, 실제 출력은 시트명 기반 파일(예: Sheet1.json)이어서
     *   다중 시트에서 오동작할 수 있습니다.
     * - 여기서는 "해당 엑셀에서 생성될 수 있는 출력 파일들"의 mtime을 비교합니다.
     */
    exportModified() {
        const modifiedFiles = [];

        // LoadDataFile.xlsx도 modified 대상에 포함 (존재하는 경우)
        const loadDataFileName = 'LoadDataFile.xlsx';
        const loadDataFilePath = path.join(this.gamedataPath, loadDataFileName);
        if (fs.existsSync(loadDataFilePath)) {
            const excelStat = fs.statSync(loadDataFilePath);
            const shouldProcess = this.shouldProcessLoadDataFile(excelStat.mtime, loadDataFilePath);
            if (shouldProcess) {
                modifiedFiles.push(loadDataFileName);
            }
        }

        // 개별 엑셀 파일들 (LoadDataFile에 정의된 파일들 제외)
        const excelFiles = this.getExcelFiles();

        for (const filename of excelFiles) {
            const excelPath = path.join(this.gamedataPath, filename);
            const excelStat = fs.statSync(excelPath);

            const shouldProcess = this.shouldProcessWorkbook(filename, excelPath, excelStat.mtime);
            if (shouldProcess) {
                modifiedFiles.push(filename);
            }
        }

        if (modifiedFiles.length === 0) {
            this.flushMergedSheets();
            this.log('수정된 파일이 없습니다.', 'success');
            return { success: true, results: [] };
        }

        this.log(`수정된 파일 ${modifiedFiles.length}개 처리`, 'info');
        return this.exportFiles(modifiedFiles);
    }

    shouldProcessWorkbook(filename, excelPath, excelMtime) {
        try {
            // enum 정의 파일은 몇 개든 _Enum.json 하나로 합쳐 나가므로 그 파일과 비교
            if (this.isEnumFile(filename)) {
                const enumJsonPath = path.join(this.jsonOutputPath, `${this.enumJsonBaseName()}.json`);
                if (!fs.existsSync(enumJsonPath)) {
                    return true;
                }
                return excelMtime > fs.statSync(enumJsonPath).mtime;
            }

            const workbook = XLSX.readFile(excelPath, {
                cellStyles: false,
                cellFormulas: false,
                cellDates: true,
                cellNF: false,
                sheetStubs: false
            });

            const candidateSheets = workbook.SheetNames
                .filter(sheetName => {
                    if (this.config.ExceptCheckEmptySheet && this.config.ExceptCheckEmptySheet.includes(sheetName)) {
                        return false;
                    }
                    if (this.isSheetExcluded(sheetName)) return false;
                    return true;
                });

            if (candidateSheets.length === 0) {
                // 처리할 시트가 없으면, 변경 감지 의미가 없으니 스킵
                return false;
            }

            // 시트명 기반 출력 파일 비교
            for (const sheetName of candidateSheets) {
                const jsonPath = path.join(this.jsonOutputPath, `${sheetName}.json`);
                if (!fs.existsSync(jsonPath)) {
                    return true;
                }
                const jsonStat = fs.statSync(jsonPath);
                if (excelMtime > jsonStat.mtime) {
                    return true;
                }
            }

            return false;
        } catch (e) {
            // mtime 비교 과정에서 실패하면 안전하게 "처리 필요"로 간주
            this.log(`modified 체크 중 오류 (${filename}): ${e.message} -> 처리 대상으로 포함`, 'warning');
            return true;
        }
    }

    shouldProcessLoadDataFile(excelMtime, loadDataFilePath) {
        try {
            const workbook = XLSX.readFile(loadDataFilePath, {
                cellStyles: false,
                cellFormulas: false,
                cellDates: true,
                cellNF: false,
                sheetStubs: false
            });

            const loadDataInfo = this.extractLoadDataInfo(workbook);
            const fileTypes = Object.keys(loadDataInfo);
            if (fileTypes.length === 0) {
                return false;
            }

            for (const fileType of fileTypes) {
                const jsonPath = path.join(this.jsonOutputPath, `${fileType}.json`);
                if (!fs.existsSync(jsonPath)) {
                    return true;
                }
                const jsonStat = fs.statSync(jsonPath);
                if (excelMtime > jsonStat.mtime) {
                    return true;
                }
            }

            return false;
        } catch (e) {
            this.log(`LoadDataFile modified 체크 중 오류: ${e.message} -> 처리 대상으로 포함`, 'warning');
            return true;
        }
    }
}

// CLI 인터페이스
function main() {
    const args = process.argv.slice(2);
    const command = args[0] || 'all';

    const options = {
        gamedataPath: process.env.GAMEDATA_PATH || path.join(process.cwd(), 'gamedata'),
        jsonOutputPath: process.env.JSON_OUTPUT_PATH || path.join(process.cwd(), 'jsondata'),
        configPath: process.env.CONFIG_PATH || path.join(process.cwd(), 'config.json'),
        csOutputPath: process.env.CS_OUTPUT_PATH || null,
        csOnly: command === 'code',
        pruneContainers: command === 'code' || command === 'all',
        verbose: args.includes('--verbose') || args.includes('-v')
    };

    const exporter = new SmartExcelExporter(options);

    switch (command) {
        case 'code': {
            if (!options.csOutputPath) {
                console.log('CS_OUTPUT_PATH가 없습니다. 내부/코드생성.bat으로 실행하세요.');
                process.exit(1);
            }
            const result = exporter.exportAll();
            exporter.finalizeContainers();
            if (!result.success) process.exitCode = 1;
            break;
        }

        case 'all': {
            const result = exporter.exportAll();
            exporter.finalizeContainers();
            if (!result.success) process.exitCode = 1;
            break;
        }

        case 'modified': {
            const result = exporter.exportModified();
            if (result && result.success === false) process.exitCode = 1;
            break;
        }

        case 'file': {
            const files = args.slice(1).filter(arg => !arg.startsWith('--'));
            if (files.length === 0) {
                console.log('처리할 파일을 지정해주세요.');
                process.exit(1);
            }
            const result = exporter.exportFiles(files);
            if (!result.success) process.exitCode = 1;
            break;
        }

        case 'help':
            console.log(`
Hugh Excel to JSON Exporter

사용법:
  node smart_exporter.js [command] [files...] [options]

명령어:
  all        - 모든 엑셀 파일 처리 (기본값) — JSON 만 낸다
  modified   - 수정된 파일만 처리 — JSON 만 낸다
  file       - 특정 파일들만 처리 — JSON 만 낸다
  code       - C# 만 낸다 (JSON 을 건드리지 않는다). Unity 메뉴/내부/코드생성.bat 전용
  help       - 도움말 표시

옵션:
  --verbose, -v  - 상세 로그 출력

기본 경로:
  입력:  ./gamedata
  출력:  ./jsondata

환경변수:
  GAMEDATA_PATH     - 입력 폴더 경로
  JSON_OUTPUT_PATH  - 출력 폴더 경로
  CONFIG_PATH       - 설정 파일 경로
            `);
            break;

        default:
            console.log(`알 수 없는 명령어: ${command}`);
            console.log('도움말을 보려면 "node smart_exporter.js help"를 실행하세요.');
            break;
    }
}

// 모듈로 사용할 때와 직접 실행할 때 구분
if (require.main === module) {
    // 던져진 오류가 그대로 올라오면 JS 스택만 나오고 뽑혔는지 안 뽑혔는지가 안 보인다.
    // 여기서 받아 빨간 [STOP] 한 줄로 바꾼다.
    try {
        main();
    } catch (e) {
        const body = `[STOP] ${e && e.message ? e.message : e} → 내보내기를 멈춘다`;
        console.log(PAINT.red ? `${PAINT.red}${body}${PAINT.off}` : body);
        if (process.env.EXPORTER_TRACE) { console.log(e && e.stack ? e.stack : ''); }
        process.exit(1);
    }
}

module.exports = SmartExcelExporter;

