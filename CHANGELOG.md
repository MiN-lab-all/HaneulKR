# 말다리 | WordBridge | 模组翻译 · 변경사항 · Changelog · 更新日志

[Steam 창작마당 · Workshop · 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900) · [정식 배포판 · Latest release · 最新正式版](https://github.com/MiN-lab-all/WordBridge/releases/latest) · [v0.8.4 → main](https://github.com/MiN-lab-all/WordBridge/compare/v0.8.4...main)

## 0.8.6

[0.8.6 소스 · Source · 源码](https://github.com/MiN-lab-all/WordBridge/tree/main/WordBridge) · [빌드 방법 · Build · 编译方法](https://github.com/MiN-lab-all/WordBridge#build)

### 한국어

- Mod of Redemption의 지하 차원문에서 만나는 칼라비아의 대사 7개를 한글로 표기합니다. 첫 만남과 재도전, 전투 이탈, 방패가 부서지는 순간에 적용됩니다. 서로 말이 통하지 않는 장면에서는 가딕어를 소리대로 옮겼습니다. 마지막 대사는 “... 타 바두를로 예.”로 표시됩니다.
- 관리인의 반응과 대걸레 관련 대사, 오메가 옵리터레이터의 광선 공격 대사를 포함해 말풍선 문구 25가지에 적용됩니다. 감시자가 떠나며 전하는 감사 인사도 따로 다듬었습니다.
- 글자가 나타나는 속도와 중간에 쉬는 시간, 표정과 전투 시작 시점을 유지합니다. NPC 대사를 채팅창에도 표시하도록 설정한 경우 같은 문구가 나옵니다. 플레이어 채팅에는 적용되지 않습니다.
- 확인한 Mod of Redemption 0.8.0.5040과 0.8.0.5060 빌드에서 특수 문구와 이미지 자막이 다시 표시됩니다. 전용 한글 패치가 번역을 맡고 있으면 중복 적용을 피합니다.
- 기존 구독자는 다시 구독하거나 캐시를 지울 필요가 없습니다. 게임 언어를 English로, 말다리 번역 언어를 한국어로 설정한 뒤 ‘Special UI / 코드 속 문구’를 켜고 모드를 다시 불러오세요.

### English

- Added Korean text for seven Calavia lines in Mod of Redemption, covering the first encounter at the underground portal, a rematch, retreat and shield break. While the characters cannot understand one another, Hangul conveys the sound of Gathic. The last line reads “... 타 바두를로 예.”
- The 25 bubble variants include those seven lines, the Janitor’s reactions and mop dialogue, and Omega Obliterator’s beam attack callout. The Warden’s farewell was revised separately.
- Text speed, pauses, expressions and combat timing are preserved. If you enable NPC dialogue in chat, the same text appears there. Player chat is unaffected.
- Restored special text and image captions on the verified Mod of Redemption 0.8.0.5040 and 0.8.0.5060 builds. WordBridge skips overlapping hooks when it detects a dedicated translation for the mod.
- Keep your subscription and cache. To see the new Korean dialogue, set the game to English, select Korean in WordBridge, enable Special UI and reload mods.

### 简体中文

- 为 Mod of Redemption 中卡拉维娅（Calavia）的 7 句台词添加了韩语显示，涵盖地下传送门前的初次相遇、再次挑战、脱离战斗和盾牌破碎。双方尚未能听懂彼此语言时，用韩文字母标出 Gathic 的读音。最后一句显示为“... 타 바두를로 예.”。
- 本次共处理 25 种对话气泡文本，包括上述 7 句、清洁机器人的反应及拖把相关对话，以及 Omega Obliterator 发射光束时的台词。另行润色了守卫离开时的致谢。
- 保留逐字显示速度、停顿、表情和战斗开始时机。若开启在聊天框中显示 NPC 对话的选项，两处文字保持一致。玩家聊天不受影响。
- 恢复了已验证的 Mod of Redemption 0.8.0.5040 和 0.8.0.5060 版本的特殊文本与图片字幕。检测到对应的专用翻译模组时，会跳过重复处理。
- 已订阅的玩家无需重新订阅或清除缓存。要查看新增的韩语对话，请将游戏语言设为 English，在 WordBridge 中选择韩语，开启 Special UI 并重新加载模组。

## 0.8.5

[0.8.5 소스 · Source · 源码](https://github.com/MiN-lab-all/WordBridge/tree/c768409a786a7c914dc4194013e2d259d8b6ae01/WordBridge) · [빌드 방법 · Build · 编译方法](https://github.com/MiN-lab-all/WordBridge#build)

### 한국어

- Calamity Fables 0.1.25에서 노틸러스 경의 선택지만 번역되고 대사는 영어로 남던 문제를 고쳤습니다. 확인한 빌드에서 대사 61개와 선택지 13개를 대조하고, 글자가 흔들리는 연출을 유지했습니다.
- Call of Void 4.3에서 ‘룬스톤 - 위장’의 이름이 검은색일 때 밝은 회색으로 표시합니다. 능력치와 사용법의 색은 유지합니다. 번역 전에 영문 이름이 저장된 접두사 아이템 23종도 현재 번역을 표시합니다.
- 칼라미티와 파르고 소울을 함께 사용할 때 ‘방어의 붉은 조각’ 등에서 방어력 표기가 깨지던 문제를 고쳤습니다. 영원 모드의 수치 보정을 반영하며 실제 능력치는 바뀌지 않습니다.
- 19개 모드에서 한국어 문구 207개를 다듬었습니다. 오탈자와 띄어쓰기를 고치고, 일부 설정과 배너에 표시되는 이름을 해당 아이템과 적의 이름에 맞췄습니다.
- 기존 구독자는 다시 구독할 필요가 없습니다. 수동 설치 시 게임을 종료하고 `WordBridge.tmod`만 교체하세요. 설정과 개인 사전, 캐시는 유지하고 업데이트 후 모드를 다시 불러오세요.

### English

- Calamity Fables 0.1.25 now refreshes the Korean text of Sir Nautilus’s dialogue along with the choices. We checked 61 dialogue entries and 13 choices on the supported build and preserved the text shake effect.
- In Call of Void 4.3, Rune Stone - Camouflage now uses light gray for a pure black title. Stat and usage colors stay intact. All 23 supported prefix items now pick up Korean names even if the mod stored their English names before translation.
- Fixed corrupted Korean defense text when Calamity and Fargo’s Souls are enabled together. Tooltips now reflect the Eternity Mode adjustment without changing gameplay stats.
- Edited 207 Korean entries across 19 mods, correcting typos and spacing and matching names in settings and banners to the corresponding items and enemies.
- Keep your Workshop subscription, settings, personal dictionaries and cache. For manual updates, close the game and replace only `WordBridge.tmod`. Reload mods after updating.

### 简体中文

- 修复了 Calamity Fables 0.1.25 中与 Sir Nautilus 对话时只有选项显示韩语的问题。在已验证的版本中核对了 61 条对话和 13 个选项，并保留了文字抖动效果。
- Call of Void 4.3 中的 Rune Stone - Camouflage 原本为纯黑色的名称现以浅灰色显示，属性和使用说明的颜色保持不变。即使模组在翻译前已保存了英文名，支持的 23 种词缀物品也会显示当前韩语译名。
- 修复了同时启用 Calamity 和 Fargo’s Souls 时防御力词缀的韩语文字异常。说明会反映永恒模式调整后的数值，实际属性保持不变。
- 润色了 19 个模组中的 207 条韩语文本，修正了错别字和空格，并将部分设置和旗帜中的名称与对应物品和敌人的名称统一。
- 已订阅的玩家无需重新订阅。手动更新时请先退出游戏，只替换 `WordBridge.tmod`。保留设置、个人词典和缓存，更新后重新加载模组即可。

## 0.8.4

[WordBridge.tmod](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.4/WordBridge.tmod) · [모델 포함 소스 · Source with models · 完整源码和模型](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.4/WordBridge-0.8.4-source.zip) · [SHA-256](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.4/SHA256SUMS.txt)

### 한국어

**울프럼 방어구를 소환할 때 쓰는 재료가 이제 소지품과 세트 효과에서 똑같이 ‘울프럼 금속 고철’로 표시됩니다.**

- 모드를 불러올 때마다 세트 효과와 툴팁의 재료명을 실제 아이템 이름과 대조합니다. 새로 설치한 모드에도 적용됩니다.
- 영문 이름이 같으면 아이콘의 ID와 모드 정보를 확인합니다. 대상을 특정하기 어려운 경우 기존 번역을 유지합니다. 복수 재료의 수량, 조사, 색상 태그와 Shift로 펼치는 설명을 다듬었습니다.
- ‘파르고’와 ‘배너 상자’ 등 한국어 표기를 통일했습니다. 모드 설정의 **한글 글꼴**에서 게임 내장 또는 맑은 고딕을 선택할 수 있습니다. Windows에 맑은 고딕이 없으면 내장 글꼴을 사용합니다.

말다리 0.8.2 구독자는 그대로 업데이트하세요. 직접 설치했다면 게임을 종료한 뒤 `WordBridge.tmod`만 교체하세요. 기존 설정과 개인 사전, 캐시는 유지해도 됩니다. 게임 언어는 English로 두고 월드 채팅에서 `/wordbridge`로 진행 상황을 확인하세요.

### English

**Korean set bonuses and tooltips now use the item names shown in your inventory.** The Wulfrum armor tooltip now names the same Wulfrum Metal Scrap you actually consume.

- WordBridge checks item references each time mods load, including newly installed mods. It uses item icons and mod IDs to distinguish identical names and keeps the existing translation when a match is unclear.
- Improved material counts, color tags, expanded Shift tooltips and Korean terminology. Choose the built-in Korean font or Malgun Gothic in Mod Configuration. The built-in font is used if the Windows font is unavailable.

Keep your WordBridge 0.8.2 subscription, settings, dictionaries and cache. For a manual update, close the game and replace `WordBridge.tmod`. Keep the game language set to English. Type `/wordbridge` in world chat to check progress.

### 简体中文

**韩语模式下，套装效果和物品说明中的材料名称现在与背包中的名称一致。** 例如，Wulfrum 套装效果中提到的 Wulfrum Metal Scrap 与实际消耗的物品使用相同的韩语名称。

- 每次加载模组时都会核对物品名称，新安装的模组也适用。遇到同名物品时，会根据图标所对应的物品 ID 和模组信息加以区分。无法确定时保留原译文。
- 改进了多种材料的数量表达、颜色标签和按住 Shift 展开的说明，统一了部分韩语术语。韩文字体可选择内置字体或 Windows 已安装的 Malgun Gothic。系统没有该字体时会使用内置字体。

已订阅 WordBridge 0.8.2 的玩家无需重新订阅。手动安装时，请先退出游戏再替换 `WordBridge.tmod`。保留现有设置、个人词典和缓存即可。游戏语言请设为 English，在世界聊天栏输入 `/wordbridge` 查看进度。

### 검증 · Local checks · 本机测试

| 한국어 비교 항목 · Korean text · 韩语文本 | 0.8.3 | 0.8.4 |
| --- | ---: | ---: |
| 같은 장비의 화면 표본 · Matched equipment screens · 同一装备的画面样本 | 14/42 | 42/42 |
| 새 시험 모드의 참조 문구 · Item references in a new test mod · 新测试模组中的物品引用 | 7/20 | 20/20 |

- 0.8.3은 로컬 비교용입니다. 본편과 모드 19개의 문구 172개에서 이름을 잘못 인용한 204곳을 바로잡았습니다. 같은 세트의 부위별 확인이 포함된 표본입니다. 최종 문법 수정 후 게임에서 추출한 두 구성의 문구 77,222개와 77,263개를 각각 다시 처리해 게임 시험판과 모두 같음을 확인했습니다.
- The comparison uses a local 0.8.3 build. We corrected 204 item references in 172 strings across Terraria and 19 mods. The sample includes individual pieces of the same set. After the final grammar adjustments, offline replays of 77,222 and 77,263 entries reproduced both in-game test runs exactly.
- 对照组为本地测试版 0.8.3。本次修正了原版和 19 个模组中 172 条文本的 204 处物品名称引用。样本包括同一套装的不同部件。最后调整语序后，分别重新处理两组游戏数据中的 77,222 条和 77,263 条文本，结果均与游戏测试版一致。

Windows x64 · tModLoader 2026.10.3.1 · Terraria 1.4.4.9 · Client only. No model weights changed. Custom UI, image text and ambiguous aliases may still be untranslated or inconsistent.

## 0.8.2

[WordBridge.tmod](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.2/WordBridge.tmod) · [모델 포함 소스 · Full source with models · 完整源码和模型](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.2/WordBridge-0.8.2-source.zip) · [SHA-256](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.2/SHA256SUMS.txt)

### 한국어

**말다리 0.8.2**부터 표시 이름과 내부 식별자, 설치 파일, 설정 폴더와 명령어가 바뀌었습니다.

- 기존 창작마당 구독만으로는 말다리로 전환되지 않습니다. [새 항목을 구독하거나](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900) 설치 파일을 받은 뒤 기존 번역 모드를 끄고 말다리만 켜세요. 두 버전을 함께 켜면 말다리가 대기합니다.
- 월드 채팅에서 `/wordbridge` 명령으로 내 번역 진행 상황을 확인하세요. 이전 명령은 말다리에 등록되지 않습니다.
- 새 파일이 없을 때 이전 설정과 개인 사전, 호환되는 캐시를 복사합니다. 기존 파일을 덮어쓰지 않습니다. 번역 모델은 0.8.1과 같습니다.
- 한국어 문구 32건을 다듬었습니다. 북극곰 발의 공격 묘사, 매직 스토리지 검색법, 레시피 브라우저의 필수 모드 안내를 고쳤습니다. 새 모드에서도 색상 태그 안의 `@ModName` 같은 영문 식별자를 보호합니다.
- 말다리를 설치하지 않은 전용 서버와 다른 플레이어를 포함해 한 PC에서 2인 접속, 재접속, 일반 채팅과 모드 아이템 동기화를 확인했습니다. Steam 친구 초대와 외부 인터넷 환경은 시험하지 않았습니다.

### English

**WordBridge 0.8.2** changes the display name, internal ID, package, settings paths and status command.

- Your old Workshop subscription does not switch automatically. [Subscribe to the new item](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900) or install the file manually. Disable the previous translator before enabling WordBridge. WordBridge stays idle if both are active.
- Type `/wordbridge` in world chat to check local progress. WordBridge does not register the old commands.
- Missing settings, personal dictionaries and compatible caches are copied from the previous installation. Existing files are kept. The models are unchanged from 0.8.1.
- Refined 32 Korean strings, including the Arctic Bear Paw tooltip, Magic Storage search syntax and a Recipe Browser dependency prompt. English `@handles` inside color tags are now protected in new mods, too.
- We verified two-player connections, reconnection, regular chat and mod item synchronization on one PC. The dedicated server and the other player ran without WordBridge. Steam invites and internet play are untested.

### 简体中文

**WordBridge 0.8.2** 更新了显示名称、内部名称、安装文件、设置路径和进度命令。

- 旧版订阅不会自动更新为 WordBridge。请[订阅新项目](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900)或手动安装新版。请先停用旧版翻译模组，再启用 WordBridge。两者同时启用时，WordBridge 将暂停翻译。
- 在世界聊天栏输入 `/wordbridge` 即可查看本机翻译进度。WordBridge 不再提供旧命令。
- 仅在新文件不存在时，才会从旧版复制设置、个人词典和兼容的缓存。已有文件不会被覆盖。翻译模型与 0.8.1 相同。
- 改进了 32 条韩语译文，包括北极熊爪的说明、Magic Storage 搜索语法和 Recipe Browser 的前置模组提示。新模组颜色标签中的`@ModName` 等英文标记 也会受到保护。
- 在同一台电脑上完成了双人连接、重新加入、聊天和模组物品同步测试。专用服务器和另一名玩家均未安装 WordBridge。尚未测试 Steam 好友邀请和外网联机。

## 0.8.1

[0.8.1 당시 안내 · Original release notes · 当时的更新说明](https://github.com/MiN-lab-all/WordBridge/releases/tag/v0.8.1)

- 표시 이름을 변경하고 이전 상태 명령과의 호환성을 유지했습니다. 0.8.0의 번역 모델과 캐시는 그대로 사용했습니다.
- The display name changed. This version kept the original status command, models and cache from 0.8.0.
- 更新了显示名称，保留了原有的进度命令，并沿用了 0.8.0 的模型和缓存。

## 0.8.0

[v0.8.0](https://github.com/MiN-lab-all/WordBridge/releases/tag/v0.8.0) · [v0.7.1 → v0.8.0](https://github.com/MiN-lab-all/WordBridge/compare/v0.7.1...v0.8.0)

### 한국어

**새 모드에서도 NPC의 말과 아이템 설명을 구분해 번역합니다.** 게임 문구로 영어→한국어 모델을 추가 학습했습니다. 번역은 모드가 내 컴퓨터에서 처리합니다. 별도 프로그램이나 API 키는 필요 없습니다.

- **전투 설명**에서 적중과 피격, 완전 충전 시 발사 불가와 발사를 멈췄을 때의 효과를 더 정확히 구분합니다. 마나 소모량이 20% 감소하는 경우와 원래의 20%로 줄어드는 경우도 구분합니다.
- **대사와 메뉴**에서는 화자의 말투와 앞 문장을 참고하고, 같은 줄의 선택지에 따라 단어의 뜻을 판단합니다. 월드 시드의 앞자리 0, 대소문자, 태그, 변수와 줄바꿈을 보호합니다.
- **모드별 교정**으로 Calamity Overhaul의 테라 칼날 투사체 설명, Split의 후방 방어 효과, Mod of Redemption의 감전과 이동 속도 설명을 다듬었습니다.
- **첫 번역**에 걸리는 시간을 줄였습니다. 기존 결과를 문구와 용도에 맞춰 찾아 쓰고, 메뉴에서 작업을 나눠 처리합니다. 새 한국어 모델은 처음 한 번 다시 번역합니다. 기존 캐시와 개인 사전은 지우지 마세요.

### English

**The English-to-Korean model now uses game context to distinguish NPC dialogue from item descriptions, including in newly installed mods.** Translation runs on your computer. No extra app or API key is required.

- Combat tooltips better distinguish hitting from taking a hit, being unable to fire at full charge from stopping fire, and reducing a cost by 20% from reducing it to 20%.
- Dialogue can use the speaker’s tone and preceding text. Menu labels use nearby choices for context. Additional checks protect world seed capitalization and leading zeros, tags, placeholders and line breaks.
- Corrected Korean descriptions for Terra Blade projectiles in Calamity Overhaul, protection from rear attacks in Split, and the interaction between electric shocks and movement speed in Mod of Redemption.
- Context-aware lookup and smaller batches in the menu reduce the initial wait. The new Korean model builds its own cache on first use. Keep your existing cache and personal dictionary.

### 简体中文

**本次更新重点改进英译韩模型。** 即使是新安装的模组，也能结合语境区分 NPC 对话与物品说明。翻译在本机完成，无需额外软件或 API 密钥。

- 改进了战斗说明的韩语翻译，区分命中与受击、满蓄力时无法开火与主动停止开火，以及消耗降低 20% 与降至原来的 20%。
- 翻译对话时参考说话人的语气和上文，翻译菜单时参考相邻选项。加强对世界种子大小写、开头的零、标签、占位符和换行的保护。
- 修正了 Calamity Overhaul 中泰拉刃的射弹说明、Split 中背后受袭时的防御效果，以及 Mod of Redemption 中触电与移动速度的关系。
- 根据文本及其用途复用译文，并在菜单中分批处理，缩短了首次翻译的等待时间。新版韩语模型会单独建立缓存，无需清除原有缓存或个人词典。

### 측정 결과 · Local tests · 本机测试

| 한국어 번역 · Korean translation · 韩语翻译 | 0.7.1 | 0.8.0 |
| --- | ---: | ---: |
| 첫 번역 대기 · First translation · 首次翻译 | 18.31 s | 3.56 s |
| 게임 실행부터 완료까지 · Launch to ready · 启动至完成 | 94.21 s | 76.97 s |
| 소형 모드 추가 · Adding a small mod · 新增小型模组 | 4.23 s | 2.56 s |

- Windows x64, 60 Hz. 기존 모드 51개에 번역기와 측정용 모드를 더했습니다. 첫 두 행은 번역 캐시 없이 4회씩, 마지막 행은 영문 136개를 추가해 3회씩 잰 중앙값입니다. 첫 행과 마지막 행은 메뉴에서 번역 상태를 처음 확인한 시점부터 반영이 끝날 때까지입니다.
- Windows x64 at 60 Hz, 51 mods plus the translator and a test mod. Medians of four runs per version with an empty translation cache, and three runs with 136 new strings. The first and last rows measure time from the first observed translation status in the menu to completion.
- Windows x64，60 Hz，51 个模组另加 翻译模组 和测试模组。前两项为清空翻译缓存后各测试 4 次的中位数，最后一项为新增 136 条英文文本后各测试 3 次的中位数。第一项和最后一项从在菜单中首次检测到翻译状态计时，直至译文显示完毕。

**한계 · Limitations · 局限**

- 추가 학습은 한국어에만 적용됩니다. 나머지 9개 언어의 모델은 그대로입니다. PC와 모드에 따라 속도가 다릅니다. 복잡한 조건은 오역될 수 있고 일부 문구는 서식을 보호하려고 원문으로 남깁니다. 이미지 자막은 일부 모드만 지원합니다. 월드에서 끊기면 **In-world speed → Menu only**를 선택하세요.
- Only the Korean model was fine-tuned. The nine other language models are unchanged. Timings vary by PC and mod list. Complex conditions may be mistranslated. Some strings stay in English to protect formatting. Image captions cover selected mods only. For stutter in a world, try **In-world speed → Menu only**.
- 仅微调了韩语模型，其余九种语言的模型保持不变。速度因电脑和模组而异。复杂条件仍可能误译，部分文本为保留格式会显示原文。图片字幕仅支持部分模组。如在世界中出现卡顿，可将 **In-world speed** 设为 **Menu only**。

### 모델과 성능 · Model and performance · 模型与性能

- OPUS-MT의 최종 학습 단계에는 검수 번역과 문형별 변형 예시를 포함한 영어·한국어 44,344쌍을 사용했습니다. 개인 번역 기록은 사용하지 않았습니다. 별도 5,374쌍에서 모델만 실행하는 시간은 64.55초에서 71.06초로 늘었습니다. 게임에서는 중복 제거와 내장 번역 색인으로 모델을 호출하는 횟수를 줄였습니다.
- The final OPUS-MT training stage used 44,344 English–Korean pairs including reviewed translations and generated variations. No personal translation history was used. Model-only inference on 5,374 held-out pairs took 64.55 s in 0.7.1 and 71.06 s in 0.8.0. Deduplication and an integrated lookup index reduce the number of model calls in game.
- OPUS-MT 最后阶段使用了 44,344 对英韩文本，包含经校对的译文和按句型生成的变体，未使用个人翻译记录。在独立的 5,374 对文本上，纯模型推理耗时从 64.55 秒增至 71.06 秒。游戏中通过去重和内置索引减少了模型调用次数。

재실행 시험 한 번에서 번역이 끝난 뒤 266~340ms의 지연이 세 번 관측됐습니다. 이후 세 번의 재시험에서는 재현되지 않았고 원인은 확인하지 못했습니다. 보스전과 멀티플레이는 시험하지 않았습니다.

One warm run showed three frame intervals of 266–340 ms after translation finished. They did not recur in three retests. The cause is unknown. Boss fights and multiplayer were not tested.

一次重复启动测试中，翻译完成后出现了三次 266–340 毫秒的帧间隔。随后三次复测未复现，原因尚未确定。未测试首领战和多人模式。

---

## 0.7.1

[한국어](#한국어-1) · [English](#english-1) · [简体中文](#简体中文-1)

### 한국어

**누가 말하는지, 어디서 무엇을 해야 하는지 더 쉽게 알 수 있습니다.** 가이드의 조언, 간호사의 치료 안내, 낚시꾼의 의뢰에 각 인물의 말투를 살렸습니다. 가라앉은 바다에서 물고기를 낚으라는 지시가 사람을 가리키는 말로 잘못 번역되던 문제도 고쳤습니다.

- **대화와 이름** — 주민 행복도와 거주 조건, 파일런 이용 안내와 생물 도감을 다듬었습니다. 본편과 모드의 NPC 85종에 한글 이름 표기 1,344개를 추가했습니다. 다른 주민을 부르는 대사에도 지원되는 이름을 표시합니다. 저장된 이름과 게임이 판정에 쓰는 값은 유지합니다.
- **모드별 수정** — 리뎀션의 긴 비명은 연출 시간을 유지하면서 말풍선에 보이는 반복음만 줄였습니다. 파고의 주민 아이템 이름과 인용문을 대사에 맞추고, 칼라미티 등 여러 모드의 대화와 전투 안내를 다듬었습니다.
- **새 모드 번역** — 일정한 형식의 의뢰에서 대상과 수량, 시간과 장소, 금지 조건과 피격 제한을 구분합니다. 완전히 충전한 상태에서 발사를 멈추는 경우와 발사할 수 없는 경우도 구분합니다.
- **설정** — 게임 언어는 **English**, 번역 언어는 **Korean**으로 두고 모드를 다시 불러오세요. ‘메뉴 및 본편 아이템’의 새 이름은 **본편 한국어 번역**입니다. 본편에 다른 한글 패치를 쓰면 이 옵션을 끌 수 있습니다. 기존 캐시는 그대로 사용할 수 있습니다.

본편과 모드 21개의 관련 문구 14,022개를 검토해 0.7.0에서 원문 그대로였던 2,363개를 한국어로 바꾸고 기존 번역 10,611개를 다듬었습니다. 대사 외에 이름과 짧은 대답, 태그 안의 표시 문구, 관련 안내도 포함한 수치입니다. 일부 스토리 분기나 모드가 직접 그리는 화면에는 영문이나 오역이 남을 수 있습니다.

### English

**Korean dialogue now better reflects who is speaking.** The Guide’s advice, the Nurse’s treatment messages and the Angler’s requests have distinct voices. Fishing quests give clearer directions, including a fix for a line that misread the Sunken Sea as a person.

- **Dialogue and names** — Revised town NPC happiness, housing requirements, pylon messages and Bestiary entries. Added 1,344 Korean name mappings across 85 NPC types, including supported references to other residents in conversation. Saved names and values used for gameplay checks are unchanged.
- **Mod fixes** — Shortened the visible repetition in a long scream in Mod of Redemption while keeping its timing. Matched NPC item names and quotes in Fargo’s Mutant Mod to the dialogue. Revised dialogue and combat messages in Calamity and other mods.
- **New mods** — Improved Korean rules for common quest patterns involving targets, quantities, time, location, prohibitions and limits on taking hits. The rules distinguish stopping fire at full charge from being unable to fire at full charge.
- **Settings** — Keep the game in **English**, select **Korean** in the mod settings and reload mods. The former “Korean menus and base items” option is now **Korean for Terraria**. You can turn it off when using another Korean pack for Terraria. Keep your existing cache.

We reviewed 14,022 entries from Terraria and 21 mods. Of these, 2,363 that still matched the original text in 0.7.0 now have Korean translations, and 10,611 existing translations were revised. These counts include names, short replies, visible text inside tags and related messages. Some story branches and custom interfaces may still contain English or translation errors.

### 简体中文

**本次更新重点改进韩语 NPC 对话。** 向导的建议、护士的治疗提示和渔夫的委托现在更符合各自的口吻。钓鱼任务的地点和条件也更清楚了，例如修正了把沉沦之海误译成人物的错误。

- **对话与姓名** — 润色了居民幸福度、入住条件、晶塔使用提示和生物图鉴的韩语文本。为 85 种 NPC 新增 1,344 条韩语译名，部分对话提到其他居民时也会显示译名。存档中的姓名和游戏判定所用的值保持不变。
- **模组修正** — 缩短了救赎模组中一段长叫声在对话框里的重复文字，保留原有演出时长。统一了 Fargo 突变模组中居民物品的名称、引语和对应台词，并改进了灾厄等模组的对话和战斗提示。
- **新模组** — 改进了常见任务句式的韩语翻译，能更好地区分目标、数量、时间、地点、禁止事项和受击限制，也能区分满蓄力时停止射击与满蓄力时无法射击。
- **设置** — 如需简体中文，请保持游戏语言为 **English**，在 翻译模组 的 **Target language** 中选择 **Chinese**，然后重新加载模组。仅在目标语言为韩语时生效的原版翻译选项已更名为 **Korean for Terraria**。无需清除缓存。

本次核对了原版和 21 个模组中的 14,022 条相关文本，为 0.7.0 中仍保留原文的 2,363 条文本补充了韩语翻译，另修订了 10,611 条已有译文。统计包括姓名、简短回答、标签内的显示文字和相关提示。部分剧情分支或模组自行绘制的界面仍可能出现英文或错译。

### 검증 범위 · Test coverage · 验证范围

| Windows x64 · tModLoader 2026.10.3.1 · English → Korean | 0.7.1 |
| --- | ---: |
| 대화 표본 · Sampled dialogue lines · 抽查对话 | 96 |
| 본문과 장소를 조합한 낚시 의뢰 · Fishing quests with location text · 含地点的钓鱼任务 | 53 |
| 파고 주민 아이템 · Fargo NPC items · Fargo 居民物品 | 43 |
| 리뎀션 줄바꿈 검사 · Redemption dialogue layout checks · 救赎模组台词换行检查 | 1,112 |
| 이전 버전 캐시로 번역 · With the 0.7.0 cache · 使用 0.7.0 缓存 | 2.7 s |
| 캐시 없이 번역 · Without a cache · 无缓存 | 19.2 s |

- 모드 51개와 번역기, 진단 모드로 각 조건을 한 번씩 측정했습니다. 게임 실행과 모드 로딩을 제외한 번역 시간이며 PC와 모드에 따라 달라집니다.
- One run per condition with 51 mods, the translator and a diagnostic mod. Timings cover translation only, excluding game startup and mod loading. Results vary by PC and mod list.
- 使用 51 个模组、翻译模组 和一个诊断模组，每种条件各测一次。仅统计翻译耗时，不含游戏启动和模组加载时间。结果因电脑配置和模组组合而异。

---

## 0.7.0

[한국어](#한국어-2) · [English](#english-2) · [简体中文](#简体中文-2)

### 한국어

**메인 메뉴와 본편 아이템도 한국어로 볼 수 있습니다.** 게임 언어는 **English**, 번역 언어는 **Korean**으로 두세요. 다른 본편 한글 패치를 사용한다면 번역 모드 설정에서 **메뉴 및 본편 아이템**을 끄고 모드를 다시 불러오세요. 기존 번역 캐시는 지울 필요가 없습니다.

- **본편과 tModLoader** — ‘싱글 플레이어’, ‘멀티플레이어’ 등 메뉴와 본편 아이템 이름·설명, 접두사, 일부 버프·NPC 이름, 로딩 도움말과 이벤트 안내를 번역합니다. 이 기능은 번역 언어가 한국어일 때 기본으로 켜집니다.
- **모드 아이템** — 키카사의 별도 장비 패널과 게임 중 이름이 조합되는 깃발·탐지기에서 영문이 남는 문제를 고쳤습니다. 일부 모드가 내부에서 비교하는 값은 유지하고 화면에 표시할 때만 번역합니다.
- **전투 설명과 호환성** — 장비 효과, 발동 조건과 피해 비율을 더 명확하게 표현했습니다. 특정 버전에서 동작을 확인한 교정은 해당 빌드에만 적용합니다. 게임의 효과와 수치는 변경하지 않습니다.
- **새 모드와 속도** — 새로 발견한 아이템 이름과 툴팁에 기존 번역과 문장 규칙을 먼저 적용해 번역 모델을 호출하는 횟수를 줄였습니다. 숫자, 변수, 태그와 이미 한국어로 표시되는 문구를 보호합니다.

**비교 결과** — 동일한 51개 모드 구성에서 첫 번역은 59.0초에서 34.8초로 줄었습니다. 전체 아이템 이름 14,760개 중 한글이 없는 이름은 5,718개에서 37개로 줄었습니다. 한글 포함 여부를 센 수치이며, 약어와 내부 키도 포함됩니다. 일부 대사, 실시간 공지, 개별 모드가 직접 그리는 UI와 이미지에는 영어가 남거나 오역이 있을 수 있습니다.

### English

**Korean now covers the main menu and Terraria items.** Keep the game language set to **English** and select **Korean** in the mod settings. If you already use a Korean pack for Terraria, disable **Korean menus and base items** and reload mods. You can keep your existing cache.

- **Terraria and tModLoader** — Added Korean text for menus including Single Player and Multiplayer, item names and tooltips, prefixes, some buffs and NPC names, loading tips and event messages. This option is on by default when Korean is selected.
- **Mod items** — Fixed English text in Kikasa’s custom equipment panel and names assembled at runtime for banners and detectors. Where mods rely on the original text internally, selected fixes apply only when the text is displayed.
- **Combat and compatibility** — Clarified equipment effects, triggers and damage ratios. Corrections that depend on a specific mod build apply only to that build. Gameplay values and effects are unchanged.
- **New mods and speed** — The translator checks known names and tooltip patterns before running the translation model. This reduces model calls and helps preserve numbers, placeholders, tags and existing Korean text.

**Test results** — With the same 51 mods, initial translation took 34.8 s, down from 59.0 s. Of 14,760 item names, the count without Hangul fell from 5,718 to 37. This counts script coverage, including acronyms and internal keys. It does not measure accuracy. Some dialogue, live news, custom UI and text in images may still be in English or contain errors.

### 简体中文

**新增主菜单和原版物品的韩语翻译。** 如需将模组翻译成简体中文，请保持游戏语言为 **English**，在 翻译模组 的 **Target language** 中选择 **Chinese**，然后重新加载模组。无需清除现有缓存。

- **原版和 tModLoader** — 目标语言为韩语时，默认翻译单人游戏、多人游戏等菜单，以及原版物品名称与说明、前缀、部分增益和 NPC 名称、加载提示及事件消息。使用其他韩语语言包时，可关闭 **Korean menus and base items** 并重新加载模组。
- **模组物品** — 修复了韩语模式下 Kikasa 装备面板、动态生成的旗帜和探测器名称中夹杂英文的问题。部分模组靠原文进行内部判断，此时只在显示时替换文字。
- **战斗说明与兼容性** — 改进了装备效果、触发条件和伤害比例的韩语表述。针对特定模组版本核实的修正仅适用于相应版本。游戏数值和效果保持不变。
- **新模组与速度** — 先匹配已有韩语译名和说明文本规则，减少模型调用，并保护数字、占位符、标签和已有韩语文本。

**韩语测试结果** — 使用相同的 51 个模组时，首次翻译耗时从 59.0 秒降至 34.8 秒。在 14,760 个物品名称中，未含韩文的名称从 5,718 个减少至 37 个。这项统计包含缩写和内部标识符，仅反映韩文覆盖情况，无法衡量翻译准确率。部分对话、实时公告、自绘界面或图片文字仍可能保留英文或出现误译。

### 측정 조건 · Test setup · 测试条件

| Windows x64 · tModLoader 2026.10.3.1 · English → Korean | 0.6.3 | 0.7.0 |
| --- | ---: | ---: |
| 첫 번역 · Initial translation · 首次翻译 | 59.007 s | 34.812 s |
| 소형 모드 모의 시험 · 84 test strings · 84 条模拟文本 | 0.973 s | 0.599 s |

- 사용자 모드 51개와 번역기, 동일한 진단 모드를 사용해 캐시와 개인 번역 없이 버전별 1회 측정했습니다. 소형 시험은 각 3회의 중앙값입니다. 게임 시작과 모드 로딩 시간은 제외했으며 PC와 모드 구성에 따라 결과가 달라집니다.
- One run per version with the same 51 mods, the translator and a diagnostic mod, with no cache or personal translations. The small test reports the median of three runs per version. Timings exclude game startup and mod loading. Results vary by PC and mod list.
- 两个版本均使用相同的 51 个模组、翻译模组 和一个诊断模组，在无缓存、无个人翻译数据的环境下各测一次。小型测试取各三次的中位数。用时不含游戏启动与模组加载，实际结果因电脑配置和模组组合而异。
