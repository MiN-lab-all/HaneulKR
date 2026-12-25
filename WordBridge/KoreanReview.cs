using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
namespace WordBridge;
internal static class KoreanReview {
    static readonly RegexOptions O=RegexOptions.None|RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
    static readonly Regex Equip=new(@"\b(?:health|mana|buffs?|debuffs?|life regen|hits?|minions?|sentries|projectiles?|crit|critical|defense|arrows?|bullets?|melee|ranged|magic|stealth|knockback|weapons?|armor|summons?|enemies|attacks?|damage|amulet|accessor(?:y|ies)|monsters?|cooldown|potion|boss|equipped)\b",O);
    static readonly Regex Neg=new(@"\b(?:no longer|doesn't|does not|won't|will not|cannot|can't|can not|not able to|never|isn't|is not|aren't|are not|don't|do not|not affected by|without consuming|unable to|prevents?)\b",O);
    static readonly Regex NegKo=new(@"않|못|없|안 |금지|불가|아니|아닙|아님|아닌|막|말|피하|방지|금물|차단|무효|해제|제외|무시|면역|비활성|미적용|필요 없이|억제|불능|마세요|제한|무관|지우|안되|안됩|불가능|말아|보호|봉인|중단|하지 마|무소모",O);
    static readonly Regex NoShop=new(@"홈페이지|상품상세|상품 정보|구매 문의|상품 페이지|주문 내역|판매 문의|개인정보 처리|회원 가입|문의하시면|견적서|상담원|상품명|판매가|세금 포함|인기 상품|검색결과|주소창|고객센터|드롭다운 목록을|고객님|머니백|도메인 등록|택배|쇼핑 카트|상품 설명|장바구니|구입 문의|반품|제품 정보|품절입니다|이메일 주소",O);
    static readonly Regex JosaRule=new(@"(?<=[가-힣])(?:은|는|을|를|가|과|와|으로|로)(?=$|[\s,.;!?])",O);
    static readonly Regex Grammar=new(@"(피해|체력|마나|플레이어|상자|소지품|아이템|세트|재료|치명타|장비|대상|투사체|무기|보스|버프|갑옷|방어력|스킬|효과|적중|속도|화염|공격|기력|발사|회복|마법|재사용 대기시간|디버프|기절|확률|시간|넉백|소환수|지팡이|검|타일|제작법|도구|장신구|저장소|센트리)(은|는|을|를|이|가|과|와|으로|로)(?=$|[\s,.;!?])",O);
    static readonly Regex Context=new(@"\b(?:item|items|inventory|chest|recipe|storage|potion|sword|shimmer|blocks?|pickaxe|tiles?|crafting|equip|right.click|left.click)\b",O);
    internal static bool Unsafe(string eng,string ko){
        if(NoShop.IsMatch(ko) || Patterns.IsMatch(ko,@"[\u3400-\u9fff].{0,15}[\u3400-\u9fff]"))return true;
        if(Patterns.IsMatch(eng,@"\b(?:withdraw(?:ing|s)?|retriev(?:e|ing|es)|take out|deposit(?:ing|s)?|transfer(?:ring|s)?|restock|store items?)\b",O) &&
            Patterns.IsMatch(ko,"삭제|파괴|폐기|버리|버립|제거|소모|소멸|철회")&&!Patterns.IsMatch(eng,@"\b(delet\w*|destroy\w*|remove\w*|consume\w*|discard\w*)\b",O))return true;
        if(!Equip.IsMatch(eng)&&!Context.IsMatch(eng))return false;
        if(Neg.IsMatch(eng)&&!NegKo.IsMatch(ko))return true;
        if(eng.Contains('%') && (eng.Contains(" below ",StringComparison.OrdinalIgnoreCase)||eng.Contains(" less than ",StringComparison.OrdinalIgnoreCase))&&
           !Patterns.IsMatch(eng,"above|higher|more|greater|over",O)&&Patterns.IsMatch(ko,"초과|% 이상|%보다 높"))return true;
        if(eng.Contains('%') && Patterns.IsMatch(eng,@"\b(above|more than|greater than)\b",O) && !Patterns.IsMatch(eng,"less|below|under|lower",O) && Patterns.IsMatch(ko,"미만|% 이하|%보다 낮"))return true;
        return false;
    }
    static bool Has(string input,string term)=>input.Contains(term,StringComparison.OrdinalIgnoreCase);
    internal static string Polish(string eng,string ko){
        if(Patterns.IsMatch(eng,@"\b(?:pots?|planters?)\b",O)&&Patterns.IsMatch(eng,@"\b(?:plant\w*|garden\w*|soil|seeds?|sprouts?|watered|grow\w*|flowers?)\b",O)&&!Patterns.IsMatch(eng,@"\b(?:cook\w*|brew\w*|food|soup|kitchen)\b",O))
            ko=ko.Replace("냄비","화분").Replace("솥에","화분에");
        if(Patterns.IsMatch(eng,@"\b(?:does not|do not|cannot|can't|won't|will not|doesn't|don't) stack(?:s)? (?:with|alongside)\b",O))
            ko=ko.Replace("함께 하지 않습니다","중첩되지 않습니다").Replace("함께하지 않습니다","중첩되지 않습니다").Replace("함께 사용할 수 없습니다","중첩되지 않습니다").Replace("함께 사용되지 않습니다","중첩되지 않습니다").Replace("함께 사용하지 않습니다","중첩되지 않습니다").Replace("함께 쌓이지 않습니다","중첩되지 않습니다").Replace("쌓이지 않습니다","중첩되지 않습니다");
        if(Patterns.IsMatch(eng,@"\b(?:fog|mist|haze)\b",O) && Patterns.IsMatch(eng,@"\blift(?:s|ing|ed)?\b",O)){
            ko=ko.Replace("안개가 올라간 것일까","안개가 걷혔나").Replace("안개가 떠오르","안개가 걷히").Replace("안개가 올라갔","안개가 걷혔").Replace("안개를 들어 올렸","안개가 걷혔");
        }
        if(Patterns.IsMatch(eng,@"\bfishing rods?\b",O))ko=ko.Replace("낚시대","낚싯대");
        if(Patterns.IsMatch(eng,@"\bin your wake\b",O))ko=ko.Replace("당신의 각성","지나간 자리");
        if(Has(eng,"chest")&&!Patterns.IsMatch(eng,@"\b(his|your|my|her|their|its) chest\b|\b(chest plate|chest armor|chest pain|heart|body|breast|lung)\b",O))
            ko=ko.Replace("가슴팍","상자").Replace("가슴","상자").Replace("흉부","상자");
        if(Has(eng,"inventory"))ko=ko.Replace("재고 목록","소지품").Replace("재고","소지품").Replace("인벤토리","소지품");
        if(Has(eng,"recipe"))ko=ko.Replace("조리법","제작법").Replace("요리법","제작법").Replace("레시피","제작법");
        if(Has(eng,"item"))ko=ko.Replace("아이 템","아이템").Replace("물품","아이템").Replace("품목","아이템");
        if(Has(eng,"shimmer"))ko=ko.Replace("희미한 빛","쉬머").Replace("희미하게 빛나는 액체","쉬머").Replace("시머","쉬머");
        if(Has(eng,"mana"))ko=ko.Replace("마 나","마나").Replace("마나 비용","마나 소모량").Replace("마나 소비","마나 소모").Replace("마나 원가","마나 소모량");
        if(Has(eng,"debuff"))ko=ko.Replace("디 버프","디버프").Replace("디버핑","디버프").Replace("디버그 효과","디버프 효과");
        if(Has(eng,"drops") && Has(eng,"enemy"))ko=ko.Replace("물방울","드롭 아이템");
        if(Has(eng,"tile"))ko=ko.Replace("타일들","타일").Replace("기와","타일");
        if(Has(eng,"craft"))ko=ko.Replace("공예","제작").Replace("크래프팅","제작");
        if(!Equip.IsMatch(eng))return ko;
        if(Has(eng,"critical")||Has(eng,"crit "))ko=ko.Replace("비판적으로 타격하는","치명타를 가하는").Replace("비판적으로 공격합니다","치명타를 가합니다").Replace("비판적으로 공격하는","치명타를 가하는").Replace("비판적으로 타격할 수 있습니다","치명타를 가할 수 있습니다").Replace("비판적인 파업","치명타").Replace("비판적 파업","치명타").Replace("비판적 타격","치명타").Replace("치명적인 타격","치명타").Replace("크리티컬 히트","치명타").Replace("치명타 확율","치명타 확률").Replace("치명적인 공격 기회","치명타 확률").Replace("치명타 기회","치명타 확률").Replace("중대한 타격","치명타").Replace("치명적인 일격","치명타").Replace("치명타 피해량","치명타 피해");
        if(Has(eng,"life steal"))ko=ko.Replace("생명 도둑","생명력 흡수").Replace("생명력 훔치기","생명력 흡수").Replace("생명 도용","생명력 흡수");
        if(Has(eng,"javelin"))ko=ko.Replace("재블린","투창").Replace("창틀","투창");
        if(Has(eng,"fire"))ko=ko.Replace("발사 될","발사될").Replace("발사 되는","발사되는").Replace("발사 되어","발사되어");
        if(Has(eng,"while"))ko=ko.Replace("하는 동안에 ","하는 동안 ");
        if(Has(eng,"damage"))ko=ko.Replace("당신의 피해량","피해량").Replace("적들에게 피해를","적에게 피해를");
        if(Has(eng,"summon"))ko=ko.Replace("소집","소환").Replace("소환장","소환").Replace("소환하는 사람","소환사");
        if(Has(eng,"minion"))ko=ko.Replace("하수인","소환수").Replace("미니언","소환수").Replace("부하 직원","소환수");
        if(Has(eng,"stealth"))ko=ko.Replace("스텔스","은신").Replace("은신 파업","은신 공격").Replace("은신 스트라이크","은신 공격").Replace("은밀한 공격","은신 공격");
        if(Has(eng,"rogue"))ko=ko.Replace("도적","로그").Replace("불량배","로그").Replace("악당","로그");
        if(Has(eng,"projectile"))ko=ko.Replace("발사체","투사체").Replace("발사물","투사체").Replace("투사 물","투사체");
        if(Has(eng,"defense"))ko=ko.Replace("방어 능력","방어력").Replace("방어력력","방어력").Replace("국방","방어력");
        if(Has(eng,"ranged"))ko=ko.Replace("원거리 공격 무기","원거리 무기").Replace("범위 피해","원거리 피해").Replace("사거리 피해","원거리 피해");
        if(Has(eng,"damage"))ko=ko.Replace("손해","피해").Replace("손상","피해").Replace("데미지","피해").Replace("대미지","피해").Replace("피해를 입힐 수있는","피해를 줄 수 있는").Replace("피해 감소 감소","받는 피해 감소율 하락");
        if(Has(eng,"knockback"))ko=ko.Replace("녹백","넉백").Replace("노크백","넉백").Replace("노크 백","넉백");
        if(Has(eng,"cooldown"))ko=ko.Replace("냉각 시간","재사용 대기시간").Replace("쿨 다운","재사용 대기시간").Replace("쿨다운","재사용 대기시간").Replace("쿨타임","재사용 대기시간");
        if(Has(eng,"life")&&Patterns.IsMatch(eng,@"\d|life (?:regeneration|steal|regen|drain)|maximum life|max life|loses? life",O))ko=ko.Replace("생명력","체력").Replace("생명 점수","체력").Replace("인생","체력").Replace("수명","체력");
        if(Has(eng,"life steal")||Has(eng,"lifesteal")||Has(eng,"life-steal"))ko=ko.Replace("체력 흡수","생명력 흡수").Replace("생명력 훔치기","생명력 흡수");
        if(Has(eng,"hp")&&Patterns.IsMatch(eng,@"\bHP\b",O))ko=ko.Replace("마력","체력");
        if(Has(eng,"mana")&&Has(eng,"regen"))ko=ko.Replace("마나 재생산","마나 재생");
        if(Has(eng,"immune"))ko=ko.Replace("면역력이 있습니다","면역입니다");
        if(Has(eng,"ammo"))ko=ko.Replace("탄약을 소비","탄약을 소모");
        if(Has(eng,"drop")&&Has(eng,"chance"))ko=ko.Replace("떨어질 기회","드롭 확률");
        if(Has(eng,"chance"))ko=ko.Replace("%의 기회","% 확률").Replace("% 기회","% 확률");
        if(Has(eng,"armor"))ko=ko.Replace("갑옷 침투","방어구 관통력").Replace("갑옷 관통력","방어구 관통력");
        if(Has(eng,"sentry"))ko=ko.Replace("보초","센트리").Replace("파수꾼","센트리");
        if(Has(eng,"fire rate"))ko=ko.Replace("화재 속도","발사 속도").Replace("화재 발생률","발사 속도");
        return ko;
    }
    internal static string Josa(string s)=>Grammar.Replace(s,m=>{
        var noun=m.Groups[1].Value;
        int tail=(noun[^1]-'가')%28;
        return noun+(m.Groups[2].Value switch {
            "으로" or "로"=>tail==0||tail==8?"로":"으로","이" or "가"=>tail==0?"가":"이",
            "을" or "를"=>tail==0?"를":"을","은" or "는"=>tail==0?"는":"은",_=>tail==0?"와":"과"});
    });
    internal static string Single(string text) {
        var s=text.TrimEnd('.','!','?',':',',');
        string x=s switch{
           "Huh"=>"응","Okay"=>"알았어","What"=>"뭐","Why"=>"왜","Who"=>"누구","Where"=>"어디","When"=>"언제","Well"=>"글쎄",
           "Run"=>"도망쳐","Help"=>"도와줘","Stop"=>"멈춰","Wait"=>"잠깐","Hey"=>"이봐","Hello"=>"안녕","Hi"=>"안녕",
           "Thanks"=>"고마워","Goodbye"=>"잘 가","Good"=>"좋아","Great"=>"좋아","Sorry"=>"미안","Ouch"=>"아야","Wow"=>"우와",
           "Oh"=>"아","Ah"=>"아","Hmm"=>"흠","Really"=>"정말","Sure"=>"그래","Enough"=>"그만","True"=>"참","False"=>"거짓",
           "Attack"=>"공격","Defend"=>"방어","Success"=>"성공","Completed"=>"완료","Failure"=>"실패","Loading"=>"불러오는 중",
           "Ready"=>"준비 완료","Awaken"=>"각성","Locked"=>"잠김","Unlocked"=>"잠금 해제됨","Unavailable"=>"사용 불가","Invalid"=>"유효하지 않음",
           "Normal"=>"일반","Eternity"=>"영원","Resentful"=>"원한에 찬","Oblatory"=>"봉헌하는","Bloodthirsty"=>"피에 굶주린",
           "Persecuted"=>"박해받는","Ephemeral"=>"덧없는","Traitorous"=>"배신한","Might"=>"힘","Moon"=>"달","Wood"=>"나무",
           "Solutions"=>"용액","Combinations"=>"조합","Edgy"=>"날이 선","Forest"=>"숲","Rain"=>"비","Danger"=>"위험","Return"=>"돌아가기",
           "Sun"=>"태양","Storm"=>"폭풍","Ocean"=>"바다","Water"=>"물","Fire"=>"불","Light"=>"빛","Darkness"=>"어둠",
           "Stun"=>"기절","Unbreakable"=>"파괴 불가","Consumable"=>"소모품","Invisible"=>"투명","Poison"=>"독","Night"=>"밤","Day"=>"낮",_=>null};
        return x==null?null:x+text[s.Length..];
    }
}
