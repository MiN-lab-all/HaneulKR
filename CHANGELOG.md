# 하늘 · Haneul Translator · 更新日志

[Steam 창작마당 · Workshop · 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3859689350) · [v0.7.0](https://github.com/MiN-lab-all/HaneulKR/releases/tag/v0.7.0) · [v0.6.3 → v0.7.0](https://github.com/MiN-lab-all/HaneulKR/compare/v0.6.3...v0.7.0)

## 0.7.0

[한국어](#한국어) · [English](#english) · [简体中文](#简体中文)

### 한국어

**메인 메뉴와 본편 아이템도 한국어로 볼 수 있습니다.** 게임 언어는 **English**, 하늘의 번역 언어는 **Korean**으로 두세요. 다른 본편 한글 패치를 사용한다면 하늘 설정에서 **메뉴 및 본편 아이템**을 끄고 모드를 다시 불러오세요. 기존 번역 캐시는 지울 필요가 없습니다.

- **본편과 tModLoader** — ‘싱글 플레이어’, ‘멀티플레이어’ 등 메뉴와 본편 아이템 이름·설명, 접두사, 일부 버프·NPC 이름, 로딩 도움말과 이벤트 안내를 번역합니다. 이 기능은 번역 언어가 한국어일 때 기본으로 켜집니다.
- **모드 아이템** — 키카사의 별도 장비 패널과 게임 중 이름이 조합되는 깃발·탐지기에서 영문이 남는 문제를 고쳤습니다. 일부 모드가 내부에서 비교하는 값은 유지하고 화면에 표시할 때만 번역합니다.
- **전투 설명과 호환성** — 장비 효과, 발동 조건과 피해 비율을 더 명확하게 표현했습니다. 특정 버전에서 동작을 확인한 교정은 해당 빌드에만 적용합니다. 게임의 효과와 수치는 변경하지 않습니다.
- **새 모드와 속도** — 새로 발견한 아이템 이름과 툴팁에 기존 번역과 문장 규칙을 먼저 적용해 번역 모델을 호출하는 횟수를 줄였습니다. 숫자, 변수, 태그와 이미 한국어로 표시되는 문구를 보호합니다.

**비교 결과** — 동일한 51개 모드 구성에서 첫 번역은 59.0초에서 34.8초로 줄었습니다. 전체 아이템 이름 14,760개 중 한글이 없는 이름은 5,718개에서 37개로 줄었습니다. 한글 포함 여부를 센 수치이며, 약어와 내부 키도 포함됩니다. 일부 대사, 실시간 공지, 개별 모드가 직접 그리는 UI와 이미지에는 영어가 남거나 오역이 있을 수 있습니다.

### English

**Korean now covers the main menu and Terraria items.** Keep the game language set to **English** and select **Korean** in Haneul. If you already use a Korean pack for Terraria, disable **Korean menus and base items** and reload mods. You can keep your existing cache.

- **Terraria and tModLoader** — Added Korean text for menus including Single Player and Multiplayer, item names and tooltips, prefixes, some buffs and NPC names, loading tips and event messages. This option is on by default when Korean is selected.
- **Mod items** — Fixed English text in Kikasa’s custom equipment panel and names assembled at runtime for banners and detectors. Where mods rely on the original text internally, selected fixes apply only when the text is displayed.
- **Combat and compatibility** — Clarified equipment effects, triggers and damage ratios. Corrections that depend on a specific mod build apply only to that build. Gameplay values and effects are unchanged.
- **New mods and speed** — Haneul checks known names and tooltip patterns before running the translation model. This reduces model calls and helps preserve numbers, placeholders, tags and existing Korean text.

**Test results** — With the same 51 mods, initial translation took 34.8 s, down from 59.0 s. Of 14,760 item names, the count without Hangul fell from 5,718 to 37. This counts script coverage, including acronyms and internal keys. It does not measure accuracy. Some dialogue, live news, custom UI and text in images may still be in English or contain errors.

### 简体中文

**新增主菜单和原版物品的韩语翻译。** 如需将模组翻译成简体中文，请保持游戏语言为 **English**，在 Haneul 的 **Target language** 中选择 **Chinese**，然后重新加载模组。无需清除现有缓存。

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

- 사용자 모드 51개와 하늘, 동일한 진단 모드를 사용해 캐시와 개인 번역 없이 버전별 1회 측정했습니다. 소형 시험은 각 3회의 중앙값입니다. 게임 시작과 모드 로딩 시간은 제외했으며 PC와 모드 구성에 따라 결과가 달라집니다.
- One run per version with the same 51 mods, Haneul and a diagnostic mod, with no cache or personal translations. The small test reports the median of three runs per version. Timings exclude game startup and mod loading. Results vary by PC and mod list.
- 两个版本均使用相同的 51 个模组、Haneul 和一个诊断模组，在无缓存、无个人翻译数据的环境下各测一次。小型测试取各三次的中位数。用时不含游戏启动与模组加载，实际结果因电脑配置和模组组合而异。
