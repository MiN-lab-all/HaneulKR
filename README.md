<p align="center"><img src="docs/haneul.gif" width="128" height="128" alt="하늘 · Haneul"></p>

<h1 align="center">하늘 · Haneul Translator</h1>
<p align="center">테라리아 모드 자동 번역 · Offline mod translation for tModLoader · 泰拉瑞亚模组离线翻译</p>

<p align="center">
  <b><a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3859689350">Steam 창작마당 · Workshop · 创意工坊</a></b> &nbsp;·&nbsp;
  <b><a href="https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR.tmod">HaneulKR.tmod ↓</a></b> &nbsp;·&nbsp;
  <a href="https://github.com/MiN-lab-all/HaneulKR/releases/tag/v0.8.0">v0.8.0</a> &nbsp;·&nbsp;
  <a href="https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR-0.8.0-source.zip">Full source + models</a>
</p>

<p align="center"><a href="#한국어">한국어</a> · <a href="#english">English</a> · <a href="#简体中文">简体中文</a> · <a href="#build">Build</a></p>

<p align="center"><a href="CHANGELOG.md">0.8.0 변경사항 · Release notes · 更新日志</a> · <a href="https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/SHA256SUMS.txt">SHA-256</a></p>

## 한국어

**0.8.0에서는 게임 문구로 한국어 모델을 추가 학습했습니다.** 새 모드에서도 NPC 대사, 아이템 설명, 메뉴를 구분해 번역하고 첫 번역 대기 시간을 줄였습니다. 새 모델은 한국어 번역을 처음 한 번 다시 만듭니다. 캐시와 개인 사전은 지우지 마세요. 다른 본편 한글 패치를 쓴다면 하늘의 **본편 한국어 번역**을 끄고 모드를 다시 불러오세요.

하늘은 모드의 영문 아이템 이름, 툴팁, 대사, 설정을 내 컴퓨터에서 번역합니다. **설치 파일 하나에 번역 모델이 들어 있습니다.** 별도 프로그램이나 API 키, 번역 요금이 필요 없습니다.

1. [Steam 창작마당에서 하늘을 구독](https://steamcommunity.com/sharedfiles/filedetails/?id=3859689350)하거나 [HaneulKR.tmod](https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR.tmod)를 직접 받으세요. 용량은 약 609 MB입니다. 한 가지 방법으로만 설치하세요. 창작마당에서 구독했다면 3단계로 넘어가세요.
2. tModLoader에서 **Workshop → Manage Mods → Open Mods Folder**를 열고 받은 파일을 넣으세요.
3. 게임 언어를 **English**로 설정하세요. 하늘을 활성화하고 모드를 다시 불러오면 기본으로 한국어 번역이 시작됩니다.
4. 다른 언어를 쓰려면 **Mod Configuration → Haneul → Target language**에서 선택하고 모드를 다시 불러오세요.

처음에는 메뉴에 머무르면 더 빠릅니다. 월드 채팅에 `/haneul`을 입력하면 진행 상황을 볼 수 있습니다. 번역 결과는 tModLoader 저장 폴더의 `HaneulOffline`에 보관합니다. 모드를 추가하거나 업데이트한 뒤 다시 불러오면 새 문구와 바뀐 문구를 찾습니다.

| 이런 경우 | 확인할 사항 |
| --- | --- |
| 플레이 중 끊김이 생겨요 | **In-world speed → Menu only**로 설정하면 월드에 있는 동안 모델 연산을 멈춥니다. |
| 영어가 남아요 | 게임 언어가 **English**인지, **Background translation**이 켜져 있는지 확인하세요. 다른 번역 모드와 겹치면 한쪽씩 켜서 비교하세요. |
| 자막이 그림을 가려요 | **왼쪽 Alt**를 누르는 동안 자막이 숨겨집니다. 설정에서 **Image captions**를 끌 수도 있습니다. |

모드의 현지화 시스템에 등록된 영문을 번역합니다. 한국어를 선택하면 메인 메뉴와 본편 아이템 이름·설명, 접두사, 버프, NPC 이름과 대사, 낚시 의뢰, 행복도, 생물 도감과 로딩 도움말 등도 번역합니다. 일부 대사와 실시간 공지에는 영어가 남을 수 있습니다. 코드에 직접 작성된 문구와 이미지 자막은 일부 모드와 버전에서 한국어·일본어로 지원합니다. 화면 전체에서 글자를 인식하는 기능은 없습니다. 숫자·변수·태그를 보존하기 어려운 문구는 원문으로 남을 수 있으며 기계 번역에는 오역이 있을 수 있습니다.

[오역이나 오류를 제보할 때](https://github.com/MiN-lab-all/HaneulKR/issues/new)는 모드 이름과 버전, 번역 언어, 원문과 표시된 번역, 발생 상황을 알려 주세요. 스크린샷에서 개인 정보는 가려 주세요.

## English

**New in 0.8.0** — A fine-tuned English-to-Korean model uses game context for NPC dialogue, item descriptions and menus, including in new mods. The initial wait is shorter in our tests. The new model builds a separate Korean cache. Keep your existing cache and dictionary. If you use a separate Korean pack for Terraria, turn off **Korean for Terraria** and reload mods.

Haneul translates English item names, tooltips, dialogue and settings from your mods on your computer. One client-side download includes the models. No extra software, API key or translation fees are required.

1. [Subscribe on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3859689350) or download [HaneulKR.tmod](https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR.tmod) (about 609 MB). Choose one method. Workshop subscribers can skip to step 3.
2. In tModLoader, go to **Workshop → Manage Mods → Open Mods Folder** and place the file there.
3. Set the game language to **English**, enable Haneul and reload mods. The default target is Korean.
4. For another language, change **Mod Configuration → Haneul → Target language** and reload mods.

The first translation runs fastest in the menu. Type `/haneul` in world chat to check progress. Translations are cached locally. Reload after adding or updating mods to pick up new or changed text. If gameplay stutters, set **In-world speed → Menu only**.

Haneul translates registered English mod text. Korean also covers parts of Terraria, including menus, items, NPC names and dialogue, happiness, fishing quests and the Bestiary. Some dialogue and live news stay in English. Selected hardcoded text and image captions are supported for Korean and Japanese on specific mod versions. Hold **Left Alt** to hide captions. There is no general OCR. Some translations may be inaccurate or incomplete. [Report an issue](https://github.com/MiN-lab-all/HaneulKR/issues/new) with the mod version, language, original text, translation and context.

## 简体中文

**0.8.0 更新** — 本次微调了英译韩模型，能结合语境翻译新模组的 NPC 对话、物品说明和菜单，并缩短了首次翻译的等待时间。简体中文等其他九种语言的模型保持不变。如需简体中文，请把游戏语言设为 **English**，将 **Target language** 设为 **Chinese** 后重新加载模组。无需清除缓存或个人词典。

Haneul 在本机翻译模组中的英文物品名称、提示、对话和设置。客户端只需安装一个文件，内含翻译模型，无需额外软件或 API 密钥，也不收取翻译费用。

1. [在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3859689350)或直接下载 [HaneulKR.tmod](https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR.tmod)（约 609 MB）。两种方式任选其一。已订阅的玩家请直接跳到第 3 步。
2. 在 tModLoader 中打开 **Workshop → Manage Mods → Open Mods Folder**，将文件放入该文件夹。
3. 将游戏语言设为 **English**，启用 Haneul 并重新加载模组。
4. 默认目标语言为韩语。请在 **Mod Configuration → Haneul → Target language** 中选择 **简体中文 (Chinese)**，然后重新加载模组。

首次翻译时，停留在主菜单会更快。在世界聊天栏输入 `/haneul` 可查看进度。翻译结果会缓存在本机。添加或更新模组后，重新加载即可处理新增或更改的文本。如果游戏卡顿，请将 **In-world speed** 设为 **Menu only**。

主要翻译模组本地化系统中的英文文本。简体中文模式只翻译模组文本。部分模组特定版本的硬编码文本和图片字幕仅支持韩语和日语。按住 **左 Alt** 可隐藏字幕。没有全屏文字识别功能。机器翻译可能出现错译或漏译。[反馈问题](https://github.com/MiN-lab-all/HaneulKR/issues/new)时，请附上模组名称和版本、目标语言、原文、译文以及出现问题的场景。

## Languages

English → 한국어 · 日本語 · 简体中文 · Español · Français · Deutsch · Italiano · Português · Русский · Polski

## Build

**빌드하려면 모델 포함 ZIP을 받으세요.** GitHub에서 자동 생성한 소스 압축 파일과 Git 저장소에는 모델 파일이 없습니다.  
**自行构建请下载含模型的完整源码包。** Git 仓库和 GitHub 自动生成的源码压缩包不含模型文件。

1. Download the [full v0.8.0 source archive with models](https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/HaneulKR-0.8.0-source.zip). The Git checkout and GitHub's automatic source archives omit the model data.
2. Extract the included `HaneulKR` folder into tModLoader's `ModSources` folder. Check for `ModSources/HaneulKR/build.txt` and `ModSources/HaneulKR/Models/`. If working from a clone, copy the matching `Models/` directory into the [HaneulKR](HaneulKR) source folder first.
3. With a working tModLoader development setup, open **Workshop → Develop Mods** and use **Build + Reload**.

Tested on Windows x64 with tModLoader 2026.10.3.1 and Terraria 1.4.4.9. Client only.

[Release checksums](https://github.com/MiN-lab-all/HaneulKR/releases/download/v0.8.0/SHA256SUMS.txt) · [Model file checksums](docs/model-sha256.txt)

### Model credits

- [OPUS-MT](https://huggingface.co/Helsinki-NLP/opus-mt-tc-big-en-ko) by Helsinki-NLP, fine-tuned, quantized and repacked by MiN ([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Tokenizer data from the earlier conversion by teamwon.
- M2M-100 by Facebook AI, converted by Xenova ([MIT](HaneulKR/Licenses/M2M100.txt)).

See [model sources, attribution and modifications](HaneulKR/Licenses/Models.txt). These notices apply to the respective model assets.
