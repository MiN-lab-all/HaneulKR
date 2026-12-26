<p align="center"><img src="docs/wordbridge.gif" width="128" height="128" alt="WordBridge"></p>

<h1 align="center">말다리 | WordBridge | 模组翻译</h1>
<p align="center">테라리아 모드 자동 번역 · Offline mod translation for tModLoader · 泰拉瑞亚模组离线翻译</p>

<p align="center">
  <b><a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900">Steam 창작마당 · Workshop · 创意工坊</a></b> &nbsp;·&nbsp;
  <b><a href="https://github.com/MiN-lab-all/WordBridge/releases/latest">정식 배포판 · Latest release · 最新正式版</a></b> &nbsp;·&nbsp;
  <a href="https://github.com/MiN-lab-all/WordBridge/tree/main/WordBridge">0.8.6 source</a> &nbsp;·&nbsp;
  <a href="https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.4/WordBridge-0.8.4-source.zip">Models from v0.8.4</a>
</p>

<p align="center"><a href="#한국어">한국어</a> · <a href="#english">English</a> · <a href="#简体中文">简体中文</a> · <a href="#build">Build</a></p>

<p align="center"><a href="CHANGELOG.md">0.8.6 변경사항 · Release notes · 更新日志</a></p>

## 한국어

**0.8.6 소스의 변경사항**

설치 파일은 [정식 배포판](https://github.com/MiN-lab-all/WordBridge/releases/latest)에서 버전을 확인한 뒤 받으세요. 아래는 이 저장소의 0.8.6 소스 기준입니다.

Mod of Redemption에서 칼라비아가 차원문 앞에서 하는 말을 한글로 읽을 수 있습니다. 서로 말이 통하지 않는 장면이라 가딕어의 발음을 그대로 옮겼습니다. 관리인과 오메가 옵리터레이터를 포함해 말풍선 대사 25가지에 적용됩니다. 말다리 설정의 ‘Special UI / 코드 속 문구’를 켜 두세요.

GitHub 0.8.4에서 업데이트하면 0.8.5의 노틸러스 경 대사, ‘룬스톤 - 위장’ 이름 색상, 방어력 표기 수정과 19개 모드의 한국어 문구 207개 개선도 함께 적용됩니다. 수동 설치 시 게임을 종료하고 WordBridge.tmod만 교체하세요.

울프럼 세트 효과와 나팔총 설명에 소지품과 같은 **울프럼 금속 고철**이 표시됩니다. 모드를 추가하고 다시 불러오면 새 아이템 이름도 대조합니다. 모드 설정의 **한글 글꼴**에서 게임 내장 또는 맑은 고딕을 고르고 저장하세요. Windows에 맑은 고딕이 없으면 게임 내장 글꼴이 유지됩니다.

**업데이트**

기존 말다리 구독자는 다시 구독할 필요가 없습니다. 직접 설치했다면 게임을 종료하고 기존 파일을 새 버전으로 교체하세요. 개인 사전과 캐시는 그대로 두세요. 이름이 바뀌기 전의 번역 모드를 사용했다면 해당 모드를 먼저 끄세요. 말다리는 이전 설치에 있던 설정과 개인 사전, 호환되는 캐시 중 빠진 파일만 복사합니다.

말다리는 테라리아 모드의 영문 아이템 이름, 툴팁, 대사와 설정을 내 컴퓨터에서 번역합니다. **설치 파일 하나에 번역 모델이 들어 있습니다.** 별도 프로그램이나 API 키, 번역 비용이 필요 없습니다.

1. [Steam 창작마당에서 말다리를 구독](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900)하거나 [WordBridge.tmod](https://github.com/MiN-lab-all/WordBridge/releases/latest/download/WordBridge.tmod)를 받으세요. 약 609 MB입니다. 한 가지 방법으로만 설치하세요. 구독했다면 3단계로 넘어가세요.
2. tModLoader에서 **Workshop → Manage Mods → Open Mods Folder**를 열고 받은 파일을 넣으세요.
3. 게임 언어를 **English**로 설정하고 **말다리**를 켠 뒤 모드를 다시 불러오세요. 기본 번역 언어는 한국어입니다.
4. 다른 언어를 쓰려면 **Mod Configuration → 말다리 → Target language**에서 선택하고 모드를 다시 불러오세요.

처음에는 메뉴에 머물면 더 빠릅니다. 월드 채팅에서 `/wordbridge` 명령으로 진행 상황을 확인하세요. 번역 결과는 tModLoader 저장 폴더의 `WordBridgeOffline`에 저장합니다. 모드를 추가하거나 업데이트한 뒤 다시 불러오면 새 문구와 바뀐 문구를 찾습니다.

**멀티플레이**

번역을 원하는 사람만 설치하세요. 전용 서버나 다른 플레이어에게 말다리를 설치할 필요가 없습니다. 플레이에 필요한 콘텐츠 모드는 서버와 같은 버전으로 맞춰 주세요. 말다리는 내가 보는 문구를 번역하며 다른 사람의 채팅을 번역하지 않습니다.

| 이런 경우 | 확인할 사항 |
| --- | --- |
| 플레이 중 끊김이 생겨요 | **In-world speed → Menu only**로 설정하면 월드에 있는 동안 모델 연산을 멈춥니다. |
| 영어가 남아요 | 게임 언어가 **English**인지, **Background translation**이 켜져 있는지 확인하세요. 다른 본편 한글 패치를 쓴다면 **본편 한국어 번역**을 끄고 모드를 다시 불러오세요. |
| 자막이 그림을 가려요 | **왼쪽 Alt**를 누르는 동안 자막이 숨겨집니다. 설정에서 **Image captions**를 끌 수도 있습니다. |

모드의 현지화 시스템에 등록된 영문을 번역합니다. 한국어를 선택하면 메인 메뉴와 본편 아이템 이름·설명, 접두사, 버프, NPC 이름과 대사, 낚시 의뢰, 행복도, 생물 도감과 로딩 도움말 등도 번역합니다. 일부 대사와 실시간 공지에는 영어가 남을 수 있습니다. 코드에 직접 작성된 문구와 이미지 자막은 일부 모드와 버전에서 한국어·일본어로 지원합니다. 화면 전체에서 글자를 인식하는 기능은 없습니다. 숫자·변수·태그를 보존하기 어려운 문구는 원문으로 남을 수 있으며 기계 번역에는 오역이 있을 수 있습니다.

[오역이나 오류를 제보할 때](https://github.com/MiN-lab-all/WordBridge/issues/new)는 모드 이름과 버전, 번역 언어, 원문과 표시된 번역, 발생 상황을 알려 주세요. 스크린샷에서 개인 정보는 가려 주세요.

## English

**Korean translation in the 0.8.6 source**

Check the version on the [latest release page](https://github.com/MiN-lab-all/WordBridge/releases/latest) before downloading. The notes below describe the 0.8.6 source.

In Mod of Redemption, Calavia’s words at the portal now appear in Hangul. The Korean text preserves the sound of Gathic because the characters do not yet understand each other. This update covers 25 dialogue variants, including lines from the Janitor and Omega Obliterator. Keep Special UI enabled for these lines.

Upgrading from GitHub v0.8.4 also includes the 0.8.5 fixes for Sir Nautilus’s dialogue, the color of the Rune Stone - Camouflage title, Korean defense text and 207 Korean entries across 19 mods. For a manual update, close the game and replace only WordBridge.tmod.

Korean tooltips and set bonuses now use the names shown in your inventory. WordBridge checks item references on every reload, including new mods. Choose the built-in Korean font or Malgun Gothic in Mod Configuration and save. The built-in font remains in use if Malgun Gothic is unavailable on Windows.

**Upgrading**

Keep your WordBridge Workshop subscription. For a manual update, close the game before replacing the file. Keep your personal dictionaries and cache. If you used the translator under its former name, disable it first. WordBridge copies only missing settings, personal dictionaries and compatible caches from the previous installation.

WordBridge translates English item names, tooltips, dialogue and settings from your mods on your computer. One client-side download includes the models. No extra software, API key or translation fees are required.

1. [Subscribe on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900) or download [WordBridge.tmod](https://github.com/MiN-lab-all/WordBridge/releases/latest/download/WordBridge.tmod) (about 609 MB). Choose one method. Workshop subscribers can skip to step 3.
2. In tModLoader, go to **Workshop → Manage Mods → Open Mods Folder** and place the file there.
3. Set the game language to **English**, enable WordBridge and reload mods. The default target is Korean.
4. For another language, change **Mod Configuration → WordBridge → Target language** and reload mods.

The first translation runs fastest in the menu. Type `/wordbridge` in world chat to check progress. Translations are cached locally. Reload after adding or updating mods to pick up new or changed text. If gameplay stutters, set **In-world speed → Menu only**.

**Multiplayer**

Only players who want translation need WordBridge. The server and other players can run without it. Match the server’s gameplay mods as usual. Translations affect your own display. Player chat is not translated.

WordBridge translates registered English mod text. Korean also covers parts of Terraria, including menus, items, NPC names and dialogue, happiness, fishing quests and the Bestiary. Some dialogue and live news stay in English. Selected hardcoded text and image captions are supported for Korean and Japanese on specific mod versions. Hold **Left Alt** to hide captions. There is no general OCR. Some translations may be inaccurate or incomplete. [Report an issue](https://github.com/MiN-lab-all/WordBridge/issues/new) with the mod version, language, original text, translation and context.

## 简体中文

**0.8.6 源码中的韩语翻译更新**

下载前请在[最新正式版页面](https://github.com/MiN-lab-all/WordBridge/releases/latest)确认版本。以下说明对应仓库中的 0.8.6 源码。

在 Mod of Redemption 中，选择韩语后，传送门前卡拉维娅（Calavia）的台词会用韩文字母标出读音，保留双方尚未能听懂彼此语言的剧情设定。此次共处理 25 种对话气泡文本，涵盖清洁机器人和 Omega Obliterator 的台词。请保持 Special UI 开启。

从 GitHub v0.8.4 升级时，还会一并获得 0.8.5 的修复，包括 Sir Nautilus 的对话、Rune Stone - Camouflage 的名称颜色、防御力文字，以及 19 个模组中 207 条韩语文本的修订。手动更新时，请先退出游戏，再替换 WordBridge.tmod 即可。

韩语模式下，套装效果和物品说明中的名称与背包中的物品名称保持一致。每次重新加载时也会核对新增模组中的物品。韩文字体可在模组设置中选择内置字体或 Malgun Gothic，保存后生效。Windows 未安装该字体时使用内置字体。

**更新方法**

已订阅 WordBridge 的玩家无需重新订阅。手动安装时，请先退出游戏再替换文件。保留现有个人词典和缓存即可。若仍使用更名前的翻译模组，请先停用该模组。WordBridge 只导入缺失的设置、个人词典和兼容缓存，不覆盖已有文件。

WordBridge 在本机翻译模组中的英文物品名称、提示、对话和设置。客户端只需安装一个文件，内含翻译模型，无需额外软件或 API 密钥，也不收取翻译费用。

1. [在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3860829900)或直接下载 [WordBridge.tmod](https://github.com/MiN-lab-all/WordBridge/releases/latest/download/WordBridge.tmod)（约 609 MB）。两种方式任选其一。已订阅的玩家请直接跳到第 3 步。
2. 在 tModLoader 中打开 **Workshop → Manage Mods → Open Mods Folder**，将文件放入该文件夹。
3. 将游戏语言设为 **English**，启用 WordBridge 并重新加载模组。
4. 默认目标语言为韩语。请在 **Mod Configuration → WordBridge → Target language** 中选择 **简体中文 (Chinese)**，然后重新加载模组。

首次翻译时，停留在主菜单会更快。在世界聊天栏输入 `/wordbridge` 可查看进度。翻译结果会缓存在本机。添加或更新模组后，重新加载即可处理新增或更改的文本。如果游戏卡顿，请将 **In-world speed** 设为 **Menu only**。

**多人游戏**

只有需要翻译的玩家才需安装 WordBridge，服务器和其他玩家均无需安装。请确保游戏内容模组与服务器版本一致。译文仅在本机显示，玩家聊天内容不会被翻译。

主要翻译模组本地化系统中的英文文本。简体中文模式只翻译模组文本。部分模组特定版本的硬编码文本和图片字幕仅支持韩语和日语。按住 **左 Alt** 可隐藏字幕。没有全屏文字识别功能。机器翻译可能出现错译或漏译。[反馈问题](https://github.com/MiN-lab-all/WordBridge/issues/new)时，请附上模组名称和版本、目标语言、原文、译文以及出现问题的场景。

## Languages

English → 한국어 · 日本語 · 简体中文 · Español · Français · Deutsch · Italiano · Português · Русский · Polski

## Build

**0.8.6를 빌드하려면 이 저장소의 소스에 0.8.4 전체 소스 ZIP의 <code>Models</code> 폴더만 추가하세요. 두 버전의 모델 파일 88개가 모두 동일합니다.**
**自行编译 0.8.6 时，请将 0.8.4 完整源码包中的 <code>Models</code> 目录复制到本仓库的源码目录中。两个版本的 88 个模型文件完全相同。**

1. [Download this repository](https://github.com/MiN-lab-all/WordBridge/archive/refs/heads/main.zip) and extract the <code>WordBridge</code> directory into tModLoader’s <code>ModSources</code> directory.
2. Copy only the <code>WordBridge/Models</code> directory from the [v0.8.4 full source archive](https://github.com/MiN-lab-all/WordBridge/releases/download/v0.8.4/WordBridge-0.8.4-source.zip) into your extracted <code>WordBridge</code> directory. All 88 model files match v0.8.6.
3. With a working tModLoader development setup, open **Workshop → Develop Mods** and use **Build + Reload**.

Tested on Windows x64 with tModLoader 2026.10.3.1 and Terraria 1.4.4.9. Client only.

[Latest release](https://github.com/MiN-lab-all/WordBridge/releases/latest) · [Model file checksums](docs/model-sha256.txt)

### Model credits

- [OPUS-MT](https://huggingface.co/Helsinki-NLP/opus-mt-tc-big-en-ko) by Helsinki-NLP, fine-tuned, quantized and repacked by MiN ([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Tokenizer data from the earlier conversion by teamwon.
- M2M-100 by Facebook AI, converted by Xenova ([MIT](WordBridge/Licenses/M2M100.txt)).

See [model sources, attribution and modifications](WordBridge/Licenses/Models.txt). These notices apply to the respective model assets.
