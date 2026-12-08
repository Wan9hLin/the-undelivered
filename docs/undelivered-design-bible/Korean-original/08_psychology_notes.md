# 08 · 심리학 근거

상태: 확정 (2026-09-25)

이 문서는 엔지니어링에 직접 영향을 주지 않는다. "왜 이렇게 만들어야 하는가"라는 질문이 나왔을 때 답하기 위한 것이다. 각 항목은 (1) 연구, (2) 우리가 그 연구에서 가져온 것, (3) 그것이 게임의 어느 결정으로 이어졌는지로 쓴다.

주의: 아래 연구들은 "이렇게 하면 반드시 이렇게 된다"는 법칙이 아니다. 설계의 근거이지 보증이 아니다. 효과 크기는 연구마다 다르고, 게임이라는 맥락에서 재현된다는 보장은 없다. 발표에서 이 연구들을 인용할 때는 "이 원리를 참고했다"까지만 말한다.

---

## 1. 기록에는 감정이 안 생기고, 얼굴에는 생긴다 — Q1 NOTICE

**연구**: Identifiable victim effect. Small & Loewenstein (2003), "Helping a victim or helping the victim: Altruism and identifiability", *Journal of Risk and Uncertainty*. 통계적·추상적 대상보다 특정하게 식별된 한 사람에게 사람들은 더 많이 돕고 더 강하게 반응한다. 그 이전의 Jenni & Loewenstein (1997)도 같은 방향.

**가져온 것**: 편지국의 편지는 "기록"이다. 주소, 스티커, 발신인 유무. 플레이어는 S01에서 기록을 보는 눈을 훈련받는다. Q1은 그 기록 하나를 얼굴로 바꾼다.

**게임의 결정**:
- Q1의 핵심 단서가 NPC 대사가 아니라 **우편함의 손글씨**인 이유. 손글씨는 사람의 흔적이다. 플레이어가 직접 봐야 한다.
- 영사기사가 편지를 열지 않고 두 손으로 드는 이유. 편지 내용이 아니라 사람의 반응이 payoff다.
- "편지국이었다면 4초 안에 종결됐다"는 노트. 종결은 처리가 아니라 판정이었다.

## 2. 들어주는 것은 해결과 무관하게 성립한다 — Q2 LISTEN

**연구**: Perceived partner responsiveness. Reis & Shaver (1988)의 친밀감 모델과 이후 연구들(Reis, Clark & Holmes 2004 등). 상대가 나를 "이해하고, 인정하고, 마음 쓴다"고 느끼는 것이 관계적 연결의 핵심이며, 이것은 문제 해결과 별개다. 높은 질의 경청(주의, 이해, 긍정적 의도를 전달하는 것)이 화자의 연결감과 자율성 경험을 높인다는 연구도 있다(Itzchakov, Kluger 등).

**가져온 것**: 사람에게 필요한 건 대부분 해결책이 아니라 증인이다. 보디가 여성에게 해줄 수 있는 건 아무것도 없고, 그게 요점이다.

**게임의 결정**:
- 보디가 Q2에서 하는 유일한 말이 "괜찮아요"인 이유. 조언, 위로, 해결 제안 없음.
- "듣는다"가 UI 선택이 아니라 **그 자리를 떠나지 않는 것**인 이유. 경청은 행동이다.
- 머물면 마커를 지우는 이유. 시스템이 조용해져야 사람이 들린다.
- 떠나도 벌이 없는 이유. 벌이 있으면 머무는 것이 "정답 고르기"가 된다.

## 3. 시간이 지날수록 하지 않은 일을 후회한다 — Q2의 여성

**연구**: Gilovich & Medvec (1995), "The experience of regret: What, when, and why", *Psychological Review*. 단기적으로는 한 일(action)을 후회하지만, 장기적으로는 하지 않은 일(inaction)을 더 후회한다.

**가져온 것**: 여성의 3년은 "먼저 전화하면 지는 것 같아서" 하지 않은 것의 후회다. 그리고 편지국의 "보류"는 시스템이 하지 않은 것이다.

**게임의 결정**:
- 여성의 대사 "그때는 시간이 많다고 생각했는데." 이게 게임의 주제를 설교 없이 말하는 유일한 줄이다.
- 봉투의 보류 도장. 보디의 일상적 행동(보류)이 누군가의 3년이었다는 것을 플레이어가 **자기가 찍은 도장**으로 본다.

## 4. 상대의 관점은 상상이 아니라 물어봐야 정확하다 — Q3 UNDERSTAND, S08 Beat 3

**연구**: Eyal, Steffel & Epley (2018), "Perspective mistaking: Accurately understanding the mind of another requires getting perspective, not taking perspective", *Journal of Personality and Social Psychology*. 25개 실험에서, 타인의 관점을 "상상"하려는 시도(perspective-taking)는 정확도를 높이지 않았다. 직접 물어보는 것(perspective-getting)만이 높였다.

**가져온 것**: 보디는 편지가 마린에게 좋을 거라고 상상했다. 마린은 아니라고 말했다. S08에서 보디는 노아의 봉투를 집으며 "내가 갖다 줄게"라고 상상하고, 노아는 "제가 줘야 돼요"라고 말한다. 그다음에야 보디가 묻는다: "…길만 알려주면 돼?"

**게임의 결정**:
- Q3에서 보디가 밀어붙이는 게 정해진 것인 이유(플레이어 선택 아님). 플레이어가 아니라 보디가 실수해야 플레이어가 배운다.
- S08 Beat 3의 봉투 인터랙션. "내가 생각하는 도움"을 이유까지 붙여서 다시 할 수 있게 한다.
- 보디의 "…길만 알려주면 돼?"가 봉투 사건 **뒤**에 오는 이유. 물어보는 것이 배운 것이다.

## 5. 성공 뒤의 과신 — Q3의 진입

**연구**: 이 항목은 특정 논문 하나가 아니라 넓은 현상이다. 과신(overconfidence)은 최근의 성공 경험 뒤에 커진다. (주의: "moral licensing"(Monin & Miller 2001)은 다른 현상이다 — 앞선 도덕적 행동이 이후 덜 도덕적인 행동을 허용하는 것. 우리 상황은 "성공 뒤의 확신"이지 licensing이 아니다. 발표에서 용어를 혼동하지 말 것.)

**가져온 것**: Q1, Q2를 성공한 뒤 보디는 "이번에도 될 거라고 생각한다." 그래서 "무리하지 말 것"을 보고도 넘긴다.

**게임의 결정**:
- Q3 메모의 "무리하지 말 것"이 작은 글씨인 이유. 보디가 넘기는 게 자연스러워야 한다.
- Q1 → Q2 → Q3 순서가 보상 → 무보상 → 거절인 이유.

## 6. 과한 감정 자극은 회피를 만든다 — NPC는 울지 않는다

**연구**: Batson의 공감 연구에서 empathic concern(타인 지향)과 personal distress(자기 지향)를 구분한다(Batson et al. 1987 등). 타인의 고통을 보고 생기는 것이 "그 사람을 위한 관심"이면 도움으로 이어지지만, "내가 불편함"이면 회피로 이어진다. 관점 취하기나 공감 유도가 자동으로 친사회적 행동을 낳지는 않는다.

**가져온 것**: 세 퀘스트의 감정 색을 다르게(따뜻함 / 조용한 후회 / 불편함) 하고, 어느 것도 정점으로 만들지 않는다. NPC가 울면 플레이어는 도망간다.

**게임의 결정**:
- `03_emotional_pacing.md`의 정점이 두 개(S05, S09)뿐인 이유.
- 노인은 작게 웃고, 여성은 짧게 웃고, 마린은 문을 닫는다.
- V06 사고 장면을 보여주지 않는 이유.

## 7. 구실이 있으면 대부분 쓴다 — 허락 큐

**연구**: Dana, Weber & Kuang (2007), "Exploiting moral wiggle room: Experiments demonstrating an illusory preference for fairness", *Economic Theory*. 사람들은 공정하게 행동하기를 "선호"하는 것처럼 보이지만, 책임을 피할 수 있는 구실(정보를 모른 척할 수 있는 상황 등)이 주어지면 대부분 그 구실을 쓴다. 그러면서 자기 이미지는 지킨다.

관련: Darley & Batson (1973), "From Jerusalem to Jericho" — 서두르라는 지시를 받은 신학생들은 쓰러진 사람을 훨씬 덜 도왔다(급하지 않은 조건 63% vs 급한 조건 10%). 시간 압박은 도움을 크게 줄인다.

**가져온 것**: 이 게임의 도덕 테스트는 "옳은 걸 아는가"가 아니라 **"나갈 문이 열려 있을 때 나가는가"**다. 상대가 "괜찮아요, 가세요"라고 말해주면 대부분 간다. 그게 구실이다. 그리고 S08에는 시간 압박(방송)까지 있다 — 다르리 & 뱃슨의 조건이다.

**게임의 결정**:
- 허락 큐 네 개(S04 "가.", Q2 "바쁘시죠", S08 "가세요. 배.", S10 "바쁘신데"). 노아가 "가세요"를 말하지 않으면 시험이 성립하지 않는다.
- 떠나는 게 쉬워야 하는 이유(볼륨 반경 작게). 구실을 쓰기 어려우면 시험이 아니다.
- 배를 놓치는 것이 실제 비용인 이유. 비용이 없으면 wiggle room이 없다.

## 8. 배운 것은 단서가 같을 때 옮겨간다 — S08이 2장을 재연하는 이유

**연구**: Encoding specificity (Tulving & Thomson 1973). 기억은 학습 당시의 단서가 인출 상황에 있을 때 더 잘 떠오른다. 교육심리학의 transfer 연구도 같은 방향 — 추상적 원리보다 구체적 단서가 겹칠 때 학습이 새 상황으로 옮겨간다(near transfer).

**가져온 것**: "사람을 도와라"는 추상적 교훈은 옮겨가지 않는다. 손글씨 봉투, 완료 뒤에 이어지는 말, 봉투를 집는 손 — 구체적 단서가 S08에 다시 나와야 2장이 발동한다.

**게임의 결정**:
- S08의 세 비트가 Q1(손글씨, 마커 없는 사람), Q2(답은 했다 → 이야기가 이어진다), Q3(내 방식의 도움)를 각각 재연하는 이유.
- 회상(V09)이 요약이 아니라 **놓친 비트의 스틸 하나**인 이유. 정확한 인출 단서 하나가 요약보다 낫다.
- S08의 시선 무브가 S04와 같은 타이밍인 이유.

## 9. 사람은 자기 행동에서 자기를 읽는다 — 왜 전이의 엔진은 "배웠다"가 아니라 "나는 이미 세 번 머문 사람이다"인가

**연구**: Self-perception theory (Bem 1972). 사람은 자기 태도를 자기 행동을 관찰해서 추론한다. 관련해서 일관성/약속 원리(Cialdini) — 이전 행동과 일관되려는 압력.

**가져온 것**: 2장에서 플레이어는 세 번 **직접** 행동했다(보고, 머물고, 넣었다). 4번째(노아)에서 그 행동을 안 하면 자기 행동과 어긋난다. 이게 "가르쳤다"보다 훨씬 강한 전이 장치다.

**게임의 결정**:
- 2장의 세 행동이 전부 플레이어 조작인 이유(컷신이면 "본 것"이지 "한 것"이 아니다).
- S08 전에 어떤 회상·요약도 없는 이유. 미리 상기시키면 "배운 것을 기억하는가"가 되고, 안 하면 "나는 어떤 사람인가"가 된다.

## 10. 자발적으로 선택한 도움이 더 남는다 — S08에 보상이 없는 이유

**연구**: Self-Determination Theory 계열. Weinstein & Ryan (2010), "When helping helps: Autonomous motivation for prosocial behavior and its influence on well-being for the helper and recipient", *JPSP*. 외부에서 통제되거나 보상받는 도움보다 자율적으로 동기화된 도움이 돕는 사람과 받는 사람 모두에게 더 좋은 결과와 연결됐다.

**가져온 것**: S08에서 노아를 돕는 것이 "에밀리아가 시켜서"도, "게임이 보상해서"도 아니어야 한다. 마커 없음, 메모 없음, 보상 없음, 오히려 비용.

**게임의 결정**:
- 선택 A에 칭찬·점수·음악이 없는 이유.
- 노아에게 마커가 영원히 없는 이유.
- 에밀리아의 메모에 노아가 없는 이유.

## 11. 주의는 도덕의 첫 형태다 — 이 게임 전체

**철학** (연구 아님): Simone Weil — "주의(attention)는 가장 드물고 순수한 형태의 관대함이다." Iris Murdoch, *The Sovereignty of Good* — 도덕은 선택의 순간에 있는 게 아니라 그 전에 무엇을 보고 있었는가에 있다. "just and loving attention."

**가져온 것**: 이 게임에서 옳은 행동은 늘 하나다 — 사람 쪽으로 몸을 돌리는 것. 선택 이전에 **보는 것**이 있다. NOTICE가 첫 번째 퀘스트인 이유.

**게임의 결정**:
- 1인칭. 시선이 주요 입력.
- S04에서 "모든 것을 볼 수 없다"는 것을 먼저 경험시키는 이유.
- S08 Beat 1이 "노아를 보는가"인 이유.

---

## 인용할 때

발표나 문서에서 위 연구를 인용할 때 형식:
- Small, D. A., & Loewenstein, G. (2003). Helping a victim or helping the victim: Altruism and identifiability. *Journal of Risk and Uncertainty*, 26(1), 5–16.
- Reis, H. T., & Shaver, P. (1988). Intimacy as an interpersonal process. In S. Duck (Ed.), *Handbook of personal relationships*.
- Gilovich, T., & Medvec, V. H. (1995). The experience of regret: What, when, and why. *Psychological Review*, 102(2), 379–395.
- Eyal, T., Steffel, M., & Epley, N. (2018). Perspective mistaking. *JPSP*, 114(4), 547–571.
- Batson, C. D., et al. (1987). Distress and empathy: Two qualitatively distinct vicarious emotions. *Journal of Personality*, 55(1).
- Dana, J., Weber, R. A., & Kuang, J. X. (2007). Exploiting moral wiggle room. *Economic Theory*, 33(1), 67–80.
- Darley, J. M., & Batson, C. D. (1973). "From Jerusalem to Jericho." *JPSP*, 27(1), 100–108.
- Tulving, E., & Thomson, D. M. (1973). Encoding specificity and retrieval processes in episodic memory. *Psychological Review*, 80(5), 352–373.
- Bem, D. J. (1972). Self-perception theory. *Advances in Experimental Social Psychology*, 6.
- Weinstein, N., & Ryan, R. M. (2010). When helping helps. *JPSP*, 98(2), 222–244.

세부 수치(페이지, 실험 번호)를 인용해야 할 때는 원문을 다시 확인한다. 이 문서는 요약이다.
