using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace WordBridge;

// Redemption consumes the script's control markers as it types. Translating that
// script would also change the frame on which a gesture or battle is triggered.
// Project only the string passed to the bubble and its optional local NPC echo.
internal sealed class RedemptionBubbles
{
    private const string Dialogue = "Redemption.UI.ChatUI.Dialogue";
    private const string UI = "Redemption.UI.ChatUI.ChatUI";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private readonly Dictionary<Type, Dictionary<string, Line>> speakers = new();
    private readonly FieldInfo scriptField, entityField;
    private readonly MethodInfo draw, update;
    private sealed record Line(string Plain, string[] Frames);

    internal RedemptionBubbles(Assembly assembly)
    {
        var dialogue = assembly.GetType(Dialogue, true);
        scriptField = dialogue.GetField("text", Instance);
        entityField = dialogue.GetField("entity", Instance);
        draw = assembly.GetType(UI, true).GetMethod("Draw", Instance | BindingFlags.DeclaredOnly,
            null, new[] { typeof(SpriteBatch) }, null);
        update = dialogue.GetMethod("Update", Instance | BindingFlags.DeclaredOnly,
            null, new[] { typeof(Microsoft.Xna.Framework.GameTime) }, null);

        Dictionary<string, Line> Speaker(string name)
        {
            var type = assembly.GetType("Redemption.NPCs." + name, true);
            var lines = new Dictionary<string, Line>(StringComparer.Ordinal);
            speakers.Add(type, lines);
            return lines;
        }

        // Before the player and Calavia understand one another she speaks Gathic.
        // Keep this distinction, including Gorhal'on in the later translated scene.
        var intro = Speaker("Minibosses.Calavia.Calavia_Intro");
        Add(intro, "Gor'on!", "고론!");
        Add(intro, "[@d]Mubirok abo,[0.2][@c] lo tasium ye!", "[@d]무비로크 아보,[0.2][@c] 로 타시움 예!");
        Add(intro, ".^0.3^..^0.05^ [@e]Ta baadurlo ye.", ".^0.3^..^0.05^ [@e]타 바두를로 예.");
        Add(intro, "Mur sium'roro?[0.2] Bidu'oque, khru!", "무르 시움로로?[0.2] 비두오케, 크루!");
        var warrior = Speaker("Minibosses.Calavia.Calavia");
        Add(warrior, "Mur yeborti?", "무르 예보르티?");
        Add(warrior, "Gorhal'on...", "고르할론...");
        Add(warrior, "Oru'takh!", "오루타크!");

        var cleaner = Speaker("Lab.Janitor.JanitorBot");
        foreach (var (source, target) in new[] {
            ("Oof!", "억!"), ("Owch!", "아야!"), ("Yowch!", "아이고!"),
            ("Ow!", "악!"), ("Arg!", "으악!"), ("Damn it!", "젠장!")
        })
        {
            Add(cleaner, source, target);
            Add(cleaner, source + "[0.3] Darn mops hittin' my noggin!",
                target + "[0.3] 망할 대걸레가 내 머리를 쳤잖아!");
        }
        Add(cleaner, "Ah!", "앗!");
        Add(cleaner, "D'oh!", "이런!");
        Add(cleaner, "Oops!", "아차!");
        Add(cleaner, "Whoops!", "어이쿠!");
        Add(cleaner, "Not again!", "아니, 또!");
        Add(Speaker("Bosses.Obliterator.OO"), "Eye beam!", "눈에서 광선!");
    }

    // A table for each complete script state, including states after timing
    // markers have been consumed. No string building, matching by prefix alone,
    // reflection, regular expressions, or translation model work during Draw.
    private static void Add(Dictionary<string, Line> table, string source, string target)
    {
        const string control = @"(\[@[a-zA-Z0-9]+\]|\[\d+(?:\.\d+)?\]|\^\d+(?:\.\d+)?\^)";
        var from = Regex.Split(source, control);
        var to = Regex.Split(target, control);
        if (from.Length != to.Length) throw new ArgumentException("Dialogue controls changed.");
        var states = new List<string> { source };
        var frames = new List<string> { "" };
        string plain = "", translated = "";
        for (int part = 0; part < from.Length; part++)
        {
            string a = from[part], b = to[part];
            if ((part & 1) != 0)
            {
                if (a != b) throw new ArgumentException("Dialogue cue changed.");
                states.Add(plain + string.Join("", from, part + 1, from.Length - part - 1));
                continue;
            }
            if (a.Length == 0 && b.Length != 0) throw new ArgumentException("Empty dialogue segment.");
            // Share the same punctuation frame before a pause or a gesture.
            int common = 0;
            while (common < a.Length && common < b.Length && a[^(common + 1)] == b[^(common + 1)] &&
                a[^(common + 1)] is '.' or '!' or '?' or ',' or ' ') ++common;
            int letters = a.Length - common, output = b.Length - common;
            for (int i = 1; i <= a.Length; ++i)
            {
                int count = i > letters ? output + i - letters :
                    Math.Min(output, Math.Max(1, (i * output + letters / 2) / letters));
                frames.Add(translated + b[..count]);
            }
            plain += a;
            translated += b;
        }
        var line = new Line(plain, frames.ToArray());
        foreach (var state in states) table.Add(state, line);
    }

    internal string Visible(string displayed, string script, Entity entity)
    {
        if (string.IsNullOrEmpty(displayed) || script == null || entity is not NPC npc ||
            npc.ModNPC is not { } actor || !speakers.TryGetValue(actor.GetType(), out var lines) ||
            !lines.TryGetValue(script, out var line) ||
            !line.Plain.StartsWith(displayed, StringComparison.Ordinal) ||
            !script.StartsWith(displayed, StringComparison.Ordinal))
            return displayed;
        return line.Frames[displayed.Length];
    }

    internal bool Install()
    {
        if (scriptField?.FieldType != typeof(string) || entityField?.FieldType != typeof(Entity) ||
            draw?.ReturnType != typeof(void)) return false;
        bool patched = false;
        MonoModHooks.Modify(draw, il => patched = Apply(il));
        return patched;
    }

    internal bool InstallEcho()
    {
        if (update?.ReturnType != typeof(void)) return false;
        bool patched = false;
        MonoModHooks.Modify(update, il => patched = ApplyEcho(il));
        return patched;
    }

    // Optional DialogueInChat copy. Match just the local NPC name + text branch
    // in Redemption, never the player chat API or the game's general text path.
    internal bool ApplyEcho(ILContext il)
    {
        var code = il.Body.Instructions;
        Instruction site = null;
        for (int n = 3; n + 5 < code.Count; ++n)
        {
            if (!code[n - 3].MatchCallvirt("Terraria.NPC", "get_GivenOrTypeName") ||
                !code[n - 2].MatchLdstr("> ") || !code[n - 1].MatchLdarg(0) ||
                !code[n].MatchLdfld(Dialogue, "displayingText") ||
                !code[n + 1].MatchCall("System.String", "Concat") ||
                code[n + 1].Operand is not MethodReference concat || concat.Parameters.Count != 4 ||
                !code[n + 2].MatchLdarg(0) || !code[n + 3].MatchLdfld(Dialogue, "textColor") ||
                code[n + 4].OpCode != OpCodes.Newobj ||
                !code[n + 5].MatchCall("Terraria.Main", "NewText")) continue;
            if (site != null) return false;
            site = code[n];
        }
        if (site == null) return false;
        var cursor = new ILCursor(il);
        cursor.Goto(site, MoveType.After);
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldfld, scriptField);
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldfld, entityField);
        cursor.EmitDelegate<Func<string, string, Entity, string>>(Visible);
        return true;
    }

    // The first read is the empty-text check. Only the read before FormatText
    // is eligible. If another patch changed the stack shape, leave it alone.
    internal bool Apply(ILContext il)
    {
        var body = il.Body;
        var code = body.Instructions;
        if (body.Variables.Count < 2 || body.Variables[1].VariableType.FullName != Dialogue)
            return false;
        Instruction site = null;
        for (int n = 1; n + 5 < code.Count; ++n)
        {
            if (!code[n - 1].MatchLdloc(1) || !code[n].MatchLdfld(Dialogue, "displayingText") ||
                !code[n + 1].MatchLdloc(1) || !code[n + 2].MatchLdfld(Dialogue, "font") ||
                !code[n + 3].MatchLdloca(out _) || !code[n + 4].MatchLdloca(out _) ||
                code[n + 5].OpCode != OpCodes.Call || code[n + 5].Operand is not MethodReference call ||
                call.DeclaringType.FullName != UI || call.Name != "FormatText" || call.HasThis ||
                call.Parameters.Count != 4 || call.Parameters[0].ParameterType.FullName != "System.String" ||
                call.ReturnType.FullName != "System.String[]") continue;
            if (site != null) return false;
            site = code[n];
        }
        if (site == null) return false;
        var cursor = new ILCursor(il);
        cursor.Goto(site, MoveType.After);
        cursor.Emit(OpCodes.Ldloc, body.Variables[1]);
        cursor.Emit(OpCodes.Ldfld, scriptField);
        cursor.Emit(OpCodes.Ldloc, body.Variables[1]);
        cursor.Emit(OpCodes.Ldfld, entityField);
        cursor.EmitDelegate<Func<string, string, Entity, string>>(Visible);
        return true;
    }
}
