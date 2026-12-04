const fs = require('fs');
const path = require('path');

const NAMESPACE = 'Game.DataLoader';

function toPascal(name) {
    const s = String(name || '');
    if (s.length === 0) {
        return s;
    }
    return s.charAt(0).toUpperCase() + s.slice(1);
}

function singularWord(word) {
    if (/ies$/.test(word) && word.length > 4) {
        return word.slice(0, -3) + 'y';
    }
    if (/(sses|shes|ches|xes|zes)$/.test(word)) {
        return word.slice(0, -2);
    }
    if (/(ss|us|is)$/.test(word)) {
        return word;
    }
    if (/s$/.test(word) && word.length > 2) {
        return word.slice(0, -1);
    }
    return word;
}

function propertyName(column) {
    const name = toPascal(column.name);
    if (csType(column.type).endsWith('[]') === false || name.endsWith('Array')) {
        return name;
    }
    return singularWord(name) + 'Array';
}

// enum 네이밍 컨벤션 강제: E접두사 제거 + 'Type' 접미사 필수 (예: EStatType -> StatType, ECurrency -> CurrencyType)
function normalizeEnumName(name) {
    let n = String(name || '').trim();
    if (/^E[A-Z]/.test(n)) {
        n = n.slice(1);
    }
    if (!n.endsWith('Type')) {
        n += 'Type';
    }
    return n;
}

// enum 정의 파일(_Enum 등)에서 수집한 enum 이름 목록. 타입행에 enum명만 적으면 enum으로 인식한다.
let knownEnums = new Set();

function setKnownEnums(names) {
    knownEnums = new Set(names || []);
}

function csType(type) {
    let t = String(type || 'string').trim();
    if (t.endsWith('!')) {
        t = t.slice(0, -1);
    }
    const lower = t.toLowerCase();
    if (lower.startsWith('enum:')) {
        const raw = t.slice('enum:'.length).trim();
        const normalized = normalizeEnumName(raw);
        console.log(`[WARN] 'enum:' 접두 표기는 폐기되었습니다: '${type}' -> 엑셀 자료형을 '${normalized}'로만 적으세요.`);
        return normalized;
    }
    // 접두사 없는 enum 표기: 타입행 값이 enum 정의(_Enum)에 있으면 enum으로 취급
    if (knownEnums.has(t)) {
        return t;
    }
    if (t.endsWith('Array') && knownEnums.has(t.slice(0, -'Array'.length))) {
        return t.slice(0, -'Array'.length) + '[]';
    }
    if (/^E?[A-Z]/.test(t) && knownEnums.has(normalizeEnumName(t))) {
        const normalized = normalizeEnumName(t);
        console.log(`[WARN] enum 이름 컨벤션 위반: '${t}' -> '${normalized}' 로 정규화됨. 엑셀 자료형 표기를 '${normalized}'로 수정하세요.`);
        return normalized;
    }
    switch (lower) {
        case 'intarray':
            return 'int[]';
        case 'floatarray':
            return 'float[]';
        case 'stringarray':
            return 'string[]';
        case 'stringarray|':
            return 'string[]';
        case 'int':
        case 'integer':
            return 'int';
        case 'long':
            return 'long';
        case 'float':
            return 'float';
        case 'double':
            return 'double';
        case 'number':
            return 'float';
        case 'bool':
        case 'boolean':
            return 'bool';
        case 'string':
        case 'text':
            return 'string';
        default:
            if (/^[A-Z]/.test(t)) {
                console.log(`[WARN] 알 수 없는 자료형 '${t}': enum이라면 _Enum 정의에 추가하세요. string으로 처리합니다.`);
            }
            return 'string';
    }
}

function findKeyColumn(columns) {
    for (const c of columns) {
        if (String(c.name).toLowerCase() === 'id') {
            return c;
        }
    }
    return columns.length > 0 ? columns[0] : null;
}


// 번역 대상 선언 — _DataExporter/Translation/translation.config.json 의 targets 가 정본이다.
// { 시트명: [컬럼, ...] } 로 접어 둔다. 여기 없는 표는 ApplyLocalize 를 안 낸다.
let localizeTargets = null;

function getLocalizeTargets() {
    if (localizeTargets !== null) {
        return localizeTargets;
    }
    localizeTargets = {};
    const configPath = path.join(__dirname, 'Translation', 'translation.config.json');
    if (fs.existsSync(configPath) === false) {
        console.warn('[codegen] translation.config.json 이 없다 - ApplyLocalize 를 내지 않는다: ' + configPath);
        return localizeTargets;
    }
    const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));
    for (const target of (config.targets || [])) {
        const table = String(target.table || '').trim();
        const columns = target.columns || [];
        if (table.length === 0 || columns.length === 0) {
            continue;
        }
        localizeTargets[table] = { idColumn: String(target.idColumn || 'Id'), columns: columns };
    }
    return localizeTargets;
}

// 누적 가중 추첨에 들어가는 컬럼만 double 을 유지한다. 나머지 double 표기는 float 로 만든다.
const DOUBLE_COLUMNS = new Set(['HeroData.RouletteWeight', 'GradeData.LuckRateMinimum', 'GradeData.LuckRateMaximum', 'RouletteConfigData.CoinWeight', 'RouletteConfigData.WildWeight']);

function columnCsType(sheetName, column) {
    const type = csType(column.type);
    if (type === 'double' && DOUBLE_COLUMNS.has(`${sheetName}.${column.name}`) === false) {
        return 'float';
    }
    return type;
}

function buildTableClass(sheetName, columns) {
    const key = findKeyColumn(columns);
    const keyType = key ? csType(key.type) : 'int';
    const keyProp = key ? toPascal(key.name) : 'Id';
    const interfaces = [`IDataKey<${keyType}>`, 'IData'];
    const localize = getLocalizeTargets()[sheetName];
    if (localize) {
        interfaces.push('ILocalizeData');
    }

    const lines = [];
    lines.push('// <auto-generated />');
    lines.push('using Newtonsoft.Json;');
    lines.push('');
    lines.push(`namespace ${NAMESPACE}`);
    lines.push('{');
    lines.push(`    public partial class ${sheetName} : ${interfaces.join(', ')}`);
    lines.push('    {');
    for (const c of columns) {
        lines.push(`        [JsonProperty("${c.name}")] public ${columnCsType(sheetName, c)} ${propertyName(c)} { get; private set; }`);
    }
    // 출처 — 익스포터가 병합할 때 싣는다. 엑셀 컬럼이 아니다 (행의 신원 = 출처 파일).
    const names = new Set(columns.map(c => String(c.name)));
    if (names.has('FilePath') === false) {
        lines.push(`        [JsonProperty("FilePath")] public string FilePath { get; private set; }`);
    }
    if (names.has('FolderPath') === false) {
        lines.push(`        [JsonProperty("FolderPath")] public string FolderPath { get; private set; }`);
    }
    lines.push('');
    lines.push(`        [JsonIgnore] public ${keyType} Key => ${keyProp};`);
    if (localize) {
        const idProp = toPascal(localize.idColumn);
        lines.push('');
        lines.push('        public void ApplyLocalize(LocalizeLookup lookup)');
        lines.push('        {');
        for (const column of localize.columns) {
            const prop = toPascal(column);
            lines.push(`            ${prop} = lookup.Text("${sheetName}", "${column}", ${idProp}, ${prop});`);
        }
        lines.push('        }');
    }
    lines.push('    }');
    lines.push('}');
    return lines.join('\n') + '\n';
}

const CONTAINER_VARIANTS = ['DictionaryContainer', 'DictionaryGroupContainer', 'SingleContainer'];

// 콘크리트 XxxDataContainer 가 실제로 상속하는 변종만 찾는다.
// 셋을 다 뿜으면 테이블마다 안 쓰는 추상 클래스가 둘씩 쌓인다 (231테이블 · 죽은 클래스 463개였다).
function collectUsedVariants(csOutputPath) {
    const used = {};
    const containerDir = path.join(path.dirname(csOutputPath), 'Containers');
    if (!fs.existsSync(containerDir)) {
        return used;
    }
    const re = /:\s*(\w+?)(DictionaryGroupContainer|DictionaryContainer|SingleContainer)\b/g;
    for (const file of fs.readdirSync(containerDir)) {
        if (file.endsWith('.cs') === false) {
            continue;
        }
        const text = fs.readFileSync(path.join(containerDir, file), 'utf8');
        let m;
        while ((m = re.exec(text)) !== null) {
            if (used[m[1]] === undefined) {
                used[m[1]] = new Set();
            }
            used[m[1]].add(m[2]);
        }
    }
    return used;
}

function buildContainerEntry(sheetName, keyType, variants) {
    const wanted = variants && variants.size > 0 ? variants : new Set(CONTAINER_VARIANTS);
    const blocks = [];
    for (const variant of CONTAINER_VARIANTS) {
        if (wanted.has(variant) === false) {
            continue;
        }
        blocks.push([
            `    public abstract class ${sheetName}${variant}`,
            `        : ${variant}<${keyType}, ${sheetName}>`,
            '    {',
            `        public override string Name => "${sheetName}";`,
            '    }'
        ].join('\n'));
    }
    return blocks.join('\n\n');
}

// 기존 Containers.Generated.cs에서 {시트명: {keyType}} 엔트리 복원 (부분 export 시 다른 테이블 유지용)
function parseExistingContainerEntries(filePath) {
    const entries = {};
    if (!fs.existsSync(filePath)) {
        return entries;
    }
    const text = fs.readFileSync(filePath, 'utf8');
    const re = /:\s*(?:DictionaryGroupContainer|DictionaryContainer|SingleContainer)<([^,>]+),\s*(\w+)>/g;
    let m;
    while ((m = re.exec(text)) !== null) {
        entries[m[2]] = { keyType: m[1].trim() };
    }
    return entries;
}

const CONTAINERS_FILE = 'Containers.Generated.cs';

/**
 * 추상 컨테이너 베이스를 Containers.Generated.cs 한 파일에 모아서 생성한다.
 * - 테이블마다 콘크리트 컨테이너가 실제로 상속하는 변종만 선언한다 (없으면 셋 다)
 * - 콘크리트 XxxDataContainer는 클라이언트가 직접 만들어 둘 중 하나를 상속한다
 * - 기존 파일과 병합하므로 부분 export(file/modified)에도 안전하다
 */
// prune 이 true 면 이번 실행에 없던 테이블을 **지운다**.
// 전량 실행일 때만 켠다 — modified 모드는 바뀐 시트만 들고 오므로 켜면 나머지가 다 날아간다.
// 이걸 안 하면 시트를 없앤 뒤 베이스 클래스가 남아 컴파일이 깨진다.
function generateContainersFile(csOutputPath, schemas, prune) {
    if (!csOutputPath || !schemas) {
        return false;
    }
    if (!fs.existsSync(csOutputPath)) {
        fs.mkdirSync(csOutputPath, { recursive: true });
    }

    const filePath = path.join(csOutputPath, CONTAINERS_FILE);
    const entries = prune === true ? {} : parseExistingContainerEntries(filePath);

    let updated = 0;
    for (const [sheetName, columns] of Object.entries(schemas)) {
        if (!columns || columns.length === 0) {
            continue;
        }
        const key = findKeyColumn(columns);
        entries[sheetName] = {
            keyType: key ? csType(key.type) : 'int',
        };
        updated++;
    }
    if (updated === 0) {
        return false;
    }

    const usedVariants = collectUsedVariants(csOutputPath);
    const names = Object.keys(entries).sort();
    const blocks = names.map(name => buildContainerEntry(name, entries[name].keyType, usedVariants[name]));

    const header = [
        '// <auto-generated />',
        '// smart_exporter(class_generator)로 자동 생성된 파일입니다. 수동 편집 금지.',
        '',
        `namespace ${NAMESPACE}`,
        '{'
    ].join('\n');

    fs.writeFileSync(filePath, header + '\n' + blocks.join('\n\n') + '\n}\n', 'utf8');
    return true;
}

function generateDataClass(sheetName, columns, csOutputPath) {
    if (!csOutputPath || !columns || columns.length === 0) {
        return false;
    }
    if (!fs.existsSync(csOutputPath)) {
        fs.mkdirSync(csOutputPath, { recursive: true });
    }
    fs.writeFileSync(path.join(csOutputPath, `${sheetName}.cs`), buildTableClass(sheetName, columns), 'utf8');
    return true;
}

module.exports = { generateDataClass, generateContainersFile, findKeyColumn, csType, toPascal, normalizeEnumName, setKnownEnums };
