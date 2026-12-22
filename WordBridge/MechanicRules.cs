using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// 한국어 툴팁의 주체와 조건, 수치가 모두 해석될 때만 채택한다.
// 미지의 효과, 이름, 제어문 등은 null로 돌려 다음 번역 단계에 맡긴다.
internal static class MechanicRules {
    const StringComparison CI = StringComparison.OrdinalIgnoreCase;
    const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture;
    // 모든 패턴은 고정 문자열이고 한 번에 한 줄만 받는다. 별도 JIT / 전역 캐시 변경 없음.
    static Regex Rule(string s) => new(@"\A(?:" + s + @")\z", Opt);
    static string G(Match m, string name) => m.Groups[name].Value;
    static string Word(Match m, string name) => G(m, name).ToLowerInvariant();
    static string Particle(string t, string yes, string no) => WeaponText.Part(t, yes, no);
    static string Subject(string t) => t + Particle(t, "이 ", "가 ");
    static string Object(string t) => t + Particle(t, "을 ", "를 ");
    static string Topic(string t) => t + Particle(t, "은 ", "는 ");
    static bool Starts(string s, string prefix) => s.StartsWith(prefix, CI);
    static bool Ends(string s, string suffix) => s.EndsWith(suffix, CI);
    static string First(string s) {
        int end = s.IndexOf(' ');
        return (end > 0 ? s[..end] : s).ToLowerInvariant();
    }

    const string Slot = @"(?:\{[A-Za-z0-9_]{1,36}(?::[-+.0-9A-Za-z#]{1,18})?\}|%(?:[1-9]\$)?[-+0]?[0-9]{0,3}(?:\.[0-9]{1,2})?[sdifuxX])";
    const string Count = @"(?:[0-9]{1,10}|" + Slot + ")";
    const string Number = @"(?:[0-9]{1,10}(?:\.[0-9]{1,7})?|" + Slot + ")";
    const string Amount = @"(?<n>\+?" + Number + @"%?)";
    const string Time = @"(?<time>" + Number + @")[ -]?(?<unit>milliseconds?|ms|seconds?|secs?|s|minutes?|mins?|hours?|ticks?|frames?|days?)";
    const string SubjectPrefix = @"(?:(?:you|it|this|this weapon|the weapon|the player|this item|this effect|this skill|this ability) )?";
    const string FireAction = @"(?:fire|shoot|attack|move|jump|dash|charge|release|use|switch weapons|change weapons|use items|be used|be fired|be charged|be activated|be released|be triggered|use this weapon|use this item|use this ability)";
    const string BuffCode = @"\[(?:cebuff|cbuff|cbuffplr):[a-z0-9_./-]{1,92}\]";
    static readonly Regex RichNumber = new(@"\[c/[0-9a-f]{6}:(?<n>" + Number + @"%?)\]|<color=#[a-f0-9]{6,8}>(?<n>" + Number + @"%?)</color>", Opt);
    static readonly Regex Framing = Rule(@"(?<pre>\[c/[0-9a-f]{6}:)(?<body>.+)\]|(?<pre><color=#[a-f0-9]{6,8}>)(?<body>.+)</color>");
    // 더 긴 문장으로 결합하기 전에 원래 등장한 수치·서식 순서까지 검사한다.
    static readonly Regex PrintfBoundary = new(@"(?<![0-9])%(?:[1-9]\$)?[-+0]?[0-9]{0,3}(?:\.[0-9]{1,2})?[sdifuxX](?=[가-힣])", RegexOptions.CultureInvariant);
    static readonly Regex HeadIcons = new(@"\A(?:\[(?:i(?:/[^:\]\r\n]+)?|item|npc):[^\]\r\n]+\] *)+", Opt);
    static readonly Regex Protected = new(@"\{[^{}\r\n]*\}|\[[a-z]+(?:/[^:\]\r\n]+)?:|[\[\]]|<[^<>\r\n]+>|[+-]?[0-9]+(?:\.[0-9]+)?%?|%|[+×÷±≤≥=]", Opt);
    static bool SameOrder(string before, string after) {
        var a = Protected.EnumerateMatches(before.AsSpan());
        var b = Protected.EnumerateMatches(after.AsSpan());
        while (a.MoveNext()) {
            if (!b.MoveNext() || !before.AsSpan(a.Current.Index, a.Current.Length).SequenceEqual(after.AsSpan(b.Current.Index, b.Current.Length))) return false;
        }
        return !b.MoveNext();
    }
    internal static string Translate(string text) {
        if (text == null || text.Length is < 5 or > 300 || !text.Contains(' ') ||
            text.AsSpan().IndexOfAny('\r', '\n', '\\') >= 0) return null;
        var line = text.Trim();
        if (line.Length < 5 || line.Contains('\t') || line.Contains("  ") || line[0] == '/' || line.Contains("{$")) return null;
        string core = line;
        List<string> paint = null;
        if ((line.Contains("[c/", CI) || line.Contains("<color=", CI)) && !line.Contains("{__value", CI)) {
            // 색상으로 감싼 수치만 임시 슬롯으로 옮긴다. 같은 수치가 두 번 나와도 위치별로 처리.
            core = RichNumber.Replace(line, m => {
                paint ??= new();
                string id = "{__value" + paint.Count + "}" + (G(m,"n").EndsWith('%') ? "%" : "");
                paint.Add(m.Value);
                return id;
            });
        }
        string result = Sentence(core, 0);
        if (result == null) return null;
        if (paint != null) for (int i = 0; i < paint.Count; i++) {
            string slot = "{__value" + i + "}" + (paint[i].Contains('%') && (paint[i].EndsWith("%]") || Ends(paint[i], "%</color>")) ? "%" : "");
            result = result.Replace(slot, paint[i], StringComparison.Ordinal);
        }
        // 서식 코드 직후에 한글이 오면 기존 경계 검사에서 %d, %s 등이 해제된다.
        if (result.Contains('%')) result = PrintfBoundary.Replace(result, "$0 ");
        if (result.Contains("{__value", CI) || !SameOrder(line, result)) return null;
        int start = text.Length - text.TrimStart().Length;
        return text[..start] + result + text[(start + line.Length)..];
    }
    static string Sentence(string line, int depth) {
        if (depth > 4 || line.Length < 4) return null;
        if (line[0] is '[' or '<') {
            var icons = HeadIcons.Match(line);
            if (icons.Success) return Sentence(line[icons.Length..], depth+1) is string inner ? icons.Value + inner : null;
            var tag = Framing.Match(line);
            if (tag.Success) {
                var body = tag.Groups["body"];
                if (Sentence(body.Value, depth + 1) is not string translated) return null;
                return line[..body.Index] + translated + line[(body.Index + body.Length)..];
            }
        }
        // 절마다 별개로 처리할 수 있는 경우만 조합한다. 소수점과 태그 내부 구분자는 분리하지 않는다.
        int stop = line.IndexOf(". ", StringComparison.Ordinal);
        if (stop < 0) stop = line.IndexOf("; ", StringComparison.Ordinal);
        if (stop > 0) {
            var a = Sentence(line[..stop], depth + 1);
            if (a == null || Sentence(line[(stop+2)..], depth + 1) is not string b) return null;
            return a.TrimEnd('.') + line.Substring(stop, 2) + b;
        }
        char last = line[^1];
        bool punctuation = last == '.' || last == '!';
        var s = punctuation ? line[..^1] : line;
        if (s.Length < 4 || s.EndsWith('.') || s.EndsWith(',') || s.EndsWith('?')) return null;
        var v = Clause(s);
        if (v == null) return null;
        return punctuation ? v + last : v.EndsWith("다", StringComparison.Ordinal) ? v + "." : v;
    }

    // 조건부 / 반복 / 선후 관계를 구분한다. 적중과 피격을 같은 동사로 접지 않는다.
    static readonly Dictionary<string, string> Cues = new(StringComparer.OrdinalIgnoreCase) {
        ["landing a shot"]="사격이 적중할 때마다", ["landing a hit"]="공격이 적중할 때마다", ["landing a critical hit"]="치명타가 적중할 때마다",
        ["on hit"]="적중 시", ["on a hit"]="적중 시", ["on a successful hit"]="공격 적중 시",
        ["on enemy hit"]="적에게 적중 시", ["on hitting an enemy"]="적에게 적중 시",
        ["upon hitting an enemy"]="적에게 적중 시", ["hitting an enemy"]="적에게 적중하면",
        ["when hitting an enemy"]="적에게 적중하면", ["when you hit an enemy"]="적에게 적중하면",
        ["when you hit a target"]="대상에게 적중하면", ["if you hit an enemy"]="적에게 적중하면",
        ["when an attack hits"]="공격이 적중하면", ["when your projectile hits an enemy"]="투사체가 적에게 적중하면",
        ["on each hit"]="적중할 때마다", ["per hit"]="적중할 때마다", ["each hit"]="적중할 때마다",
        ["whenever you hit an enemy"]="적에게 적중할 때마다", ["each time you hit an enemy"]="적에게 적중할 때마다",
        ["after hitting an enemy"]="적에게 적중한 후", ["on melee hit"]="근접 공격 적중 시",
        ["on a melee hit"]="근접 공격 적중 시", ["on ranged hit"]="원거리 공격 적중 시", ["on magic hit"]="마법 공격 적중 시",
        ["when hit"]="피격 시", ["when struck"]="피격 시", ["when you are hit"]="피격 시",
        ["when you get hit"]="피격 시", ["when you are struck"]="피격 시", ["if you are hit"]="피격 시",
        ["when you are struck by an enemy"]="적에게 피격 시", ["when hit by an enemy"]="적에게 피격 시",
        ["when you are hit by an enemy"]="적에게 피격 시", ["upon being hit"]="피격 시", ["on being hit"]="피격 시",
        ["upon getting hit"]="피격 시", ["on getting hit"]="피격 시", ["if hit"]="피격 시",
        ["when hurt"]="피격 시", ["taking a hit"]="피격 시", ["getting hit"]="피격 시",
        ["when you take a hit"]="피격 시", ["when taking a hit"]="피격 시",
        ["whenever you are hit"]="피격될 때마다", ["each time you are hit"]="피격될 때마다",
        ["after being hit"]="피격 후", ["after getting hit"]="피격 후", ["after taking a hit"]="피격 후",
        ["when you take damage"]="피해를 받으면", ["when taking damage"]="피해를 받으면",
        ["when damaged"]="피해를 받으면", ["when you are damaged"]="피해를 받으면",
        ["upon taking damage"]="피해를 받으면", ["on taking damage"]="피해를 받으면",
        ["taking damage"]="피해를 받으면", ["after taking damage"]="피해를 받은 후",
        ["after you take damage"]="피해를 받은 후", ["after dealing damage"]="피해를 준 후",
        ["when you deal damage"]="피해를 주면", ["on dealing damage"]="피해를 주면",
        ["on attack"]="공격 시", ["when you attack"]="공격 시", ["when attacking"]="공격 시",
        ["on kill"]="적 처치 시", ["on enemy kill"]="적 처치 시", ["on killing an enemy"]="적 처치 시",
        ["on a kill"]="적 처치 시", ["after killing an enemy"]="적을 처치한 후", ["after defeating an enemy"]="적을 처치한 후",
        ["upon killing an enemy"]="적 처치 시", ["when you kill an enemy"]="적을 처치하면",
        ["when you defeat an enemy"]="적을 처치하면", ["killing an enemy"]="적을 처치하면",
        ["per kill"]="적을 처치할 때마다", ["each kill"]="적을 처치할 때마다", ["every kill"]="적을 처치할 때마다",
        ["when an enemy dies"]="적이 죽으면", ["when you die"]="사망 시", ["on death"]="사망 시",
        ["when a minion kills an enemy"]="소환수가 적을 처치하면", ["on a minion kill"]="소환수가 적을 처치하면",
        ["on critical hit"]="치명타 적중 시", ["on a critical hit"]="치명타 적중 시",
        ["on crit"]="치명타 적중 시", ["on critical strike"]="치명타 적중 시",
        ["on a critical strike"]="치명타 적중 시", ["upon landing a critical hit"]="치명타 적중 시",
        ["when you land a critical hit"]="치명타 적중 시", ["when you critically strike"]="치명타 적중 시",
        ["after a critical hit"]="치명타 적중 후", ["after a critical strike"]="치명타 적중 후",
        ["on use"]="사용 시", ["when used"]="사용 시", ["when fired"]="발사 시", ["on impact"]="충돌 시",
        ["while equipped"]="장착 중에는", ["when equipped"]="장착하면", ["while held"]="손에 들고 있는 동안",
        ["while in combat"]="전투 중에는", ["while out of combat"]="비전투 중에는",
        ["while attacking"]="공격하는 동안", ["while not attacking"]="공격하지 않는 동안",
        ["while moving"]="이동 중에는", ["while standing still"]="가만히 서 있으면", ["while not moving"]="움직이지 않으면",
        ["while airborne"]="공중에서는", ["while in the air"]="공중에서는", ["while grounded"]="지상에서는",
        ["while on the ground"]="지상에서는", ["during the day"]="낮에는", ["at night"]="밤에는",
        ["while on cooldown"]="재사용 대기시간 중에는", ["while the ability is on cooldown"]="재사용 대기시간 중에는",
        ["while a boss is alive"]="살아 있는 보스가 있으면", ["while a boss is active"]="보스가 활동 중이면",
        ["while a boss is nearby"]="근처에 보스가 있으면", ["during boss fights"]="보스전 중에는",
        ["while at full health"]="체력이 가득 찬 상태에서는", ["at full health"]="체력이 가득 찬 상태에서는",
        ["at full life"]="체력이 가득 찬 상태에서는", ["at full mana"]="마나가 가득 찬 상태에서는",
        ["while at full mana"]="마나가 가득 찬 상태에서는", ["when you lose a stack"]="중첩을 하나 잃으면",
        ["while at maximum stacks"]="최대 중첩 상태에서는", ["at max stacks"]="최대 중첩 상태에서는",
        ["at maximum stacks"]="최대 중첩 상태에서는", ["at full stacks"]="최대 중첩 상태에서는",
        ["when fully stacked"]="최대로 중첩되면", ["per stack"]="중첩당", ["for each stack"]="중첩당",
        ["on reaching full charge"]="완전히 충전되면", ["after reaching full charge"]="완전히 충전된 후",
        ["until the weapon is fully charged"]="무기가 완전히 충전될 때까지",
        ["until it is fully charged"]="완전히 충전될 때까지", ["unless it is fully charged"]="완전히 충전되지 않으면",
        ["while the weapon is charging"]="무기를 충전하는 동안", ["while reloading"]="재장전 중에는",
        ["when you release the charge"]="충전을 해제하면", ["when you finish charging"]="충전을 마치면",
        ["while dashing"]="돌진 중에는", ["after dashing"]="돌진한 후", ["upon dashing"]="돌진 시",
        ["when you dash"]="돌진하면", ["when you dodge an attack"]="공격을 회피하면",
        ["after a successful dodge"]="회피에 성공한 후", ["on dodge"]="회피 시", ["after dodging"]="회피 후",
        ["on projectile hit"]="투사체 적중 시", ["upon striking an enemy"]="적에게 적중 시",
        ["on hitting enemies"]="적에게 적중 시", ["upon hitting enemies"]="적에게 적중 시",
        ["when you strike an enemy"]="적에게 적중하면", ["when striking an enemy"]="적에게 적중하면",
        ["each critical hit"]="치명타가 적중할 때마다", ["on a crit"]="치명타 적중 시",
        ["per enemy killed"]="적을 처치할 때마다", ["per enemy hit"]="적에게 적중할 때마다",
        ["when you get a kill"]="적을 처치하면", ["after a kill"]="적 처치 후",
        ["when you are killed"]="사망 시", ["when killed"]="사망 시",
        ["when your minions hit an enemy"]="소환수가 적에게 공격을 적중시키면",
        ["when a minion hits an enemy"]="소환수가 적에게 공격을 적중시키면",
        ["while charging"]="충전 중에는", ["when charging"]="충전 시", ["while not charging"]="충전하지 않을 때는",
        ["when fully charged"]="완전히 충전되면", ["at full charge"]="완전히 충전되면",
        ["once fully charged"]="완전히 충전되면", ["upon reaching full charge"]="완전히 충전되면",
        ["when you reach full charge"]="완전히 충전되면", ["while fully charged"]="완전히 충전된 상태에서는",
        ["until fully charged"]="완전히 충전될 때까지", ["unless fully charged"]="완전히 충전되지 않으면",
        ["before fully charged"]="완전히 충전되기 전에는", ["before reaching full charge"]="완전히 충전되기 전에는",
        ["when not fully charged"]="완전히 충전되지 않으면", ["while firing"]="발사 중에는",
        ["when firing"]="발사 시", ["when shooting"]="발사 시", ["when you fire"]="발사 시", ["when you shoot"]="발사 시",
        ["while shooting"]="발사 중에는", ["when you start firing"]="발사를 시작하면",
        ["when you begin firing"]="발사를 시작하면", ["when you start charging"]="충전을 시작하면",
        ["when you stop firing"]="발사를 멈추면", ["when you stop shooting"]="발사를 멈추면",
        ["when you stop charging"]="충전을 중단하면", ["when you release the attack button"]="공격 버튼을 놓으면",
        ["when the attack button is released"]="공격 버튼을 놓으면", ["when released"]="버튼을 놓으면",
        ["upon release"]="버튼을 놓으면", ["on release"]="버튼을 놓으면", ["when released at full charge"]="완전히 충전된 상태에서 버튼을 놓으면"
    };

    static string Unit(string raw) => raw.ToLowerInvariant() switch {
        "s" or "sec" or "secs" or "second" or "seconds" => "초",
        "ms" or "millisecond" or "milliseconds" => "밀리초", "minute" or "minutes" or "min" or "mins" => "분",
        "hour" or "hours" => "시간", "tick" or "ticks" => "틱", "frame" or "frames" => "프레임", "day" or "days" => "일", _ => null
    };
    static string Clock(Match m) => G(m, "time") + Unit(G(m, "unit"));
    static string Quantity(string q) => q.ToLowerInvariant() switch {
        "a" or "an" or "one" => "한", "two" => "두", "three" => "세", "four" => "네", "five" => "다섯", _ => q
    };
    static string Resource(string t) => t.ToLowerInvariant() switch {
        "life" or "health" or "hp" => "체력", "mana" or "mp" => "마나",
        "energy" => "에너지", "charges" => "충전 횟수", "stacks" => "중첩 수", _ => null
    };
    const string ResourceName = @"(?:life|health|hp|mana|mp|energy)";
    const string Relation = @"(?:at or below|at or above|below|under|above|over|at most|at least|less than|more than|greater than|no more than|no less than|exactly)";
    static readonly Regex Crossing = Rule(@"(?:when|if|while|once) (?:(?:your )?(?<r>" + ResourceName + @") (?:(?<verb>falls|drops|rises|goes|is|remains) )?(?:(?<cmp>" + Relation + @") )?" + Amount + @"(?: or (?<tail>less|lower|below|more|higher|above))?(?: of (?:your )?(?:max|maximum) (?<max>" + ResourceName + @"))?|(?:you (?:have|are) )?(?:at )?(?:(?<cmp>" + Relation + @") )?" + Amount + @" (?<r>" + ResourceName + @"|stacks|charges)(?: or (?<tail>less|lower|below|more|higher|above))?)");
    static readonly Regex ReleaseCue = Rule(@"(?:(?:if|when) you (?<act>stop firing|stop shooting|stop charging|release the attack button|release the charge|release the shot)|(?<act>releasing the attack button|stopping fire)) (?<stage>before reaching full charge|before fully charged|before it is fully charged|early|at full charge|while fully charged|once fully charged|after reaching full charge)");
    static readonly Regex Cycle = Rule(@"(?:every|on every) (?<n>first|second|third|fourth|fifth|" + Count + @")(?:st|nd|rd|th)? (?<consecutive>consecutive )?(?<event>(?:(?:melee|magic|ranged|critical) )?(?:hit|attack|strike|shot|kill|use))");
    static readonly Regex ClockCue = Rule(@"(?<kind>every|after|for|once every|once per) " + Time);
    static readonly Regex StackCue = Rule(@"(?<lead>at|upon reaching|after reaching|when you reach|while you have|when you have) (?<n>" + Count + @")(?<plus>\+)? stacks?");
    static readonly Regex CueTag = Rule(@"(?:while you have|while affected by|while) (?<name>" + BuffCode + @")(?: is active)?");
    static string Condition(string s) {
        if (Cues.TryGetValue(s, out var found)) return found;
        if (s.Length > 100) return null;
        if (s.Contains("charg", CI) || s.Contains("early", CI)) {
            var m = ReleaseCue.Match(s);
            if (m.Success) {
                var phase = Word(m,"stage") switch {
                    "early" => "도중에 ", "at full charge" or "while fully charged" => "완전히 충전된 상태에서 ",
                    "once fully charged" or "after reaching full charge" => "완전히 충전한 뒤 ", _ => "완전히 충전되기 전에 "
                };
                return phase + (Word(m,"act") switch {
                    "stop charging" => "충전을 중단하면", "release the attack button" or "releasing the attack button" => "공격 버튼을 놓으면",
                    "release the charge" => "충전을 해제하면", "release the shot" => "발사하면", _ => "발사를 멈추면"
                });
            }
        }
        if (s.Contains('[')) {
            var m = CueTag.Match(s);
            if (m.Success) return G(m,"name") + " 효과가 활성화된 동안";
        }
        string first = First(s);
        if (first is "every" or "after" or "for" or "once") {
            var m = ClockCue.Match(s);
            if (m.Success) return Clock(m) + (Word(m,"kind") switch {
                "after" => " 후", "for" => " 동안", "every" => "마다", _ => "마다 한 번"
            });
        }
        if (first is "every" or "on") {
            var m = Cycle.Match(s);
            if (m.Success) {
                string n = Word(m,"n") switch {
                    "first" => "한", "second" => "두", "third" => "세", "fourth" => "네", "fifth" => "다섯", _ => G(m,"n")
                };
                string k = Word(m,"event");
                string act = First(k) switch { "melee" => "근접 공격 ", "magic" => "마법 공격 ", "ranged" => "원거리 공격 ", "critical" => "치명타 ", _ => "" };
                string ending = k[(k.LastIndexOf(' ') + 1)..] switch {
                    "hit" => "적중할 때마다", "kill" => "처치할 때마다", "shot" => "발사할 때마다", "use" => "사용할 때마다",
                    "strike" when act=="치명타 " => "적중할 때마다", _ => act=="" ? "공격할 때마다" : "할 때마다"
                };
                if (ending == "할 때마다") { ending = act.TrimEnd() + ending; act = ""; }
                return (m.Groups["consecutive"].Success ? "연속으로 " : "") + n + (char.IsAsciiDigit(n[0]) || n[0] is '{' or '%' ? "번 " : " 번 ") + act + ending;
            }
        }
        if (s.Contains("stack", CI)) {
            var m = StackCue.Match(s);
            if (m.Success) {
                bool threshold = Word(m,"lead") is "upon reaching" or "when you reach" or "after reaching";
                string n = G(m,"n") + G(m,"plus");
                return threshold ? "중첩 수가 " + n + "에 도달하면" : n + "중첩일 때";
            }
        }
        if (first is not ("if" or "while" or "when" or "once")) return null;
        if (s.AsSpan().IndexOfAny("0123456789{%".AsSpan()) < 0) return null;
        var gate = Crossing.Match(s);
        if (!gate.Success || G(gate,"n").StartsWith('+')) return null;
        var resource = Resource(G(gate,"r"));
        if (gate.Groups["max"].Success && Resource(G(gate,"max")) != resource) return null;
        string cmp = Word(gate,"cmp"), tail = Word(gate,"tail");
        if (cmp != "" && tail != "") return null;
        string op = (cmp != "" ? cmp : tail) switch {
            "below" or "above" when tail!="" => tail == "below" ? " 이하" : " 이상",
            "below" or "under" or "less than" => " 미만", "above" or "over" or "more than" or "greater than" => " 초과",
            "at most" or "no more than" or "at or below" or "lower" or "less" => " 이하",
            "at least" or "no less than" or "at or above" or "more" or "higher" => " 이상",
            "exactly" => "", _ => null
        };
        if (op == null) return null;
        string verb = Word(gate,"verb");
        if ((verb is "rises" && op is " 미만" or " 이하") || (verb is "falls" or "drops" && op is " 초과" or " 이상")) return null;
        string qualifier = gate.Groups["max"].Success ? "최대 " + resource + "의 " : "";
        return Subject(resource) + qualifier + (op == "" ? "정확히 " : "") + G(gate,"n") + op +
            (verb is "drops" or "falls" or "rises" or "goes" ? "이 되면" : "일 때");
    }

    // 빠른 어휘 경계. 일반 대사, 설정 이름, 알 수 없는 문장에 복잡한 구문 분석을 적용하지 않는다.
    static readonly HashSet<string> Leads = new((
        "a absorb absorbs accumulated activate activates add adds after all always an applies apply are arrow arrows at attack " +
        "attacking attacks automatically beam beams before begin boosts briefly bullet bullets can can't cannot " +
        "cause causes chance charge charge: charges charging conserve conserves consume consumes convert converts cooldown cooldown: cost costs critical " +
        "create creates damage dash deal deals debuff decrease decreases defense does doesn't duration duration: during each emit emits " +
        "enemies every fire fires firing for fully gain gains getting gives grant granted grants has have heal " +
        "generate generates healing heals health hits hitting hold holding if ignore ignores immune immunity increase increased increases inflict " +
        "inflicts internal is it jump killing landing laser lasers last lasts launch launches life lose " +
        "kills loses magic mana manually max maximum melee minimum minion missiles moving movement multiplies negates never next no nullifies on once only " +
        "pass passes penetrates pierce pierces press pressing projectile projectiles provide provides ranged receive receives " +
        "recharge recharges recover recovers reduce reduces reflect reflects refresh refreshes regain regains regenerate " +
        "regenerates release releases releasing reloading remove removes restore restores rocket rockets rogue save saves shoot " +
        "shooting shoots shots spend spends stack stacks stacks: star stars start steal steals stopping strikes summon take takes taking target the there " +
        "these they this throw throws total trigger triggers unable unless until upon use uses weapon weapons when whenever while will " +
        "won't you your ").Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
    static readonly Regex Tail = new(@" (?:at|above|while|after|upon|on|if|when|until|unless|before|during|once|per|for each|whenever|every) ",Opt);
    static bool IsCue(string key) => key is "landing" or "when" or "if" or "while" or "on" or "upon" or "before" or "after" or "at" or "during" or "unless" or "until" or "whenever" or "once" or "every" or "taking" or "getting" or "hitting" or "killing" or "stopping" or "releasing" or "each" or "for";
    static string Triggered(string cue, string action) {
        // "Melee attacks inflict X on hit"의 발동 조건은 하나다.
        if (cue == "적중 시") {
            if (action.StartsWith("공격 시 ", StringComparison.Ordinal)) action = action[5..];
            if (action.StartsWith("적중 시 ", StringComparison.Ordinal) || action.StartsWith("치명타 적중 시 ", StringComparison.Ordinal)) return action;
            int attack = action.IndexOf(" 공격 시 ", StringComparison.Ordinal);
            if (attack > 0 && action[..attack].Contains(" 및 ", StringComparison.Ordinal))
                return action[..attack]+" 공격 적중 시 "+action[(attack+6)..];
            int pair = action.IndexOf(" 및 투사체로 ", StringComparison.Ordinal);
            if (pair > 0) return action[..pair] + " 및 투사체 적중 시 " + action[(pair+8)..];
            foreach (string school in AttackClasses) {
                if (action.StartsWith(school + " 공격 시 ", StringComparison.Ordinal)) return school + " 공격 적중 시 " + action[(school.Length+6)..];
                if (action.StartsWith(school + " 공격 적중 시 ", StringComparison.Ordinal)) return action;
            }
        }
        return cue + " " + action;
    }
    static readonly string[] AttackClasses = { "근접", "원거리", "마법", "소환", "로그", "소환수" };
    static readonly HashSet<string> DefiniteSubjects = new((
        "afflicted target enemy extra effectiveness player effect skill buff debuff shield stacks next charge weapon " +
        "projectile projectiles bullet bullets arrow arrows attack attacks shot shots beam beams bolt bolts fireball fireballs " +
        "laser lasers rocket rockets missile missiles spear spears star stars").Split(' '),StringComparer.OrdinalIgnoreCase);
    static string Clause(string s) {
        int wordEnd = s.IndexOf(' ');
        if (wordEnd < 1) return null;
        string word = s[..wordEnd];
        if (!(char.IsAsciiDigit(s[0]) || s[0] is '+' or '{' or '%' || Leads.Contains(word))) return null;
        string first = word.ToLowerInvariant();
        if (first is "the" or "an" or "a" or "these") {
            int next = s.IndexOf(' ', wordEnd + 1);
            if (next < 0) return null;
            var name = s[(wordEnd+1)..next];
            if (!DefiniteSubjects.Contains(name) && !(first=="a" && name.Equals("stack",CI))) return null;
        }
        // Fire Arrow 등의 아이템 이름과 UI 레이블을 명령형 문장으로 오인하지 않는다.
        if (first is "fire" or "use" or "charge" or "release") {
            int secondEnd = s.IndexOf(' ', wordEnd+1);
            if (secondEnd < 0) return null;
            if (char.IsUpper(s[wordEnd+1]) && s[(wordEnd+1)..secondEnd].ToLowerInvariant() is not ("a" or "an" or "the" or "two" or "three" or "four" or "five"))
                return null;
        }
        if (IsCue(first)) {
            int cut = s.IndexOf(", ",StringComparison.Ordinal);
            int colon = s.IndexOf(": ",StringComparison.Ordinal);
            if (colon >= 0 && (cut < 0 || colon < cut)) cut = colon;
            if (cut > 1 && Condition(s[..cut]) is string prefix) {
                string rest = Body(s[(cut+2)..], true);
                return rest == null ? null : Triggered(prefix, rest);
            }
            // 여러 줄 툴팁은 조건절 한 줄만 들어올 수도 있다.
            if (first is "when" or "if" && cut < 0 && ReleaseCue.IsMatch(s)) return Condition(s);
            // 쉼표가 없을 때에도 조건과 술어를 모두 해석한 경우에만 적용한다.
            int index = Math.Min(100, cut > 0 ? cut : s.Length - 1);
            for (int i = s.LastIndexOf(' ', index); i >= 4; i = s.LastIndexOf(' ', i - 1)) {
                if (i > s.Length - 4 || s[i-1] is ',' or ':') continue;
                if (Condition(s[..i]) is string cue && Body(s[(i+1)..], true) is string value) return Triggered(cue, value);
            }
            if (first is not ("releasing" or "every" or "each" or "taking")) return null;
        }
        string result = Body(s, false);
        if (result != null) return result;
        // 숫자가 붙은 반복 간격은 원래 수치 순서를 지킨다.
        foreach (Match split in Tail.Matches(s)) {
            var condition = Condition(s[(split.Index+1)..]);
            if (condition == null) continue;
            string body = s[..split.Index];
            if (Permission.Match(body) is { Success: true } auth && Word(auth,"auth") is "can only" or "may only") {
                string when = condition switch {
                    "낮에는" => "낮에만", "밤에는" => "밤에만", "장착 중에는" => "장착 중에만", "충전 중에는" => "충전 중에만",
                    "완전히 충전되면" or "완전히 충전된 상태에서는" => "완전히 충전된 상태에서만",
                    "공중에서는" => "공중에서만", "지상에서는" => "지상에서만", "전투 중에는" => "전투 중에만", "비전투 중에는" => "비전투 중에만",
                    "이동 중에는" => "이동 중에만", "가만히 서 있으면" => "가만히 서 있을 때만",
                    "체력이 가득 찬 상태에서는" => "체력이 가득 찼을 때만", "마나가 가득 찬 상태에서는" => "마나가 가득 찼을 때만",
                    "재장전 중에는" => "재장전 중에만", "돌진 중에는" => "돌진 중에만", "최대 중첩 상태에서는" => "최대 중첩 상태에서만",
                    _ when condition.EndsWith("일 때", StringComparison.Ordinal) => condition + "만", _ => null
                };
                if (when==null || auth.Groups["mode"].Success || auth.Groups["post"].Success) return null;
                return when+" "+ActionVerb(Word(auth,"act"))+"할 수 있습니다";
            }
            if (Body(body, true) is not string effect) continue;
            if (condition.Contains("마다",StringComparison.Ordinal) && Protected.IsMatch(body) && Protected.IsMatch(condition)) {
                int verb = effect.LastIndexOf(' ');
                if (verb > 0 && effect.EndsWith("다") && !effect.Contains(". ")) {
                    string head = effect[..verb];
                    char end = head[^1];
                    string count = end is '발' or '개' or '}' or '%' || char.IsAsciiDigit(end) ? "씩 " : " ";
                    return head + count + condition + " " + effect[(verb+1)..];
                }
            }
            if (condition.EndsWith("일 때", StringComparison.Ordinal) && Protected.IsMatch(body) && Protected.IsMatch(condition))
                return effect + ". " + condition + " 적용됩니다";
            return Triggered(condition, effect);
        }
        return null;
    }

    const string Mode = @"(?<mode>automatically |manually )?";
    const string School = @"(?:melee|ranged|magic|summon|rogue|critical|minion|projectile)";
    const string Actor = @"(?<actor>(?:your )?(?:" + School + @"(?: and " + School + @")? )?(?:hits|attacks(?: and projectiles)?|strikes|kills)|your projectiles|projectiles|this weapon|this effect|this item|this skill|this ability|you|it)";
    static readonly Regex Proc = Rule(@"(?:(?:(?:" + Actor + @" )?(?:have|has|gain|grants?|give|gives|have got) |there is )(?:an? )?)?(?<rate>" + Number + @"%) chance (?<neg>not )?(?:to|of) (?<what>.+)");
    static readonly Regex StacksEnd = new(@"(?:,? (?:stacking |stacks |can stack )?(?:up to |to a maximum of |capped at |maximum of )(?<count>" + Count + @") (?:times?|stacks?)|,? \((?:max(?:imum)?[: ]*|up to )(?<count>" + Count + @")(?: times?| stacks?)?\))\z", Opt);
    static readonly Regex IntervalEnd = new(@",? (?<link>for|over) " + Time + @"\z", Opt);
    static readonly Regex Delay = Rule(SubjectPrefix + @"(?<can>can |may |will )?(?<only>only )?(?:be )?" + Mode + @"(?<act>triggers?|triggered|activates?|activated|occurs?|procs?|recharges?|regenerates?|used) (?<only>only )?(?<once>once )?(?:every|per) (?:" + Time + @"|(?<singular>tick|second|minute|hour|day))");
    static readonly Regex Cooldown = Rule(SubjectPrefix + @"(?:(?:has|with) (?:an? )?)?(?<qualifier>internal |total )?(?:(?<label>cooldown|duration|charge time|recharge time|activation delay)(?:: | of | is | )" + Time + @"|" + Time + @" (?<qualifier>internal |total )?(?<label>cooldown|duration|charge time|recharge time|activation delay))");
    static readonly Regex Duration = Rule(@"(?<each>each stack |all stacks |the stacks |(?:(?:the |this )?(?:effect|buff|debuff|shield)|it) )?(?:will )?(?:lasts?|persists?) (?:for )?" + Time);
    static readonly Regex ChargeTime = Rule(SubjectPrefix + @"(?:takes?|requires?) " + Time + @" to (?<full>fully )?charge|(?:fully charging|charging) (?:takes|requires) " + Time);
    static readonly Regex StackLimit = Rule(SubjectPrefix + @"(?:can )?stacks? (?<cap>(?:up to|a maximum of|to a maximum of) )?(?<count>" + Count + @") (?:times?|stacks?)|(?:max(?:imum)? stacks?|stack limit):? (?<count>" + Count + @")");
    static readonly Regex NoStack = Rule(SubjectPrefix + @"(?:cannot|can't|do not|does not|doesn't|will not|won't) stack(?<self> with itself)?");
    static readonly Regex StackGrant = Rule(SubjectPrefix + @"(?<op>gain|gains|grants?|gives?|receives?|adds?|loses?|removes?|consumes?|consuming|spends?|clears?) (?<count>all(?: your)?|a|one|two|three|four|five|" + Count + @") (?<extra>additional |extra )?stacks?");
    static string Timing(string s) {
        if (s.Contains("cooldown", CI) || s.Contains("duration", CI) || s.Contains("charge time", CI) || s.Contains("activation delay",CI)) {
            var d = Cooldown.Match(s);
            if (d.Success) {
                string label = Word(d,"label") switch {
                    "duration" => "지속 시간", "charge time" => "충전 시간", "recharge time" => "재충전 시간",
                    "activation delay" => "발동 지연 시간", _ => "재사용 대기시간"
                };
                var q = Word(d,"qualifier") switch { "total "=>"총 ", "internal "=>"내부 ", _=>"" };
                bool caption = s.Contains(':') || d.Groups["time"].Index == 0;
                return caption ? q + label + (s.Contains(':') ? ": " : " ") + Clock(d) : q + Topic(label) + Clock(d) + "입니다";
            }
        }
        if (s.Contains("last", CI) || s.Contains("persist",CI)) {
            var m = Duration.Match(s);
            if (m.Success) {
                string who = Word(m,"each") switch {
                    "each stack " => "각 중첩은 ", "all stacks " => "모든 중첩이 ", "the stacks " => "중첩이 ",
                    "this buff " or "the buff " => "버프가 ", "this debuff " or "the debuff " => "디버프가 ",
                    "this shield " or "the shield " => "보호막이 ", "this effect " or "the effect " => "효과가 ", _ => ""
                };
                return who + Clock(m) + " 동안 지속됩니다";
            }
        }
        if (s.Contains(" every ", CI) || s.Contains(" per ", CI)) {
            var m = Delay.Match(s);
            if (m.Success) {
                bool once = m.Groups["once"].Success;
                string period = Word(m,"singular") switch {
                    "day" => once ? "하루에 " : "매일 ", "hour" => once ? "한 시간에 " : "한 시간마다 ",
                    "minute" => once ? "분당 " : "매분 ", "second" => once ? "초당 " : "매초 ",
                    "tick" => once ? "틱당 " : "틱마다 ", _ => Clock(m) + "마다 "
                };
                bool only = m.Groups["only"].Success;
                if (once) period += only ? "한 번만 " : "한 번 ";
                else if (only) period = period.TrimEnd() + "만 ";
                string action = Word(m,"act") switch {
                    "used" => "사용", "recharge" or "recharges" => "재충전", "regenerate" or "regenerates" => "재생", _ => "발동"
                };
                bool possible = Word(m,"can") is "can " or "may ";
                return period + ModeKo(m) + action + (possible ? "할 수 있습니다" : action=="발동" ? "합니다" : "됩니다");
            }
        }
        if (s.Contains("charg", CI)) {
            var m = ChargeTime.Match(s);
            if (m.Success) return (m.Groups["full"].Success || Starts(s,"fully ") ? "완전히 " : "") + "충전하는 데 " + Clock(m) + " 걸립니다";
        }
        return null;
    }
    static string ModeKo(Match m) => Word(m,"mode").Trim() switch { "automatically" => "자동으로 ", "manually" => "직접 ", _ => "" };
    static string ActorKo(string v) {
        if (v.StartsWith("your ", StringComparison.Ordinal)) v = v[5..];
        if (v is "" or "you" or "it" or "this effect" or "this item" or "this skill" or "this ability") return "";
        if (v == "this weapon") return "이 무기는 ";
        if (v == "projectiles") return "투사체는 ";
        string SchoolName(string raw) => raw switch {
            "magic" => "마법 공격", "melee" => "근접 공격", "ranged" => "원거리 공격", "rogue" => "로그 공격", "summon" => "소환 공격",
            "minion" => "소환수 공격", "projectile" => "투사체", "critical" => "치명타", _ => ""
        };
        string prefix = SchoolName(First(v));
        bool composite = v.EndsWith(" and projectiles", StringComparison.Ordinal);
        if (composite) v = v[..^16];
        int link = v.IndexOf(" and ", StringComparison.Ordinal);
        if (link > 0) prefix += " 및 " + SchoolName(First(v[(link+5)..]));
        if (composite) return (prefix=="" ? "공격" : prefix)+" 및 투사체로 ";
        return v[(v.LastIndexOf(' ')+1)..] switch {
            "kills" => prefix=="" ? "적 처치 시 " : prefix + Particle(prefix, "으로 ", "로 ")+"적 처치 시 ",
            "hits" or "strikes" => (prefix=="" ? "" : prefix+" ") + "적중 시 ",
            _ => (prefix=="" ? "공격" : prefix)+" 시 "
        };
    }
    static string Body(string input, bool conditional, int depth=0) {
        if (input.Length < 3 || depth > 3) return null;
        string s = input;
        if (s.Contains(" chance ",CI)) {
            var p = Proc.Match(s);
            if (p.Success) {
                string body = G(p,"what");
                if (p.Groups["neg"].Success) body = "not " + body;
                var effect = Body(body, true, depth+1);
                return effect == null ? null : ActorKo(Word(p,"actor")) + G(p,"rate") + " 확률로 " + effect;
            }
        }
        if (s.Contains("cooldown",CI) || s.Contains("activation delay",CI) || s.Contains(" every ",CI) || s.Contains(" per ", CI) || s.Contains("last",CI) || s.Contains("persist",CI) ||
            s.Contains("takes ",CI) || s.Contains("requires ",CI) || s.Contains("duration",CI) || s.Contains("charge time",CI)) {
            string clock = Timing(s);
            if (clock != null) return clock;
        }
        string cap = "";
        if (s.Contains("stack", CI)) {
            if (StackLimit.IsMatch(s)) return Stack(s);
            var c = StacksEnd.Match(s);
            if (c.Success && c.Index > 0) {
                var body = s[..c.Index];
                if (c.Value.Contains("stack", CI) || StackGrant.IsMatch(body)) {
                    string count = G(c,"count");
                    cap = ". 최대 " + count + "회까지 중첩됩니다";
                    s = body;
                }
            }
        }
        string duration = "";
        if (s.Contains(" for ", CI) || s.Contains(" over ",CI)) {
            var t = IntervalEnd.Match(s);
            if (t.Success) {
                duration = Clock(t) + (Word(t,"link") == "over" ? "에 걸쳐 " : " 동안 ");
                s = s[..t.Index];
            }
        }
        if (duration.EndsWith("걸쳐 ", StringComparison.Ordinal))
            return cap=="" && (Recover.IsMatch(s) || LifeSteal.IsMatch(s)) ? Recovery(s, duration) : null;
        string rendered = Atom(s, conditional, duration);
        if (rendered != null) return rendered + cap;
        // 두 효과가 지속 시간이나 중첩 한도를 공유하는지 모호한 경우에는 분리하지 않는다.
        if (duration != "" || cap != "" || depth >= 2 || s.Contains(" or ",CI)) return null;
        int cut = s.IndexOf(" and ", CI);
        if (cut < 3 || cut >= s.Length-5 || s.Contains(", and ", CI)) return null;
        string first = s[..cut], next = s[(cut+5)..];
        if (first.Contains(" not ", CI) || first.Contains("cannot", CI) || first.Contains("n't", CI) || Starts(first,"not ")) return null;
        string left = Body(first,conditional,depth+1);
        if (left == null || !left.EndsWith('다')) return null;
        string right = Body(next,true,depth+1);
        if (right == null && (Starts(first,"restore ") || Starts(first,"restores ") || Starts(first,"recover ") || Starts(first,"recovers ")))
            right = Recovery("restore " + next,"");
        if (right == null) return null;
        if (left.EndsWith("합니다", StringComparison.Ordinal)) return left[..^3]+"하고 "+right;
        if (left.EndsWith("됩니다", StringComparison.Ordinal)) return left[..^3]+"되며 "+right;
        if (left.EndsWith("줍니다", StringComparison.Ordinal)) return left[..^3]+"주고 "+right;
        if (left.EndsWith("습니다", StringComparison.Ordinal) && !left.EndsWith("있습니다", StringComparison.Ordinal) && !left.EndsWith("없습니다", StringComparison.Ordinal))
            return left[..^3]+"고 "+right;
        return null;
    }
    static string Stack(string s) {
        var m = StackLimit.Match(s);
        if (m.Success) return (m.Groups["cap"].Success || Starts(s,"max") || Starts(s,"stack limit") ? "최대 " : "") + G(m,"count") + "회 중첩됩니다";
        if (NoStack.Match(s) is { Success: true } noStack)
            return (noStack.Groups["self"].Success ? "같은 효과와 " : "") + "중첩되지 않습니다";
        m = StackGrant.Match(s);
        if (m.Success) {
            string n = G(m,"count");
            bool all = Starts(n,"all");
            string number = all ? "" : char.IsAsciiLetter(n[0]) ? Quantity(n) + " 개" : n + "개";
            string action = Word(m,"op") switch {
                "lose" or "loses" => "잃습니다", "remove" or "removes" or "clear" or "clears" => "제거합니다",
                "consume" or "consumes" or "spend" or "spends" or "consuming" => "소모합니다", "add" or "adds" => "추가합니다", _ => "얻습니다"
            };
            if (all) return action is "얻습니다" or "추가합니다" ? null : "중첩을 모두 " + action;
            return "중첩을 " + number + (m.Groups["extra"].Success ? " 더 " : " ") + action;
        }
        return s.ToLowerInvariant() switch {
            "lose all stacks" or "all stacks are lost" or "all stacks are removed" or "all stacks are cleared" or
            "all stacks are consumed" or "lose all your stacks" => s.Contains("consumed",CI) ? "모든 중첩이 소모됩니다" : "중첩을 모두 잃습니다",
            "lose a stack" or "a stack is lost" or "one stack is lost" => "중첩을 하나 잃습니다",
            "stacks are lost" or "stacks are removed" => "중첩이 사라집니다",
            "stacks decay over time" or "stacks decrease over time" => "시간이 지나면 중첩 수가 감소합니다",
            "refreshes all stacks" or "refresh all stacks" => "모든 중첩을 갱신합니다",
            "stacks are refreshed" or "refresh stacks" => "중첩을 갱신합니다",
            _ => null
        };
    }

    const string Vital = @"(?<kind>max(?:imum)? |missing |lost |current |remaining )?(?<r>" + ResourceName + ")";
    static readonly Regex Recover = Rule(SubjectPrefix + @"(?:will )?(?<v>restore[sd]?|recover[sd]?|recovering|regains?|regenerates?|heals?|healing|restoring|gains?|loses?|consumes?|costs?|uses?|spends?|steals?|absorbs?) (?:you (?:for )?|for )?(?<limit>up to )?" + Amount + @" (?:of (?:your )?)?" + Vital + @"(?: points?)?(?: (?<period>per second|each second|every second|per use|per hit|per enemy hit|per kill|per attack))?");
    static readonly Regex LifeSteal = Rule(SubjectPrefix + @"(?:heals? (?:you )?for|recovers?|restores?|steals?|converts?) (?<n>" + Number + @"%) of (?:the |your )?damage (?:you )?(?:deal|dealt)(?: (?:into|as) (?<r>life|health|mana))?");
    static readonly Regex CancelCost = Rule(SubjectPrefix + @"(?<neg>do not |does not |doesn't |will not |won't |not |never )?(?<verb>consumes?|consuming|uses?|spends?|conserves?|saves?) (?:an? )?(?<obj>ammo|ammunition|arrows?|bullets?|mana|health|life|energy)");
    static readonly Regex Barrier = Rule(SubjectPrefix + @"(?<op>gain|gains|grant|grants|give|gives|receives?|creates?|generate[sd]?) (?:you )?(?:a )?shield(?: (?:(?:that |which )?absorbs?|capable of absorbing|absorbing|that blocks) (?<up>up to )?" + Amount + @" (?:points? of )?(?:incoming )?damage)?");
    static string Recovery(string s, string time) {
        var m = Recover.Match(s);
        if (m.Success) {
            string r = Resource(G(m,"r"));
            string n = G(m,"n");
            string part = Word(m,"kind") switch {
                "max " or "maximum " => "최대 ", "current " => "현재 ", "missing " or "lost " => "잃은 ", "remaining " => "남은 ", _ => ""
            };
            string per = Word(m,"period") switch {
                "per second" or "each second" or "every second" => "초당 ", "per use" => "사용할 때마다 ",
                "per enemy hit" => "적에게 적중할 때마다 ", "per hit" => "적중할 때마다 ", "per kill" => "적을 처치할 때마다 ", "per attack" => "공격할 때마다 ", _ => ""
            };
            string verb = Word(m,"v") switch {
                "lose" or "loses" => "잃습니다", "consume" or "consumes" or "use" or "uses" or "spend" or "spends" or "cost" or "costs" => "소모합니다",
                "steal" or "steals" or "absorb" or "absorbs" => "흡수합니다", "gain" or "gains" => "얻습니다", _ => "회복합니다"
            };
            if (part != "" && !n.EndsWith('%')) return null;
            if (part == "최대 " && verb=="얻습니다" && !s.Contains(" of ", CI)) return null;
            string limit = m.Groups["limit"].Success ? "최대 " : "";
            string amount = n.EndsWith('%') && part != "" ? part + r + "의 " + limit + n + "를 " : Object(part+r) + limit + n + " ";
            if (time != "" && per != "") return time.EndsWith("걸쳐 ") ? null : per + amount + verb + ". 효과는 " + time + "지속됩니다";
            if (time.EndsWith("걸쳐 ") && verb=="얻습니다") return null;
            if (time != "" && part=="") {
                string ending = n.EndsWith('%') ? "를 " : n[^1] switch {
                    '0' or '1' or '3' or '6' or '7' or '8' => "을 ", '2' or '4' or '5' or '9' => "를 ", _ => "만큼 "
                };
                return limit + r + " " + n + ending + time + verb;
            }
            return per + amount + time + verb;
        }
        m = LifeSteal.Match(s);
        if (m.Success) {
            string n = G(m,"n");
            string r = Resource(G(m,"r"));
            if (!m.Groups["r"].Success && (s.Contains("convert",CI) || s.Contains("recover",CI) || s.Contains("restore",CI))) return null;
            return "준 피해의 " + n + "를 " + (r=="마나" ? "마나로 " : "체력으로 ") + time +
                (s.Contains("steal",CI) ? "흡수합니다" : s.Contains("convert",CI) ? "전환합니다" : "회복합니다");
        }
        m = Barrier.Match(s);
        if (m.Success) {
            string what = m.Groups["n"].Success ? "피해를 " + (m.Groups["up"].Success ? "최대 " : "") + G(m,"n") + " 흡수하는 " : "";
            string op = Word(m,"op");
            string verb = Starts(op,"create") || Starts(op,"generate") ? "생성합니다" : "얻습니다";
            if (what=="" || time=="") return time + what + "보호막을 " + verb;
            return what + "보호막을 " + verb + ". 보호막은 " + time + "유지됩니다";
        }
        m = CancelCost.Match(s);
        if (!m.Success) return null;
        string obj = Word(m,"obj") switch {
            "ammo" or "ammunition" => "탄약", "arrow" or "arrows" => "화살", "bullet" or "bullets" => "탄환",
            "mana" => "마나", "energy" => "에너지", _ => "체력"
        };
        bool save = Word(m,"verb") is "save" or "saves" or "conserve" or "conserves";
        if (save && (m.Groups["neg"].Success || obj is "체력" or "에너지")) return null;
        return time + Object(obj) + (m.Groups["neg"].Success || save ? "소모하지 않습니다" : "소모합니다");
    }

    static readonly Regex Immunity = Rule(SubjectPrefix + @"(?<neg>does not |doesn't |do not |will not |cannot |can never |is not |are not |not )?(?:(?:grants?|gains?|provides?|gives?) (?:you )?immunity (?:to|against)|(?:become |are |is )?immune to|immunity to) (?<name>.+)");
    static readonly Regex Inflict = Rule(@"(?:" + Actor + @" )?(?<verb>inflicts?|inflicting|causes?|appl(?:y|ies)|grants?|gives?|receives?|gains?|are inflicted with|is inflicted with) (?:you |the )?(?<name>.+?)(?<type> buff| debuff)?(?: (?:to|on) (?<target>the target|the enemy|enemies|nearby enemies|hit enemies|the attacker|yourself))?");
    static string Buff(string raw) {
        string effect = raw.ToLowerInvariant() switch {
            "stuns" => "기절", "slows" => "둔화", "honey" => "꿀", "silence" => "침묵", "freezing" => "빙결",
            "fire" => "불", "invulnerability" or "invincibility" => "무적", _ => null
        };
        return effect ?? StatTemplates.Terms(raw, true);
    }
    static string Status(string s, string time) {
        var m = s.Contains("immun",CI) ? Immunity.Match(s) : Match.Empty;
        if (m.Success) {
            string what = Buff(G(m,"name"));
            if (what == null) return null;
            string neg = Word(m,"neg");
            bool grant = s.Contains("grant",CI) || s.Contains("give",CI) || s.Contains("provide",CI);
            if (grant) return what + " 면역을 " + time + (neg=="" ? "부여합니다" : neg is "cannot " or "can never " ? "부여할 수 없습니다" : "부여하지 않습니다");
            return what + "에 " + time + (neg=="" ? "면역이 됩니다" : neg is "cannot " or "can never " ? "면역이 될 수 없습니다" : "면역이 없습니다");
        }
        m = Inflict.Match(s);
        if (!m.Success || Buff(G(m,"name")) is not string status) return null;
        string actor = ActorKo(Word(m,"actor"));
        string who = Word(m,"target") switch {
            "the enemy" or "enemies" => "적에게 ", "the target" => "대상에게 ", "nearby enemies" => "주변 적에게 ",
            "hit enemies" => "적중한 적에게 ", "the attacker" => "공격자에게 ", "yourself" => "자신에게 ", _ => ""
        };
        string kind = Word(m,"type") switch { " buff" => " 버프", " debuff" => " 디버프", _ => status.EndsWith("버프") ? "" : " 효과" };
        string verb = Word(m,"verb");
        if (verb is "is inflicted with" or "are inflicted with") {
            if (Word(m,"actor") != "you" || who!="") return null;
            return time=="" ? status + " 상태에 걸립니다" : status + " 상태에 " + time + "걸립니다";
        }
        bool self = verb is "gain" or "gains" or "receive" or "receives" || s.Contains(" you ",CI);
        if (self && who != "") return null;
        return actor + who + Object(status + kind) + time + (self ? "얻습니다" : "부여합니다");
    }

    const string StatName = @"(?<attr>[a-z][a-z '-]{1,62}?)";
    static readonly Regex Bonus = Rule(SubjectPrefix + @"(?:(?<verb>gains?|grants?|gives?|provides?|adds?|receives?) (?:you )?)?(?:an? )?(?<up>up to )?" + Amount + @" (?:(?<change>increased|decreased|reduced|more|less|additional|bonus|extra) )?" + StatName);
    static readonly Regex Change = Rule(SubjectPrefix + @"(?<op>increase[sd]?|reduce[sd]?|decrease[sd]?|lowers?|raises?|boosts?) (?:your )?" + StatName + @" (?<way>by|to) " + Amount + @"(?<multi>x)?");
    static readonly Regex Brief = Rule(@"(?<op>increases?|raises?|reduces?|decreases?|lowers?|boosts?) (?:your )?" + StatName);
    static readonly Regex Changed = Rule(@"(?:your )?" + StatName + @" (?:(?:is|are) )?(?<op>increase[sd]|decrease[sd]|reduce[sd]|lowered|raised|boosted|capped|caps|multiplied) (?<way>by|to|at) " + Amount + @"(?<multi>x)?");
    static readonly Regex Damage = Rule(@"(?<who>you |the target |the enemy |enemies |the player |your attacks |the afflicted |your minions |it |attacks |the projectile |this weapon )?(?:will )?(?<v>deals?|receives?|takes?|dealing|taking|inflicts?|reflects?) (?:an? )?(?:(?<n>" + Number + @"(?:%|x)?)|(?<multi>double|triple|half|twice the)) (?:(?<mod>more|less|extra|reduced|increased|additional|bonus) )?(?<name>(?:[a-z -]{2,32} )?damage)(?: (?<period>per second|each second|per hit))?");
    static readonly Regex NegateDefense = Rule(@"(?:your attacks |attacks |this weapon |the projectile |projectiles )?(?:ignores?|bypasses?|penetrates?) " + Amount + @" (?:points? of )?(?<target>enemy |the enemy's |the target's )?(?<name>defense|defence|armor|armour)");
    static readonly Regex Factor = Rule(@"(?:multiplies (?<name>[a-z- ]{2,40}) by " + Amount + @"x|(?<what>(?:(?:magic|melee|ranged|summon|rogue) )?weapons|attacks|projectiles|your minions) deal " + Amount + @"x damage)");
    static readonly Regex Bounds = Rule(@"(?<lo>minimum|maximum) (?<name>[a-z -]{2,44}) is (?<n>" + Number + @"(?:%|x)?)(?:, (?:and )?(?<hi>minimum|maximum) (?<name2>[a-z -]{2,44}) is (?<n2>" + Number + @"(?:%|x)?))?");
    static string Metric(string raw) {
        string x = raw.ToLowerInvariant();
        return x switch {
            "flat damage" => "고정 피해", "damage" or "damage dealt" => "피해량", "defense" or "defence" => "방어력", "critical strike chance" or "crit chance" => "치명타 확률",
            "critical hit chance" => "치명타 확률", "attack speed" => "공격 속도", "movement speed" => "이동 속도",
            "damage reduction" => "피해 감소율", "damage taken" or "incoming damage" => "받는 피해",
            "beam speed" => "광선 속도", "charge rate" or "charge speed" => "충전 속도", "charge time" => "충전 시간",
            "recharge rate" => "재충전 속도", "recharge time" => "재충전 시간", "cooldown" => "재사용 대기시간",
            "total damage" => "총 피해량", "all damage" => "모든 피해량", "all weapon damage" => "모든 무기 피해량",
            "damage boost" or "damage bonus" or "the extra damage bonus" => "추가 피해량",
            "debuff damage" => "디버프 피해량", "debuff damage increase" => "디버프 피해 증가량",
            "accumulated damage" => "누적 피해량", "minion slot" => "소환수 슬롯", "sentry slot" => "센트리 슬롯",
            "maximum number of minions" or "max number of minions" => "소환수 한도",
            "mana" or "life" or "health" or "hp" or "mp" or "energy" => null,
            _ => StatTemplates.Terms(raw)
        };
    }
    static string Timed(string effect, string time) {
        if (effect == null || time.Length == 0) return effect;
        if (time.EndsWith("걸쳐 ", StringComparison.Ordinal)) return null;
        if (!Protected.IsMatch(effect)) return time + effect;
        if (effect.EndsWith("합니다")) return effect[..^3] + "하며, " + time + "지속됩니다";
        return effect + ". 효과는 " + time + "지속됩니다";
    }
    static string Stats(string s, bool conditional, string time) {
        if (Starts(s,"minimum ") || Starts(s,"maximum ")) {
            var m = Bounds.Match(s);
            if (m.Success && Metric(G(m,"name")) is string attr) {
                static string Bound(string kind, string v) =>
                    (kind=="minimum" ? "최소 " : "최대 ") + (v[^1] is 'x' or 'X' ? v[..^1] + "배" : v);
                string n = Bound(Word(m,"lo"),G(m,"n"));
                if (!m.Groups["hi"].Success) return Timed(Topic(attr)+n+"입니다",time);
                if (Word(m,"lo")==Word(m,"hi") || Word(m,"name")!=Word(m,"name2")) return null;
                return Timed(Topic(attr)+n+", "+Bound(Word(m,"hi"),G(m,"n2"))+"입니다",time);
            }
        }
        if (s.Contains("damage",CI)) {
            var d = Damage.Match(s);
            if (d.Success) {
                string label = Metric(G(d,"name"));
                if (label == null) return null;
                string who = Word(d,"who") switch {
                    "the target " => "대상이 ", "the enemy " or "enemies "=>"적이 ", "the afflicted "=>"효과를 받은 대상이 ",
                    "your minions " => "소환수가 ", "the projectile "=>"투사체가 ", "this weapon "=>"이 무기가 ",
                    "your attacks " or "attacks "=>"공격으로 ", _=>""
                };
                string direction = Word(d,"v") switch { "receive" or "receives" or "take" or "takes" or "taking" => "받는 ", "reflect" or "reflects"=>"반사하는 ", _=>"주는 " };
                string n = G(d,"n");
                string period = Word(d,"period") switch { "per second" or "each second" => "초당 ", "per hit" => "적중할 때마다 ", _ => "" };
                string delta = Word(d,"mod") switch { "less" or "reduced" => "감소", "" => "", _=>"증가" };
                if (delta != "" && n != "" && !n.EndsWith('x') && !n.EndsWith('X'))
                    return Timed(who + direction + Subject(label) + period + n + " " + delta + "합니다",time);
                if (delta != "") return null;
                string value = Word(d,"multi") switch {
                    "double" or "twice the" => "두 배의 ", "triple" => "세 배의 ", "half" => "절반의 ",
                    _ => n.EndsWith('x') || n.EndsWith('X') ? n[..^1]+"배의 " : n + "의 "
                };
                string predicate = direction switch { "받는 "=>"받습니다", "반사하는 "=>"반사합니다", _=>"줍니다" };
                if (label.EndsWith("피해량")) label = label[..^1];
                return Timed(who + period + value + Object(label) + predicate,time);
            }
        }
        if (s.Contains("defen",CI) || s.Contains("armor",CI) || s.Contains("armour",CI)) {
            var m = NegateDefense.Match(s);
            if (m.Success) {
                string target = Word(m,"target") switch { "the target's " => "대상의 ", "" => "", _ => "적의 " };
                return Timed(target + "방어력을 " + G(m,"n") + " 무시합니다", time);
            }
        }
        if (s.Contains("x",CI)) {
            var m = Factor.Match(s);
            if (m.Success) {
                string item = Word(m,"what") switch {
                    "weapons" => "무기 피해량", "magic weapons" => "마법 무기 피해량", "melee weapons" => "근접 무기 피해량",
                    "ranged weapons" => "원거리 무기 피해량", "summon weapons" => "소환 무기 피해량", "rogue weapons" => "로그 무기 피해량",
                    "attacks" => "공격 피해량", "projectiles" => "투사체 피해량", "your minions" => "소환수 피해량", _ => Metric(G(m,"name"))
                };
                if (item != null && !G(m,"n").EndsWith('%')) return Timed(Subject(item) + G(m,"n") + "배가 됩니다", time);
            }
        }
        if (time!="" || conditional) {
            var brief = Brief.Match(s);
            if (brief.Success && Metric(G(brief,"attr")) is string what) {
                string op = Word(brief,"op");
                return Timed(Subject(what)+(op[0] is 'd' or 'l' || Starts(op,"reduc") ? "감소합니다" : "증가합니다"),time);
            }
        }
        var change = Change.Match(s);
        if (!change.Success) change = Changed.Match(s);
        if (change.Success && Metric(G(change,"attr")) is string stat) {
            string op = Word(change,"op");
            string way = Word(change,"way");
            string num = G(change,"n");
            bool multi = change.Groups["multi"].Success;
            if ((num.StartsWith('+') && (Starts(op,"reduc") || Starts(op,"decreas"))) || (multi && num.EndsWith('%'))) return null;
            if (op is "capped" or "caps") return way!="at" ? null : Timed(Topic(stat)+"최대 "+num+(multi?"배":"")+"입니다",time);
            if (op=="multiplied") return !multi || way!="by" ? null : Timed(Subject(stat)+num+"배가 됩니다",time);
            if (way == "at" || (multi && way != "to")) return null;
            string value = way == "to" ? num + (multi ? "배로 " : num[^1] switch {
                '0' or '3' or '6' => "으로 ", '1' or '2' or '4' or '5' or '7' or '8' or '9' or '%' => "로 ", _ => "(으)로 "
            }) : num + " ";
            return Timed(Subject(stat) + value + (op[0] is 'd' or 'l' || Starts(op,"reduc") ? "감소합니다" : "증가합니다"),time);
        }
        var b = Bonus.Match(s);
        if (!b.Success || Metric(G(b,"attr")) is not string term) return null;
        string amount = G(b,"n");
        string action = Word(b,"change") switch { "less" or "decreased" or "reduced" => "감소", "" => "", _ => "증가" };
        bool verb = b.Groups["verb"].Success;
        if (action == "" && !amount.StartsWith('+') && !verb) return null;
        if (action == "감소" && amount.StartsWith('+')) return null;
        if (b.Groups["up"].Success) amount = "최대 " + amount;
        if (!conditional && time=="" && !verb) return term + " " + amount + (action == "" || amount.StartsWith('+') ? "" : " "+action);
        if (action=="") action = "증가";
        return Timed(Subject(term) + amount + " " + action + "합니다",time);
    }

    const string Key = @"(?<key>(?:(?:the )?(?:left|right) mouse button|(?:left|right)[ -]click|the attack button|attack|LMB|RMB|<left>|<right>|\[[a-z0-9_]{1,30}\]|\{[a-z0-9_]{1,30}\}))";
    static readonly Regex Control = Rule(@"(?<op>press|pressing|hold|holding|release|releasing) (?:down )?" + Key + @" (?<stage>early |at full charge |when fully charged |before reaching full charge )?(?:(?:to|will) )?(?<action>.+)|(?<op>hold) to (?<action>.+)");
    static readonly Regex Releasing = Rule(@"(?:(?:then |and )?release(?: it)? to )(?<action>.+)");
    static readonly Regex Permission = Rule(SubjectPrefix + @"(?:(?:becoming|becomes|are|is) )?(?<auth>cannot|can not|can't|can no longer|unable to|can only|may only|do not|does not|doesn't|will not|won't|never|can) " + Mode + @"(?<act>" + FireAction + @")(?<post> automatically| manually)?");
    static readonly Regex State = Rule(SubjectPrefix + @"(?<what>charging|firing|shooting|dashing|jumping|attacking|moving) (?:is|becomes) (?<verb>disabled|enabled|impossible|possible)");
    static readonly Regex PlainAction = Rule(SubjectPrefix + @"(?:will )?" + Mode + @"(?<act>fires?|shoots?|attacks?|dashes|dash|jump|jumps|reloads?|activates?|triggers?|detonates?|explodes?|releases?|recharges?|charges?)(?<post> automatically| manually)?");
    static readonly Regex Charging = Rule(@"(?:charges?|begin charging|start charging|charge up) (?:(?:the|your|this|a) )?(?<kind>shot|weapon|attack|gun|bow|beam|spell|cannon|laser)");
    static string ActionVerb(string en) => en switch {
        "fire" or "fires" or "shoot" or "shoots" or "firing" or "shooting" or "be fired" => "발사",
        "attack" or "attacks" or "attacking" => "공격", "dash" or "dashes" or "dashing" => "돌진",
        "charge" or "charges" or "charging" or "be charged" => "충전", "jump" or "jumps" or "jumping" => "점프",
        "move" or "moving" => "이동", "change weapons" or "switch weapons" => "무기를 교체", "use items" => "아이템을 사용",
        "use this weapon" => "이 무기를 사용", "use this item" => "이 아이템을 사용", "use this ability" => "이 능력을 사용",
        "use" or "be used" => "사용", "reload" or "reloads" => "재장전", "recharge" or "recharges" => "재충전",
        "activate" or "activates" or "be activated" => "활성화", "trigger" or "triggers" or "be triggered" => "발동",
        "release" or "releases" or "be released" => "해제", "detonate" or "detonates" or "explode" or "explodes" => "폭발",
        _ => null
    };
    static string Permit(string s, bool conditional) {
        var m = Permission.Match(s);
        if (m.Success) {
            string action = ActionVerb(Word(m,"act"));
            if (action == null || (m.Groups["mode"].Success && m.Groups["post"].Success)) return null;
            string mode = m.Groups["post"].Success ? (Word(m,"post")==" automatically" ? "자동으로 " : "직접 ") : ModeKo(m);
            string flag = Word(m,"auth");
            if (flag is "can only" or "may only") return null;
            if (flag=="do not" && Starts(s,"do not ")) return null;
            return mode + action + (flag switch {
                "can" => "할 수 있습니다", "cannot" or "can not" or "can't" or "unable to" => "할 수 없습니다",
                "can no longer" => "할 수 없게 됩니다", _ => "하지 않습니다"
            });
        }
        m = State.Match(s);
        if (m.Success) return ActionVerb(Word(m,"what")) + (Word(m,"verb") is "disabled" or "impossible" ? "할 수 없습니다" : "할 수 있습니다");
        m = PlainAction.Match(s);
        if (m.Success && (conditional || m.Groups["post"].Success || m.Groups["mode"].Success)) {
            if (m.Groups["mode"].Success && m.Groups["post"].Success) return null;
            string mode = m.Groups["post"].Success ? (Word(m,"post")==" automatically" ? "자동으로 " : "직접 ") : ModeKo(m);
            string verb = ActionVerb(Word(m,"act"));
            return verb == null ? null : mode + verb + "합니다";
        }
        m = Charging.Match(s);
        if (m.Success) {
            string label = Word(m,"kind") switch {
                "attack" => "공격", "weapon" => "무기", "bow" => "활", "shot" => "탄환", "beam" => "광선",
                "gun" => "총", "spell" => "주문", "cannon" => "대포", "laser" => "레이저", _ => null
            };
            return label == null ? null : Object(label) + (Starts(s,"begin ") || Starts(s,"start ") ? "충전하기 시작합니다" : "충전합니다");
        }
        return null;
    }
    static string Controls(string s) {
        Match m = Control.Match(s);
        if (!m.Success) {
            m = Releasing.Match(s);
            if (!m.Success) return null;
            string single = G(m,"action");
            var result = Permit(single,true) ?? Shot(single);
            return result == null ? null : "버튼을 놓으면 " + result;
        }
        string key = Word(m,"key") switch {
            "left-click" or "left click" or "the left mouse button" or "left mouse button" => "마우스 왼쪽 버튼",
            "right-click" or "right click" or "the right mouse button" or "right mouse button" => "마우스 오른쪽 버튼",
            "the attack button" or "attack" => "공격 버튼", _ => G(m,"key")
        };
        string stage = Word(m,"stage") switch {
            "at full charge " or "when fully charged " => "완전히 충전된 상태에서 ",
            "before reaching full charge " => "완전히 충전되기 전에 ", "early " => "도중에 ", _ => ""
        };
        string input = Word(m,"op") switch {
            "hold" or "holding" => "길게 누르면 ", "press" or "pressing" => "누르면 ", _ => "놓으면 "
        };
        string text = G(m,"action");
        int link = text.IndexOf(", ",StringComparison.Ordinal);
        string a = link < 0 ? text : text[..link];
        string first = Permit(a,true) ?? Shot(a) ?? (a.ToLowerInvariant() switch {
            "cancels the charge" or "cancel the charge" => "충전이 취소됩니다",
            "stops charging" or "stop charging" => "충전이 중단됩니다",
            "cancels the attack" or "cancel the attack" => "공격이 취소됩니다", _ => null
        });
        if (first == null) return null;
        string prefix = key=="" ? "" : key[0] is '[' or '{' or '<' ? key+" " : Object(key);
        string output = stage + prefix + input + first;
        if (link < 0) return output;
        var follow = Releasing.Match(text[(link+2)..]);
        if (!follow.Success || input != "길게 누르면 ") return null;
        string second = Permit(G(follow,"action"), true) ?? Shot(G(follow,"action"));
        if (second == null) return null;
        return output.EndsWith("합니다") ? output[..^3] + "하고, 놓으면 " + second : output + ". 버튼을 놓으면 " + second;
    }
    const string BodyName = @"(?:arrows?|bullets?|shots?|bolts?|beams?|lasers?|projectiles?|attacks?|fireballs?|rockets?|missiles?|spears?|stars?|it|they)";
    static readonly Regex Through = Rule(@"(?:(?:a |an |the |this |your |these )?(?<what>" + BodyName + @") )?(?<can>can )?(?:pierces?|penetrates?|pass(?:es)? through) (?:through )?(?<limit>up to |at most |a maximum of |at least |a minimum of |only )?(?<n>" + Count + @") (?<extra>additional |more |different )?(?<target>enemies|enemy|foes?|targets?)(?<end> per shot| at once| before disappearing| before exploding| before vanishing)?");
    static readonly Regex Blocked = Rule(@"(?:(?:the |this |these |your )?(?<what>" + BodyName + @") )?(?<neg>does not |do not |doesn't |cannot |can't |will not |won't )?(?:pierces?|penetrates?|pass(?:es)? through) (?<target>walls|tiles|blocks|enemies|targets|enemies and walls)");
    static readonly Regex Fire = Rule(SubjectPrefix + @"(?:will )?" + Mode + @"(?<op>fires?|shoots?|launch(?:es)?|releases?|throws?|emits?|creates?) (?:(?:an?|the) |(?<n>" + Count + @"|two|three|four|five) )?(?<adj>(?:(?:homing|concentrated|piercing|explosive|fiery|powerful|large|small|charged|magic|energy|frozen|poisoned|heat|fire|ice|lightning|weak) ){0,2})(?<obj>" + BodyName + @"|heat beams?|beams? of concentrated heat|shockwaves?|sword beams?|laser beams?|heat rays?|ice shards?|shards?|orbs?|energy blasts?|waves?)(?: (?:that|which) (?<extra>.+))?");
    static string Ammo(string word) => word.TrimEnd('s') switch {
        "bullet" or "shot" => "탄환", "arrow" => "화살", "bolt" => "화살", "attack" => "공격", "beam" => "광선",
        "rocket" => "로켓", "missile" => "미사일", "fireball" => "화염구", "laser" => "레이저", "star" => "별", "projectile" => "투사체",
        "spear" => "창", "beam of concentrated heat" or "beams of concentrated heat" or "heat ray" or "heat beam" => "고열 광선",
        "sword beam" => "검기", "laser beam" => "레이저 광선", "shockwave" => "충격파", "ice shard" => "얼음 파편",
        "shard" => "파편", "orb" => "구체", "wave" => "파동", "energy blast" => "에너지 폭발", _ => null
    };
    static string Pierce(string s) {
        var m = Through.Match(s);
        bool count = m.Success;
        if (!count) m = Blocked.Match(s);
        if (!m.Success) return null;
        var subject = Ammo(Word(m,"what"));
        string topic = subject == null ? "" : Topic(subject);
        string target = Word(m,"target");
        if (!count) {
            string obj = target switch { "walls" => "벽", "blocks" => "블록", "tiles" => "타일", "enemies" => "적", "targets" => "대상", _ => "적과 벽" };
            return topic + Object(obj) + (s.Contains("pass",CI) ? "통과" : "관통") + (m.Groups["neg"].Success ? "하지 못합니다" : "합니다");
        }
        string timing = Word(m,"end") switch {
            " per shot"=>"한 발당 ", " at once"=>"한 번에 ", " before disappearing" or " before vanishing"=>"사라지기 전에 ", " before exploding"=>"폭발하기 전에 ", _=>""
        };
        string limit = Word(m,"limit") switch { "at least " or "a minimum of " => "최소 ", "" or "only " => "", _ => "최대 " };
        string extra = Word(m,"extra");
        string name = Starts(target,"target") ? "개의 " : "명의 ";
        name += (extra=="different " ? "서로 다른 " : "") + (Starts(target,"target") ? "대상" : "적") + (Word(m,"limit")=="only " ? "만 " : "을 ");
        return topic + timing + limit + G(m,"n") + name + (extra is "additional " or "more " ? "추가로 " : "") + (m.Groups["can"].Success ? "관통할 수 있습니다" : "관통합니다");
    }
    static string Shot(string s) {
        var m = Fire.Match(s);
        if (!m.Success || Ammo(Word(m,"obj")) is not string item || item=="공격") return null;
        string mods = Word(m,"adj");
        if (mods == "concentrated heat " && item=="광선") { mods = ""; item = "고열 광선"; }
        if (mods == "concentrated " && item=="고열 광선") mods = "";
        if (mods != "") {
            string name="";
            foreach(string t in mods.Split(' ',StringSplitOptions.RemoveEmptyEntries)) {
                name += t switch {
                    "homing"=>"유도 ", "concentrated"=>"응축된 ", "piercing"=>"관통 ", "explosive"=>"폭발성 ",
                    "fiery" or "fire"=>"화염 ", "powerful"=>"강력한 ", "large"=>"커다란 ", "small"=>"작은 ", "charged"=>"충전된 ",
                    "magic"=>"마법 ", "energy"=>"에너지 ", "frozen"=>"얼어붙은 ", "poisoned"=>"독 ", "heat"=>"고열 ",
                    "ice"=>"얼음 ", "lightning"=>"번개 ", "weak"=>"약한 ", _=>""
                };
            }
            item = name + item;
        }
        string op = Word(m,"op");
        string action = Starts(op,"throw") ? "던집니다" : Starts(op,"creat") ? "생성합니다" : "발사합니다";
        string n = G(m,"n");
        string amount = n=="" ? "" : Quantity(n) + (char.IsAsciiLetter(n[0]) ? " " : "") + (action=="발사합니다" ? "발" : "개") + " ";
        string output = ModeKo(m) + Object(item) + amount + action;
        if (!m.Groups["extra"].Success) return output;
        string extra = G(m,"extra");
        string mod = extra.ToLowerInvariant() switch {
            "explode on impact" or "explodes on impact" => "충돌하면 폭발합니다",
            "ignore gravity" or "ignores gravity" => "중력의 영향을 받지 않습니다",
            "home in on nearby enemies" or "homes in on nearby enemies" => "주변 적을 추적합니다",
            "home in on enemies" or "homes in on enemies" => "적을 추적합니다",
            "pierce infinitely" or "pierces infinitely" => "제한 없이 관통합니다",
            "bounce off walls" or "bounces off walls" => "벽에 튕깁니다", _ => Pierce(extra)
        };
        return mod == null ? null : output + ". " + Topic(item) + mod;
    }

    static readonly Regex PerStack = Rule(@"(?:(?:you )?(?:grants?|gives?|gains?|adds?) )(?<count>a|one|" + Count + @") stacks?(?:, | and )(?:each )?(?:grant(?:s|ing)?|giv(?:e|es|ing)|add(?:s|ing)?|provid(?:e|es|ing)) (?:an? )?(?:additional |extra )?" + Amount + @" (?<metric>[a-z -]{2,44}) (?:per|for each) stack");
    static string Scaling(string s) {
        var m = PerStack.Match(s);
        if (!m.Success || Metric(G(m,"metric")) is not string metric) return null;
        string count = G(m,"count");
        bool word = char.IsAsciiLetter(count[0]);
        return Quantity(count) + (word ? " 번씩 " : "회씩 ") + "중첩되며, 중첩당 " + Subject(metric) + G(m,"n") + "씩 증가합니다";
    }
    static string Atom(string input, bool conditional, string time) {
        if (input.Length < 3) return null;
        string s = input;
        string prior = "";
        if (Starts(s,"briefly ")) {
            if (time!="") return null;
            time="잠시 "; s=s[8..];
        }
        bool next = Starts(s,"your next ") || Starts(s,"the next ") || Starts(s,"next ");
        if (next) {
            string rest = s[(s.IndexOf("next ", CI)+5)..];
            int cut = rest.IndexOf(' ');
            if (cut <= 0) return null;
            prior = First(rest) switch {
                "attack" => "다음 공격은 ", "hit" => "다음 적중 시 ", "shot" => "다음 발사는 ", _ => null
            };
            if (prior == null) return null;
            s=rest[(cut+1)..];
            conditional=true;
        } else if (Starts(s,"each stack ") || Starts(s,"every stack ")) {
            prior="중첩당 "; s=s[(Starts(s,"each ")?11:12)..];
            conditional=true;
        }
        if (s.Length < 3) return null;
        string val = null;
        string stem = First(s);
        bool subject = stem is "you" or "it" or "this" or "the" or "your";
        if (time!="") {
            if (s.Contains("stack",CI) && StackGrant.Match(s) is { Success:true } stack &&
                Word(stack,"op") is "gain" or "gains" or "grant" or "grants" or "give" or "gives" or "receive" or "receives" or "add" or "adds")
                val = Stack(s) is string got ? got + ". 중첩은 " + time + "유지됩니다" : null;
            if (val==null && (Permission.IsMatch(s) || State.IsMatch(s))) val = Timed(Permit(s, conditional),time);
        }
        if (time=="") {
            if (s.Contains("stack", CI)) val = Stack(s) ?? Scaling(s);
            if (val==null && (Starts(s,"release") || Starts(s,"releasing") || Starts(s,"hold") || Starts(s,"press"))) val=Controls(s);
            if (val==null && (s.Contains("pierc",CI) || s.Contains("penetrat",CI) || s.Contains("through",CI))) val=Pierce(s);
            if (val==null && (subject || conditional || stem is "can" or "cannot" or "can't" or "does" or "doesn't" or "do" or "unable" or "won't" or "will" or
                "never" or "automatically" or "manually" or "attacking" or "firing" or "shooting" or "moving" or "jumping" or "dashing" or "charging" or "charge" or "charges" or "begin" or "start" ||
                Ends(s," automatically") || Ends(s," manually"))) val = Permit(s, conditional);
            if (val==null && (subject || stem is "will" or "automatically" or "manually" or "fire" or "fires" or "shoot" or "shoots" or "launch" or "launches" or
                "release" or "releases" or "throw" or "throws" or "emit" or "emits" or "create" or "creates")) val = Shot(s);
            if (val==null && s.Length is >= 11 and <= 52 && char.IsAsciiLetter(s[0])) val = s.ToLowerInvariant() switch {
                "all charge is lost" or "lose all charge" or "lose all your charge" => "충전량을 모두 잃습니다",
                "charging is canceled" or "charging is cancelled" or "the charge is canceled" or "the charge is cancelled" => "충전이 취소됩니다",
                "charging stops" or "charging is interrupted" => "충전이 중단됩니다",
                "negates fall damage" => "낙하 피해를 막습니다", "nullifies defense" => "방어력이 무효화됩니다",
                "ignore defense" or "ignores defense" or "ignore enemy defense" or "ignores enemy defense" => "적의 방어력을 무시합니다",
                "gain immunity" or "grants immunity" => "면역을 얻습니다",
                "cannot critically strike" or "cannot crit" or "cannot deal critical strikes" => "치명타가 발생하지 않습니다",
                "always critically strikes" or "always crits" => "항상 치명타가 발생합니다",
                "critically strike" or "deal a critical strike" or "deal a critical hit" => "치명타가 발생합니다",
                _ => null
            };
        }
        if (val==null && (subject || stem is "do" or "does" or "doesn't" or "will" or "won't" or "not" or "never" or "give" or "gives" or
            "gain" or "gains" or "grant" or "grants" or "create" or "creates" or "generate" or "generates" or "receive" or "receives" or
            "lose" or "loses" or "cost" or "costs" or "steal" or "steals" or "spend" or "spends" or "absorb" or "absorbs" or "use" or "uses" or
            "save" or "saves" or "heal" or "heals" or "healing" || Starts(stem,"re") || Starts(stem,"con"))) val = Recovery(s, time);
        if (val==null) val = Stats(s, conditional, time);
        if (val==null && (subject || stem is "attacks" or "hits" or "strikes" or "kills" or "critical" or "magic" or "ranged" or "melee" or
            "rogue" or "summon" or "minion" or "projectile" or "projectiles" or "gain" or "gains" or "grant" or "grants" or "give" or "gives" or
            "causes" or "cause" or "apply" or "applies" or "receive" or "receives" || Starts(stem,"inflict") || s.Contains("immun",CI))) val = Status(s, time);
        return val == null ? null : prior + val;
    }
}

