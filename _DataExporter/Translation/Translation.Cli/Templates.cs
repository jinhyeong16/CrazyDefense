namespace Translation.Cli
{
    internal static class Templates
    {
        public const string Usage = @"Translation — 게임 DB 의 원문으로 번역 시트를 최신화하고, 시트를 읽어 게임에 넣을 번들을 만드는 CLI

사용법
  translation init                     설정 파일 견본을 만든다
  translation sync                     게임 DB 의 원문으로 번역 시트를 최신화한다
                                       (새 키 추가 · 원문 바뀐 키 표시 · 같은 원문 번역 추천 · 사라진 키 표시)
  translation validate                 번역 시트를 검사한다 (미번역, 플레이스홀더 불일치, 키 중복, 끝나지 않은 번역)
  translation export                   번역 시트를 읽어 언어별 번들 + 매니페스트를 만든다
  translation diff <이전> <이후>       매니페스트 두 개를 비교해 내려받을 언어를 알려준다

옵션
  -c, --config <경로>           설정 파일 (기본 translation.config.json)
  -o, --out <경로>              번들 출력 폴더 (설정의 output.directory를 덮어쓴다)
  -v, --version <문자열>        번들 버전 (비우면 UTC 타임스탬프)
      --strict                  검증 오류가 있으면 실패로 끝낸다 (validate는 미번역도 오류로 본다)
      --verbose                 경고와 이슈를 전부 출력한다
      --force                   init에서 기존 파일을 덮어쓴다
      --prune                   sync에서 게임 DB 에 없는 키의 행을 지운다 (기본은 표시만)
      --dry-run                 sync 결과만 보여 주고 시트에 쓰지 않는다

종료 코드
  0 성공   1 사용법 오류   2 실패   3 검증 오류

sync 만 게임 DB 를 읽고 시트에 쓴다. export 와 validate 는 시트를 읽기만 한다.";

        public const string StarterConfig = @"{
  ""//"": ""언어 식별자는 프로젝트가 쓰는 값을 그대로 적는다. SDK는 어떤 체계도 강제하지 않는다."",
  ""sourceLanguage"": ""KR"",
  ""languages"": [
    { ""id"": ""KR"", ""displayName"": ""한국어"", ""bcp47"": ""ko"" },
    { ""id"": ""US"", ""displayName"": ""English"", ""bcp47"": ""en"", ""fallbackId"": ""KR"" },
    { ""id"": ""TW"", ""displayName"": ""繁體中文"", ""bcp47"": ""zh-Hant"", ""fallbackId"": ""KR"" }
  ],

  ""//keyCodec"": ""키가 한 컬럼에 붙어 있으면 flat, TranslationKey(시트명_컬럼명)+Id 두 컬럼이면 translationKey, Table/Column/Id로 나뉘어 있으면 tuple."",
  ""keyCodec"": { ""kind"": ""flat"", ""keyColumn"": ""id"", ""separator"": ""_"" },

  ""//keyCodecs"": ""시트마다 코덱이 다르면 { 시트명: 코덱 }. 없는 시트는 keyCodec을 쓴다."",
  ""keyCodecs"": {
    ""Localization_Quest"": { ""kind"": ""translationKey"", ""keyColumn"": ""TranslationKey"", ""idColumn"": ""Id"", ""separator"": ""_"" }
  },

  ""//naming"": ""dataRowOffset은 헤더 다음에 건너뛸 행 수. 2행이 타입 행인 시트는 1."",
  ""naming"": {
    ""translationSheetPrefix"": ""Localization_"",
    ""standaloneSheetName"": ""Localization"",
    ""dataRowOffset"": 0
  },

  ""//translations"": ""번역 시트 위치. type은 csv, excel, googleSheets 중 하나."",
  ""translations"": {
    ""type"": ""csv"",
    ""path"": ""./translations""
  },

  ""//gameData"": ""sync가 원문을 읽을 게임 DB. type은 json, csv, excel 중 하나. 테이블 이름 = 파일 이름."",
  ""gameData"": {
    ""type"": ""json"",
    ""path"": ""../gamedata/json""
  },

  ""//sync"": ""sync가 시트에 남기는 표식. 원문이 바뀐 번역 앞에 changedMarker, 추천 번역 앞에 suggestedMarker, 상태는 stateColumn에."",
  ""sync"": {
    ""changedMarker"": ""[번역수정필요]"",
    ""suggestedMarker"": ""[추천데이터로 번역됨]"",
    ""stateColumn"": ""_State""
  },

  ""//output"": ""Unity Resources/Addressables로 실으려면 fileExtension을 .json으로. csvFileName을 주면 전 언어 한 장짜리 CSV를 같이 굽는다."",
  ""output"": {
    ""directory"": ""./dist"",
    ""compression"": ""none"",
    ""bakeFallback"": true,
    ""indentJson"": false,
    ""fileExtension"": "".json"",
    ""manifestFileName"": ""manifest.json"",
    ""csvFileName"": """"
  },

  ""//targets"": ""번역할 대상. table이 빈 항목은 UI 문자열 세트다 — sync가 원문을 읽으려면 sourceTable(테이블)과 idColumn(키 컬럼)을 준다."",
  ""targets"": [
    { ""table"": """", ""sheet"": ""Localization"", ""sourceTable"": ""LocalizationData"", ""idColumn"": ""Key"" },
    { ""table"": ""Quest"", ""idColumn"": ""id"", ""columns"": [""quest_name_key"", ""reward_name""] }
  ]
}
";
    }
}
