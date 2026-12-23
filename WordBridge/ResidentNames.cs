using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace WordBridge;

// 이름 뽑기, 저장, 업적 판정, 패킷과 NPC.GivenName 자체는 건드리지 않는다.
// 대화에 넘기는 주민 이름과 화면에 그리는 문구만 NPC 종류와 원문이 모두 맞을 때 표시한다.
[Autoload(Side=ModSide.Client)]
public sealed class ResidentNames : ModSystem {
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    sealed class Data {
        public Dictionary<string,Dictionary<string,string>> Names {get;set;}
        public HashSet<string> Pools {get;set;}
    }
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    readonly Dictionary<int,Dictionary<string,string>> tables=new();
    // Only hits from the finite signed-off name list are cached. Never store a custom name.
    readonly Dictionary<(int,string),string> memo=new();
    static HashSet<string> pools;
    internal static bool NameSource(string digest)=>pools?.Contains(digest)==true;
    static int NpcType(string key){
        if(key.Contains('/'))return ModContent.TryFind<ModNPC>(key,out var def)?def.Type:-1;
        var field=typeof(NPCID).GetField(key,BindingFlags.Static|BindingFlags.Public);
        return field?.IsLiteral==true?Convert.ToInt32(field.GetRawConstantValue()):-1;
    }
    string Display(int type,string raw){
        if(string.IsNullOrEmpty(raw) || raw.Length>80 || !char.IsAsciiLetter(raw[0])
            || !tables.TryGetValue(type,out var map) || Language.ActiveCulture.Name!="en-US")return raw;
        if(memo.TryGetValue((type,raw),out var value))return value;
        if(!map.TryGetValue(SourceRules.Id("@Given",raw),out value))return raw;
        memo[(type,raw)]=value;
        return value;
    }
    string Title(int type,string text){
        if(string.IsNullOrEmpty(text)||text.Length>180||!char.IsAsciiLetter(text[0]))return text;
        int stop=text.IndexOf(" (",StringComparison.Ordinal);
        if(stop<1||!text.EndsWith(')'))return text;
        string raw=text[..stop], mapped=Display(type,raw);
        if(raw==mapped)return text;
        if(text.AsSpan(stop+2,text.Length-stop-3).SequenceEqual(mapped.AsSpan()))return mapped;
        return mapped+text[stop..];
    }
    string OnName(NPC npc,string value)=>npc!=null && npc.HasGivenName && value==npc.GivenName ? Display(npc.type,value):value;
    string OnTitle(NPC npc,string value)=>npc!=null && npc.HasGivenName ? Title(npc.type,value):value;

    string OnHousing(string text,NPC npc){
        if(npc==null || !npc.HasGivenName || string.IsNullOrEmpty(text))return text;
        string raw=npc.GivenName;
        if(!text.StartsWith(raw+" (",StringComparison.Ordinal))return text;
        var value=Display(npc.type,raw);
        return raw==value?text:value+text[raw.Length..];
    }

    // Insert after the original getter at individual text consumers. Preserve its receiver on
    // the evaluation stack, never replace the getter for saves, NPC AI or other mods.
    // Every permitted consumer on these pinned builds only formats a name for GetChat.
    // In particular, skip reads used to select a story branch (Amber, Taylor, Tenvon, Gamma).
    static bool IsChatLabel(Instruction inst,MethodReference m){
        var next=inst.Next;
        if(next==null||m.Name is not ("get_GivenName" or "get_FullName"))return false;
        if(next.OpCode==OpCodes.Stelem_Ref)return true;
        if(next.Operand is MethodReference call){
            return call.DeclaringType.FullName=="Terraria.Localization.Language" && call.Name=="GetTextValue"
                || call.DeclaringType.FullName=="System.String" && call.Name=="Format";
        }
        if(next.OpCode==OpCodes.Ldstr && next.Next?.Operand is MethodReference text &&
            text.DeclaringType.FullName=="Terraria.Localization.Language" && text.Name=="GetTextValue" &&
            next.Next.Next?.Operand is MethodReference concat && concat.DeclaringType.FullName=="System.String" && concat.Name=="Concat")return true;
        if(m.Name=="get_FullName" && next.OpCode==OpCodes.Ldc_R4){
            // Redemption also displays the recovery time after a town NPC has been knocked out.
            for(int i=0;i<14 && next!=null;i++,next=next.Next){
                if(next.Operand is not MethodReference other)continue;
                if(other.DeclaringType.FullName=="Microsoft.Xna.Framework.MathHelper" && other.Name=="Lerp")continue;
                return other.DeclaringType.FullName=="Terraria.Localization.Language" && other.Name=="GetTextValue";
            }
        }
        return false;
    }
    int Install(MethodInfo method,bool descriptionsOnly=false,bool dialogueOnly=false,bool chat=false){
        if(method==null || method.IsAbstract || method.ContainsGenericParameters)return 0;
        int applied=0;
        try{
            MonoModHooks.Modify(method,il=>{
                var cursor=new ILCursor(il);
                int count=0;
                foreach(var inst in il.Body.Instructions.ToArray()){
                    if(inst.OpCode!=OpCodes.Call && inst.OpCode!=OpCodes.Callvirt)continue;
                    // The short GetNPCHouseBannerText helper may be inlined. Guard the actual draw site as well.
                    if(inst.Operand is MethodReference house && house.DeclaringType.FullName=="Terraria.Lang"
                        && house.Name=="GetNPCHouseBannerText" && !house.HasThis && house.Parameters.Count==2
                        && house.Parameters[0].ParameterType.FullName=="Terraria.NPC" && house.Parameters[1].ParameterType.FullName=="System.Int32"
                        && house.ReturnType.FullName=="System.String" && inst.Previous?.Previous!=null
                        && inst.Previous.MatchLdloc(out int _) && inst.Previous.Previous.MatchLdloc(out int v)
                        && il.Body.Variables[v].VariableType.FullName=="Terraria.NPC"){
                        cursor.Goto(inst,MoveType.After);
                        cursor.Emit(OpCodes.Ldloc,il.Body.Variables[v]);
                        cursor.EmitDelegate<Func<string,NPC,string>>(OnHousing);
                        count++;
                        continue;
                    }
                    if(inst.Operand is not MethodReference m || m.DeclaringType.FullName!="Terraria.NPC" ||
                        m.ReturnType.FullName!="System.String")continue;
                    bool getter=m.HasThis && m.Parameters.Count==0 &&
                        (m.Name is "get_GivenName" or "get_GivenOrTypeName" or "get_FullName");
                    bool byId=!m.HasThis && m.Parameters.Count==1 && m.Parameters[0].ParameterType.FullName=="System.Int32" &&
                        (m.Name is "GetFirstNPCNameOrNull" or "GetFullnameByID");
                    if((!getter && !byId) || (descriptionsOnly && m.Name!="get_GivenName"))continue;
                    if(chat && !IsChatLabel(inst,m))continue;
                    // Only string concatenation (including the string[] overload) consumes
                    // the inserted name. Equality checks such as the Gamma easter egg stay intact.
                    if(dialogueOnly && (m.Name!="get_GivenName" || !(inst.Next?.OpCode==OpCodes.Stelem_Ref ||
                        inst.Next?.Next?.Operand is MethodReference join && join.DeclaringType.FullName=="System.String" && join.Name=="Concat")))continue;
                    cursor.Goto(inst,MoveType.Before);
                    cursor.Emit(OpCodes.Dup);
                    cursor.Goto(inst,MoveType.After);
                    if(getter)cursor.EmitDelegate<Func<NPC,string,string>>(m.Name=="get_FullName"?OnTitle:OnName);
                    else cursor.EmitDelegate<Func<int,string,string>>(m.Name=="GetFullnameByID"?Title:Display);
                    count++;
                }
                applied=count;
            });
        }catch(Exception ex){Mod.Logger.Warn("NPC label skipped: "+method.Name+" ("+ex.GetType().Name+")");}
        return applied;
    }
    public override void PostSetupContent(){
        if(Main.dedServ)return;
        var opt=ModContent.GetInstance<Options>();
        try{
            using var stream=Mod.GetFileStream("Korean/Residents.hkt");
            var data=JsonSerializer.Deserialize<Data>(stream);
            if(data?.Names==null||data.Pools==null)return;
            // These entries are used to generate saved names, even when translating to another language.
            pools=data.Pools;
            if(Hangul.Target!="ko" || Language.ActiveCulture.Name!="en-US")return;
            foreach(var pair in data.Names){
                if(!opt.BaseGameKorean&&!pair.Key.Contains('/'))continue;
                int slash=pair.Key.IndexOf('/');
                if(slash>0){
                    string owner=pair.Key[..slash];
                    if(ModLoader.Mods.Any(other=>other!=Mod && other.TranslationForMods?.Contains(owner)==true))continue;
                    if(owner=="CalValEX"&&ModLoader.HasMod("CalamitysVanities_KR"))continue;
                }
                int id=NpcType(pair.Key);
                if(id>0)tables[id]=pair.Value;
            }
        }catch(Exception ex){Mod.Logger.Warn("NPC name dictionary skipped: "+ex.GetType().Name);return;}
        if(tables.Count==0)return;
        int sites=0;
        void Wire(Type type,params string[] names){
            if(type==null)return;
            foreach(var method in type.GetMethods(All|BindingFlags.DeclaredOnly))
                if(names.Contains(method.Name))sites+=Install(method);
        }
        Wire(typeof(Lang),"CreateDialogSubstitutionObject","GetNPCHouseBannerText");
        Wire(typeof(Main),"DrawNPCHousesInUI","DrawNPCHousesInWorld","HoverOverNPCs","DrawInterface_14_EntityHealthBars","DrawInfoAccs","DrawMap");
        Wire(typeof(Main).Assembly.GetType("Terraria.GameContent.ShopHelper"),"ApplyNpcRelationshipEffect","LoveNPCByTypeName","LikePrincess");
        if(opt.LiteralUI && ModLoader.TryGetMod("BetterDialogue",out var ui) && ui.Code!=null &&
            ui.Version.ToString()=="1.1.7" && ui.Code.ManifestModule.ModuleVersionId==new Guid("fcf9184f-4a4c-4e7a-9b90-127c05cd2e1d")
            && !ModLoader.Mods.Any(p=>p!=Mod && p.TranslationForMods?.Contains(ui.Name)==true)){
            foreach(string button in new[]{"AnglerQuest","BartenderHelp","DryadWorldStatus","DyeTraderQuest","GoblinTinkererReforge","GuideCrafting","GuideHelp","Happiness","NurseHeal","PainterDecorShop","PartyGirlMusic","Shop","StylistHaircut","TaxCollectorTax"}){
                var t=ui.Code.GetType("BetterDialogue.UI.VanillaChatButtons."+button+"Button");
                sites+=Install(t?.GetMethod("Description",All|BindingFlags.DeclaredOnly,null,new[]{typeof(NPC),typeof(Player)},null),true);
            }
        }
        if(opt.LiteralUI && ModLoader.TryGetMod("AlchemistNPCLite",out var alchemy) && alchemy.Code!=null &&
            alchemy.Version.ToString()=="1.9.9" && alchemy.Code.ManifestModule.ModuleVersionId==new Guid("7b86be87-9a61-45f3-8f9f-7b651a95d528")
            && !ModLoader.HasMod("AlchemistNPCLite_KR") &&
            !ModLoader.Mods.Any(p=>p!=Mod && p.TranslationForMods?.Contains(alchemy.Name)==true)){
            foreach(string role in new[]{"Alchemist","Architect","Brewer","Jeweler","Musician","YoungBrewer"}){
                var t=alchemy.Code.GetType("AlchemistNPCLite.NPCs."+role);
                sites+=Install(t?.GetMethod("GetChat",All|BindingFlags.DeclaredOnly,null,Type.EmptyTypes,null),dialogueOnly:true);
            }
        }
        void WireChat(string owner,string version,string mvid,string patch,params string[] types){
            if(!opt.LiteralUI || !ModLoader.TryGetMod(owner,out var installed) || installed.Code==null ||
                installed.Version.ToString()!=version || installed.Code.ManifestModule.ModuleVersionId!=new Guid(mvid) ||
                patch.Length>0 && ModLoader.HasMod(patch) ||
                ModLoader.Mods.Any(p=>p!=Mod && p!=installed && p.TranslationForMods?.Contains(owner)==true))return;
            foreach(var name in types){
                var t=installed.Code.GetType(name);
                if(t==null)continue;
                foreach(var method in t.GetMethods(All|BindingFlags.DeclaredOnly)){
                    if(method.Name!="GetChat")continue;
                    var args=method.GetParameters();
                    bool mod=method.ReturnType==typeof(string)&&args.Length==0;
                    bool global=method.ReturnType==typeof(void)&&args.Length==2&&args[0].ParameterType==typeof(NPC)&&args[1].ParameterType==typeof(string).MakeByRefType();
                    if(mod||global)sites+=Install(method,chat:true);
                }
            }
        }
        WireChat("CalamityMod","2.2.4","7614607c-68d0-4303-b15c-f81f41595072","CalamiTyKRT",
            "CalamityMod.NPCs.CalamityGlobalTownNPC",
            "CalamityMod.NPCs.TownNPCs.Bandit",
            "CalamityMod.NPCs.TownNPCs.SeaKing");
        WireChat("Fargowiltas","3.4.0.1","2314995d-a9be-4f0e-a65b-b063289b73ed","FargowiltasKR",
            "Fargowiltas.Content.NPCs.LumberJack",
            "Fargowiltas.Content.NPCs.MutantNPC.Mutant",
            "Fargowiltas.Content.NPCs.DevianttNPC.Deviantt",
            "Fargowiltas.Common.WoTGModCompatability");
        WireChat("Fargowiltas","3.4.0.2","223ad958-db7a-4fda-a38c-36ffb166476e","FargowiltasKR",
            "Fargowiltas.Content.NPCs.LumberJack",
            "Fargowiltas.Content.NPCs.MutantNPC.Mutant",
            "Fargowiltas.Content.NPCs.DevianttNPC.Deviantt",
            "Fargowiltas.Common.WoTGModCompatability");
        WireChat("Split","1.0.12","1fd213af-a26e-4ee9-b30a-7abe25e4a0d7","",
            "Split.NPCs.Monsters.Bosses.ParaffinStalker",
            "Split.Content.NPCs.Town.Genoshi.Collector");
        WireChat("Redemption","0.8.0.5010","f53b2ac1-a549-4152-b67b-f8be0fe8c09c","RedemptionKR",
            "Redemption.NPCs.Friendly.TownNPCs.Daerel",
            "Redemption.NPCs.Friendly.TownNPCs.TBot",
            "Redemption.NPCs.Friendly.TownNPCs.Zephos",
            "Redemption.NPCs.Friendly.Ragnos.Ragnos");
        WireChat("Redemption","0.8.0.5020","316e2469-cbf2-4b69-8e3e-79e25e026d4e","RedemptionKR",
            "Redemption.NPCs.Friendly.TownNPCs.Daerel",
            "Redemption.NPCs.Friendly.TownNPCs.TBot",
            "Redemption.NPCs.Friendly.TownNPCs.Zephos",
            "Redemption.NPCs.Friendly.Ragnos.Ragnos");
        WireChat("Redemption","0.8.0.5030","19f4dff0-d6f3-43df-ac8a-2345ef6f1c52","RedemptionKR",
            "Redemption.NPCs.Friendly.TownNPCs.Daerel",
            "Redemption.NPCs.Friendly.TownNPCs.TBot",
            "Redemption.NPCs.Friendly.TownNPCs.Zephos",
            "Redemption.NPCs.Friendly.Ragnos.Ragnos");
        WireChat("CalValEX","11.4.2","30d9ce4d-8cbb-46ab-b48a-2f09e5618dce","CalamitysVanities_KR",
            "CalValEX.NPCs.Oracle.OracleNPC");
        Mod.Logger.Info($"Korean NPC labels: {tables.Count} types, {sites} display sites.");
    }
    public override void Unload(){pools=null;tables.Clear();memo.Clear();}
}
