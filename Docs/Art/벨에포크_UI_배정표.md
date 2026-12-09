# 벨에포크 UI 배정표

`Art/_tools/make_belle_epoque_ui.jsx`의 ASSIGN 표에서 자동으로 만든 문서. 고칠 때는 그 표를 고치고 스크립트를 다시 돌릴 것.

- 틀(창 · 판 · 칸 · 카드)은 **위 모서리 모티프가 전부 다름**, 버튼은 **(끝마개 모티프, 가운데 보석) 짝이 전부 다름** — 스크립트가 검사함
- 같은 기능(뒤로 · 닫기 · 취소 · 메인 화면으로 · 포기/나가기)은 어느 화면에서나 같은 모양 (찾기 쉬워야 하므로). 그 밖에는 겹치는 모양 없음
- 맞춤 규칙: `label:` 버튼 글자 (단축키 안내 뗀 것) · `^` 앞부분 · `$` 끝부분 · `*` 포함 · `tag:` 코드에서 붙인 이름표 · `name:` 오브젝트 이름 · `sheet:`/`modal:` 창 제목 · `pool:` 이름표 없는 것들이 돌려 쓰는 예비

| 자리 | 종류 | 맞춤 | 장식 (모서리 / 보석 · 곁장식) | 재질 · 에나멜 | 변 | 문장 · 기둥 | 바탕 무늬 | 에셋 |
|---|---|---|---|---|---|---|---|---|
| 메인 · [전투 진입] 큰 칸 (파티 초상) | 창 | `tag:hub.hero` | guimardBud 0 · 아래 fanCanopy 0 · 곁 gasLamp 0 | gold / verdigr · amber | inlay | glassVault | damask | frame_hub_hero |
| 여정 지도 · [파티 · 장비] 창 | 창 | `sheet:파티 · 장비` | cogWing 0 · 아래 rivetPlate 0 · 곁 gear 0 | bronze / iron · emerald | barInner | gearCrown | rivetgrid | frame_sheet_party_equip |
| 전투 진입 · [저장 파티] 창 | 창 | `sheet:저장 파티` | lily 0 · 아래 ginkgo 0 · 곁 bellflower 0 | brass / nickel · violet | double | lilyTrio | fleur | frame_sheet_saved_party |
| 전투 진입 · [오토 조작] 창 | 창 | `sheet:오토 조작` | gaugeDial 0 · 아래 gear 1 · 곁 valveWheel 0 | copper / brass · night | stepped | clockFace | guilloche | frame_sheet_auto |
| 전투원 보기 · [○○ 해금] 창 | 창 | `sheet$: 해금` | keyhole 0 · 아래 peacockEye 0 · 곁 chain 0 | gold / iron · sapphire | bimetal | keyStone | scales | frame_sheet_unlock |
| [설정] 창 (메인 · 전투 공통) | 창 | `sheet:설정` | valveWheel 1 · 아래 chain 1 · 곁 gaugeDial 1 | nickel / brass · jade | triple | gaugeTwin | crosshatch | frame_sheet_settings |
| 전투 · 일시정지 판 | 창 | `name:PausePanel` | crescent 0 · 아래 constellation 0 · 곁 spiderweb 0 | verdigr / gold · night | inlay | haloStars | waves | frame_battle_pause |
| 전투 · 포기 확인 창 (여정 포기 · 이 장 그만두기) | 창 | `modal$:그만둘까요?` `modal$:포기할까요?` | spiderweb 1 · 아래 keyhole 1 · 곁 crescent 1 | iron / copper · wine | bar | owlMask | lattice | frame_modal_abandon |
| 전투 결과 창 (승리 · 패배 · 기록 · 이벤트 보상 탭) | 창 | `tag:battle.end` | sunrise 0 · 아래 whiplash 0 · 곁 dragonfly 0 | gold / brass · ruby | double | wingedGear | honeycomb | frame_modal_result |
| 전투 · 조커: 가져올 카드 고르기 | 창 | `modal^:조커` | peacockEye 1 · 아래 iris 0 · 곁 quill 0 | brass / verdigr · peacock | inlay | peacockFan | quatrefoil | frame_modal_joker |
| 전투 · 버릴 카드 고르기 | 창 | `modal^:버릴 카드` | dragonfly 1 · 아래 shell 0 · 곁 quill 1 | nickel / copper · opal | barInner | dragonflyCrest | chevron | frame_modal_discard |
| 전투 · 초강화 고르기 | 창 | `modal^:초강화` | sunrise 1 · 아래 muchaHalo 0 · 곁 zigzagMosaic 0 | gold / copper · amber | stepped | sunburst | rings | frame_modal_super |
| 전투 결과 · 이벤트 (카드 · 전투원 강화, 부활) | 창 | `modal^:이벤트:` `modal^:회복 이벤트` | poppy 0 · 아래 acanthus 0 · 곁 bellflower 1 | copper / gold · ruby | bimetal | poppyWreath | basket | frame_modal_event_pick |
| 전투 결과 · 새 리더 고르기 | 창 | `modal^:리더 ` | muchaHalo 1 · 아래 lily 1 · 곁 cogWing 1 | brass / gold · wine | triple | laurel | pinstripe | frame_modal_leader |
| 여정 · 상점 / 정비소 · 상점 (복제 · 제거 · 받을 전투원 포함) | 창 | `modal*:상점` | shell 1 · 아래 ginkgo 1 · 곁 chain 2 | bronze / brass · amber | double | ginkgoPair | guilloche | frame_modal_shop |
| 여정 · 장비 획득 (누구에게 장착) | 창 | `modal^:장비 획득` | gear 2 · 아래 rivetPlate 1 · 곁 cogWing 2 | iron / brass · amber | barInner | thistleSpire | rivetgrid | frame_modal_equip |
| 여정 · 이벤트 창 (제목이 이벤트마다 다름) | 창 | `tag:journey.modal` | acanthus 1 · 아래 iris 1 · 곁 whiplash 1 | verdigr / bronze · jade | inlay | cartouche | damask | frame_modal_event |
| 오토 규칙 편집 창 | 창 | `tag:auto.editor` | gaugeDial 2 · 아래 valveWheel 2 · 곁 gear 3 | copper / nickel · sapphire | stepped | compass | crosshatch | frame_auto_editor |
| 오토 편집 · 항목 고르기 창 | 창 | `tag:auto.option` | constellation 1 · 아래 quill 2 · 곁 sunrise 2 | nickel / copper · violet | double | hourglass | pinstripe | frame_auto_option |
| 기여도 창 | 창 | `tag:contribution` | zigzagMosaic 1 · 아래 poppy 1 · 곁 fanCanopy 1 | bronze / gold · emerald | bimetal | balance | waves | frame_contribution |
| 여정 끝 · 저장할 칸 고르기 창 | 창 | `tag:saveselect` | ginkgo 2 · 아래 lily 2 · 곁 shell 1 | brass / verdigr · jade | triple |  | scales | frame_saveselect |
| 튜토리얼 안내 말풍선 | 창 | `name:TutBubble` | dragonfly 2 · 곁 lily 3 | verdigr / brass · jade | double |  | fleur | frame_tutorial_bubble |
| 스토리 대화 상자 | 창 | `tag:story.dialog` | iris 2 · 아래 whiplash 2 · 곁 bellflower 2 | brass / copper · violet | inlay |  | damask | frame_story_dialog |
| 전투 진입 · 왼쪽 전투원 판 | 판 | `tag:entry.member` | whiplash 3 · 곁 lily 3 | brass / verdigr · peacock | double |  | damask | frame_entry_member |
| 전투 진입 · 오른쪽 시작 카드 판 | 판 | `tag:entry.card` | peacockEye 2 · 곁 poppy 2 | copper / gold · wine | inlay |  | quatrefoil | frame_entry_card |
| 파티 편성 · 1번 자리 | 판 | `tag:party.slot0` | guimardBud 1 · 곁 bellflower 0 | brass / verdigr · amber | bar |  | rings | frame_party_slot0 |
| 파티 편성 · 2번 자리 | 판 | `tag:party.slot1` | fanCanopy 2 · 곁 gear 0 | copper / brass · opal | double |  | scales | frame_party_slot1 |
| 파티 편성 · 3번 자리 | 판 | `tag:party.slot2` | dragonfly 3 · 곁 quill 0 | nickel / verdigr · jade | triple |  | honeycomb | frame_party_slot2 |
| 파티 편성 · 4번 자리 | 판 | `tag:party.slot3` | muchaHalo 2 · 곁 crescent 0 | bronze / gold · wine | stepped |  | fleur | frame_party_slot3 |
| 파티 편성 · 빈 자리 | 판 | `tag:party.empty` | spiderweb 2 | iron / nickel · night | bar |  | crosshatch | frame_party_empty |
| 파티 편성 · 오른쪽 파티 정보 판 | 판 | `tag:party.info` | volute 0 · 곁 gear 1 | brass / copper · sapphire | barInner |  | guilloche | frame_party_info |
| 스토리 · 장 목록 | 판 | `tag:story.list` | bellflower 3 · 곁 lily 0 | brass / nickel · violet | double |  | pinstripe | frame_story_list |
| 스토리 · 장 설명 | 판 | `tag:story.detail` | quill 3 · 곁 iris 1 | copper / brass · ivory | inlay |  | damask | frame_story_detail |
| 도전 · 스테이지 목록 | 판 | `tag:challenge.list` | chain 3 · 곁 rivetPlate 0 | iron / brass · ruby | stepped |  | rivetgrid | frame_challenge_list |
| 도전 · 스테이지 설명 | 판 | `tag:challenge.detail` | rivetPlate 2 · 곁 zigzagMosaic 1 | bronze / copper · amber | bimetal |  | chevron | frame_challenge_detail |
| 전투원 보기 · 전투원 목록 | 판 | `tag:codex.list` | ginkgo 3 · 곁 peacockEye 0 | verdigr / brass · peacock | double |  | scales | frame_codex_list |
| 전투원 보기 · 패시브 · 카드 판 | 판 | `tag:codex.detail` | acanthus 3 · 곁 muchaHalo 0 | brass / verdigr · emerald | inlay |  | quatrefoil | frame_codex_detail |
| 장비 도감 · 장비 설명 판 | 판 | `tag:codex.equip` | gear 3 · 곁 valveWheel 1 | iron / copper · amber | barInner |  | basket | frame_codex_equip |
| 전투원 보기 · 세이브 탭 설명 판 | 판 | `tag:saves.detail` | keyhole 2 · 곁 chain 1 | nickel / brass · sapphire | triple |  | lattice | frame_saves_detail |
| 전투 · 전체 카드 목록 | 판 | `tag:pausecodex.list` | constellation 2 · 곁 crescent 2 | verdigr / nickel · night | double |  | waves | frame_pausecodex_list |
| 전투 · 전체 카드 설명 | 판 | `tag:pausecodex.detail` | crescent 2 · 곁 constellation 1 | nickel / verdigr · opal | inlay |  | honeycomb | frame_pausecodex_detail |
| 전투 결과 · MVP 칸 | 판 | `tag:end.mvp` | sunrise 2 · 곁 cogWing 2 | gold / copper · ruby | stepped |  | rings | frame_end_mvp |
| 전투 결과 · 보상 칸 | 판 | `tag:end.reward` | zigzagMosaic 2 · 곁 poppy 0 | brass / gold · emerald | bimetal |  | basket | frame_end_reward |
| 여정 지도 · 지도 판 | 판 | `tag:journey.map` | whiplash 2 · 곁 guimardBud 1 | verdigr / brass · amber | inlay |  | lattice | frame_journey_map |
| 여정 지도 · 다음 막 판 | 판 | `tag:journey.next` | fanCanopy 3 · 곁 sunrise 1 | gold / verdigr · opal | double |  | chevron | frame_journey_next |
| 여정 갈림길 · 전투 칸 | 칸 | `tag:choice.Battle` | zigzagMosaic 3 | iron / copper · ruby | stepped |  | chevron | frame_choice_battle |
| 여정 갈림길 · 정예 칸 | 칸 | `tag:choice.Elite` | spiderweb 3 | bronze / iron · amber | bimetal |  | lattice | frame_choice_elite |
| 여정 갈림길 · 이벤트 칸 | 칸 | `tag:choice.Event` | iris 3 | verdigr / nickel · sapphire | double |  | waves | frame_choice_event |
| 여정 갈림길 · 정비소 칸 | 칸 | `tag:choice.Workshop` | valveWheel 3 | copper / brass · emerald | barInner |  | rivetgrid | frame_choice_workshop |
| 여정 갈림길 · 보스 칸 | 칸 | `tag:choice.Boss` | crescent 3 | iron / gold · violet | inlay |  | scales | frame_choice_boss |
| 여정 갈림길 · 상점 칸 | 칸 | `tag:choice.Shop` | shell 2 | gold / bronze · amber | triple |  | basket | frame_choice_shop |
| 장비 획득 · 장비 카드 | 칸 | `tag:journey.equip_item` | chain 2 | brass / iron · amber | double |  | rivetgrid | frame_journey_equip_item |
| 장비 획득 · 전투원 줄 | 칸 | `tag:journey.member_row` | rivetPlate 3 | nickel / brass · jade | bar |  | pinstripe | frame_journey_member_row |
| 메인 · [스토리] 칸 | 칸 | `tag:nav.스토리` | lily 1 · 곁 iris 0 | brass / verdigr · violet | inlay |  | fleur | frame_nav_story |
| 메인 · [튜토리얼] 칸 | 칸 | `tag:nav.튜토리얼` | gaugeDial 1 · 곁 quill 2 | nickel / brass · ivory | double |  | guilloche | frame_nav_tutorial |
| 메인 · [파티 편성] 칸 | 칸 | `tag:nav.파티 편성` | cogWing 1 · 곁 rivetPlate 1 | bronze / brass · emerald | barInner |  | honeycomb | frame_nav_party |
| 메인 · [전투원 보기] 칸 | 칸 | `tag:nav.전투원 보기` | peacockEye 0 · 곁 dragonfly 0 | verdigr / gold · peacock | bimetal |  | scales | frame_nav_chars |
| 메인 · [장비 도감] 칸 | 칸 | `tag:nav.장비 도감` | gear 0 · 곁 valveWheel 0 | iron / brass · amber | stepped |  | rivetgrid | frame_nav_equip |
| 튜토리얼 · 1 기본 전투 | 칸 | `tag:tut.0` | dragonfly 0 · 곁 bellflower 1 | brass / verdigr · jade | double |  | rings | frame_tut_0 |
| 튜토리얼 · 2 발현과 강화 | 칸 | `tag:tut.1` | ginkgo 1 · 곁 sunrise 0 | gold / brass · amber | inlay |  | quatrefoil | frame_tut_1 |
| 튜토리얼 · 3 오토 | 칸 | `tag:tut.2` | poppy 1 · 곁 gaugeDial 0 | copper / nickel · ruby | triple |  | guilloche | frame_tut_2 |
| 튜토리얼 · 4 여정 | 칸 | `tag:tut.3` | acanthus 2 · 곁 gasLamp 1 | verdigr / bronze · emerald | barInner |  | lattice | frame_tut_3 |
| 전투 · 카드 설명 쪽지 | 칸 | `name:Tooltip` | bellflower 1 | brass / iron · amber | double |  | pinstripe | frame_chip_tooltip |
| 전투 · 리더 스킬 쪽지 | 칸 | `name:LeaderTip` | volute 1 | gold / iron · ruby | inlay |  | damask | frame_chip_leader |
| 전투 · 규칙 설명 쪽지 | 칸 | `name:RuleDetail` | volute 2 | nickel / iron · sapphire | triple |  | crosshatch | frame_chip_rule |
| 알림 쪽지 | 칸 | `name:Toast` | volute 3 | bronze / iron · jade | bar |  | waves | frame_chip_toast |
| 스토리 · 이름 띠 | 칸 | `name:NameBar` | quill 0 | gold / brass · wine | bimetal |  | fleur | frame_story_namebar |
| 카드 테두리 · 빨강 | 카드 | `card:Red` | whiplash 0 · 곁 poppy 3 | copper / gold · ruby | inlay |  |  | frame_card_red |
| 카드 테두리 · 파랑 | 카드 | `card:Blue` | fanCanopy 0 · 곁 iris 3 | nickel / brass · sapphire | double |  |  | frame_card_blue |
| 카드 테두리 · 초록 | 카드 | `card:Green` | guimardBud 2 · 곁 ginkgo 0 | verdigr / brass · emerald | bimetal |  |  | frame_card_green |
| 카드 테두리 · 노랑 | 카드 | `card:Yellow` | sunrise 3 · 곁 bellflower 3 | gold / bronze · amber | triple |  |  | frame_card_yellow |
| 카드 테두리 · 주황 | 카드 | `card:Orange` | gasLamp 0 · 곁 shell 3 | bronze / copper · amber | stepped |  |  | frame_card_orange |
| 카드 테두리 · 검정 | 카드 | `card:Black` | constellation 3 · 곁 crescent 3 | iron / nickel · night | barInner |  |  | frame_card_black |
| 카드 테두리 · 보라 | 카드 | `card:Purple` | muchaHalo 3 · 곁 lily 2 | brass / gold · violet | inlay |  |  | frame_card_purple |
| 예비 창 1 | 창 | `pool:window` | gasLamp 2 · 아래 keyhole 3 · 곁 chain 3 | copper / brass · wine | double | guimardLamps | lattice | frame_spare_window0 |
| 예비 창 2 | 창 | `pool:window` | gasLamp 3 · 아래 poppy 3 · 곁 fanCanopy 2 | nickel / gold · jade | inlay | gearCrown | scales | frame_spare_window1 |
| 예비 판 1 | 판 | `pool:panel` | keyhole 3 · 곁 acanthus 1 | brass / iron · amber | triple |  | damask | frame_spare_panel0 |
| 예비 판 2 | 판 | `pool:panel` | guimardBud 3 · 곁 dragonfly 2 | verdigr / copper · opal | double |  | honeycomb | frame_spare_panel1 |
| 예비 판 3 | 판 | `pool:panel` | iris 0 · 곁 whiplash 3 | copper / nickel · violet | bimetal |  | guilloche | frame_spare_panel2 |
| 예비 판 4 | 판 | `pool:panel` | poppy 2 · 곁 gear 2 | bronze / verdigr · ruby | inlay |  | rings | frame_spare_panel3 |
| 예비 판 5 | 판 | `pool:panel` | gasLamp 1 · 곁 spiderweb 3 | nickel / copper · sapphire | stepped |  | chevron | frame_spare_panel4 |
| 예비 칸 1 | 칸 | `pool:tile` | shell 0 | brass / verdigr · amber | double |  | fleur | frame_spare_tile0 |
| 예비 칸 2 | 칸 | `pool:tile` | shell 3 | copper / brass · jade | bar |  | rings | frame_spare_tile1 |
| 예비 칸 3 | 칸 | `pool:tile` | quill 1 | nickel / brass · violet | triple |  | scales | frame_spare_tile2 |
| 예비 칸 4 | 칸 | `pool:tile` | quill 2 | bronze / nickel · ruby | inlay |  | basket | frame_spare_tile3 |
| 예비 칸 5 | 칸 | `pool:tile` | chain 0 | verdigr / copper · amber | barInner |  | lattice | frame_spare_tile4 |
| 예비 칸 6 | 칸 | `pool:tile` | chain 1 | gold / iron · sapphire | double |  | honeycomb | frame_spare_tile5 |
| 예비 칸 7 | 칸 | `pool:tile` | bellflower 2 | iron / brass · emerald | stepped |  | waves | frame_spare_tile6 |
| 예비 칸 8 | 칸 | `pool:tile` | bellflower 0 | brass / copper · night | bimetal |  | crosshatch | frame_spare_tile7 |
| 모든 화면 · ‹ 뒤로 / ‹ 돌아가기 / 뒤로 | 버튼 | `label:‹ 뒤로` `label:‹ 돌아가기` `label:뒤로` | whiplash 0 · 보석 lozenge | iron / brass · jade | bar |  | pinstripe | btn_back |
| 모든 창 · 닫기 | 버튼 | `label^:닫기` | keyhole 0 · 보석 ring | nickel / iron · night | double |  | crosshatch | btn_close |
| 모든 창 · 취소 | 버튼 | `label:취소` | rivetPlate 0 · 보석 rivets | iron / nickel · wine | stepped |  | rivetgrid | btn_cancel |
| 여정 이벤트 · 확인 | 강조 버튼 | `label:확인` | sunrise 0 · 보석 star | gold / brass · amber | inlay |  | rings | btn_ok |
| 메인 · 전투 진입 (대표, 양옆 기마르 기둥) | 강조 버튼 | `label:전투 진입` | guimardBud 0 · 보석 bud | gold / verdigr · amber | inlay |  guimardPost | damask | btn_hub_enter |
| 메인 · 모바일 화면으로 / 컴퓨터 화면으로 | 버튼 | `label:모바일 화면으로` `label:컴퓨터 화면으로` | constellation 0 · 보석 dial | nickel / brass · sapphire | triple |  | guilloche | btn_hub_device |
| 튜토리얼 · 시작 | 강조 버튼 | `label:시작` | fanCanopy 0 · 보석 gem | gold / brass · emerald | bimetal |  | fleur | btn_tut_start |
| 튜토리얼 · 다시 하기 | 버튼 | `label:다시 하기` | volute 1 · 보석 cross | brass / iron · jade | double |  | scales | btn_tut_retry |
| 튜토리얼 끝 · 튜토리얼 목록 | 버튼 | `label:튜토리얼 목록` | ginkgo 1 · 보석 bud | brass / nickel · emerald | barInner |  | fleur | btn_tut_list |
| 전투 진입 · 저장 파티 고르기 (구석) | 버튼 | `label^:저장 파티` | lily 0 · 보석 fleur | brass / nickel · violet | barInner |  | damask | btn_entry_partyslot |
| 전투 진입 · 오토 조작 고르기 (구석) | 버튼 | `label^:오토 조작` | gear 0 · 보석 gear | copper / brass · night | stepped |  | guilloche | btn_entry_autoslot |
| 전투 진입 · 파티 편성 (빈 파티일 때) | 강조 버튼 | `label:파티 편성` | cogWing 0 · 보석 gem | gold / bronze · ruby | inlay |  | honeycomb | btn_entry_party |
| 전투 진입 · 여정 시작 / 전투 시작 (대표, 메트로 간판 + 가스등 기둥) | 강조 버튼 | `label:여정 시작` `label:전투 시작` | gasLamp 0 · 보석 bud | gold / verdigr · amber | double | metroSign gasLampPost | lattice | btn_entry_journey |
| 전투 진입 · 시작 카드로 선택하기 | 강조 버튼 | `label:시작 카드로 선택하기` | peacockEye 0 · 보석 marquise | gold / copper · peacock | bimetal |  | quatrefoil | btn_entry_pickcard |
| 파티 편성 · 리더로 | 버튼 | `label:리더로` | muchaHalo 0 · 보석 star | brass / gold · wine | triple |  | rings | btn_party_leader |
| 파티 편성 · 빼기 | 지우기 버튼 | `label:빼기` | spiderweb 0 · 보석 cross | copper / iron · ruby | bar |  | crosshatch | btn_party_remove |
| 파티 편성 · 기본덱으로 채우기 | 버튼 | `label:기본덱으로 채우기` | acanthus 0 · 보석 rivets | bronze / brass · jade | double |  | basket | btn_party_fill |
| 파티 편성 · 모두 빼기 | 지우기 버튼 | `label:모두 빼기` | chain 0 · 보석 lozenge | iron / copper · wine | stepped |  | lattice | btn_party_clear |
| 파티 편성 · 이름 바꾸기 / 확정 | 버튼 | `label:이름 바꾸기` `label:확정` | quill 0 · 보석 ring | nickel / brass · ivory | triple |  | pinstripe | btn_party_rename |
| 파티 편성 · 전투원 보기 | 버튼 | `label:전투원 보기` | peacockEye 1 · 보석 gem | verdigr / brass · peacock | inlay |  | scales | btn_party_chars |
| 스토리 · 파티 고르기 | 버튼 | `label:파티 고르기` | lily 1 · 보석 bud | brass / verdigr · emerald | double |  | fleur | btn_story_party |
| 스토리 · 이야기 시작 / 다시 보기 | 강조 버튼 | `label:이야기 시작` `label:다시 보기` | iris 0 · 보석 fleur | gold / brass · violet | inlay |  | damask | btn_story_start |
| 스토리 대화 · 건너뛰기 | 버튼 | `label^:건너뛰기` | iris 1 · 보석 crescent | nickel / verdigr · violet | double |  | waves | btn_story_skip |
| 도전 · 도전 파티 고르기 | 버튼 | `label:도전 파티 고르기` | zigzagMosaic 0 · 보석 lozenge | bronze / nickel · sapphire | barInner |  | chevron | btn_challenge_party |
| 도전 · 도전 시작 | 강조 버튼 | `label:도전 시작` | sunrise 1 · 보석 star | gold / copper · ruby | double |  | chevron | btn_challenge_start |
| 세이브 탭 · 도전 시작 · 스테이지 고르기 | 강조 버튼 | `label:도전 시작 · 스테이지 고르기` | sunrise 2 · 보석 dial | gold / bronze · amber | triple |  | rings | btn_saves_start |
| 세이브 탭 · 도전 파티에 넣기 / 빼기 | 버튼 | `label*:도전 파티` `label^:이 전투원은` | cogWing 1 · 보석 gear | brass / verdigr · jade | bar |  | honeycomb | btn_saves_team |
| 세이브 탭 · 이 세이브 지우기 | 지우기 버튼 | `label:이 세이브 지우기` `label:한 번 더 누르면 삭제` | spiderweb 1 · 보석 crescent | copper / iron · ruby | double |  | crosshatch | btn_saves_delete |
| 전투원 보기 · 해금 · 영혼석 N개 | 강조 버튼 | `label^:해금 · 영혼석` | keyhole 1 · 보석 gem | gold / iron · sapphire | stepped |  | scales | btn_unlock_buy |
| 해금 창 · 해금하기 | 강조 버튼 | `label:해금하기` | keyhole 2 · 보석 marquise | gold / brass · ruby | inlay |  | quatrefoil | btn_unlock_confirm |
| 오토 조작 창 · 오토 규칙 편집 | 버튼 | `label:오토 규칙 편집` | gaugeDial 0 · 보석 dial | copper / nickel · night | inlay |  | guilloche | btn_auto_edit |
| 오토 편집 · 이 오토 사용하기 | 강조 버튼 | `label:이 오토 사용하기` | gaugeDial 2 · 보석 star | verdigr / brass · emerald | inlay |  | rings | btn_auto_use |
| 오토 편집 · 규칙 추가 | 버튼 | `label^:규칙 추가` | valveWheel 2 · 보석 cross | bronze / nickel · violet | double |  | basket | btn_auto_add |
| 오토 편집 · 기본 오토 템플릿 | 버튼 | `label^:기본 오토 템플릿` | constellation 1 · 보석 dial | brass / copper · night | triple |  | waves | btn_auto_template |
| 오토 편집 · 규칙 모두 지우기 | 지우기 버튼 | `label:규칙 모두 지우기` | chain 2 · 보석 crescent | copper / iron · ruby | bar |  | lattice | btn_auto_clear |
| 오토 편집 · 슬롯 이름 바꾸기 / 저장 | 버튼 | `label:슬롯 이름 바꾸기` `label:저장` | acanthus 1 · 보석 ring | nickel / brass · ivory | double |  | pinstripe | btn_auto_rename |
| 전투 · 일시정지 (둥근 압력계 메달) | 특수 버튼 | `label:` `` `` | crescent 0 · 보석 ring | brass / iron · night | bar |  |  | btn_battle_pause |
| 전투 · AUTO (둥근 톱니 메달) | 특수 버튼 | `label:AUTO` | gear 1 · 보석 gear | copper / brass · emerald | bar |  |  | btn_battle_auto |
| 일시정지 · 계속 | 강조 버튼 | `label:계속` | crescent 1 · 보석 star | gold / verdigr · night | double |  | waves | btn_battle_resume |
| 일시정지 · 전체 카드 | 버튼 | `label:전체 카드` | quill 1 · 보석 marquise | brass / nickel · peacock | triple |  | scales | btn_battle_codex |
| 일시정지 · 결과 · 기여도 | 버튼 | `label:기여도` | gaugeDial 1 · 보석 ring | bronze / brass · emerald | stepped |  | rings | btn_battle_contrib |
| 일시정지 · 오토 설정 | 버튼 | `label:오토 설정` | gear 2 · 보석 gear | copper / brass · sapphire | bimetal |  | guilloche | btn_battle_autoset |
| 일시정지 · 설정 | 버튼 | `label:설정` | valveWheel 0 · 보석 dial | nickel / copper · jade | barInner |  | crosshatch | btn_battle_settings |
| 일시정지 · 조작법 / 조작법 접기 | 버튼 | `label^:조작법` | ginkgo 0 · 보석 fleur | verdigr / bronze · amber | double |  | fleur | btn_battle_help |
| 전투 · 여정 · 포기 / 나가기 (빨간 글씨, 어느 화면이든 같은 모양) | 지우기 버튼 | `label:여정 포기` `label:스토리 나가기` `label:튜토리얼 나가기` `label:전투 그만두기` `label:그만두기` `label:한 번 더: 포기` `label:여정 그만두기` | spiderweb 2 · 보석 cross | iron / copper · ruby | stepped |  | lattice | btn_quit |
| 전투 결과 · 전투 기록 | 버튼 | `label:전투 기록` | quill 2 · 보석 lozenge | nickel / bronze · ivory | double |  | pinstripe | btn_end_log |
| 전투 결과 · 이벤트 보상 | 버튼 | `label:이벤트 보상` | poppy 0 · 보석 gem | copper / gold · ruby | inlay |  | quatrefoil | btn_end_event |
| 전투 결과 · 다음 스테이지 / 이야기 이어 보기 / N막으로 | 강조 버튼 | `label^:다음 스테이지` `label:이야기 이어 보기` `label$:막으로` | dragonfly 0 · 보석 bud | gold / verdigr · opal | double |  | honeycomb | btn_end_next |
| 전투 결과 · 다시 도전 | 강조 버튼 | `label:다시 도전` | whiplash 1 · 보석 ring | gold / copper · amber | bimetal |  | damask | btn_end_retry |
| 모든 결과 화면 · 메인 화면으로 | 버튼 | `label:메인 화면으로` | guimardBud 1 · 보석 lozenge | brass / iron · jade | triple |  | fleur | btn_mainmenu |
| 전투 결과 · 스테이지 고르기 | 버튼 | `label:스테이지 고르기` | zigzagMosaic 1 · 보석 star | bronze / gold · violet | double |  | chevron | btn_end_stagepick |
| 전투 결과 · 장 고르기 | 버튼 | `label:장 고르기` | lily 2 · 보석 marquise | brass / verdigr · violet | bar |  | fleur | btn_end_chapterpick |
| 전투 결과 · 연장전 (보스 +15%) | 버튼 | `label^:연장전` | sunrise 3 · 보석 crescent | copper / gold · wine | stepped |  | rings | btn_end_overtime |
| 전투 결과 · 최종 보스 도전 (양옆 엉겅퀴 첨탑) | 강조 버튼 | `label:최종 보스 도전` | crescent 2 · 보석 gem | gold / iron · ruby | inlay |  spirePost | scales | btn_end_finalboss |
| 조커 · 가져오지 않기 | 버튼 | `label:가져오지 않기` | shell 0 · 보석 ring | nickel / iron · opal | double |  | waves | btn_reward_skip |
| 여정 지도 · 파티 · 장비 | 버튼 | `label:파티 · 장비` | cogWing 2 · 보석 gear | bronze / brass · emerald | barInner |  | rivetgrid | btn_journey_partyequip |
| 여정 지도 · N막으로 출발 | 강조 버튼 | `label$:막으로 출발` | gasLamp 1 · 보석 star | gold / verdigr · amber | inlay |  | lattice | btn_journey_nextact |
| 여정 갈림길 · 출발 / 출발 · 전투 | 강조 버튼 | `label^:출발` | gasLamp 2 · 보석 bud | gold / brass · ruby | double |  | chevron | btn_journey_go |
| 상점 · 나가기 | 강조 버튼 | `label:나가기` | shell 1 · 보석 lozenge | gold / bronze · amber | triple |  | basket | btn_journey_leave |
| 장비 획득 · 추출 (톱니 +N) | 지우기 버튼 | `label^:추출` | valveWheel 1 · 보석 rivets | copper / iron · ruby | stepped |  | rivetgrid | btn_journey_extract |
| 튜토리얼 말풍선 · 다음 ▶ | 강조 버튼 | `label$:▶` | dragonfly 1 · 보석 star | gold / brass · jade | inlay |  | fleur | btn_tutorial_next |
| 설정 · 기본값으로 | 버튼 | `label:기본값으로` | chain 1 · 보석 ring | nickel / iron · jade | triple |  | crosshatch | btn_settings_default |
| 여정 끝 · 저장하고 끝내기 | 강조 버튼 | `label:저장하고 끝내기` | quill 3 · 보석 gem | gold / nickel · sapphire | double |  | guilloche | btn_saveselect_save |
| 전투 진입 · 전투원 넘기기 ‹ › | 특수 버튼 | `label:‹` `label:›` | volute 2 · 보석 lozenge | brass / verdigr · peacock | bar |  |  | btn_arrow |
| 예비 버튼 1 | 버튼 | `pool:secondary` | bellflower 0 · 보석 gem | brass / iron · peacock | double |  | damask | btn_spare_sec0 |
| 예비 버튼 2 | 버튼 | `pool:secondary` | bellflower 1 · 보석 star | nickel / brass · violet | bar |  | scales | btn_spare_sec1 |
| 예비 버튼 3 | 버튼 | `pool:secondary` | bellflower 2 · 보석 ring | verdigr / copper · amber | triple |  | rings | btn_spare_sec2 |
| 예비 버튼 4 | 버튼 | `pool:secondary` | shell 2 · 보석 fleur | bronze / nickel · jade | inlay |  | waves | btn_spare_sec3 |
| 예비 버튼 5 | 버튼 | `pool:secondary` | shell 3 · 보석 dial | copper / brass · sapphire | double |  | honeycomb | btn_spare_sec4 |
| 예비 버튼 6 | 버튼 | `pool:secondary` | volute 3 · 보석 marquise | iron / gold · wine | barInner |  | lattice | btn_spare_sec5 |
| 예비 버튼 7 | 버튼 | `pool:secondary` | muchaHalo 1 · 보석 cross | brass / nickel · night | stepped |  | pinstripe | btn_spare_sec6 |
| 예비 버튼 8 | 버튼 | `pool:secondary` | dragonfly 2 · 보석 lozenge | nickel / verdigr · opal | bimetal |  | fleur | btn_spare_sec7 |
| 예비 버튼 9 | 버튼 | `pool:secondary` | poppy 1 · 보석 bud | bronze / copper · ruby | double |  | quatrefoil | btn_spare_sec8 |
| 예비 버튼 10 | 버튼 | `pool:secondary` | ginkgo 2 · 보석 rivets | verdigr / brass · emerald | triple |  | basket | btn_spare_sec9 |
| 예비 강조 버튼 1 | 강조 버튼 | `pool:primary` | fanCanopy 1 · 보석 star | gold / copper · ruby | inlay |  | rings | btn_spare_pri0 |
| 예비 강조 버튼 2 | 강조 버튼 | `pool:primary` | muchaHalo 2 · 보석 gem | gold / verdigr · sapphire | double |  | damask | btn_spare_pri1 |
| 예비 강조 버튼 3 | 강조 버튼 | `pool:primary` | iris 2 · 보석 fleur | gold / nickel · violet | bimetal |  | fleur | btn_spare_pri2 |
| 예비 지우기 버튼 1 | 지우기 버튼 | `pool:danger` | acanthus 3 · 보석 cross | copper / iron · ruby | stepped |  | crosshatch | btn_spare_dan0 |
| 예비 지우기 버튼 2 | 지우기 버튼 | `pool:danger` | rivetPlate 3 · 보석 crescent | iron / copper · wine | double |  | lattice | btn_spare_dan1 |
