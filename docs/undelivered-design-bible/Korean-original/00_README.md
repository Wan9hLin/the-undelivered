# 《전해지지 못한 것들》 디자인 바이블 · README

이 폴더는 15분 인터랙티브 내러티브 게임 《전해지지 못한 것들》(I'mPossible · The Undelivered)의 설계 바이블이다.
PDF 세 권(Thought Flow, Game Flow, Production Script)에 담지 못한 **왜**, **어떤 느낌으로**, **무엇을 하면 안 되는지**를 담는다.

이 문서의 독자는 두 종류다.
1. 게임을 만드는 엔지니어와 아티스트.
2. 그들이 쓰는 AI 코딩 도구(Codex 등). AI가 읽을 수 있게 ID, 상태 플래그, 트리거 이름은 전부 영문으로 고정했다.

---

## 1. 읽는 순서

처음 이 프로젝트를 접하는 사람은 이 순서로 읽는다.

| 순서 | 파일 | 소요 | 이걸 읽고 나면 |
|---|---|---|---|
| 1 | (PDF) 1_Thought_Flow | 10분 | 왜 이 게임이 이런 모양이 됐는지 |
| 2 | (PDF) 2_Game_Flow | 10분 | 15분이 어떻게 흘러가는지 |
| 3 | (PDF) 3_Production_Script | 30분 | 모든 장면, 대사, 제작 형식 |
| 4 | `01_vision_and_pillars.md` | 15분 | 이 게임의 기둥 다섯 개와 반(反)목표 |
| 5 | `03_emotional_pacing.md` | 15분 | 어디가 세고 어디가 조용한지 |
| 6 | `04a/04b/04c_scenes_*.md` | 60분 | 장면별 상세 스펙 |
| 7 | `05_systems.md` | 30분 | 시스템 단위 규칙 |
| 8 | 나머지 | 필요할 때 | 대사 ID, 영상 샷리스트, 심리학 근거, 결정 로그, 아트, 기술 |

AI에게 시킬 때는 `12_codex_guide.md`부터 읽힌다.

## 2. 파일 목록

```
00_README.md               이 파일
01_vision_and_pillars.md   비전, 단 하나의 질문, 디자인 기둥, 반목표
02_story_bible.md          세계관, 편지국, 인물의 깊은 배경, 사건 타임라인
03_emotional_pacing.md     장면별 강도 곡선, 조용한 구간, 음악·UI·입력 밀도 규칙
04a_scenes_ch1.md          제1장 장면 스펙 (S01–S04)
04b_scenes_ch2.md          제2장 장면 스펙 (S05–S07, Q1–Q3)
04c_scenes_ch3_epilogue.md 제3장 + 에필로그 장면 스펙 (S08–S10)
05_systems.md              스탬핑, 시선/주의, 행동 선택, 현관 템플릿, 마커, 캡처 회상, 영상 이음새, 세이브
06_dialogue_and_text.md    모든 대사와 화면 문구 (ID 부여)
07_video_shotlist.md       V00–V10 샷리스트
08_psychology_notes.md     설계 근거가 되는 심리학 연구
09_decisions_log.md        확정된 결정, 열린 결정, 변경 이력
10_art_direction.md        아트 방향 (팀이 계속 채워 나가는 문서)
11_tech_notes.md           기술 사실과 미정 항목 (팀이 계속 채워 나가는 문서)
12_codex_guide.md          AI 코딩 도구로 작업할 때의 가이드
```

## 3. 무엇이 진실인가 (Source of Truth)

문서끼리 충돌하면 이 순서를 따른다.

1. **`3_Production_Script` (PDF)** — 대사, 장면 순서, 제작 형식. 이 바이블은 스크립트를 설명하고 확장하지, 덮어쓰지 않는다.
2. **이 바이블 (`04_*`, `05_*`)** — 스크립트에 없는 인터랙션 스펙, 상태, 트리거.
3. **`2_Game_Flow` (PDF)** — 구조 요약.
4. **`1_Thought_Flow` (PDF)** — 방향과 이유.

충돌을 발견하면 고치지 말고 먼저 `09_decisions_log.md`의 "열린 결정"에 적는다. 결정이 나면 스크립트와 바이블을 같이 고친다.

## 4. 이 바이블을 어떻게 유지하는가

이 문서는 완성본이 아니라 살아 있는 문서다. 특히 `10_art_direction.md`와 `11_tech_notes.md`는 지금 절반이 비어 있고, 팀이 채워야 한다.

규칙:
- **결정이 바뀌면 `09_decisions_log.md`에 먼저 쓴다.** 날짜, 무엇을, 왜, 누가.
- 그다음 관련 파일을 고친다. 스크립트 대사가 바뀌면 `06_dialogue_and_text.md`도 같이.
- 파일 상단의 `상태` 줄을 갱신한다. (`확정` / `작업 중` / `미정`)
- AI가 만든 변경도 같은 규칙을 따른다. AI에게 "바꿨으면 09에 기록해라"를 항상 함께 지시한다.
- 지우지 말고 취소선이나 "폐기" 표시를 쓴다. 왜 버렸는지가 나중에 더 중요하다.

## 5. 용어

| 용어 | 뜻 |
|---|---|
| 형식 (format) | 구간을 어떻게 만드는가. GP / CH / NA / VD / TX (아래 표) |
| 구간 (segment) | 장면 안의 최소 단위. 하나의 형식을 가진다 |
| 장면 (scene) | S01–S10, Q1–Q3 |
| 비트 (beat) | 장면 8 안의 세 단계 (NOTICE / LISTEN / UNDERSTAND) |
| 허락 큐 (permission cue) | 상대가 "괜찮아요, 가세요"라고 말해주는 순간. 이 게임의 도덕 테스트 |
| 회상 (memory / safety net) | 장면 8에서 배로 향한 플레이어에게 보여주는 1–2초 스틸 |
| 현관 템플릿 (doorway template) | Q1–Q3 NPC 대화의 공통 스테이징 |

### 형식 코드

| 코드 | 이름 | 무엇 |
|---|---|---|
| `GP` | GAMEPLAY | Unity. 플레이어가 조작한다. 플레이어가 하지 않으면 아무 일도 없다 |
| `CH` | BEHAVIORAL CHOICE | Unity. 버튼 없이 플레이어의 실제 이동·행동으로 갈린다. 절대 영상 불가 |
| `NA` | NARRATIVE | Unity 인게임 연출. NPC 간단 동작 + 대사, 또는 보디의 손이 자동으로 일하는 구간 |
| `VD` | CUTSCENE VIDEO | 사전 제작 영상. Unity 아트 스타일로 만든다 |
| `TX` | TEXT / UI | 화면 위 문구: 메모, 편지, 시간표, 시스템 문구 |

## 6. ID 규칙

- 장면: `S01` … `S10`, 퀘스트: `Q1` `Q2` `Q3`
- 구간: `S02.3` (장면 2의 세 번째 구간). 각 장면 스펙 파일에 표가 있다.
- 영상: `V00` … `V10`
- 상태 플래그: `FLAG_<SCENE>_<NAME>` 예) `FLAG_S02_FOLLOWED`
- 트리거(볼륨·인터랙션): `TRG_<SCENE>_<NAME>` 예) `TRG_S08_APPROACH_NOAH`
- 이벤트: `EVT_<NAME>` 예) `EVT_QUEST_COMPLETE`
- 대사: `DLG_<SCENE>_<NN>` 예) `DLG_S01_03`. 전체 목록은 `06_dialogue_and_text.md`
- 화면 문구: `OST_<SCENE>_<NN>`
- 캡처 스틸: `CAP_Q1` `CAP_Q2` `CAP_Q3`

이 ID들은 번역해도 바꾸지 않는다.
