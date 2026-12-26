using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Terraria;
using Terraria.ModLoader;
using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace WordBridge;

// 표적은 로컬에서 직접 확인한 UI 문구에 한정한다. 전체 문자열, 입력, 채팅 및 저장 데이터를 가로채지 않는다.
// 빌드 ID, 선언 타입/메서드, 릴리스 버전, 원문 해시, 출현 횟수 중 하나라도 다르면 해당 메서드 전체를 건너뛴다.
public sealed partial class LiteralSystem : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    private sealed record Line(string Digest, string Korean, string Japanese, int Count);
    private sealed record Target(int Token, string TypeName, string MethodName, Line[] Lines);
    private sealed record Profile(string ModName, string Version, Guid Build, string[] Patches, Target[] Methods);

    public override void PostSetupContent()
    {
        if (Main.dedServ || !ModContent.GetInstance<Options>().LiteralUI) return;
        string language = Hangul.Target;
        if (language is not ("ko" or "ja") ||
            Terraria.Localization.Language.ActiveCulture.Name != "en-US") return;
        var edits = 0;
        var methods = 0;
        var modules = 0;
        var skipped = 0;
        var failed = 0;
        foreach (var profile in Catalog())
        {
            if (!ModLoader.TryGetMod(profile.ModName, out var target)) continue;
            if (target.Code == null || target.Version.ToString() != profile.Version ||
                target.Code.ManifestModule.ModuleVersionId != profile.Build ||
                profile.Patches.Any(name => ModLoader.TryGetMod(name, out _)) ||
                ModLoader.Mods.Any(other => other != target && other != Mod && other.TranslationForMods?.Contains(profile.ModName) == true))
            {
                skipped += profile.Methods.Length;
                continue;
            }
            var before = methods;
            foreach (var site in profile.Methods)
            {
                try
                {
                    var method = target.Code.ManifestModule.ResolveMethod(site.Token);
                    if (method == null || method.Name != site.MethodName ||
                        method.DeclaringType?.FullName != site.TypeName || method.ContainsGenericParameters ||
                        method.IsConstructor || method.IsAbstract)
                    {
                        ++skipped;
                        continue;
                    }
                    // tML의 MonoModHooks 수명 주기에 등록한다. 후속 재적용 시에도 매번 원문 일치를 검사한다.
                    int count = 0;
                    MonoModHooks.Modify(method, il =>
                    {
                        var changes = new List<(Instruction Instruction, Line Text)>();
                        foreach (var instruction in il.Body.Instructions)
                        {
                            if (instruction.OpCode != OpCodes.Ldstr || instruction.Operand is not string s) continue;
                            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
                            foreach (var text in site.Lines)
                                if (text.Digest == hash)
                                    changes.Add((instruction, text));
                        }
                        foreach (var text in site.Lines)
                            if (changes.Count(entry => entry.Text == text) != text.Count) return;
                        foreach (var entry in changes)
                        {
                            var literal = entry.Instruction;
                            if (profile.ModName == "Redemption" && site.MethodName == "ModifyTypeName"
                                && literal.Operand is "'s " or "'s Blood Apparition")
                            {
                                // Templates used by menus and bestiaries have no player owner.
                                // Look at the already-loaded name; never write to a player or NPC.
                                if (literal.Previous?.OpCode != OpCodes.Ldfld ||
                                    literal.Previous.Operand is not Mono.Cecil.FieldReference nameField ||
                                    nameField.DeclaringType.FullName != "Terraria.Player" || nameField.Name != "name" ||
                                    nameField.FieldType.FullName != "System.String") return;
                                var c = new ILCursor(il);
                                c.Goto(literal, MoveType.Before);
                                c.Emit(OpCodes.Dup);
                                c.Goto(literal, MoveType.After);
                                c.EmitDelegate<Func<string,string,string>>(OwnerSuffix);
                            }
                            literal.Operand = language == "ja" ? entry.Text.Japanese : entry.Text.Korean;
                        }
                        count = changes.Count;
                    });
                    if (count != 0) { edits += count; ++methods; }
                    else ++skipped;
                }
                catch (Exception error)
                {
                    ++failed;
                    Mod.Logger.Warn($"Literal skipped {profile.ModName}/{site.MethodName} ({error.GetType().Name})");
                }
            }
            // Same profile, language and other-patch gates as the other literal UI sites.
            if (profile.ModName == "Redemption" && language == "ko")
            {
                try
                {
                    var bubbles = new RedemptionBubbles(target.Code);
                    if (bubbles.Install())
                    {
                        ++edits;
                        ++methods;
                        if (bubbles.InstallEcho()) { ++edits; ++methods; }
                        else ++skipped;
                    }
                    else ++skipped;
                }
                catch (Exception ex)
                {
                    ++failed;
                    Mod.Logger.Warn($"Redemption bubble formatter unavailable ({ex.GetType().Name})");
                }
            }
            // Only the verified client formatter sees the shorter line. The dialogue
            // instance keeps all original typewriter frames and its end trigger.
            if (profile.ModName == "Redemption" && profile.Version != "0.8.0.5000" && language == "ko")
            {
                try
                {
                    var formatter = target.Code.GetType("Redemption.UI.ChatUI.ChatUI")?.GetMethod(
                        "FormatText", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                        null, new[] { typeof(string), typeof(ReLogic.Graphics.DynamicSpriteFont),
                            typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null);
                    if (formatter?.ReturnType == typeof(string[]))
                    {
                        MonoModHooks.Modify(formatter, il =>
                        {
                            var c = new ILCursor(il);
                            c.Emit(OpCodes.Ldarg_0);
                            c.EmitDelegate<Func<string,string>>(DisplayNozaLine);
                            c.Emit(OpCodes.Starg, il.Method.Parameters[0]);
                        });
                        ++edits;
                        ++methods;
                    }
                    else ++skipped;
                }
                catch (Exception ex)
                {
                    ++failed;
                    Mod.Logger.Warn($"Korean NPC formatter unavailable ({ex.GetType().Name})");
                }
            }
            if (methods > before) ++modules;
        }
        Mod.Logger.Info($"Literal UI: lang={language}, sites={edits}, methods={methods}, mods={modules}, skipped={skipped}, failed={failed}");
    }

    // 해당 tModLoader 설치본에서 검토한 표시 전용 메서드. 원본 DLL에는 쓰지 않는다.
    private static string OwnerSuffix(string owner, string suffix)
    {
        if (!string.IsNullOrEmpty(owner)) return suffix;
        if (suffix.StartsWith("의 ", StringComparison.Ordinal)) return suffix[2..];
        return suffix.StartsWith("の", StringComparison.Ordinal) ? suffix[1..] : suffix;
    }

    private const string NozaKey = "Mods.Redemption.Cutscene.Noza.MidFight4";
    private static readonly string NozaFull = "안 돼" + new string('애', 236) + "!!!";
    private static readonly string NozaFit = "안 돼" + new string('애', 118) + "!!!";
    private static string DisplayNozaLine(string line)
    {
        // This is a ten-row bubble. Only accept an exact prefix of our own Korean line.
        if (line == null || line.Length < 6 || line.Length > NozaFull.Length ||
            !NozaFull.StartsWith(line, StringComparison.Ordinal) ||
            Terraria.Localization.Language.GetTextValue(NozaKey) != NozaFull) return line;
        int total = line.Length - 3;
        int visible = 3 + (Math.Min(236, total) + 1) / 2 + Math.Max(0, total - 236);
        return NozaFit[..visible];
    }

    private static IEnumerable<Profile> Catalog()
    {
        yield return new Profile("BetterDialogue", "1.1.7", new Guid("fcf9184f-4a4c-4e7a-9b90-127c05cd2e1d"), new string[] {  }, new Target[]
        {
            new Target(0x0600008D, "BetterDialogue.UI.VanillaChatButtons.AnglerQuestButton", "Description", new Line[] {
                new Line("3D6C78FF2277897CFA9DF6D7CE3285FD94FFFD1E1F14167C9D8ADD202CF887EA", "여기서 ", "今日は", 1),
                new Line("43052C6752862E53C22B74A617F4EC5E3B850027042BF479B65245EF68F2DD7B", "의 오늘 낚시 의뢰를 확인해 보세요.", "にどんな魚を頼まれるか、確かめよう。", 1) }),
            new Target(0x06000093, "BetterDialogue.UI.VanillaChatButtons.BartenderHelpButton", "Description", new Line[] {
                new Line("7F6C3D081A78C9346411590A3F1B2F7E3F6F1EED22A0B4D16341C96930789598", "혹시 ", "もしかしたら", 1),
                new Line("21ADA58079DD6C536F14A5F6E7EBDAC6DC94D0831D40CB8FBDCA4FBDBC41EED3", "에게 물어보면 다른 차원에서 온 기묘한 침략자들을 알지도 몰라요.", "なら、異世界から来た奇妙な侵略者のことを知っているかも。", 1) }),
            new Target(0x06000099, "BetterDialogue.UI.VanillaChatButtons.DryadPurifyButton", "Description", new Line[] {
                new Line("25E311A0AE1889F59A06EC4943A7C44E8442EB1213BE36C9EA257779D9FAF346", "…아직 탄산음료가 가득하네요. 그냥 목마르다고 해도 될 텐데.", "…まだソーダがいっぱいだ。のどが渇いたって言えばいいのに。", 1) }),
            new Target(0x0600009F, "BetterDialogue.UI.VanillaChatButtons.DryadWorldStatusButton", "Description", new Line[] {
                new Line("205BFF77251BC1BDD5530D5B7740B4D676E30363B1B36355244C3BA8D600CD1B", "오염을 기막히게 감지하는 ", "邪悪な気配にとびきり敏感な", 1),
                new Line("16AF8941F09C8523751F7BBA2E84DD03A42DCE26DC81C328556B224719FCF60F", "에게 이 세계가 얼마나 오염됐는지 물어보세요.", "に、この世界がどれだけ汚染されているか聞こう。", 1) }),
            new Target(0x060000A5, "BetterDialogue.UI.VanillaChatButtons.DyeTraderQuestButton", "Description", new Line[] {
                new Line("04ACCEF2787AA1CBDB17C4C26D2F56CA77B8FFC21DB7C5582F31E33F69928F4F", "의 부탁으로 희귀한 식물을 찾아보세요! 다른 곳에서는 구할 수 없는 특별한 염료로 바꿔 줄 거예요.", "が珍しい植物を探しているよ！　ここでしか手に入らない特別な染料と交換してもらおう。", 1) }),
            new Target(0x060000AB, "BetterDialogue.UI.VanillaChatButtons.ExitButton", "Description", new Line[] {
                new Line("499B4CBC34F9714E0F2C3C1F5499C672785FE34606272129D3A54F4FC5419A5F", "대화창을 닫습니다.", "会話を終える。", 1) }),
            new Target(0x060000B1, "BetterDialogue.UI.VanillaChatButtons.GoblinTinkererReforgeButton", "Description", new Line[] {
                new Line("645018D318F81BD0B5680AF1E59E1231688ACF6BB202602A37D9140D55C26D84", "에게 돈을 주고 아이템을 재련하세요. 솜씨에 따라 더 강해질 수도, 더 약해질 수도 있습니다.", "にお金を払って装備を鍛え直してもらおう。強くなるか、弱くなるかは運次第！", 1) }),
            new Target(0x060000B7, "BetterDialogue.UI.VanillaChatButtons.GuideCraftingButton", "Description", new Line[] {
                new Line("D2EC7D2A22657D582E42A69529F5AB427F9231878B6C8AF4C603849A7E5B03C4", "에게 ‘재료’ 아이템을 건네 보세요. 이 넓은 우주의 기본 제작법을 모조리 외우고 있다니 살짝 걱정스럽지만, 어디에 쓰는지 바로 알려 줄 거예요!", "はこの世界の基本レシピを全部覚えているんだって。ちょっと心配になるけど、「素材」を渡せば使い道を教えてくれるよ！", 1) }),
            new Target(0x060000BE, "BetterDialogue.UI.VanillaChatButtons.GuideHelpButton", "Description", new Line[] {
                new Line("281F9ECA99789ABFDCF6E7FB46DB9FA8C0D0434A515D4F9B163467D951B9D930", "에게 모험에 유용한 정보를 들어 보세요. 막힐 때는 이 친구가 최고예요!", "は冒険に役立つ知識の宝庫。行き詰まったら相談しよう！", 1) }),
            new Target(0x060000C4, "BetterDialogue.UI.VanillaChatButtons.HappinessButton", "Description", new Line[] {
                new Line("4F0B4950AE51F8B2E0E6DA6A870805DD6E98047788EBF7D38443057FE3C680E2", "지금 사는 곳이 ", "今の住まいを", 1),
                new Line("D37CAE3199784D1BE746E30572BBF6E52DE7A0C8BAB688588E71C7ECBC65FC3C", "의 마음에 들까요? 직접 물어보면 알겠죠…", "は気に入っているかな？　聞いてみればわかるかも…", 1) }),
            new Target(0x060000CC, "BetterDialogue.UI.VanillaChatButtons.NurseHealButton", "Description", new Line[] {
                new Line("A04819A9CD940283F16940C5F813075E470B9AF4C134B9FF362DCDBD9F5D77B0", "돈을 내고 ", "お金を払って", 1),
                new Line("193E4EB5EA5911E860D9C9AC4299CF82A66977A007CFA61BA3976621ABE70055", "에게 상처를 치료받으세요.", "に傷を治してもらおう。", 1) }),
            new Target(0x060000D2, "BetterDialogue.UI.VanillaChatButtons.OldManBreakCurseButton", "Description", new Line[] {
                new Line("ABB1EE02FC6CDAAA2630F45922B70A843660A144F9C2D529BF9A87A6200F9FC7", "이 노인은 저주에 걸린 것 같아요. 그 저주를 깨뜨려 볼까요?", "この老人は呪われているようだ。呪いを解いてみる？", 1) }),
            new Target(0x060000D8, "BetterDialogue.UI.VanillaChatButtons.PainterDecorShopButton", "Description", new Line[] {
                new Line("3D6C78FF2277897CFA9DF6D7CE3285FD94FFFD1E1F14167C9D8ADD202CF887EA", "여기서 ", "今日は", 1),
                new Line("79112C247ED00CD0994EF0BE558D12088DCF42AA216551BB1C91A78BEA24E96A", "의 상품을 살펴보세요.\n…또요.", "が何を売っているか見てみよう。\n…もう一度。", 1) }),
            new Target(0x060000DE, "BetterDialogue.UI.VanillaChatButtons.PartyGirlMusicButton", "Description", new Line[] {
                new Line("562E2AD99649023202C9CF6DD0AF3A97FEE5654F5254029261F53F8879137707", "의 파티 사랑은 대단하죠. 그래도 가끔 음악을 바꾸지 않으면 아무리 멋진 파티라도 금방 질리잖아요?", "はパーティーが大好き。でも、たまには曲を変えないと、どんなに楽しいパーティーでも飽きちゃうよね？", 1) }),
            new Target(0x060000E4, "BetterDialogue.UI.VanillaChatButtons.PetButton", "Description", new Line[] {
                new Line("C7B74114390BD36C85B28A39D02E924608ED8D574512D67E7715FC1F562533CF", "쓰담쓰담, 토닥토닥, 복슬복슬, 쓰담쓰담. 그래, 착하지. :)", "なでなで、ぽんぽん、もふもふ、よしよし。いい子だね。 :)", 1) }),
            new Target(0x060000EC, "BetterDialogue.UI.VanillaChatButtons.ShopButton", "Description", new Line[] {
                new Line("3D6C78FF2277897CFA9DF6D7CE3285FD94FFFD1E1F14167C9D8ADD202CF887EA", "여기서 ", "今日は", 1),
                new Line("3892BDA2DB38B3AFB8DEFF6EB7D9632F8BE0C4324995A814BDD9103856DA8AFF", "의 상품을 살펴보세요.", "が何を売っているか見てみよう。", 1) }),
            new Target(0x060000F2, "BetterDialogue.UI.VanillaChatButtons.StylistHaircutButton", "Description", new Line[] {
                new Line("64CC2549CA382E12C0CB5CD5B15685C4DC4D93F9CBA685E2295A7F7EB2F0B85D", "머리 모양이 지겹나요? 새 스타일을 원한다면 ", "今の髪形に飽きた？　イメチェンするなら", 1),
                new Line("C23EB1273D2DCDF7765C70B865C76B8F56CB92548423AF4A0770C523E6C01D9D", "에게 맡겨 보세요!", "にお任せ！", 1) }),
            new Target(0x060000FA, "BetterDialogue.UI.VanillaChatButtons.TaxCollectorTaxButton", "Description", new Line[] {
                new Line("7A3EB1C176D5FC85FC3C688C715719F54E7404322BA12E4D7BAB5F61E7D086BE", " 덕분에 직접 마을을 돌며 세금을 걷지 않아도 돼요. 가끔 들러 몫을 챙기세요!", "が町のみんなから税金を集めてくれるよ。ときどき受け取りに行こう！", 1) }),
            new Target(0x06000100, "BetterDialogue.UI.VanillaChatButtons.TheOneSignButton", "Description", new Line[] {
                new Line("13BEFD37FAF4FC0DFAA4517CE01D8EB79D0142136261CCE445E229035B1378BF", "표지판의 내용을 수정합니다.", "看板の文章を編集する。", 1),
                new Line("0425C3A3EEE1C8FD5ECB23684167C98B78A625C2AA41B5CEC33B3821D80E894C", "표지판의 변경 사항을 확정합니다.", "看板の変更を確定する。", 1) }),
            new Target(0x06000109, "BetterDialogue.UI.DefaultDialogueStyles.Classic", "get_Description", new Line[] {
                new Line("E008A25454978F9401B9C20EE2B79119EF33FC263B8056A0C9FB9C4AF630F50D", "모두에게 익숙한 기본 대화창입니다. 취향에 따라 호불호가 갈리죠.\n[c/FFFF00:기본 선택 항목입니다.]", "おなじみの標準会話ウィンドウ。好みは人それぞれ。\n[c/FFFF00:初期設定はこれです。]", 1) }),
            new Target(0x0600010D, "BetterDialogue.UI.DefaultDialogueStyles.ClassicRefurbished", "get_Description", new Line[] {
                new Line("35AD460F62E2AD08A5A9840DF0913FA391B9457CE8857F7C69C4BF6E3D259BEB", "기본 대화창을 살짝 다듬었습니다.\n익숙한 분위기를 그대로 살리면서 멋을 조금 더했습니다.", "標準の会話ウィンドウを少しだけアレンジ。\nいつもの雰囲気はそのままに、ちょっとだけおしゃれに。", 1) }),
        });
        yield return new Profile("MagicStorage", "0.7.0.11", new Guid("06175f1a-32f6-4ff9-922a-8805e8cd9c60"), new string[] { "MagicStorage_KR" }, new Target[]
        {
            new Target(0x0600071E, "MagicStorage.Items.ShadowDiamondCondition", "GetConditionDescription", new Line[] {
                new Line("1B09AD450C7FE33C191AF73F845EF2FDD78E1D3B898F95DC0C2DDF02D5A910A0", "각 보스를 처음 처치할 때 획득", "各ボスを初めて倒したときにドロップ", 1) }),
            new Target(0x06001032, "MagicStorage.Common.Global.GUITooltips", "ModifyTooltips", new Line[] {
                new Line("8B4E6E1AD8FEA6B15344633E2A291058C8DE5827DE9920B67110D6E63708F65F", "<미지정>", "<未設定>", 1),
                new Line("5B9F51465222A86CBBD9562F4260D6CC8C80D29E56AE587B6ABBAAA3CF08B5C8", "단축키 ", "キー ", 1),
                new Line("7E3ADD9A16DD91EABE646E8F8062F801AABB7EB2A0E1AC49352DDAAAD7D0863C", " 입력 시 이 아이템의 인코딩된 정보를 대화창에 표시합니다.", " を押すと、このアイテムの符号化されたデータをチャットに表示します。", 1),
                new Line("195348A5574C4AED85F9C11C1762FA7D55F90BA8A1073DE9EE71490E16448178", "이 아이템에 GlobalItem 데이터가 있습니다.\n출처\n  ", "このアイテムには GlobalItem データが含まれています。\n提供元\n  ", 1) }),
        });
        yield return new Profile("OreExcavator", "0.8.9", new Guid("73612310-4899-4197-8f28-613c3ee9a082"), new string[] { "OreExcavator_KR" }, new Target[]
        {
            new Target(0x06000028, "OreExcavator.ExcavatorItem", "ModifyTooltips", new Line[] {
                new Line("AED36B23066D40EFAA52E3C16E29A0E6C40D779C03E07BE22CC69D9F121A8D15", "우클릭", "右クリック", 1),
                new Line("352649FDCB1F6C543E1D6E135853E986948FEE1B2A9A2BCFA76CCCB49EF05C03", "좌클릭", "左クリック", 1) }),
            new Target(0x06000036, "OreExcavator.Commands.VersionCommand", "get_Description", new Line[] {
                new Line("972FE63FD37CDEFB7104385D3F46F0FD427F650DCC28745FA82845FD5AA8934C", "지정한 모드(예: OreExcavator) 또는 tModLoader의 설치 버전을 표시합니다.", "指定した Mod（例：OreExcavator）または tModLoader のインストール済みバージョンを表示します。", 1) }),
        });
        yield return new Profile("DisableCorruptionSpread", "1.3.1", new Guid("9b350a46-76dd-4522-882d-e93303cd558a"), new string[] {  }, new Target[]
        {
            new Target(0x06000019, "DisableCorruptionSpread.ToggleCorruptionSpread", "get_Description", new Line[] {
                new Line("DD0D695CA1C3A4D4D0D555EAF11001C5EACFCD81BA6510BFD80AC34F577D3089", "오염 확산을 켜거나 끕니다.", "不浄の地の拡大を切り替えます。", 1) }),
        });
        yield return new Profile("StructureHelper", "3.1.1", new Guid("d97eefde-76f9-44f1-87c1-b2d35cffc9d7"), new string[] {  }, new Target[]
        {
            new Target(0x06000151, "StructureHelper.Content.GUI.NameConfirmPopup", "Draw", new Line[] {
                new Line("618664FFADE6E2B641815F2CDC42943C75976C88E63425467FA897D26127B9C6", "구조물 이름을 입력하세요", "建造物の名前を入力", 1) }),
            new Target(0x060001B1, "StructureHelper.ChestHelper.ChestRule", "get_Tooltip", new Line[] {
                new Line("C5286489C67081C7100DF907E9932D5A736EF5F03764DBD3F1ED7B92C6FD7129", "오류인 것 같습니다! 제보해 주세요.", "不具合のようです！　報告をお願いします。", 1) }),
            new Target(0x060001C1, "StructureHelper.ChestHelper.ChestRuleChance", "get_Tooltip", new Line[] {
                new Line("4F82F2AA1BB5710A634CBD3921320B3FED3E07B92E13A9E3702E90DFE1161651", "목록의 각 아이템을 지정한 확률로 생성합니다.\n표시된 순서대로 생성 여부를 결정합니다.", "リストの各アイテムを指定の確率で生成します。\n表示順に抽選します。", 1) }),
            new Target(0x060001C8, "StructureHelper.ChestHelper.ChestRuleGuaranteed", "get_Tooltip", new Line[] {
                new Line("0F0BC96A13F6B29BA8B86BFB3BD8AB59B71B1717CE66F3C670A7EC871176667C", "목록의 모든 아이템을 반드시 생성합니다.\n표시된 순서대로 생성합니다.", "リストの全アイテムを必ず生成します。\n表示順に生成します。", 1) }),
            new Target(0x060001D0, "StructureHelper.ChestHelper.ChestRulePool", "get_Tooltip", new Line[] {
                new Line("CB95B8F3000CDE8DE16F2C719C9F1AC46B9BBC389918F2ED0847349399DE82EA", "목록에서 지정한 개수만큼 무작위로 골라 생성합니다.\n가중치를 적용할 수 있습니다.", "リストから指定の個数をランダムに選んで生成します。\n重みを設定できます。", 1) }),
            new Target(0x060001D8, "StructureHelper.ChestHelper.ChestRulePoolChance", "get_Tooltip", new Line[] {
                new Line("53C86203EB18626FD351CA0943AACACD5C576F07B4B9B6016FAAAE174510CA87", "지정한 확률로 목록에서 정해진 개수만큼\n아이템을 무작위로 골라 생성합니다.\n가중치를 적용할 수 있습니다.", "指定の確率で、リストから決まった個数を\nランダムに選んで生成します。\n重みを設定できます。", 1) }),
        });
        yield return new Profile("CalValEX", "11.4.2", new Guid("30d9ce4d-8cbb-46ab-b48a-2f09e5618dce"), new string[] { "CalamitysVanities_KR" }, new Target[]
        {
            new Target(0x060001F8, "CalValEX.NPCs.JellyPriest.JellyPriestBound", "GetChat", new Line[] {
                new Line("F95E13896FCCD57A64E541EC95136011103E6B45DD0D1E2EFBD7126646A10E8F", "반갑네, 육지의 생물이여! 나는 이 오랜 바다를 떠나, 한때 바다가 수많은 이의 아름다운 왕국이던 시절의 신을 찾아 여행하려 한다네. 혹시 그분을 어디서 찾을 수 있을지 짐작 가는 곳이 있나?", "やあ、陸の生き物よ！　私はこの古き海を離れ、かつてここが多くの民の美しき王国だった頃の神を探しに行くのだ。どこを探せばよいか、何か心当たりはないかね？", 1) }),
        });
        yield return new Profile("CalamityMod", "2.2.4", new Guid("7614607c-68d0-4303-b15c-f81f41595072"), new string[] { "CalamiTyKRT" }, new Target[]
        {
            new Target(0x060035F0, "CalamityMod.NPCs.TownNPCs.ShadySalesmanShopTooltips", "ModifyTooltips", new Line[] {
                new Line("0BF87775527A1EEEF08411095CEA8B7472087AF016B1BA9375F67A0542618C00", "오류: 기본 게임 아이템은 판매 문구를 지원하지 않습니다.", "エラー：基本ゲームのアイテムには売り文句を設定できません。", 1) }),
        });
        var redemption = new Profile("Redemption", "0.8.0.5000", new Guid("c727981f-9063-46ea-aa06-df1b96469440"), new string[] { "RedemptionKR" }, new Target[]
        {
            new Target(0x06000102, "Redemption.RedeSystem", "DrawSkeletonInvasionUI", new Line[] {
                new Line("FAD5ACDDB011CD62070378462C4AC876EE09CC7BA4EE41C790B63EBE0C411179", "무덤의 광란", "墓場の乱舞", 1) }),
            new Target(0x06000103, "Redemption.RedeSystem", "DrawFowlMorningUI", new Line[] {
                new Line("B0C1DF0161539AD30B0A36E31555068AFAB00952ADFDD2568063989D571CB17A", "닭들의 아침", "ニワトリの朝", 1) }),
            new Target(0x06000104, "Redemption.RedeSystem", "DrawKeepGauntletUI", new Line[] {
                new Line("9ED95A81E1B8E043F077A2221FE43BF891ED824A02B16863050D006494359198", "성채의 시련", "砦の試練", 1) }),
            new Target(0x0600677D, "Redemption.Items.Weapons.PostML.Magic.SongOfTheAbyss", "ModifyTooltips", new Line[] {
                new Line("C16777E99DDCF10134BE2B85F1231D0C3513675C125A2E77262664D7D024DA72", "'영혼 없는 자들이 오기 전에 만들어졌지만, 그들의 존재로 변질된 리라.\n그 소리를 들으면 사람과 물고기를 가리지 않고 집어삼키는 거대한 호수 괴수가\n나타난다는 전설 때문에 감히 이 악기를 연주하는 이는 드물었다.'", "「魂なき者たちが現れる前に作られ、その存在に侵された竪琴。\nその音色は人も魚も丸のみにする巨大な湖の怪物を呼び寄せると伝えられ、\nあえてこの楽器を奏でる者はほとんどいなかった」", 1),
                new Line("19A76E49207D760BD969A8C075C1353DA8778FFA42F5C704FD1226B3C2F9E493", "[Shift]를 누르고 있으면 배경 이야기를 볼 수 있습니다.", "[Shift] 長押しで背景物語を表示", 1) }),
            new Target(0x0600949E, "Redemption.Globals.RedeItem", "ModifyTooltips", new Line[] {
                new Line("503AE449CDAF7DE580D25D48242CD6EA2D6FAF9D21B259935D923104FC85BF80", "-후원자 아이템-", "-支援者アイテム-", 1) }),
            new Target(0x0600720F, "Redemption.Items.Weapons.PreHM.Ranged.LunarShot", "ModifyTooltips", new Line[] {
                new Line("B4298E01A65EE3AB80F2FF7AC8B6B444E3F6B0D09810250798F33A4573C9A6DD", "반사할 달빛이 없습니다…", "反射する月明かりがない…", 1) }),
            new Target(0x06007487, "Redemption.Items.Weapons.PreHM.Ammo.MoonflareArrow", "ModifyTooltips", new Line[] {
                new Line("B4298E01A65EE3AB80F2FF7AC8B6B444E3F6B0D09810250798F33A4573C9A6DD", "반사할 달빛이 없습니다…", "反射する月明かりがない…", 1) }),
            new Target(0x06007526, "Redemption.Items.Weapons.PreHM.Summon.MoonflareStaff", "ModifyTooltips", new Line[] {
                new Line("B4298E01A65EE3AB80F2FF7AC8B6B444E3F6B0D09810250798F33A4573C9A6DD", "반사할 달빛이 없습니다…", "反射する月明かりがない…", 1) }),
            new Target(0x060074A4, "Redemption.Items.Weapons.PreHM.Summon.BaseCruxCard", "ModifyTooltips", new Line[] {
                new Line("1D68D6F51AA4F9C6CBEFABAD629DD1C65C08A6257D6DD42C859D94E70EEB5338", " 기본 체력", " 基礎体力", 1),
                new Line("62459EDD9A5BFFEB5F245CC2F20F362175DBEE1916911A5269E65DEE96DBB664", " 방어력", " 防御力", 1) }),
            new Target(0x0600798D, "Redemption.Items.Quest.BookOfBonuses", "ModifyTooltips", new Line[] {
                new Line("0031B2A6B8EB0D24B40D31194580AC21F0E64C96138A390A0FFC2A3CA8B96468", "[c/808080:(미발견)]", "[c/808080:（未発見）]", 1) }),
            new Target(0x06008F7B, "Redemption.Items.Accessories.PostML.LastLight", "ModifyTooltips", new Line[] {
                new Line("6C6370976BCA596EF05083C30018BD267D00CED273F4B4275BA255901B8D24D0", "영혼 충전량: ", "霊力の蓄積量：", 1) }),
            new Target(0x06008FD2, "Redemption.Items.Accessories.PostML.ObliterationDrive", "ModifyTooltips", new Line[] {
                new Line("9717F908B3CD10B7D2F0FF7C25239412AE8C4ED0F531E3559CE50DB6CC98B789", "피격 범위 ", "当たり判定 ", 1) }),
            new Target(0x06009367, "Redemption.Globals.DecapitationCondition", "GetConditionDescription", new Line[] {
                new Line("3A317D55985786A59A6AA4450702D377E6C2AD448514BE94DFEBD270794784EA", "참수 시 획득", "首をはねるとドロップ", 1) }),
            new Target(0x0600936C, "Redemption.Globals.AndroidHeadCondition", "GetConditionDescription", new Line[] {
                new Line("3A317D55985786A59A6AA4450702D377E6C2AD448514BE94DFEBD270794784EA", "참수 시 획득", "首をはねるとドロップ", 1) }),
            new Target(0x0600936F, "Redemption.Globals.CloakedDuelistHoodCondition", "GetConditionDescription", new Line[] {
                new Line("3A317D55985786A59A6AA4450702D377E6C2AD448514BE94DFEBD270794784EA", "참수 시 획득", "首をはねるとドロップ", 1) }),
            new Target(0x06009373, "Redemption.Globals.LostSoulCondition", "GetConditionDescription", new Line[] {
                new Line("254EFE1E9D95C6F769F5ECDF1865A193980468A8091D3BFF3B95383F8CBD9E0B", "NPC로 등장", "NPC として出現", 1) }),
            new Target(0x06009377, "Redemption.Globals.OnFireCondition", "GetConditionDescription", new Line[] {
                new Line("E4FA3D24561178A4A2265A498BC44F69E368B13B39C172A754C3ADA671CF23B9", "불타는 상태일 때 획득", "炎上中にドロップ", 1) }),
            new Target(0x0600937B, "Redemption.Globals.TeddyCondition", "GetConditionDescription", new Line[] {
                new Line("785E42C050EF2846CB751E5683E92B7B1556700747BC601845F3C886598B426E", "대동굴에서 자연 생성된 경우 획득", "洞窟層で自然出現した場合にドロップ", 1) }),
            new Target(0x0600937F, "Redemption.Globals.RoosterPaintingCondition", "GetConditionDescription", new Line[] {
                new Line("D2DCBD0755FCA9D6DE0E9C449A4BBCAA55E2BD94E5455D58C47AB927A2ECA717", "보스가 강화된 상태일 때 획득", "ボスの強化中にドロップ", 1) }),
            new Target(0x06009383, "Redemption.Globals.YoyosTidalWake", "GetConditionDescription", new Line[] {
                new Line("5D6BCC23AE501109B49CDDB5B37A16FE3E6D868D3BDE6721E65F0C1816831C52", "기계 보스를 하나 이상 처치한 뒤 해변의 적에게서 획득", "メカボスをいずれか1体倒した後、海辺の敵がドロップ", 1) }),
            new Target(0x06009387, "Redemption.Globals.CavernKeyCondition", "GetConditionDescription", new Line[] {
                new Line("56D9C1DA8888AAF28557B048FDBB9DDDC5584B3BBE50DC4F4ACFE16098235601", "대동굴의 적에게서 획득", "洞窟層の敵がドロップ", 1) }),
            new Target(0x0600938B, "Redemption.Globals.SoulCandleCondition", "GetConditionDescription", new Line[] {
                new Line("8EFFE529C6BC4C37EAA6BF32C6F840D480D7E6B1E66F8519308FC467C449694A", "영혼이 속박된 상태에서 적을 처치하면 획득", "魂を縛られた状態で敵を倒すとドロップ", 1) }),
            new Target(0x0600938F, "Redemption.Globals.OutSoullessCondition", "GetConditionDescription", new Line[] {
                new Line("9BE82BBC1DF51F0D81FE23EE94AFFD42482EDDBD0F2A40228FF04B122EA6295E", "영혼 없는 동굴 밖에서 획득", "魂なき洞窟の外でドロップ", 1) }),
            new Target(0x06009393, "Redemption.Globals.InSoullessCondition", "GetConditionDescription", new Line[] {
                new Line("4585CB5E3B67E64544350EC8E33D0C371124E68C8C0C7BFE43E3CD82ACAEE6B4", "영혼 없는 동굴 안에서 획득", "魂なき洞窟の中でドロップ", 1) }),
            new Target(0x06009397, "Redemption.Globals.KeyringCondition", "GetConditionDescription", new Line[] {
                new Line("DF9BD64629226958AE4A7CA3B99A19DA64630F7CA928B270FB8EAF5AADAED66F", "이 아이템을 보유하지 않았을 때 획득", "このアイテムを持っていないときにドロップ", 1) }),
            new Target(0x0600939B, "Redemption.Globals.PrisonKeyCondition", "GetConditionDescription", new Line[] {
                new Line("2CCD34456AA6AF44C843139319B156A9B271AC403B943D457EA1EA499FACBD2D", "영혼 없는 감옥을 떠난 후 획득", "魂なき牢獄を出た後にドロップ", 1) }),
            new Target(0x0600939F, "Redemption.Globals.EggCrackerCondition", "GetConditionDescription", new Line[] {
                new Line("5D94A449D6CB48BF5D979077038EC902FCE5BDEE4F3692E54956DBE43DF575E7", "닭 황제가 살아 있는 동안 획득", "ニワトリ皇帝の生存中にドロップ", 1) }),
            new Target(0x060093A3, "Redemption.Globals.GoldenGatewayCondition", "GetConditionDescription", new Line[] {
                new Line("7B419A844E22436927E0B692C2867E72B11B8F8E9269DF96A6CE748ACC3D390D", "황금 관문을 활성화하기 전에 획득", "黄金の門を起動する前にドロップ", 1) }),
            new Target(0x060093AF, "Redemption.Globals.SludgeSpoonCondition", "GetConditionDescription", new Line[] {
                new Line("DCD8450ED5AF371FF88743A9A10FCDEFF08CDE9AF704754BA036741DEB015863", "다른 점액 덩어리를 흡수한 수에 따라 드롭 확률 증가", "ほかのスライムを吸収した数に応じてドロップ率が上昇", 1) }),
        });
        // The inspected builds from 5010 onward share these sites. Keep the 5000 line digests
        // and method identities, with an explicit token map, never an offset.
        if (ModLoader.TryGetMod("Redemption", out var installed) &&
            (installed.Version.ToString() is "0.8.0.5010" or "0.8.0.5020" or "0.8.0.5030" or "0.8.0.5040" or "0.8.0.5060"))
        {
            redemption = redemption with
            {
                Version = "0.8.0.5010",
                Build = new Guid("f53b2ac1-a549-4152-b67b-f8be0fe8c09c"),
                Methods = redemption.Methods.Select(site => site with
                {
                    Token = site.Token switch
                    {
                        0x06000102 => 0x06000103,
                        0x06000103 => 0x06000104,
                        0x06000104 => 0x06000105,
                        0x0600677D => 0x06006784,
                        0x0600949E => 0x060094B3,
                        0x0600720F => 0x06007216,
                        0x06007487 => 0x0600748E,
                        0x06007526 => 0x0600752F,
                        0x060074A4 => 0x060074AD,
                        0x0600798D => 0x06007996,
                        0x06008F7B => 0x06008F8C,
                        0x06008FD2 => 0x06008FE3,
                        0x06009367 => 0x06009378,
                        0x0600936C => 0x0600937D,
                        0x0600936F => 0x06009380,
                        0x06009373 => 0x06009384,
                        0x06009377 => 0x06009388,
                        0x0600937B => 0x0600938C,
                        0x0600937F => 0x06009390,
                        0x06009383 => 0x06009394,
                        0x06009387 => 0x06009398,
                        0x0600938B => 0x0600939C,
                        0x0600938F => 0x060093A0,
                        0x06009393 => 0x060093A4,
                        0x06009397 => 0x060093A8,
                        0x0600939B => 0x060093AC,
                        0x0600939F => 0x060093B0,
                        0x060093A3 => 0x060093B4,
                        0x060093AF => 0x060093C4,
                        _ => 0
                    }
                }).Where(site => site.Token != 0).ToArray()
            };
        }
        if(redemption.Version=="0.8.0.5010")
            redemption=redemption with { Methods=redemption.Methods.Append(
                new Target(0x060032BF, "Redemption.NPCs.Space.AndroidSitting", "GetChat", new Line[] {
                        new Line("87721689EE42F4415E4AFE0D0F0A84D4CD837DD0C66635BD0734127EE0E0B5B7", " → ", " → ", 1),
                        new Line("2D567EB0D07DEC5FA050638200EEE212F19484920AB81A95AF4E5EC620383E63", "성기사 이동 위치: ", "聖騎士の移動先：", 1),
                        new Line("D076FC1EA82E52ED890FDBD16A127BBDE1F448A0BCF5F4666F5285A2EBEA6076", "병사 이동 위치: ", "兵士の移動先：", 1),
                        new Line("D93C6814878494108A2C7C4155BB1BAE2001A7484F5EF02D8C1426BB9304CCA9", "학살자 이동 위치: ", "スレイヤーの移動先：", 1),
                        new Line("5D5F2DFC817C66119643BC863F91B88D257A401DD8C5F7129E0A122B54EA74C1", "함선 이동 위치: ", "艦の移動先：", 1),
                        new Line("1A950ADFCB74282741AE6696F119BAB8CC1862429861C9DEF89FAF498AF87874", "(둘 다 아주 집중한 듯하다)", "（二人ともかなり集中しているようだ）", 1),
                        new Line("15381C1AF926CD61A1214491F68A340933F2ED038DD324A0EBE7BC38580027B8", "(스트레스를 받는 듯하다)", "（ストレスを感じているようだ）", 1),
                        new Line("137F7D30ED329FCDD61E6AA2FA8E9AB909590FDA599D105BD53B1ABDDB4DA191", "(자신만만해 보인다)", "（自信に満ちているようだ）", 1),
                        new Line("C5EC01FC77B3DE1DEFB9C5121D6B09D87C295E2DA4BC4B7D236CC53190555B3C", "(이기고 있는 듯하다)", "（優勢のようだ）", 1),
                        new Line("23AD8FE9EA0E2B1C535F7F9A120E65D21308FE900C93621C24F8972A8FC280B7", "(지고 있는 듯하다)", "（劣勢のようだ）", 1),
                        new Line("DEE10D0A40577FABBEE2170E58D986E7428E116A69AD9910A12475220E0FA674", "체크메이트. 다음 판으로 넘어갑니다.", "チェックメイト。次の対局に移行します。", 1),
                        new Line("171D101B6C4180ACBF3341B974C8A222C49720A0A2552FF34CF14FD288BBB428", "가짜 킹 슬레이어 감지. 킹 슬레이어에게 경고 전송 중... 메시지 전송 실패.", "偽のキングスレイヤーを検知。キングスレイヤーに警告中… メッセージの送信に失敗しました。", 1),
                        new Line("F1E1DE6790F52A9C008A167DD8B8A28722EF9F8C53E6E5DF6EBF1AE044F3505E", "로봇, 우리의 4D 체스판을 돌려주십시오.", "ロボット、我々の4Dチェス盤を返してください。", 1),
                        new Line("BEE55E649563739759C0618E1FFCC2039916185B6597553D73B3A4B532074F0E", "닭, 우리의 4D 체스판을 돌려주십시오.", "ニワトリ、我々の4Dチェス盤を返してください。", 1),
                        new Line("493C487B90DD8CE71970965C8B854D983EA196914E4AAD8BFC5B89EF759F113F", "인간, 우리의 4D 체스판을 돌려주십시오.", "人間、我々の4Dチェス盤を返してください。", 1),
                        new Line("4D8F666BDAB8762592094123D67DE5B98C719BF67B383FC91A573DC1864F233F", "(둘 다 짜증이 난 듯하다)", "（二人ともいらだっているようだ）", 1)
                })).ToArray() };
        if (redemption.Version == "0.8.0.5010")
            redemption = redemption with { Methods = redemption.Methods.Concat(new Target[]
            {
                new Target(0x060035F8, "Redemption.NPCs.PreHM.Blobble", "ModifyTypeName", new Line[] { new Line("2AB0E6BDB626D2AE71AA2A0E0EB8D6B3DC39123270B785DF8915305ED968EF98", "서블", "サーブル", 1) }),
                new Target(0x06003D21, "Redemption.NPCs.Kingdom.BloodskullGhost", "ModifyTypeName", new Line[] { new Line("FB2FCE4F9E9C756244D4EE98DB6F01D2F862D235D8D2E5DC8C07B93548622BC1", "의 핏빛 환영", "の血の幻影", 1) }),
                new Target(0x0600455A, "Redemption.NPCs.Friendly.SpiritSummons.AncientGladestoneGolem_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060045A0, "Redemption.NPCs.Friendly.SpiritSummons.Balvath_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060045B1, "Redemption.NPCs.Friendly.SpiritSummons.BloodAmalgam_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060045C2, "Redemption.NPCs.Friendly.SpiritSummons.BloodGoober_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060045D1, "Redemption.NPCs.Friendly.SpiritSummons.BloodSkeleton_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004635, "Redemption.NPCs.Friendly.SpiritSummons.CorpseWalkerPriest_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004653, "Redemption.NPCs.Friendly.SpiritSummons.Demon_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x0600467F, "Redemption.NPCs.Friendly.SpiritSummons.EpidotrianSkeleton_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004695, "Redemption.NPCs.Friendly.SpiritSummons.ForestNymph_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060046BB, "Redemption.NPCs.Friendly.SpiritSummons.KeepGuardian_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060046DD, "Redemption.NPCs.Friendly.SpiritSummons.KeepPicket_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060046F8, "Redemption.NPCs.Friendly.SpiritSummons.MoonflareSkeleton_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004712, "Redemption.NPCs.Friendly.SpiritSummons.MossyGoliath_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x0600472F, "Redemption.NPCs.Friendly.SpiritSummons.RedDevil_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004740, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonAssassin_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004756, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonDuelist_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x0600476F, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonFlagbearer_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004784, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonNoble_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060047A4, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonWanderer_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x060047C2, "Redemption.NPCs.Friendly.SpiritSummons.SkeletonWarden_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004803, "Redemption.NPCs.Friendly.SpiritSummons.SunkenCaptain_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06004811, "Redemption.NPCs.Friendly.SpiritSummons.SunkenDeckhand_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x0600481E, "Redemption.NPCs.Friendly.SpiritSummons.SunkenParrot_SS", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
                new Target(0x06008CA4, "Redemption.Items.Armor.PostML.FlockKeeper.SpiritSheep", "ModifyTypeName", new Line[] { new Line("B8071BD76CF62A7999FCE95A8AB9E69B7B167721B8348F1F61EA7DBB2343C0D9", "의 ", "の", 1) }),
            }).ToArray() };
        // 5020 has 53 changed metadata tokens. The 56 method bodies, literal
        // hashes, call counts and owner sites were compared with the 5010 build.
        // Require the exact module ID here, then all existing per-site checks.
        if (redemption.Version == "0.8.0.5010" && installed?.Version.ToString()=="0.8.0.5020")
        {
            redemption = redemption with
            {
                Version = "0.8.0.5020",
                Build = new Guid("316e2469-cbf2-4b69-8e3e-79e25e026d4e"),
                Methods = redemption.Methods.Select(site => site with
                {
                    Token = site.Token switch
                    {
                        0x06000103 => 0x06000103,
                        0x06000104 => 0x06000104,
                        0x06000105 => 0x06000105,
                        0x06006784 => 0x06006787,
                        0x060094B3 => 0x060094B5,
                        0x06007216 => 0x06007219,
                        0x0600748E => 0x06007491,
                        0x0600752F => 0x06007531,
                        0x060074AD => 0x060074B0,
                        0x06007996 => 0x06007998,
                        0x06008F8C => 0x06008F8E,
                        0x06008FE3 => 0x06008FE5,
                        0x06009378 => 0x0600937A,
                        0x0600937D => 0x0600937F,
                        0x06009380 => 0x06009382,
                        0x06009384 => 0x06009386,
                        0x06009388 => 0x0600938A,
                        0x0600938C => 0x0600938E,
                        0x06009390 => 0x06009392,
                        0x06009394 => 0x06009396,
                        0x06009398 => 0x0600939A,
                        0x0600939C => 0x0600939E,
                        0x060093A0 => 0x060093A2,
                        0x060093A4 => 0x060093A6,
                        0x060093A8 => 0x060093AA,
                        0x060093AC => 0x060093AE,
                        0x060093B0 => 0x060093B2,
                        0x060093B4 => 0x060093B6,
                        0x060093C4 => 0x060093C6,
                        0x060032BF => 0x060032C2,
                        0x060035F8 => 0x060035FB,
                        0x06003D21 => 0x06003D24,
                        0x0600455A => 0x0600455D,
                        0x060045A0 => 0x060045A3,
                        0x060045B1 => 0x060045B4,
                        0x060045C2 => 0x060045C5,
                        0x060045D1 => 0x060045D4,
                        0x06004635 => 0x06004638,
                        0x06004653 => 0x06004656,
                        0x0600467F => 0x06004682,
                        0x06004695 => 0x06004698,
                        0x060046BB => 0x060046BE,
                        0x060046DD => 0x060046E0,
                        0x060046F8 => 0x060046FB,
                        0x06004712 => 0x06004715,
                        0x0600472F => 0x06004732,
                        0x06004740 => 0x06004743,
                        0x06004756 => 0x06004759,
                        0x0600476F => 0x06004772,
                        0x06004784 => 0x06004787,
                        0x060047A4 => 0x060047A7,
                        0x060047C2 => 0x060047C5,
                        0x06004803 => 0x06004806,
                        0x06004811 => 0x06004814,
                        0x0600481E => 0x06004821,
                        0x06008CA4 => 0x06008CA6,
                        _ => 0
                    }
                }).Where(site => site.Token != 0).ToArray()
            };
        }
        // 5030의 표시 메서드 56개와 FormatText 본문을 5020과 대조했다.
        // 5010 기준 토큰에서 직접 찾고, 다른 모듈 ID에는 위 검증을 통과시키지 않는다.
        else if (redemption.Version == "0.8.0.5010" && installed?.Version.ToString()=="0.8.0.5030")
        {
            redemption = redemption with
            {
                Version = "0.8.0.5030",
                Build = new Guid("19f4dff0-d6f3-43df-ac8a-2345ef6f1c52"),
                Methods = redemption.Methods.Select(site => site with
                {
                    Token = site.Token switch
                    {
                        0x06000103 => 0x06000103,
                        0x06000104 => 0x06000104,
                        0x06000105 => 0x06000105,
                        0x06006784 => 0x060067AE,
                        0x060094B3 => 0x060094DD,
                        0x06007216 => 0x06007240,
                        0x0600748E => 0x060074B8,
                        0x0600752F => 0x06007558,
                        0x060074AD => 0x060074D7,
                        0x06007996 => 0x060079BF,
                        0x06008F8C => 0x06008FB6,
                        0x06008FE3 => 0x0600900D,
                        0x06009378 => 0x060093A2,
                        0x0600937D => 0x060093A7,
                        0x06009380 => 0x060093AA,
                        0x06009384 => 0x060093AE,
                        0x06009388 => 0x060093B2,
                        0x0600938C => 0x060093B6,
                        0x06009390 => 0x060093BA,
                        0x06009394 => 0x060093BE,
                        0x06009398 => 0x060093C2,
                        0x0600939C => 0x060093C6,
                        0x060093A0 => 0x060093CA,
                        0x060093A4 => 0x060093CE,
                        0x060093A8 => 0x060093D2,
                        0x060093AC => 0x060093D6,
                        0x060093B0 => 0x060093DA,
                        0x060093B4 => 0x060093DE,
                        0x060093C4 => 0x060093EE,
                        0x060032BF => 0x060032E8,
                        0x060035F8 => 0x06003621,
                        0x06003D21 => 0x06003D4A,
                        0x0600455A => 0x06004584,
                        0x060045A0 => 0x060045CA,
                        0x060045B1 => 0x060045DB,
                        0x060045C2 => 0x060045EC,
                        0x060045D1 => 0x060045FB,
                        0x06004635 => 0x0600465F,
                        0x06004653 => 0x0600467D,
                        0x0600467F => 0x060046A9,
                        0x06004695 => 0x060046BF,
                        0x060046BB => 0x060046E5,
                        0x060046DD => 0x06004707,
                        0x060046F8 => 0x06004722,
                        0x06004712 => 0x0600473C,
                        0x0600472F => 0x06004759,
                        0x06004740 => 0x0600476A,
                        0x06004756 => 0x06004780,
                        0x0600476F => 0x06004799,
                        0x06004784 => 0x060047AE,
                        0x060047A4 => 0x060047CE,
                        0x060047C2 => 0x060047EC,
                        0x06004803 => 0x0600482D,
                        0x06004811 => 0x0600483B,
                        0x0600481E => 0x06004848,
                        0x06008CA4 => 0x06008CCE,
                        _ => 0
                    }
                }).Where(site => site.Token != 0).ToArray()
            };
        }
        else if (redemption.Version == "0.8.0.5010" && installed?.Version.ToString() is "0.8.0.5040" or "0.8.0.5060")
            redemption = NewRedemptionProfile(redemption, installed.Version.ToString());
        yield return redemption;
        yield return new Profile("DragonLens", "2.2", new Guid("6ab97438-5b21-4c10-aad9-cce84c150581"), new string[] { "DragonLensKR" }, new Target[]
        {
            new Target(0x06000570, "DragonLens.Content.GUI.FieldEditors.MiniItemSlot", "Draw", new Line[] {
                new Line("00AA38801B0DE6319B6DA33A28B00994A6B4C271202EA1072BF4484EC027C758", "소지 중", "所持中", 1),
                new Line("C4DC8A3877A429EB48C2BD0A74A52CE0C0A23674CA153D7E00CDCB487AA889A5", "장착 중", "装備中", 1) }),
            new Target(0x060005CF, "DragonLens.Content.Commands.DedservAdmin", "get_Description", new Line[] {
                new Line("5EA37E3ECBCEFC0A84ABDFA4B1076DE73FD090DAC155948C9330CA4CBDBC8A64", "지정한 사용자의 관리자 권한을 켜거나 끕니다.", "指定したユーザーの管理者権限を切り替えます。", 1) }),
        });
        yield return new Profile("CalamityOverhaul", "0.9209", new Guid("41bb9c89-9752-4b4b-b679-d6d9db84a7c0"), new string[] { "CalamityOverhaulKR" }, new Target[]
        {
            new Target(0x06001B1A, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetCipherPanel", "DrawContent", new Line[] {
                new Line("828C1100180459B4D36CCD5352B9C13D021149DE3008A222D8F0C2F0375C6B87", "암호 행렬", "暗号マトリクス", 1) }),
            new Target(0x06001B61, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetDebriefPanel", "DrawContent", new Line[] {
                new Line("16545284A79F9700762C62863998CDE350467E03FBF3208A206742E241CE23C4", "// 구망 연결", "// 旧ネット接続", 1),
                new Line("5873ED5079B39C98A968C7333606B0A85734579A1CAA63E1189A94DEB061969F", "접속 보고서", "接続レポート", 3) }),
            new Target(0x06001B9C, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetHud", "DrawTimedLine", new Line[] {
                new Line("A0D5892623B563F97C48540FD7C853FE67E64C174C01BE25F0988BEA78993C3E", "연결 해제 중 ", "切断中 ", 1) }),
            new Target(0x06001B9D, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetHud", "DrawDepthLine", new Line[] {
                new Line("670C3712BB7F3FFE3A2D652282F369747A141A749F973979E7BE6EDCCF7E362C", "<< 깊이 ", "<< 深度 ", 2),
                new Line("D025C770420633E997EB7B7F2E7B8BF77F67EC13211A868E5214C9731552CA9B", " // 연결 안전", " // 接続安全", 1) }),
            new Target(0x06001BA4, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetHud", "DrawHeader", new Line[] {
                new Line("D331EBE20EE3073F359D76DD1F0268D365AA5E6D4C93B1946A749C2FB4F394C8", "잡음", "ノイズ", 1),
                new Line("19A6EDC453A398D95E0D4AFAD01250DF0FC8473221E49B60686126EB7F59F0C8", "등급 ", "ランク ", 1),
                new Line("054545BEA4B4E94853B1DAA4074A932E65A55D8FBA7A48EFF7CEB62A88C1944D", "포위망", "包囲網", 1) }),
            new Target(0x06001BA5, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetHud", "DrawLedgerLine", new Line[] {
                new Line("6A91289C68773157C375C66ADA3D8F7502635E67CD1EC7A01166D4C73B1ED915", "기록 ", "記録 ", 1) }),
            new Target(0x06001BAF, "CalamityOverhaul.Content.Scenarios.OldNet.UI.OldNetLoadingScreen", "DrawMenu", new Line[] {
                new Line("4B17501736DEC378863BECE53C9B1A6D25CED5BC5C3F6FE27D507F120ACA4E9F", "// 구망 연결 해제", "// 旧ネット切断", 1),
                new Line("679ADDB36011B555AC51B6E6FD0DB33EAFAB3FF2F50A2217FE7095916D6B87D9", "// 구망 연결  블랙월 너머", "// 旧ネット接続　ブラックウォールの先へ", 1),
                new Line("7D861C5482C079359A8D650B0D1A558E4D88BC4D20F2CCAA1CED08A2D7C7E4B5", "연결 끊김", "接続断", 1),
                new Line("DD13299365D5A31C2B05A4783B93C1A70D34606CCC59096B838AACDF7DACA12E", "신경 접속", "神経接続", 1),
                new Line("BB2066BE60A2912C5E0A86519DD479416C8A895A7AA255C4DB58BBDB1EC6EE16", "구망 프로토콜", "旧ネット規約", 1),
                new Line("F580E5CDEB4224301B94A4DB0054FD42AD13C7396E958CE837A5F2CDDBD6A072", "현실로 복귀 중", "現実世界へ帰還中", 1),
                new Line("4D6908B0950F10B3D0661112C25166A5163F2A98B05BD17C9AEABB7332177BA2", "블랙월 통과 중", "ブラックウォール通過中", 1),
                new Line("471644426B8D69F6BAFE867725F17E88B1C2AF6B2648BEF12F6CF3B93CB9F76E", "신호 고정점", "信号固定点", 1) }),
            new Target(0x06014A89, "CalamityOverhaul.Content.Cyberwares.UIs.CyberInventoryPanel", "DrawHeader", new Line[] {
                new Line("45C5180EEF4D9267C7323841C2C68043719632F95C661DDC8882EA6E2576205D", "사이버웨어", "サイバーウェア", 2),
                new Line("D5FB6FFBA23C7DA446FE3AAF7126670D9E97173CA20AC387F5D3F04AAB24FD7E", " 사용 가능", " 使用可能", 1) }),
            new Target(0x06014A8A, "CalamityOverhaul.Content.Cyberwares.UIs.CyberInventoryPanel", "DrawCapacityBar", new Line[] {
                new Line("30E5508898A0B7AC99BD088E4E5D5D6BCCD1A2B1548F9110EEBF436D809F2FB8", "용량 ", "容量 ", 1) }),
            new Target(0x06014A8B, "CalamityOverhaul.Content.Cyberwares.UIs.CyberInventoryPanel", "DrawEquippedSection", new Line[] {
                new Line("596C43DD3390A51D921C7AC223091821409AA098904EAC31B76240089B21A62E", "[ 장착 중 ]", "[ 装着中 ]", 1),
                new Line("F726B61DD6139C502406839791981548D821D7C0A00560EE7A9C32FEE703A2E9", "빅터에게서 교체", "ヴィクターの店で交換", 1),
                new Line("A9726F44E37CFBA679F2F101A1001512B56DCC41E2BE52200BDFCE5015ABC9BE", "> 리퍼닥 방문 <", "> リパードクを訪ねる <", 1) }),
            new Target(0x06014A8C, "CalamityOverhaul.Content.Cyberwares.UIs.CyberInventoryPanel", "DrawItemList", new Line[] {
                new Line("8DEC87A620B3BA1E3520154608E06820059E6C93C073380574DA67CB61C6D7E8", "호환 가능한", "対応する", 1),
                new Line("256A374EF81848BF4A14F55A717C0C792D5234FFF4B68D30F772111BBEAF7C5F", "사이버웨어 없음", "サイバーウェアなし", 1),
                new Line("ADFE61C2CE292441AF0D08B119730C7E58310B566BD2331828D51C8A6BD470CD", "사용 가능", "使用可能", 1),
                new Line("32498821D2BCB81A38A7514150E3947726B5F1D82CC69D6EED20DE24E62A9C72", "용량: ", "容量：", 1),
                new Line("97BC38DAFA4A8E594B6D7594639F6A37BC89CAA981C3F30D22DC306994DB8B87", "용량 초과", "容量超過", 1) }),
            new Target(0x060022E3, "CalamityOverhaul.Content.Scenarios.Kiyume.UI.KiyumeLoadingScreen", "DrawMenu", new Line[] {
                new Line("3E6E2097691311AC761AECA0B5F637EE66FF8B2A7F6547F10D474F3C2A90B9EF", "꿈에서 깨어남", "夢から覚める", 1),
                new Line("B4256117D078A39F22E8CB7E0665159EA7120BC327F164BC40A7C2ADD6618477", "귀몽", "鬼の夢", 1) }),
            new Target(0x06002758, "CalamityOverhaul.Content.Scenarios.Kiame.UI.KiameLoadingScreen", "DrawMenu", new Line[] {
                new Line("9B22288F60019391B5B25205A164726B8A9CF0B0F273FC79E4508E5116B1FB99", "비가 그침", "雨がやむ", 1),
                new Line("5F9DC7956B976E5EFDE675EC7B1F274CA97D241EB7861743AA627C544A6BB40C", "귀우", "鬼の雨", 1) }),
            new Target(0x06000BC6, "CalamityOverhaul.Content.UIs.OverhaulSettings.WorldGenSettingsCategory", "GetTooltip", new Line[] {
                new Line("8174CBA3DB05CB8687D70382FB724FA2E50E66EDF37BCB84F84FB04A92D9B470", "구조물 생성 밀도", "建造物の生成密度", 1) }),
        });
        yield return new Profile("CalamityHunt", "1.2.3", new Guid("ad57718c-6e23-45a7-8f32-04dd69a57e11"), new string[] { "Hunt_of_the_Old_God_KR", "CalamityHuntKR" }, new Target[]
        {
            new Target(0x06000014, "CalamityHunt.HUtils", "get_ShortTooltip", new Line[] {
                new Line("A7AE131AE45E200CEF4AE10909FE72957141C79C47AB033AAA295D41DB838245", "높은 곳에서 들려오는 속삭임이 귓가에 맴돕니다…", "高みからのささやきが耳元で踊る…", 1) }),
            new Target(0x06000016, "CalamityHunt.HUtils", "get_LeftShiftExpandTooltip", new Line[] {
                new Line("C9CCA70C448B2B74E2BFD0C0CB7DA0E66D2DA9AA00855D6795AD86BB89911EDA", "REPLACE THIS NOW 키를 눌러 귀를 기울이세요.", "REPLACE THIS NOW キーを押して耳を澄ませよう", 1) }),
        });
        yield return new Profile("CalamityEntropy", "4.3", new Guid("a93258f4-0820-4712-8273-563a066427a2"), new string[] { "CalamityEntropyKR" }, new Target[]
        {
            new Target(0x0600040A, "CalamityEntropy.Core.ChatTags.TweakToolTips", "ModifyTooltips", new Line[] {
                new Line("50691A64BA5A1D3A5A341D2B204A1AD500F93AD991D77C102FE5672BABEFDA30", "단축키 ", "キー ", 1),
                new Line("49AF276DC6E527AA7C6A766BA7D7A5012A94720609815B1D13003D63D23FA24C", " 유지 시 버프 정보 표시", " を長押しでバフ情報を表示", 1) }),
        });
        yield return new Profile("SilkyUIFramework", "0.3.0", new Guid("728e6d26-0ad7-4ccf-887a-948ef5b27cb4"), new string[] {  }, new Target[]
        {
            new Target(0x060004F3, "SilkyUIFramework.Configs.DeathTextOffsetPreview", "Draw", new Line[] {
                new Line("4829B8C980B570184A35C4CE079B2A5C88D72A44DBC3E670F2E540B9F7178AD8", "보기 편한 위치로 옮기세요.", "見やすい位置に移動してください。", 2) }),
        });
        yield return new Profile("VFXPlus", "1.1", new Guid("eea215c0-717b-40cd-ad83-82488ac8391e"), new string[] {  }, new Target[]
        {
            new Target(0x0600054E, "VFXPlus.Content.FeatheredFoe.FeatheredFoeBoss", "PreDraw", new Line[] {
                new Line("2C84C9EF0C9F1BEFDA68912D5B5A921C5E0005694C2FFAAC6188E68245F0DC0F", "곁다리로 만든 거니까 그냥 지나쳐 주세요.", "片手間に作ったものです。気にしないでください。", 1) }),
        });
        yield return new Profile("Split", "1.0.12", new Guid("1fd213af-a26e-4ee9-b30a-7abe25e4a0d7"), new string[] {  }, new Target[]
        {
            new Target(0x060038BA, "Split.Core.Items.SplitGlobalItem", "ModifyTooltips", new Line[] {
                new Line("D3E64E93B6F58C524A902CAE3E26F61EA2C81D83D2D6CD655551347B36F0C606", "개편을 위해 삭제된 아이템으로, 현재는 정상적으로 획득할 수 없습니다!", "改修のため削除され、現在は通常の方法では入手できません！", 1) }),
            new Target(0x06003A0E, "Split.SplitPlayer+<>c", "<SetStaticDefaults>b__163_0", new Line[] {
                new Line("CCA94C56DEB8A8625AEE7E0EB571652767D82517C40B81ADAC180DA20E01F8C7", "타이머", "タイマー", 1),
                new Line("51BB7F22F0FF2AF1F1FEB995C983FB4144AD8650F75A2FA830B3FC9E0AF0662B", "작동 중인 타이머가 없습니다.", "作動中のタイマーはありません。", 1) }),
            new Target(0x06003A94, "Split.Drawing.RenderObjectSystem+<>c", "<SetStaticDefaults>b__4_0", new Line[] {
                new Line("AF8AC49F08676B15485A4BBE4AD79508DD58545CDD428A3D5D213E07C40AE4FC", "그리기 순서", "描画レイヤー", 1) }),
        });
        yield return new Profile("CalamityFables", "0.1.25", new Guid("44a613c0-80c6-4022-8a28-dc2e4ea64f74"), new string[] { "CalamityFabelsKR" }, new Target[]
        {
            new Target(0x06001D00, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumWashingMachinePosterItem", "get_PosterTooltip", new Line[] {
                new Line("0D9BA113F487B8183123618E8B55E164360BA04335F0337D767D2CEAA2058962", "'업계에서 가장 빠르고 꼼꼼한 세탁을 보장합니다. 불만족 시 전액 환불!\n[c/EED202:경고!] 동봉된 고정 장치를 단단히 잠근 다음에 작동하십시오.'", "「業界最速、隅々まで洗い上げます。ご満足いただけなければ全額返金！\n[c/EED202:警告！] 作動前に付属の留め具をしっかり固定してください」", 1) }),
            new Target(0x06001D0A, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumAcrobaticsPackPosterItem", "get_PosterTooltip", new Line[] {
                new Line("31467E85590219750E75C8A25E7827E4D9AF78B72BADAF8D6EB1A0F293C6D778", "'동굴에서 날개를 써 보셨나요? 그야말로 악몽이죠!\n탐험가 여러분께 곡예 장비™를 추천합니다!'", "「洞窟で翼を使ったことはありますか？　まさに悪夢ですよね！\nそんな探検家の皆様にはアクロバット装備™をおすすめします！」", 1) }),
            new Target(0x06001D14, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumDiggingTurtlePosterItem", "get_PosterTooltip", new Line[] {
                new Line("CBBE7BB637B658609DD7A68758D5364A4DA0D4A1B36DBAA97DC1DF7203A65373", "'오래 기다리셨습니다! 굴착 두더지™의 후속 제품입니다. 거북이답게 폭발하기 전까지 무려 3초나 더 버팁니다!'", "「お待たせしました！　掘削モグラ™の後継機です。さすがはカメ、爆発するまでなんと3秒も長持ち！」", 1) }),
            new Target(0x06001D1E, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumGrapplerPosterItem", "get_PosterTooltip", new Line[] {
                new Line("E0CBFCE09FF012D78BA93D3CC2CAF5D1E72A73A649562B35D41D89E87FBE9907", "'꽉 붙잡으세요!'", "「しっかりつかまって！」", 1) }),
            new Target(0x06001D28, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumRoverPosterItem", "get_PosterTooltip", new Line[] {
                new Line("96B13795D90A5EF5534EDDCE085B18DF3C4BE5F824020AF9197530188CB6DCD1", "'친구는 가까이, 탐사차™는 더 가까이!'", "「友は近くに、探査車™はもっと近くに！」", 1) }),
            new Target(0x06001D32, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumGyratorPosterItem", "get_PosterTooltip", new Line[] {
                new Line("207B66C92657D9066891E6A9A74B7A139F86D88E0A743F869E024F92CC5120FA", "'옛것이 곧 새것! 시대를 초월한 명작으로 울프럼 사의 소박했던 초창기를 만나 보세요!\n다른 울프럼 사 제품을 구매하시면 무료로 드립니다.'", "「古きものこそ新しい！　時代を超えた名作で、ウルフラム社の原点に触れてみませんか？\nほかのウルフラム社製品をご購入の方に無料で進呈します」", 1) }),
            new Target(0x06001D3C, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumFidgetPosterItem", "get_PosterTooltip", new Line[] {
                new Line("BD9A7E8AACFC8168A77497E0E784FBF66F88FA689AFEECE28A01BE6ACFB9F661", "'울프럼 사 제품을 구매할 때마다 놀라운 장난감을 드립니다. 총 151종을 모두 모아 보세요!'", "「ウルフラム社製品をお買い上げのたびに、素敵なおもちゃをプレゼント。全151種類を集めよう！」", 1) }),
            new Target(0x06001D46, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumPowerArmorPosterItem", "get_PosterTooltip", new Line[] {
                new Line("FEB01AAD62B5A015D07C9289619669AA8621CE572129E53278D9D1AE2F38B876", "'인기 없고 존재감도 없는 쓸모없는 사람으로 사는 데 지치셨나요?\n이 슈트만 있으면 우리 존 울프럼™처럼 누구에게나 사랑과 존경을 받을 수 있습니다!'", "「人気も存在感もない毎日にうんざりですか？\nこのスーツを着れば、あなたも我らがジョン・ウルフラム™のように、みんなに愛され尊敬される存在に！」", 1) }),
            new Target(0x06001D50, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumMortarPosterItem", "get_PosterTooltip", new Line[] {
                new Line("14E6D051AA5561108B6854C5493143CDD035B6D5157A4E3F08CBC8954A93B57C", "'침입자를 직접 상대하기 귀찮으신가요?\n이 방어 장치 몇 대만 있으면 부수적 피해를 최소화하면서 여러분의 재산을 지킬 수 있습니다!'", "「侵入者を自分で追い払うのは面倒ですか？\nこの防衛装置を数台置くだけで、周囲への被害を抑えつつ大切な財産を守れます！」", 1) }),
            new Target(0x06001D5A, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumRollerPosterItem", "get_PosterTooltip", new Line[] {
                new Line("54576A2F8FB9B3A1748BC9A8B83FFD29600B56D6F56EC2031D6F9999F1035052", "'이 톱니바퀴를 곁에 두면 일이 술술 풀립니다!'", "「この歯車があれば、何もかもがスムーズに回り始めます！」", 1) }),
            new Target(0x06001D64, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumMagnetizerPosterItem", "get_PosterTooltip", new Line[] {
                new Line("8D60C331D77E19ADED554878A51D56C389A1094AC4F102F3F8560AF55F15534A", "'뜨거운 성원에 힘입어 울프럼 사의 전용 배달 로봇이 드디어 출시됐습니다!\n[c/EED202:경고!] 철이 함유된 제품은 운송하지 마십시오.'", "「大好評につき、ウルフラム社専用の配達ロボットがついに登場！\n[c/EED202:警告！] 鉄を含む製品の運搬には使用しないでください」", 1) }),
            new Target(0x06001D6E, "CalamityFables.Content.Tiles.Wulfrum.Furniture.WulfrumComputerPosterItem", "get_PosterTooltip", new Line[] {
                new Line("AA4D25F47B77C88FC406CC67588B286FCF5AB2F59B199EB94E62A4D93DB1AB10", "'울프럼 사 상품 검색 엔진만을 위한 1테라바이트!\n최신 버전의 울프럼 OS DX가 기본으로 설치되어 있습니다.'", "「ウルフラム社の商品検索エンジンだけに、丸ごと1テラバイト！\n最新版のウルフラム OS DX を標準搭載しています」", 1) }),
        });
    }
}

