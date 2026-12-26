using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace WordBridge;

// Only annotate verified layouts. No game textures, UI elements or input are changed.
// Hold left Alt to uncover the original. Foreign fields are read-only, version gated.
public sealed class ImageCaptions : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    internal const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private readonly FieldInfo imageField = typeof(UIImage).GetField("_texture", Fields);
    private bool hooked, redemption, redemption5020, improve;
    private Func<float> noteProgress;
    private static readonly Color Paper = new(250, 245, 205);
    private static readonly Color Ink = new(65, 47, 38);

    // Only verified code builds are eligible. Keep dedicated resource patches
    // in charge, even if they don't declare a TranslationForMods relationship.
    private static readonly Dictionary<string, (string Version, Guid Build, string Patch)> Layouts = new()
    {
        ["NoxusBoss"] = ("1.2.31", new("90c999de-75fd-46fe-aa1b-fbfc3e5f4dbe"), "WrathoftheGodsKR"),
        ["ImproveGame"] = ("1.8.3", new("e07f4050-1e91-4454-8d43-939c04a65a57"), "QolKRTrans"),
        ["Redemption"] = ("0.8.0.5000", new("c727981f-9063-46ea-aa06-df1b96469440"), "RedemptionKR"),
        ["Split"] = ("1.0.12", new("1fd213af-a26e-4ee9-b30a-7abe25e4a0d7"), null),
        ["CalValEX"] = ("11.4.2", new("30d9ce4d-8cbb-46ab-b48a-2f09e5618dce"), "CalamitysVanities_KR"),
        ["CalamityMod"] = ("2.2.4", new("7614607c-68d0-4303-b15c-f81f41595072"), "CalamiTyKRT")
    };

    private static bool Enabled => !Main.dedServ && ModContent.GetInstance<Options>().Captions &&
        Hangul.Target is "ko" or "ja" && Language.ActiveCulture.Name == "en-US";

    // These exact builds share the same paper colours, image bounds and pamphlet frames.
    private static bool UsesRedemption5020Layout(Mod mod) =>
        (mod.Version.ToString() == "0.8.0.5020" &&
         mod.Code?.ManifestModule.ModuleVersionId == new Guid("316e2469-cbf2-4b69-8e3e-79e25e026d4e")) ||
        (mod.Version.ToString() == "0.8.0.5030" &&
         mod.Code?.ManifestModule.ModuleVersionId == new Guid("19f4dff0-d6f3-43df-ac8a-2345ef6f1c52")) ||
        LiteralSystem.VerifiedRedemptionLayout(mod.Version.ToString(), mod.Code?.ManifestModule.ModuleVersionId);

    internal static bool Known(string name) =>
        Enabled && Layouts.TryGetValue(name, out var layout) && ModLoader.TryGetMod(name, out var mod) &&
        ((mod.Version.ToString() == layout.Version && mod.Code?.ManifestModule.ModuleVersionId == layout.Build) ||
         (name == "Redemption" && mod.Version.ToString() == "0.8.0.5010" &&
          mod.Code?.ManifestModule.ModuleVersionId == new Guid("f53b2ac1-a549-4152-b67b-f8be0fe8c09c")) ||
         (name == "Redemption" && UsesRedemption5020Layout(mod))) &&
        (layout.Patch == null || !ModLoader.TryGetMod(layout.Patch, out _)) &&
        !ModLoader.Mods.Any(other => other != mod && other.TranslationForMods?.Contains(name) == true);

    internal static string Text(string ko, string ja) =>
        Hangul.Target switch { "ko" => ko, "ja" => ja, _ => string.Empty };

    internal static bool Ready => Enabled && !Main.keyState.IsKeyDown(Keys.LeftAlt) &&
        FontAssets.MouseText?.Value?.IsCharacterSupported(Hangul.Target == "ko" ? '한' : 'あ') == true &&
        TextureAssets.MagicPixel?.Value != null;

    public override void PostSetupContent()
    {
        if (!Enabled) return;
        redemption = Known("Redemption");
        redemption5020 = redemption && ModLoader.TryGetMod("Redemption",out var redMod) &&
            UsesRedemption5020Layout(redMod);
        improve = Known("ImproveGame");
        if (imageField != null && (redemption || improve))
        {
            try { On_UIImage.DrawSelf += AfterImage; hooked = true; }
            catch (Exception ex) { Mod.Logger.Warn("Image UI captions unavailable: " + ex.GetType().Name); }
        }

        // In these builds the English, Russian and Chinese note is drawn from a bitmap.
        if (Known("NoxusBoss") && ModLoader.TryGetMod("NoxusBoss", out var noxus))
        {
            try
            {
                var getter = noxus.Code.GetType("NoxusBoss.Core.Graphics.UI.HandwrittenNote.HandwrittenNoteUI")?
                    .GetProperty("AnimationCompletion", BindingFlags.Public | BindingFlags.Static)?.GetMethod;
                if (getter != null && getter.ReturnType == typeof(float))
                    noteProgress = getter.CreateDelegate<Func<float>>();
            }
            catch (Exception ex) { Mod.Logger.Warn("Handwritten note caption unavailable: " + ex.GetType().Name); }
        }
        Mod.Logger.Info($"Image captions: lang={Hangul.Target}, UI={hooked}, note={noteProgress != null}, poster={Known("Split")}, pong={Known("CalValEX")}, ping={Known("CalamityMod")}");
    }

    public override void Unload()
    {
        if (hooked) On_UIImage.DrawSelf -= AfterImage;
        hooked = false;
        noteProgress = null;
        noteLayer = null;
        lastNote = null;
        lines = null;
    }

    internal static void Box(SpriteBatch batch, int x, int y, int width, int height, Color color)
        => batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, width, height), color);

    internal static void Line(SpriteBatch batch, string text, int x, int y, int width, int height, Color color, float max = 1f, bool center = false)
    {
        var font = FontAssets.MouseText.Value;
        Vector2 size = font.MeasureString(text);
        float s = Math.Min(max, Math.Min(width / Math.Max(1, size.X), height / Math.Max(1, size.Y)));
        var pos = new Vector2(x + (center ? (int)((width - size.X * s) / 2) : 0), y + (int)((height - size.Y * s) / 2));
        batch.DrawString(font, text, pos, color, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
    }

    private void AfterImage(On_UIImage.orig_DrawSelf original, UIImage self, SpriteBatch batch)
    {
        original(self, batch);
        if (!hooked || (!redemption && !improve) || self.ImageScale != 1f || self.Rotation != 0 || self.Color.A < 250) return;
        var bounds = self.GetDimensions().ToRectangle();
        if (bounds.Width is not (572 or 328 or 608 or 234) || !Ready) return;
        try
        {
            if (imageField.GetValue(self) is not Asset<Texture2D> asset || !asset.IsLoaded || asset.IsDisposed ||
                asset.Value.Width != bounds.Width || asset.Value.Height != bounds.Height) return;
            string path = asset.Name.Replace('\\', '/');
            int x = bounds.X, y = bounds.Y;
            bool Match(string relative, string full) => path == relative || path == full;
            // The Korean atlas has extra space below the ink. Align the visible
            // strokes with the title band and with the original sample path.
            bool koInk=Hangul.Target=="ko";
            if (improve && bounds.Width == 572 && bounds.Height == 74 &&
                (Match("Assets/Images/UI/Construct/Tutorial_StructList_En", "ImproveGame/Assets/Images/UI/Construct/Tutorial_StructList_En") || Match("Assets/Images/UI/Construct/Tutorial_StructList_Zh", "ImproveGame/Assets/Images/UI/Construct/Tutorial_StructList_Zh")))
            {
                Box(batch, x+12, y+7, 445, 30, new Color(63,79,141));
                bool chinese=path.EndsWith("_Zh",StringComparison.Ordinal);
                string title=chinese?Text("건축 구조물", "建築構造"):Text("QoL 구조물", "QoL 建築物");
                Line(batch, title, x+19, y+(koInk?13:8), 425, 28, Color.White);
                // The sample paths (including the filename and separators) differ
                // across these textures. Keep the original pixels after the label.
                int width=chinese?63:59;
                Box(batch, x+20, y+44, width, 23, new Color(30,39,73));
                Line(batch, Text("파일 경로", "パス"), x+22, y+(koInk?48:43), width-4, 24, Color.White, .78f, true);
            }
            else if (redemption && bounds.Width == 328 && bounds.Height == 548 && Match("UI/Blackjack/BlackjackUI_Info", "Redemption/UI/Blackjack/BlackjackUI_Info"))
            {
                Box(batch, x+29, y+12, 270, redemption5020?84:82,
                    redemption5020?new Color(251,251,251):new Color(250,250,250));
                Line(batch, ImageCaptions.Text("블랙잭 규칙", "ブラックジャックの遊び方"), x+29, y+(koInk?23:12), 270, 82, new Color(48,117,144), koInk?1.83f:1.45f, true);
            }
            else if (redemption && bounds.Width == 234 && bounds.Height == 314 && Match("UI/CookingMinigame/CookingPaper", "Redemption/UI/CookingMinigame/CookingPaper"))
            {
                Box(batch, x+16, y+8, 175, 67, redemption5020?new Color(252,248,200):Paper);
                Line(batch, ImageCaptions.Text("주문서", "注文票"), x+16, y+(koInk?18:8), 175, 67, Ink, koInk?1.87f:1.55f, true);
            }
            else if (redemption && bounds.Width == 608 && bounds.Height == 332 && Match("UI/NukeDetonationUI_BG", "Redemption/UI/NukeDetonationUI_BG"))
            {
                // Only the instructions on the right-hand paper. Never touch controls.
                if(redemption5020){
                    var background=new Color(252,248,200);
                    Box(batch, x+294, y+68, 286, 200, background);
                    Box(batch, x+580, y+236, 6, 5, background);
                }
                else Box(batch, x+290, y+68, 295, 213, Paper);
                Line(batch, ImageCaptions.Text("수동 기폭 절차", "手動起爆の手順"), x+295, y+68, 276, 27, Ink);
                Line(batch, ImageCaptions.Text("1. 스위치 A와 B를 위로 올립니다.", "1. スイッチ A と B を上げます。"), x+295, y+100, 280, 24, Ink, .85f);
                Line(batch, ImageCaptions.Text("2. 빨간 버튼 아래의 불빛을 확인합니다.", "2. 赤いボタンの下のライトを確認します。"), x+295, y+126, 280, 24, Ink, .85f);
                Line(batch, ImageCaptions.Text("3. 안전 덮개를 엽니다.", "3. 安全カバーを開けます。"), x+295, y+152, 280, 24, Ink, .85f);
                Line(batch, ImageCaptions.Text("4. 빨간 버튼을 누릅니다.", "4. 赤いボタンを押します。"), x+295, y+178, 280, 24, Ink, .85f);
                Line(batch, ImageCaptions.Text("경고! 작동 후에는 취소할 수 없습니다.", "警告！ 起動後は取り消せません。"), x+295, y+219, 280, 24, new Color(152,46,37), .85f);
                Line(batch, ImageCaptions.Text("30초 안에 287.5피트 밖으로 대피하세요.", "30秒以内に287.5フィート以上離れて！"), x+295, y+245, 280, 24, new Color(152,46,37), .85f);
            }
        }
        catch (Exception ex)
        {
            redemption = redemption5020 = improve = false;
            Mod.Logger.Warn("Skipped incompatible image layout: " + ex.GetType().Name);
        }
    }

    // Runtime-only. The game supplies this note after localization. Never hide
    // the bitmap if the result is partial, the wrong script, or too long to fit.
    private string lastNote;
    private int lastWidth;
    private string[] lines;
    private LegacyGameInterfaceLayer noteLayer;
    private string[] ReadLetter(int width)
    {
        string text = Language.GetTextValue("Mods.NoxusBoss.Dialog.SolynHandwrittenNoteFarewellText");
        if (text == lastNote && width == lastWidth) return lines;
        lastNote = text;
        lastWidth = width;
        lines = null;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 900 || text.Contains('[') || text.Contains('{')) return null;
        bool korean = Hangul.Target == "ko";
        int translated = 0, latin = 0;
        foreach (char c in text)
        {
            if (korean ? c is >= '가' and <= '힣' : c is >= 'ぁ' and <= 'ヿ') ++translated;
            if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z') ++latin;
        }
        if (translated < 30 || latin > translated / 3) return null;
        var font = FontAssets.MouseText.Value;
        var result = new List<string>();
        foreach (string paragraph in text.Split(new[] {'\n', '\r'}, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!font.AreCharactersSupported(paragraph)) return null;
            string pending = paragraph;
            while (pending.Length > 0)
            {
                if (result.Count == 16) return null;
                int lo = 0, hi = pending.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    if (font.MeasureString(pending[..mid]).X * .88f <= width) lo = mid;
                    else hi = mid - 1;
                }
                if (lo == 0) return null;
                if (lo < pending.Length)
                {
                    int space = pending.LastIndexOf(' ', lo);
                    if (space > lo * 2 / 3) lo = space;
                }
                result.Add(pending[..lo].TrimEnd());
                pending = pending[lo..].TrimStart();
            }
        }
        if (result.Count >= 4) lines = result.ToArray();
        return lines;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (noteProgress == null) return;
        try
        {
            if (noteProgress() < .97f || !Ready) return;
            int index = layers.FindIndex(layer => layer.Name == "Wrath of the Gods: Solyn's Handwritten Note");
            noteLayer ??= new LegacyGameInterfaceLayer("WordBridge: Solyn", DrawLetter, InterfaceScaleType.None);
            layers.Insert(index < 0 ? layers.Count : index + 1, noteLayer);
        }
        catch (Exception ex) { noteProgress = null; Mod.Logger.Warn("Note layer skipped: " + ex.GetType().Name); }
    }

    private bool DrawLetter()
    {
        try
        {
            if (noteProgress == null || noteProgress() < .97f || !Ready) return true;
            var b = Main.spriteBatch;
            int w = Math.Min(944, Main.screenWidth - 36), h = Math.Min(510, Main.screenHeight - 36);
            if (w < 420 || h < 300) return true;
            var message = ReadLetter(w - 56);
            if (message == null) return true;
            int x = (Main.screenWidth - w) / 2, y = (Main.screenHeight - h) / 2;
            var parchment = new Color(249,240,232);
            Box(b,x-3,y-3,w+6,h+6,new Color(154,111,84));
            Box(b,x,y,w,h,parchment);
            int step = (h-32) / message.Length;
            for (int i = 0; i < message.Length; ++i)
            {
                if (message[i].Length == 0) continue;
                bool signed = i == message.Length - 1 && message[i].Length <= 9;
                Line(b,message[i],signed ? x+w-115 : x+28,y+16+i*step,signed ? 92 : w-56,step,
                    signed ? new Color(141,41,80) : Ink,1.05f);
            }
        }
        catch (Exception ex) { noteProgress = null; Mod.Logger.Warn("Skipped handwritten note: " + ex.GetType().Name); }
        return true;
    }
}

public sealed class ImageItemCaptions : GlobalItem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    private static FieldInfo frame;
    private static bool failedPoster, failedPamphlet;
    public override void Unload() { frame = null; failedPoster = failedPamphlet = false; }
    public override bool AppliesToEntity(Item entity, bool lateInstantiation)
        => lateInstantiation && entity.ModItem?.Name switch
        {
            "WantedPoster" => entity.ModItem.Mod.Name == "Split" && ImageCaptions.Known("Split"),
            "CinderChurchPamphlet" => entity.ModItem.Mod.Name == "Redemption" && ImageCaptions.Known("Redemption"),
            _ => false
        };

    public override void PostDrawTooltipLine(Item item, DrawableTooltipLine line)
    {
        if (line.Name != "ItemName" || line.Mod != "Terraria" || !ImageCaptions.Ready || item.ModItem == null) return;
        try
        {
            var b = Main.spriteBatch;
            if (item.ModItem.Name == "WantedPoster" && !failedPoster)
            {
                int x = line.X-12, y = line.Y+102;
                var tint = new Color(181,158,135);
                var ink = new Color(62,34,54);
                ImageCaptions.Box(b,x+241,y+61,152,92,tint);
                ImageCaptions.Line(b,ImageCaptions.Text("오스카", "オスカー"),x+248,y+71,138,37,ink,1.15f);
                ImageCaptions.Line(b,ImageCaptions.Text("론샷", "ローンショット"),x+248,y+109,138,37,ink,1.15f);
                ImageCaptions.Box(b,x+13,y+158,377,120,tint);
                ImageCaptions.Line(b,ImageCaptions.Text("한심한 배신자이자 도둑.", "情けない裏切り者にして盗人。"),x+20,y+161,361,26,ink);
                ImageCaptions.Line(b,ImageCaptions.Text("입버릇은 \"난 해적이 아니야!", "口癖は「俺は海賊じゃない！"),x+20,y+189,361,26,ink);
                ImageCaptions.Line(b,ImageCaptions.Text("그냥 그런 콘셉트라고, 이 바보들아!\"", "そういう格好なだけだ、バカども！」"),x+20,y+217,361,26,ink);
                ImageCaptions.Line(b,ImageCaptions.Text("내성적이며 미혼.", "内向的。独身。"),x+20,y+245,361,26,ink);
            }
            else if (item.ModItem.Name == "CinderChurchPamphlet" && !failedPamphlet)
            {
                frame ??= item.ModItem.GetType().GetField("pamphletFrame", ImageCaptions.Fields);
                if (frame?.GetValue(item.ModItem) is not int index || index < 0 || index > 3) return;
                string text = index switch { 0 => ImageCaptions.Text("잿불 교회 최고! 지금 가입하세요!", "残り火教会は最高！ 今すぐ入信を！"), 1 => ImageCaptions.Text("잿불 교회에서 멋진 삶을! 지금 가입하세요!", "残り火教会で素敵な人生を！ 今すぐ入信を！"),
                    2 => ImageCaptions.Text("우리가 바로 잿불 교회다!", "我らこそ残り火教会だ！"), _ => ImageCaptions.Text("언제나 잿불을 따르는 이들", "いつも残り火と共に") };
                int x = Math.Clamp(line.X-16, 4, Math.Max(4,(int)(Main.screenWidth/Main.UIScale)-368));
                int y = Math.Clamp(line.Y+353, 4, Math.Max(4,(int)(Main.screenHeight/Main.UIScale)-36));
                ImageCaptions.Box(b,x,y,360,32,new Color(80,32,39));
                ImageCaptions.Line(b,text,x+6,y+1,348,30,new Color(255,237,161),.92f,true);
            }
        }
        catch (Exception ex)
        {
            if (item.ModItem.Name == "WantedPoster") failedPoster = true; else failedPamphlet = true;
            Mod.Logger.Warn("Skipped image tooltip: " + ex.GetType().Name);
        }
    }
}

public sealed class ImageProjectileCaptions : GlobalProjectile
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    private static ModPlayer playerTemplate;
    private static FieldInfo pongActive, pongStage, pingActive, pingTimer;
    private static bool failedPong, failedPing;

    public override void Unload()
    {
        playerTemplate = null;
        pongActive = pongStage = pingActive = pingTimer = null;
        failedPong = failedPing = false;
    }

    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
        => lateInstantiation && entity.ModProjectile?.Name switch
        {
            "PongUI" => entity.ModProjectile.Mod.Name == "CalValEX" && ImageCaptions.Known("CalValEX"),
            "M1GarandHoldout" => entity.ModProjectile.Mod.Name == "CalamityMod" && ImageCaptions.Known("CalamityMod"),
            _ => false
        };

    public override void PostDraw(Projectile projectile, Color lightColor)
    {
        if (projectile.owner != Main.myPlayer || !ImageCaptions.Ready || projectile.ModProjectile == null) return;
        var modProjectile = projectile.ModProjectile;
        var player = Main.LocalPlayer;
        bool pong = modProjectile.Name == "PongUI";
        try
        {
            if (pong && !failedPong && projectile.width == 832 && projectile.height == 512)
            {
                if (playerTemplate == null && !ModContent.TryFind("CalValEX","CalValEXPlayer",out playerTemplate)) return;
                if (!player.TryGetModPlayer(playerTemplate, out ModPlayer live)) return;
                pongActive ??= live.GetType().GetField("pongactive", ImageCaptions.Fields);
                pongStage ??= live.GetType().GetField("pongstage", ImageCaptions.Fields);
                if (pongActive?.GetValue(live) is not true || pongStage?.GetValue(live) is not int stage || stage < 0 || stage > 2) return;
                Vector2 pos = projectile.Center - Main.screenPosition + new Vector2(modProjectile.DrawOffsetX,modProjectile.DrawOriginOffsetY);
                var batch = Main.spriteBatch;
                int x = (int)pos.X - 232, y = (int)pos.Y - 102;
                Color tint = stage == 1 ? new Color(255,136,124) : new Color(103,248,242);
                ImageCaptions.Box(batch,x,y,464,172,new Color(19,37,46));
                ImageCaptions.Line(batch,stage == 0 ? ImageCaptions.Text("핑퐁", "ピンポン") : stage == 1 ? ImageCaptions.Text("패배", "敗北") : ImageCaptions.Text("승리!", "勝利！"),x,y+12,464,42,tint,1.35f,true);
                ImageCaptions.Line(batch,stage == 0 ? ImageCaptions.Text("왼쪽 클릭으로 시작", "左クリックでスタート") : ImageCaptions.Text("왼쪽 클릭으로 다시 도전", "左クリックで再挑戦"),x,y+66,464,34,Color.White,1.05f,true);
                ImageCaptions.Line(batch,ImageCaptions.Text("오른쪽 클릭으로 나가기", "右クリックで終了"),x,y+109,464,34,Color.White,1.05f,true);
            }
            else if (!pong && !failedPing && modProjectile.Name == "M1GarandHoldout")
            {
                pingActive ??= modProjectile.GetType().GetField("shouldPing", ImageCaptions.Fields);
                pingTimer ??= modProjectile.GetType().GetField("pingAnimationTimer", ImageCaptions.Fields);
                if (pingActive?.GetValue(modProjectile) is not true || pingTimer?.GetValue(modProjectile) is not int timer || timer < 15 || timer > 107) return;
                var pos = player.Center - Main.screenPosition + new Vector2(-40*player.direction,-76*player.gravDir);
                Utils.DrawBorderString(Main.spriteBatch, ImageCaptions.Text("챙!", "キーン！"), pos, new Color(255,214,137), .85f, .5f, .5f);
            }
        }
        catch (Exception ex)
        {
            if (pong) failedPong = true; else failedPing = true;
            Mod.Logger.Warn("Skipped projectile caption: " + ex.GetType().Name);
        }
    }
}
