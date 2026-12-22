using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace WordBridge;

// Only classify complete phrases. A missed token should defer to the model, never guess a word inside a sentence.
// Order in the compact glossary: English, Korean, Japanese, Spanish, Chinese, French, German, Russian, Portuguese, Italian, Polish.
internal static class Lexicon
{
    private static readonly Dictionary<string,string[]> Terms = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string,string> Heads = new(StringComparer.Ordinal);
    private static readonly Dictionary<string,string> Modifiers = new(StringComparer.Ordinal);
    private static readonly Dictionary<string,string> UI = new(StringComparer.OrdinalIgnoreCase);
    private const string Number = @"(?:[+-]?\d+(?:[.,]\d+)?|\{[0-9]+(?::[A-Za-z0-9.]+)?\})";
    private static readonly RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | Patterns.Compile;
    private static readonly Regex DPS = new(@"^(Heat|Sickness|Water|Cold|Typeless|All types) - ("+Number+@") DPS$",Opt);
    private static readonly Regex DataLog = new(@"^Data Log #[0-9]{1,3}(?:,[0-9]{3})*$",Opt);
    private static readonly Regex Stat = new(@"^(" + Number + @"%?) (increased|reduced|decreased) ([a-z ]{2,58})$",Opt);
    private static readonly Regex Gain = new(@"^(increases|reduces|decreases) (?:your )?([a-z ]{2,58}) by ("+Number+@"%?)$",Opt);
    private static readonly Regex Numeric = new(@"^(?:(Default(?: is|:)|Flight time:|Horizontal speed:|Launch velocity:|Acceleration multiplier:|Permanently increases maximum life by|Can store up to|Uses|Upgrades storage unit to) )?("+Number+@"%?)(?: (second cooldown|minute cooldown|second total cooldown|chance to not consume ammo|chance not to consume ammo|chance to save ammo|items|more defense|less defense|health per second|minion slots?|capacity|defense|damage|mana|melee damage|magic damage|summon damage|ranged damage))?$", Opt);

    static Lexicon()
    {
        foreach(var line in Glossary.Split('\n',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            var fields=line.Split('|');
            if(fields.Length==11) Terms[fields[0]]=fields;
        }
        foreach(var pair in Terms) {
            if(pair.Key is "Load" or "Reload" or "Play" or "Craft" or "Save" or "Close" or "Search" or "Cancel" or "Back" or "Help" or "Off" or "On" or "No" or "Yes" or "Apply" or "Quit" or "Delete" or "Enable" or "Disable")continue;
            Heads[pair.Key]=pair.Value[1];
        }
        Fill(Heads,Nouns);
        Fill(Modifiers,Attributes);
        Fill(UI,Labels);
        Fill(Heads,Bosses);
        Fill(Modifiers,Bosses);
        foreach(var key in new[]{"Devourer of Gods","Dragonfolly","Hive Mind","Old Duke","Perforators","Plaguebringer Goliath","Slime God","Keeper","Warden","Avatar of Emptiness"}) {
            if(Heads.TryGetValue(key,out var translated))Modifiers["The "+key]=Heads["The "+key]=translated;
        }
    }
    private static void Fill(Dictionary<string,string> table,string rows) {
        foreach(var row in rows.Split(new[]{'\n','|'},StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)){
            int k=row.IndexOf('=');
            if(k>0 && k<row.Length-1) table[row[..k]]=row[(k+1)..];
        }
    }

    internal static string Translate(string text,string lang)
    {
        int column=lang switch { "ko"=>1,"ja"=>2,"es"=>3,"zh"=>4,"fr"=>5,"de"=>6,"ru"=>7,"pt"=>8,"it"=>9,"pl"=>10,_=>0 };
        if(column==0 || string.IsNullOrWhiteSpace(text) || text.Length>1500)return null;
        if(!text.Contains('\n'))return One(text,column);
        var sb=new StringBuilder(text.Length);
        bool changed=false;
        foreach(var line in text.Split('\n')) {
            if(string.IsNullOrWhiteSpace(line))sb.Append(line);
            else {
                var t=One(line,column);
                if(t==null)return null;
                sb.Append(t); changed=true;
            }
            sb.Append('\n');
        }
        return changed?sb.ToString(0,sb.Length-1):null;
    }

    private static string One(string line,int column)
    {
        string core=line.Trim();
        if(core.Length==0 || core.Length>180)return null;
        int prefix=0, suffix=0;
        // Honor only well-formed whole-line item and color wrappers, leaving the markers untouched.
        if(core.StartsWith("[c/",StringComparison.Ordinal) && core.EndsWith(']') && core.IndexOf(']')==core.Length-1) {
            var colon=core.IndexOf(':');
            if(colon<4 || colon>20 || colon+2>=core.Length)return null;
            prefix=colon+1; suffix=1;
        } else if(core.StartsWith("[i:",StringComparison.Ordinal)) {
            int end=core.IndexOf(']');
            if(end<4 || end>=core.Length-1)return null;
            prefix=end+1;
        }
        var middle=core[prefix..(core.Length-suffix)];
        string plain=middle.Trim();
        if(plain.Length==0)return null;
        string result=Word(plain,column);
        if(result==null && plain.EndsWith('.') && plain.Length>1) {
            string r=Word(plain[..^1],column);
            if(r!=null)result=r+".";
        }
        if(result==null)return null;
        if(plain.Length==line.Length)return result;
        int start=line.Length-line.TrimStart().Length + prefix+middle.Length-middle.TrimStart().Length;
        return line[..start]+result+line[(start+plain.Length)..];
    }

    private static string Word(string s,int col)
    {
        s=s switch { "Singleplayer" or "Single Player"=>"Single Player","Multi Player"=>"Multiplayer","Save & Exit"=>"Save and Exit","Host and Play"=>"Host & Play","Right-click to open"=>"Right click to open",_=>s };
        if(Terms.TryGetValue(s,out var term))return term[col];
        if(col==1 && UI.TryGetValue(s,out var label))return label;
        if(s.Length>1 && (char.IsDigit(s[0]) || s[0]=='{' || s[0]=='+' || s[0]=='-')) {
            var stat=Stat.Match(s);
            if(stat.Success) return Metric(stat.Groups[3].Value,stat.Groups[1].Value,stat.Groups[2].Value.StartsWith("inc",StringComparison.OrdinalIgnoreCase),col);
        }
        if(s.Contains(" by ",StringComparison.OrdinalIgnoreCase)){
            var gain=Gain.Match(s);
            if(gain.Success) {
                var key=gain.Groups[2].Value;
                if(key.Equals("max number of minions",StringComparison.OrdinalIgnoreCase))key="Minion Slots";
                if(key.Equals("max number of sentries",StringComparison.OrdinalIgnoreCase))key="Sentry Slots";
                return Metric(key,gain.Groups[3].Value,gain.Groups[1].Value.StartsWith("inc",StringComparison.OrdinalIgnoreCase),col);
            }
        }
        if(col!=1)return null;
        if(s.StartsWith("Data Log #",StringComparison.Ordinal) && DataLog.IsMatch(s))return "데이터 기록 "+s[9..];
        if(s.EndsWith(" DPS",StringComparison.Ordinal)){
            var dps=DPS.Match(s);
            if(dps.Success) {
                var type=dps.Groups[1].Value;
                if(type.Equals("Water",StringComparison.OrdinalIgnoreCase))return "물 - 초당 피해 "+dps.Groups[2].Value;
                if(UI.TryGetValue(type,out var damageType))return damageType+" - 초당 피해 "+dps.Groups[2].Value;
            }
        }
        if(s.EndsWith(')') && s.Length<100) {
            int open=s.IndexOf(" (",StringComparison.Ordinal);
            if(open>0 && s[..open] is "Treasure Bag" or "Music Box" && open+3<s.Length){
                var title=s[(open+2)..^1];
                var head=Compound(s[..open],0);
                var tail=Compound(title,0);
                if(head!=null && tail!=null)return head+" ("+tail+")";
            }
        }
        if(s.AsSpan().IndexOfAny("0123456789{".AsSpan())>=0) {
            var m=Numeric.Match(s);
            if(m.Success) {
                string n=m.Groups[2].Value;
                return (m.Groups[1].Value.ToLowerInvariant(),m.Groups[3].Value.ToLowerInvariant()) switch {
                    ("default is" or "default:","")=>"기본값: "+n,
                    ("flight time:","")=>"비행 시간: "+n,
                    ("horizontal speed:","")=>"수평 속도: "+n,
                    ("launch velocity:","")=>"발사 속도: "+n,
                    ("acceleration multiplier:","")=>"가속도 배율: "+n,
                    ("permanently increases maximum life by","")=>"최대 체력이 영구적으로 "+n+" 증가합니다",
                    ("can store up to","items")=>"아이템을 최대 "+n+"개까지 보관할 수 있습니다",
                    ("uses","minion slot" or "minion slots")=>"소환수 슬롯 "+n+"칸 사용",
                    ("upgrades storage unit to","capacity")=>"저장 장치의 용량을 "+n+"칸으로 업그레이드합니다",
                    ("","second cooldown")=>"재사용 대기시간 "+n+"초",
                    ("","second total cooldown")=>"총 재사용 대기시간 "+n+"초",
                    ("","minute cooldown")=>"재사용 대기시간 "+n+"분",
                    ("","chance to not consume ammo" or "chance not to consume ammo" or "chance to save ammo")=>n+" 확률로 탄약을 소모하지 않습니다",
                    ("","more defense")=>"방어력 "+n+" 증가",
                    ("","less defense")=>"방어력 "+n+" 감소",
                    ("","health per second")=>"초당 체력 "+n,
                    ("","items")=>"아이템 "+n+"개",
                    ("","defense" or "damage" or "mana" or "melee damage" or "magic damage" or "summon damage" or "ranged damage")=>Terms[m.Groups[3].Value][1]+" "+n,
                    _=>null
                };
            }
        }
        if(s.Length>75 || !char.IsAsciiLetterUpper(s[0]) || s.Contains('[') || s.Contains('{'))return null;
        // An item name is accepted only when both the qualifier and the head are known.
        return Compound(s,0) ?? Compound(System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s),0);
    }

    private static string Compound(string s,int depth)
    {
        if(Heads.TryGetValue(s,out var whole))return whole;
        if(depth>=3)return null;
        var space=s.IndexOf(' ');
        if(space<1||space>=s.Length-1)return null;
        int end=s.Length;
        for(int n=0;n<5;n++) {
            end=s.LastIndexOf(' ',end-1);
            if(end<=0 || end==s.Length-1)break;
            if(Modifiers.TryGetValue(s[..end],out var prefix)){
                var tail=Compound(s[(end+1)..],depth+1);
                if(tail!=null)return prefix+" "+tail;
            }
        }
        return null;
    }

    private static string Metric(string key,string number,bool gain,int column)
    {
        string normalized=key.ToLowerInvariant();
        if(normalized is not ("damage" or "damage reduction" or "defense" or "movement speed" or "attack speed" or "armor penetration" or "knockback" or "life" or "mana" or "life regeneration" or "mana regeneration" or "max life" or "max mana" or "minion slots" or "sentry slots" or "fishing power" or "cooldown" or "mana usage" or "mana cost" or "attack range" or "maximum life" or "maximum mana" or "health" or "maximum health" or "max health" or "life regen" or "mana regen" or "speed" or "damage taken" or "damage multiplier" or "spawn rate" or "max minions" or "flight time")
            && !normalized.EndsWith(" damage",StringComparison.Ordinal)
            && !normalized.EndsWith(" speed",StringComparison.Ordinal)
            && !normalized.EndsWith(" chance",StringComparison.Ordinal)
            && !normalized.EndsWith(" power",StringComparison.Ordinal))return null;
        string metric;
        if(Terms.TryGetValue(key,out var row))metric=row[column];
        else if(column==1 && UI.TryGetValue(key,out var label))metric=label;
        else return null;
        if(metric=="받는 피해 감소율")metric="피해 감소율";
        return column switch {
            1=>metric+" "+number+(gain?" 증가":" 감소"),
            2=>metric+" "+number+(gain?"増加":"減少"),
            3=>metric+(gain?" (aumento: ":" (reducción: ")+number+")",
            4=>metric+(gain?"提高":"降低")+number,
            5=>metric+(gain?" en hausse de ":" en baisse de ")+number,
            6=>metric+(gain?" erhöht um ":" verringert um ")+number,
            7=>metric+(gain?" (повышение на ":" (снижение на ")+number+")",
            8=>metric+(gain?" (aumento de ":" (redução de ")+number+")",
            9=>metric+(gain?" in aumento di ":" in calo di ")+number,
            10=>metric+(gain?" (wzrost o ":" (spadek o ")+number+")",
            _=>null
        };
    }

    private const string Glossary=@"Enabled|켜짐|有効|Activado|已启用|Activé|Aktiviert|Включено|Ativado|Attivo|Włączone
Disabled|꺼짐|無効|Desactivado|已禁用|Désactivé|Deaktiviert|Отключено|Desativado|Disattivato|Wyłączone
On|켜기|オン|Sí|开|Oui|An|Вкл.|Ligado|Sì|Wł.
Off|끄기|オフ|No|关|Non|Aus|Выкл.|Desligado|No|Wył.
Yes|예|はい|Sí|是|Oui|Ja|Да|Sim|Sì|Tak
No|아니요|いいえ|No|否|Non|Nein|Нет|Não|No|Nie
All|전체|すべて|Todo|全部|Tout|Alle|Все|Tudo|Tutto|Wszystkie
None|없음|なし|Ninguno|无|Aucun|Keine|Нет|Nenhum|Nessuno|Brak
Default|기본값|初期設定|Predeterminado|默认|Par défaut|Standard|По умолчанию|Padrão|Predefinito|Domyślne
Settings|설정|設定|Ajustes|设置|Paramètres|Einstellungen|Настройки|Configurações|Impostazioni|Ustawienia
Config|설정|設定|Configuración|设置|Configuration|Einstellungen|Настройки|Configuração|Configurazione|Konfiguracja
Client Config|클라이언트 설정|クライアント設定|Configuración del cliente|客户端设置|Paramètres du client|Client-Einstellungen|Настройки клиента|Configurações do cliente|Impostazioni client|Ustawienia klienta
Server Config|서버 설정|サーバー設定|Configuración del servidor|服务器设置|Paramètres du serveur|Server-Einstellungen|Настройки сервера|Configurações do servidor|Impostazioni server|Ustawienia serwera
User Interface|사용자 인터페이스|ユーザーインターフェース|Interfaz|用户界面|Interface|Benutzeroberfläche|Интерфейс|Interface|Interfaccia|Interfejs użytkownika
Close|닫기|閉じる|Cerrar|关闭|Fermer|Schließen|Закрыть|Fechar|Chiudi|Zamknij
Back|뒤로|戻る|Volver|返回|Retour|Zurück|Назад|Voltar|Indietro|Wstecz
Cancel|취소|キャンセル|Cancelar|取消|Annuler|Abbrechen|Отмена|Cancelar|Annulla|Anuluj
Save|저장|保存|Guardar|保存|Enregistrer|Speichern|Сохранить|Salvar|Salva|Zapisz
Reset|초기화|リセット|Restablecer|重置|Réinitialiser|Zurücksetzen|Сбросить|Redefinir|Ripristina|Przywróć domyślne
Search|검색|検索|Buscar|搜索|Rechercher|Suchen|Поиск|Pesquisar|Cerca|Szukaj
Help|도움말|ヘルプ|Ayuda|帮助|Aide|Hilfe|Справка|Ajuda|Aiuto|Pomoc
Inventory|소지품|持ち物|Inventario|物品栏|Inventaire|Inventar|Инвентарь|Inventário|Inventario|Ekwipunek
Recipes|조합법|レシピ|Recetas|配方|Recettes|Rezepte|Рецепты|Receitas|Ricette|Receptury
Craft|제작|作る|Fabricar|制作|Fabriquer|Herstellen|Создать|Criar|Crea|Wytwórz
Items|아이템|アイテム|Objetos|物品|Objets|Gegenstände|Предметы|Itens|Oggetti|Przedmioty
Bestiary|생물 도감|生物図鑑|Bestiario|生物图鉴|Bestiaire|Bestiarium|Бестиарий|Bestiário|Bestiario|Bestiariusz
Weapons|무기|武器|Armas|武器|Armes|Waffen|Оружие|Armas|Armi|Broń
Accessories|장신구|アクセサリー|Accesorios|饰品|Accessoires|Accessoires|Аксессуары|Acessórios|Accessori|Akcesoria
Armor|방어구|防具|Armadura|盔甲|Armure|Rüstung|Броня|Armadura|Armatura|Pancerz
Materials|재료|素材|Materiales|材料|Matériaux|Materialien|Материалы|Materiais|Materiali|Materiały
Tools|도구|道具|Herramientas|工具|Outils|Werkzeuge|Инструменты|Ferramentas|Strumenti|Narzędzia
Ammo|탄약|弾薬|Munición|弹药|Munitions|Munition|Боеприпасы|Munição|Munizioni|Amunicja
Melee|근접|近接|Cuerpo a cuerpo|近战|Corps à corps|Nahkampf|Ближний бой|Corpo a corpo|Mischia|Walka wręcz
Ranged|원거리|遠距離|A distancia|远程|À distance|Fernkampf|Дальний бой|À distância|A distanza|Walka dystansowa
Magic|마법|魔法|Magia|魔法|Magie|Magie|Магия|Magia|Magia|Magia
Summon|소환|召喚|Invocación|召唤|Invocation|Beschwörung|Призыв|Invocação|Evocazione|Przywoływanie
Damage|피해|ダメージ|Daño|伤害|Dégâts|Schaden|Урон|Dano|Danno|Obrażenia
Melee Damage|근접 피해|近接ダメージ|Daño cuerpo a cuerpo|近战伤害|Dégâts de mêlée|Nahkampfschaden|Урон в ближнем бою|Dano corpo a corpo|Danno da mischia|Obrażenia w walce wręcz
Ranged Damage|원거리 피해|遠距離ダメージ|Daño a distancia|远程伤害|Dégâts à distance|Fernkampfschaden|Дальний урон|Dano à distância|Danno a distanza|Obrażenia dystansowe
Magic Damage|마법 피해|魔法ダメージ|Daño mágico|魔法伤害|Dégâts magiques|Magieschaden|Магический урон|Dano mágico|Danno magico|Obrażenia magiczne
Summon Damage|소환 피해|召喚ダメージ|Daño de invocación|召唤伤害|Dégâts d’invocation|Beschwörungsschaden|Урон призывателей|Dano de invocação|Danno da evocazione|Obrażenia przywołanych stworzeń
Critical Strike Chance|치명타 확률|クリティカル率|Probabilidad de golpe crítico|暴击率|Chance de coup critique|Kritische Trefferchance|Шанс критического удара|Chance de acerto crítico|Probabilità di colpo critico|Szansa na trafienie krytyczne
Defense|방어력|防御力|Defensa|防御力|Défense|Verteidigung|Защита|Defesa|Difesa|Obrona
Damage Reduction|받는 피해 감소율|ダメージ軽減率|Reducción de daño|伤害减免|Réduction des dégâts|Schadensreduktion|Снижение урона|Redução de dano|Riduzione del danno|Redukcja obrażeń
Movement Speed|이동 속도|移動速度|Velocidad de movimiento|移动速度|Vitesse de déplacement|Bewegungsgeschwindigkeit|Скорость передвижения|Velocidade de movimento|Velocità di movimento|Prędkość ruchu
Attack Speed|공격 속도|攻撃速度|Velocidad de ataque|攻击速度|Vitesse d’attaque|Angriffsgeschwindigkeit|Скорость атаки|Velocidade de ataque|Velocità di attacco|Szybkość ataku
Armor Penetration|방어구 관통력|防御貫通|Penetración de armadura|护甲穿透|Pénétration d’armure|Rüstungsdurchdringung|Пробивание брони|Penetração de armadura|Penetrazione armatura|Przebicie pancerza
Knockback|넉백|ノックバック|Retroceso|击退|Recul|Rückstoß|Отбрасывание|Recuo|Contraccolpo|Odrzut
Life|체력|ライフ|Vida|生命值|Vie|Leben|Жизнь|Vida|Vita|Zdrowie
Mana|마나|マナ|Maná|魔力|Mana|Mana|Мана|Mana|Mana|Mana
Life Regeneration|체력 재생|ライフ回復|Regeneración de vida|生命再生|Régénération de vie|Lebensregeneration|Регенерация здоровья|Regeneração de vida|Rigenerazione della vita|Regeneracja zdrowia
Mana Regeneration|마나 재생|マナ回復|Regeneración de maná|魔力再生|Régénération de mana|Manaregeneration|Регенерация маны|Regeneração de mana|Rigenerazione del mana|Regeneracja many
Max Life|최대 체력|最大ライフ|Vida máxima|最大生命值|Vie maximale|Maximales Leben|Максимум здоровья|Vida máxima|Vita massima|Maksymalne zdrowie
Max Mana|최대 마나|最大マナ|Maná máximo|最大魔力|Mana maximal|Maximales Mana|Максимум маны|Mana máxima|Mana massimo|Maksymalna mana
Minion Slots|소환수 슬롯|召喚枠|Espacios de esbirros|仆从栏位|Emplacements de sbires|Dienerplätze|Ячейки прислужников|Espaços de lacaios|Slot servitori|Miejsca na sługi
Sentry Slots|센트리 슬롯|セントリー枠|Espacios de centinelas|哨兵栏位|Emplacements de sentinelles|Wachpostenplätze|Ячейки часовых|Espaços de sentinelas|Slot sentinelle|Miejsca na wieżyczki
Fishing Power|낚시 위력|釣りパワー|Poder de pesca|渔力|Puissance de pêche|Angelkraft|Сила рыбалки|Poder de pesca|Potenza di pesca|Moc wędkarska
Cooldown|재사용 대기시간|クールダウン|Tiempo de recarga|冷却时间|Temps de recharge|Abklingzeit|Перезарядка|Tempo de recarga|Tempo di recupero|Czas odnowienia
Explosion|폭발|爆発|Explosión|爆炸|Explosion|Explosion|Взрыв|Explosão|Esplosione|Eksplozja
Fireball|화염구|火の玉|Bola de fuego|火球|Boule de feu|Feuerball|Огненный шар|Bola de fogo|Palla di fuoco|Kula ognia
Banner|현수막|旗|Estandarte|旗帜|Bannière|Banner|Знамя|Estandarte|Stendardo|Sztandar
Water|물|水|Agua|水|Eau|Wasser|Вода|Água|Acqua|Woda
Fire|불|火|Fuego|火|Feu|Feuer|Огонь|Fogo|Fuoco|Ogień
Ice|얼음|氷|Hielo|冰|Glace|Eis|Лёд|Gelo|Ghiaccio|Lód
Star|별|星|Estrella|星星|Étoile|Stern|Звезда|Estrela|Stella|Gwiazda
Lightning|번개|雷|Rayo|闪电|Foudre|Blitz|Молния|Raio|Fulmine|Błyskawica
Chest|상자|宝箱|Cofre|宝箱|Coffre|Truhe|Сундук|Baú|Forziere|Skrzynia
Sword|검|剣|Espada|剑|Épée|Schwert|Меч|Espada|Spada|Miecz
Arrow|화살|矢|Flecha|箭|Flèche|Pfeil|Стрела|Flecha|Freccia|Strzała
Bow|활|弓|Arco|弓|Arc|Bogen|Лук|Arco|Arco|Łuk
Staff|지팡이|杖|Bastón|法杖|Bâton|Stab|Посох|Cajado|Bastone|Kostur
Shield|방패|盾|Escudo|盾牌|Bouclier|Schild|Щит|Escudo|Scudo|Tarcza
Helmet|투구|兜|Casco|头盔|Casque|Helm|Шлем|Elmo|Elmo|Hełm
Platform|플랫폼|足場|Plataforma|平台|Plateforme|Plattform|Платформа|Plataforma|Piattaforma|Platforma
Right click to open|우클릭하여 열기|右クリックで開く|Clic derecho para abrir|右键打开|Clic droit pour ouvrir|Rechtsklick zum Öffnen|ПКМ, чтобы открыть|Clique direito para abrir|Clic destro per aprire|Kliknij prawym przyciskiem, aby otworzyć
Not consumable|소모되지 않음|消費しない|No se consume|不会消耗|Non consommable|Wird nicht verbraucht|Не расходуется|Não é consumido|Non si consuma|Nie zużywa się
Load|불러오기|読み込む|Cargar|加载|Charger|Laden|Загрузить|Carregar|Carica|Wczytaj
Reload|다시 불러오기|再読み込み|Recargar|重新加载|Recharger|Neu laden|Перезагрузить|Recarregar|Ricarica|Wczytaj ponownie
Menu|메뉴|メニュー|Menú|菜单|Menu|Menü|Меню|Menu|Menu|Menu
Main Menu|메인 메뉴|メインメニュー|Menú principal|主菜单|Menu principal|Hauptmenü|Главное меню|Menu principal|Menu principale|Menu główne
Single Player|싱글플레이|シングルプレイ|Un jugador|单人游戏|Solo|Einzelspieler|Одиночная игра|Um jogador|Giocatore singolo|Jeden gracz
Multiplayer|멀티플레이|マルチプレイ|Multijugador|多人游戏|Multijoueur|Mehrspieler|Сетевая игра|Multijogador|Multigiocatore|Wielu graczy
Mods|모드|Mod|Mods|模组|Mods|Mods|Моды|Mods|Mod|Mody
Mod Browser|모드 찾아보기|Modブラウザー|Explorador de mods|模组浏览器|Navigateur de mods|Mod-Browser|Браузер модов|Navegador de mods|Browser delle mod|Przeglądarka modów
Mod Sources|모드 소스|Modソース|Código de mods|模组源码|Sources des mods|Mod-Quellcode|Исходный код модов|Código dos mods|Sorgenti delle mod|Źródła modów
Manage Mods|모드 관리|Modの管理|Gestionar mods|管理模组|Gérer les mods|Mods verwalten|Управление модами|Gerenciar mods|Gestisci mod|Zarządzaj modami
Reload Mods|모드 다시 불러오기|Modを再読み込み|Recargar mods|重新加载模组|Recharger les mods|Mods neu laden|Перезагрузить моды|Recarregar mods|Ricarica mod|Wczytaj mody ponownie
Workshop|창작마당|ワークショップ|Workshop|创意工坊|Workshop|Workshop|Мастерская|Oficina|Workshop|Warsztat
Achievements|도전 과제|実績|Logros|成就|Succès|Errungenschaften|Достижения|Conquistas|Obiettivi|Osiągnięcia
Credits|제작진|スタッフ|Créditos|制作人员|Crédits|Mitwirkende|Авторы|Créditos|Riconoscimenti|Twórcy
Exit|종료|終了|Salir|退出|Quitter|Beenden|Выйти|Sair|Esci|Wyjdź
Quit|종료|終了|Salir|退出|Quitter|Beenden|Выйти|Sair|Esci|Wyjdź
Save and Exit|저장 후 나가기|セーブして終了|Guardar y salir|保存并退出|Sauvegarder et quitter|Speichern und beenden|Сохранить и выйти|Salvar e sair|Salva ed esci|Zapisz i wyjdź
Play|플레이|プレイ|Jugar|开始游戏|Jouer|Spielen|Играть|Jogar|Gioca|Graj
New|새로 만들기|新規作成|Nuevo|新建|Nouveau|Neu|Создать|Novo|Nuovo|Utwórz
Create|만들기|作成|Crear|创建|Créer|Erstellen|Создать|Criar|Crea|Utwórz
Delete|삭제|削除|Eliminar|删除|Supprimer|Löschen|Удалить|Excluir|Elimina|Usuń
Rename|이름 바꾸기|名前を変更|Cambiar nombre|重命名|Renommer|Umbenennen|Переименовать|Renomear|Rinomina|Zmień nazwę
Select Player|캐릭터 선택|キャラクター選択|Elegir personaje|选择角色|Choisir un personnage|Charakter auswählen|Выбор персонажа|Selecionar personagem|Seleziona personaggio|Wybierz postać
Select World|월드 선택|ワールド選択|Elegir mundo|选择世界|Choisir un monde|Welt auswählen|Выбор мира|Selecionar mundo|Seleziona mondo|Wybierz świat
Join via Steam|Steam으로 참가|Steamから参加|Unirse por Steam|通过 Steam 加入|Rejoindre via Steam|Über Steam beitreten|Присоединиться через Steam|Entrar pelo Steam|Unisciti tramite Steam|Dołącz przez Steam
Join via IP|IP로 참가|IPで参加|Unirse por IP|通过 IP 加入|Rejoindre via IP|Über IP beitreten|Присоединиться по IP|Entrar pelo IP|Unisciti tramite IP|Dołącz przez IP
Host & Play|서버 열고 플레이|ホストして遊ぶ|Alojar y jugar|创建并游玩|Héberger et jouer|Hosten und spielen|Создать сервер и играть|Hospedar e jogar|Ospita e gioca|Hostuj i graj
Language|언어|言語|Idioma|语言|Langue|Sprache|Язык|Idioma|Lingua|Język
Interface|인터페이스|インターフェース|Interfaz|界面|Interface|Oberfläche|Интерфейс|Interface|Interfaccia|Interfejs
Video|화면|ビデオ|Vídeo|视频|Vidéo|Grafik|Видео|Vídeo|Video|Wideo
Audio|소리|オーディオ|Audio|音频|Audio|Audio|Звук|Áudio|Audio|Dźwięk
Controls|조작 설정|操作設定|Controles|控制|Commandes|Steuerung|Управление|Controles|Comandi|Sterowanie
Keybindings|키 설정|キー設定|Asignación de teclas|按键绑定|Raccourcis clavier|Tastenbelegung|Назначение клавиш|Atalhos do teclado|Assegnazione tasti|Przypisanie klawiszy
Apply|적용|適用|Aplicar|应用|Appliquer|Anwenden|Применить|Aplicar|Applica|Zastosuj
OK|확인|決定|Aceptar|确定|OK|OK|ОК|OK|OK|OK
Confirm|확인|確認|Confirmar|确认|Confirmer|Bestätigen|Подтвердить|Confirmar|Conferma|Potwierdź
Enable|켜기|有効にする|Activar|启用|Activer|Aktivieren|Включить|Ativar|Attiva|Włącz
Disable|끄기|無効にする|Desactivar|禁用|Désactiver|Deaktivieren|Выключить|Desativar|Disattiva|Wyłącz
Default Settings|기본 설정|初期設定|Ajustes predeterminados|默认设置|Paramètres par défaut|Standardeinstellungen|Настройки по умолчанию|Configurações padrão|Impostazioni predefinite|Ustawienia domyślne
Mod Settings|모드 설정|Mod設定|Ajustes de mods|模组设置|Paramètres des mods|Mod-Einstellungen|Настройки модов|Configurações de mods|Impostazioni mod|Ustawienia modów";
    private const string Nouns=@"Bolt=볼트
Wall=벽면
Proj=투사체
Beam=광선
Mask=가면
Plush=봉제 인형
Blast=폭발
Blade=칼날
Relic=유물
Trophy=전리품
Shard=파편
Laser=레이저
Projectile=투사체
Ball=구체
Orb=구슬
Enchantment=인챈트
Dye=염료
Ray=광선
Shot=탄환
Bullet=총알
Lantern=등불
Door=문
Chip=칩
Bomb=폭탄
Soul=영혼
Marker=표식
Hat=모자
Telegraph=공격 예고
Slash=참격
Candle=양초
Burst=폭발
Cage=우리
Table=탁자
Heart=심장
Spirit=정령
Spike=가시
Potion=물약
Slime=슬라임
Wave=파동
Lamp=램프
Chair=의자
Bench=긴 의자
Work Bench=작업대
Core=핵
Statue=조각상
Ring=반지
Plushie=봉제 인형
Head=머리
Dresser=서랍장
Deathray=죽음의 광선
Brick=벽돌
Cloud=구름
Skull=해골
Light=빛
Candelabra=촛대
Bed=침대
Bubble=거품
Spear=창
Crate=나무 상자
Knife=칼
Sink=개수대
Bathtub=욕조
Chandelier=샹들리에
Scythe=대낫
Barrel=통
Clock=시계
Grandfather Clock=괘종시계
Tombstone=묘비
Arc=전기 아크
Sphere=구체
Leggings=각반
Bookcase=책장
Eye=눈
Hand=손
Shell=껍질
Aura=오라
Missile=미사일
Crystal=수정
Cannon=대포
Pet=펫
Pillar=기둥
Flame=불꽃
Feather=깃털
Drone=드론
Vortex=소용돌이
Wings=날개
Talisman=부적
Helm=투구
Fragment=조각
Flare=섬광
Greaves=각반
Servant=하수인
Spark=불티
Module=모듈
Wand=마법봉
Spawner=생성기
Sofa=소파
Rocket=로켓
Remains=잔해
Hook=갈고리
Energy=에너지
Piano=피아노
Portal=차원문
Breastplate=흉갑
Headstone=묘석
Key=열쇠
Block=블록
Dagger=단검
Turret=포탑
Round=탄환
Mark=표식
Sign=표지판
Minion=소환수
Altar=제단
Balloon=풍선
Rod=막대
Rain=비
Pulse=맥동
Boots=장화
Box=상자
Music Box=뮤직 박스
Bottle=병
Gas=가스
Moon=달
Dash=대시
Hood=두건
Dart=다트
Toilet=변기
Strike=일격
Blueprint=설계도
Debuff=디버프
Lance=랜스
Gate=관문
Machine=기계
Monolith=석탑
Guardian=수호자
Hammer=망치
Mist=안개
Chunk=덩어리
Crown=왕관
Stone=돌
Egg=알
Energizer=에너지 증폭기
Combination=조합
Seal=인장
Nuke=핵폭탄
Flames=화염
Dragon=용
Torch=횃불
Disk=디스크
Ore=광석
Pants=바지
Buff=버프
Ritual=의식
Field=역장
Elemental=정령
Automaton=자동인형
Mine=지뢰
Rift=균열
Stream=물줄기
Bell=종
Obelisk=오벨리스크
Coral=산호
Cog=톱니바퀴
Crab=게
Blaster=블래스터
Plating=장갑판
Bee=벌
Bar=주괴
Figurine=모형
Omen=징조
Gravestone=묘비
Chain=사슬
Squirrel=다람쥐
Fury=분노
Needle=바늘
Rune=룬
Shockwave=충격파
Chestplate=흉갑
Jar=단지
Frame=틀
Tent=텐트
Unit=장치
Serpent=뱀
Cell=세포
Panel=패널
Stinger=독침
Tentacle=촉수
Blood=피
Sludge=오물
Sigil=인장
Whip=채찍
Rock=바위
Bloom=꽃
Butterfly=나비
Bobber=낚시찌
Beacon=신호기
Glob=덩어리
Sapling=묘목
Storm=폭풍
Body=몸통
Seed=씨앗
Arm=팔
Flash=섬광
Scepter=홀
Blossom=꽃
Grenade=수류탄
Kunai=쿠나이
Echo=메아리
Claw=발톱
Pot=항아리
Tome=마법서
Lens=수정체
Chicken=닭
Sickle=낫
Bone=뼈
Meteor=유성
Fountain=분수
Spore=포자
Clone=분신
Pile=더미
Ember=불씨
Barrier=장벽
Mechanism=장치
Seeds=씨앗
Sand=모래
Cross=십자가
Note=쪽지
Item=아이템
Void=공허
God=신
Saw=톱
Flower=꽃
Axe=도끼
Mirror=거울
Generator=발전기
Station=작업대
Pickaxe=곡괭이
Sun=태양
Cleaver=식칼
Comet=혜성
Geyser=간헐천
Jelly=젤리
Spray=분사
Boulder=바위
Icicle=고드름
Thorn=가시
Tail=꼬리
Fist=주먹
Trail=궤적
Gun=총
Gaze=시선
Sentry=센트리
Cloak=망토
Pearl=진주
Abyss=심연
Slab=석판
Dawn=새벽
Eel=뱀장어
Corpse=시체
Matter=물질
Tree=나무
Kit=키트
Urn=항아리
Forge=용광로
Breath=숨결
Petal=꽃잎
Death=죽음
Bat=박쥐
Charm=부적
Blessing=축복
Infection=감염
Crawler=기어다니는 자
Scarf=목도리
Fish=물고기
Dust=가루
Geode=정동석
Alloy=합금
Terminal=단말기
Drill=드릴
Shock=충격
Trap=함정
Envelope=봉투
Pylon=파일런
Bag=가방
Treasure Bag=보물 가방
Effect=효과
Scrap=고철
Glove=장갑
Tooth=이빨
Rifle=소총
Swarm=무리
Earth=대지
Fang=송곳니
Bonus=보너스
Shark=상어
Mushroom=버섯
Trident=삼지창
Reaper=사신
Bead=구슬
Statuette=작은 조각상
Rubble=잔해
Drive=드라이브
Jewel=보석
Idol=우상
Totem=토템
Dummy=허수아비
Wood=나무
Wood Wall=나무 벽면
Stone Wall=돌 벽면
Brick Wall=벽돌 벽면
Log=통나무
Banner=현수막
Floppy Disk=플로피 디스크
Chest of Drawers=서랍장
Guard=경비병
Basket=바구니
Shelf=선반
Bench Seat=긴 의자
Book=책
Vase=꽃병
Candle Holder=촛대
Decoration=장식
Pillar Wall=기둥 벽면
Poster=포스터
Bookshelf=책장
Candleholder=촛대
Water Fountain=분수
Starfish=불가사리
Grappling Hook=갈고리
Fishing Rod=낚싯대
Fishing Pole=낚싯대
Fragment Block=파편 블록
Wing=날개
Backpack=배낭
Coin=동전
Acorn=도토리
Healing Potion=치유 물약
Mana Potion=마나 물약
Heart Crystal=생명 수정
Enchanted Sword=마법의 검
Copper Shortsword=구리 단검
Magic Mirror=마법 거울
Suspicious Looking Eye=수상해 보이는 눈
Life Crystal=생명 수정
Life Fruit=생명 열매
Mana Crystal=마나 수정
Fallen Star=별똥별
Storm Cloud=먹구름
Fire Bolt=화염탄
Ice Bolt=얼음탄
Lightning Bolt=벼락
King Slime=킹 슬라임
Queen Slime=퀸 슬라임
Eye of Cthulhu=크툴루의 눈
Brain of Cthulhu=크툴루의 뇌
Eater of Worlds=세계의 포식자
Skeletron=스켈레트론
Skeletron Prime=스켈레트론 프라임
Queen Bee=여왕벌
Wall of Flesh=살점의 벽
The Twins=쌍둥이
The Destroyer=파괴자
Plantera=플랜테라
Golem=골렘
Moon Lord=달의 군주
Empress of Light=빛의 여제
Duke Fishron=피시론 공작
Goblin=고블린
Skeleton=해골
Zombie=좀비
Demon=악마
Ghost=유령
Fairy=요정
Worm=벌레
Wolf=늑대
Owl=올빼미
Pig=돼지
Rabbit=토끼
Bunny=토끼
Snail=달팽이
Jellyfish=해파리
Seahorse=해마
Sniper=저격수
Warrior=전사
Archer=궁수
Warlock=흑마법사
Mage=마법사
Ranger=레인저
Merchant=상인
Guide=가이드
Wizard=마법사
Nurse=간호사
Summoner=소환사
Storage Heart=저장소 중심부
Storage Unit=저장 장치
Storage Access=저장소 접근 장치
Crafting Access=제작 접근 장치
Remote Storage Access=원격 저장소 접근 장치
Storage Connector=저장소 연결기
Crafting Station=제작대
Crafting Table=제작대
Activity=활동
Storage=저장소
Minion Slot=소환수 슬롯
Sentry Slot=센트리 슬롯
Lightning Arc=번개 줄기
Coal=석탄
Rapid Fire=연속 사격
Rain Cloud=비구름
Eye Fire=눈에서 뿜는 불꽃
Blood Moon=핏빛 달
Blood Stream=핏줄기
Blood Cell=혈구
Blood Shot=혈탄
Blood Thorn=피 가시
Blood Fountain=피의 분수
Blood Crystal=혈정석
Blood Orb=피의 구슬
Flaming Blood=불타는 피
Fire Wall=화염 장벽
Frostbite=동상
Fire Eye=불의 눈
Blood Crawler=피의 거미
Cursed Fire=저주받은 불꽃
Blood Bag=혈액 팩
Light Ray=광선
Ghost Fire=도깨비불
Titan Heart=거인의 심장
Panel Wall=패널 벽면
Plating Wall=장갑판 벽면
Energy Barrier Wall=에너지 장벽 벽면
Sheet Wall=판재 벽면
Sheet=판재
Sheets=판재
Siding=외장재
Siding Wall=외장재 벽면
Droid=드로이드
Acrobatics Pack=곡예 장치
Battery=배터리
Hat & Goggles=모자와 고글
Jacket=재킷
Overalls=멜빵바지
Metal Scrap=금속 고철
Lure=미끼
Labstation=실험대
Panels=패널
Wall Mounted Bulb=벽걸이 전구
Scaffold Kit=비계 키트
Prosthesis=의수
Screwdriver=드라이버
Blunderbuss=나팔총
Controller=제어기
Amplifier=증폭기
Hovercraft=호버크래프트
Rover=탐사차
Screw=나사
Slingshot=새총
Tank=전차
Army=부대
Transmitter=송신기
Keys=열쇠
Control Panel=제어판
Globe=구체
Satchel=가방
Vanilla=기본 게임
Bulk Container Slot=대량 보관함 슬롯
Empty Pin Slot=빈 핀 슬롯
The Penetrator=관통자
Sparkling Love=반짝이는 사랑
The Final Dawn=최후의 여명
Data Logs=데이터 기록
Supreme Witch=대마녀
Acid Rain=산성비
Sunken Sea=가라앉은 바다
Brimstone Crags=유황 암벽
Bio Lab=생물 연구소
Astral Infection=아스트랄 감염지
Underground Astral Infection=지하 아스트랄 감염지
Exo Mechs=엑소 기계 병기
Sandstorm=모래 폭풍
The Corruption=오염지대
The Crimson=진홍지대
The Hallow=신성지대";
    private const string Attributes=@"Tiny=작은|Wulfrum=울프럼
Ancient=고대
Void=공허의
Astral=아스트랄
Blood=피의
Cosmic=우주의
Auric=오릭
Hell=지옥의
Ice=얼음
Soul=영혼의
Brimstone=유황
Profaned=부정한
Holy=신성한
Shadow=그림자
Crystal=수정
Dark=어둠의
Laboratory=연구소
Mini=미니
Spirit=정령의
Golden=황금
Exo=엑소
Omega=오메가
Living=살아 있는
Phantasmal=환영의
Silverwood=은목
Shadestone=그림자돌
Slime=슬라임
Desert=사막의
Blighted=오염된
Frost=서리
Cursed=저주받은
Abyssal=심연의
Plague=역병
Broken=부서진
Bloodstone=혈석
Black=검은
Storm=폭풍의
Lightning=번개
Light=빛의
Star=별의
Giant=거대한
Ashen=잿빛
Frostbite=혹한의
Phantowax=환영 밀랍
Blue=파란
Elder=고대
Baby=아기
Solar=태양의
Red=붉은
Silva=실바
Abyss=심연의
Cyber=사이버
Divine=신성한
Phantom=유령
Marnite=마르나이트
Sea=바다의
Xenomonolith=제노모놀리스
Blazing=불타는
Petrified=석화된
Big=큰
Tesla=테슬라
Crimson=진홍의
Demon=악마의
Plasma=플라스마
Sand=모래
Xenium=제늄
Evergold=영원한 황금
Gold=금
Magic=마법
Old=오래된
Eye=눈
Energy=에너지
Acid=산성
Irradiated=방사능에 오염된
Enchanted=마법이 깃든
Mutant=돌연변이
Monolith=석탑
Nuclear=핵
Otherworldly=이세계의
Dragon=용의
Stellar=별의
Plagued=역병에 걸린
Statigel=스태티젤
Emerald=에메랄드
Potted=화분에 심은
Onyxwood=오닉스목
Electric=전기
Small=작은
Cosmilite=코스밀라이트
Obsidian=흑요석
Snow=눈
Life=생명의
Spore=포자
Rune=룬
Hive=벌집
Lunar=달의
Eternal=영원한
Wind=바람의
Bone=뼈
Nebula=성운
Spectral=유령
Burning=불타는
Aquatic=수중
Toxic=독성
Driftwood=유목
Sparkling=반짝이는
Celestial=천상의
Molten=용암
Water=물
Acidwood=산성목
Hallowed=신성한
True=진정한
Squirrel=다람쥐
Iron=철
Sulphurous=유황
Scorching=작열하는
Prismatic=무지갯빛
Fire=화염
Mana=마나
Deep=깊은
Aged=낡은
Navystone=남청석
Jungle=정글
Elemental=원소
Nature=자연의
Sky=하늘의
Moon=달의
Green=초록색
Skeleton=해골
Mirror=거울
Ink=잉크
Large=대형
Marble=대리석
Templar=성기사
Pink=분홍색
Mushroom=버섯
Champion=챔피언
Lost=잃어버린
Sun=태양의
Ghastly=섬뜩한
Gilded=금박
Daedalus=다이달로스
Calamitas=칼라미타스
Forbidden=금단의
Heart=심장
Shadowflame=그림자불꽃
Skull=해골
Fish=물고기
Vortex=소용돌이
Sandstone=사암
Granite=화강암
Bloody=피 묻은
Frozen=얼어붙은
Leviathan=레비아탄
Chicken=닭
Crab=게
Xenomite=제노마이트
Shadesteel=그림자강철
Cloud=구름
Corrupt=타락한
Death=죽음의
Wooden=나무
Wood=나무
Stardust=별의 먼지
Toy=장난감
Time=시간의
Thermal=열
Sunken=가라앉은
Hanging=매달린
Bunker=벙커
Soulless=영혼 없는
Neutron=중성자
Terra=테라
Brain=뇌
Rainbow=무지개
Ichor=이코르
Sulphuric=황산
Tarragon=타라곤
Fungal=균류
Draedon=드레이돈
Infernal=지옥의
Smooth=매끄러운
Thorn=가시
Floppy=플로피
Scrap=고철
Fake=가짜
Super=슈퍼
Calamity=재앙의
Cactus=선인장
King=왕의
Homing=유도
Fallen=타락한
Flesh=살점
Forgotten=잊힌
Gravity=중력
Purple=보라색
White=흰색
Lab=연구소
Prism=프리즘
Rusty=녹슨
Gel=젤
Night=밤의
Possessed=빙의된
Storage=저장소
Suspicious=수상한
Grave=무덤
Poison=독
Ghost=유령
Coral=산호
Gamma=감마
Diamond=다이아몬드
Starlight=별빛
Great=거대
Clockwork=태엽
Scarlet=진홍빛
Heat=열기
Ruby=루비
Nameless=이름 없는
Radiant=찬란한
Evil=사악한
Space=우주
Rain=비
Chlorophyte=녹조류
Haunted=유령이 깃든
Yellow=노란
Hardened=단단한
Pulse=펄스
Arctic=극지
Glacier=빙하
Magma=마그마
Swarm=군집
Holographic=홀로그램
Mysterious=수수께끼의
War=전쟁의
Flaming=화염
Flame=불꽃
Spider=거미
Lava=용암
Infected=감염된
Laser=레이저
Primordial=태초의
Dead=죽은
Glass=유리
Nova=신성
Piercing=관통
Radioactive=방사성
Fractal=프랙탈
Mechanical=기계
Runic=룬
Endless=끝없는
Titan=거인
Dungeon=던전
Ocean=바다의
Shell=껍질
Bee=벌
Explosive=폭발성
Skeletron=스켈레트론
Rotten=썩은
Supreme=최고의
Topaz=토파즈
Ash=재
Reinforced=강화된
Rusted=녹슨
Onyx=오닉스
Ethereal=천상의
Shattered=산산조각 난
Providence=프로비던스
Yharon=야론
Aerialite=에어리얼라이트
Sacred=성스러운
Amber=호박
Amethyst=자수정
Aqua=물
Dust=먼지
Cavern=동굴
Copper=구리
Silver=은
Silver Wood=은목
Lead=납
Tin=주석
Tungsten=텅스텐
Platinum=백금
Stone=돌
Demonite=데모나이트
Crimtane=크림테인
Mythril=미스릴
Orichalcum=오리칼쿰
Adamantite=아다만타이트
Titanium=티타늄
Cobalt=코발트
Palladium=팔라듐
Ebonwood=흑단목
Pearlwood=진주목
Boreal Wood=한대목
Palm Wood=야자나무
Living Wood=생나무
Spooky=으스스한
Red Brick=붉은 벽돌
Orange=주황색
Gray=회색
Grey=회색
Brown=갈색
Cyan=청록색
Lime=연두색
Teal=청록색
Violet=보랏빛
Greater=대형
Lesser=소형
Strong=강력한
Weak=약한
Heavy=무거운
Rapid=속사
Dense=고밀도
Charged=충전된
Unstable=불안정한
Vertical=수직
Horizontal=수평
King Slime=킹 슬라임
Queen Slime=퀸 슬라임
Queen Bee=여왕벌
Duke Fishron=피시론 공작
Eye of Cthulhu=크툴루의 눈
Brain of Cthulhu=크툴루의 뇌
Eater of Worlds=세계의 포식자
Skeletron Prime=스켈레트론 프라임
Wall of Flesh=살점의 벽
The Twins=쌍둥이
The Destroyer=파괴자
Plantera=플랜테라
Moon Lord=달의 군주
Empress of Light=빛의 여제
Golem=골렘
Kikasa=키카사
Blackhole=블랙홀
Shade=그림자
Stratus=층운
Anodized=양극 산화 처리된
Oni=오니
Tectonic=지각의
Oblivion=망각의
Cinder=잿불
Titan Heart=거인의 심장
Frostbite Wood=혹한목
Ash Wood=잿빛나무
Blood Moon=핏빛 달
Solar Flare=태양 폭발
Ghost Fire=도깨비불
Snowflake=눈송이
Sapphire=사파이어
Magic Storage=매직 스토리지";
    private const string Bosses=@"Abominationn=어보미네이션
Banished Baron=추방당한 남작
Cursed Coffin=저주받은 관
Deviantt=데비언트
Eridanus=에리다누스
Lifelight=생명의 빛
Mutant=돌연변이
Trojan Squirrel=트로이 다람쥐
Anahita=아나히타
Apollo=아폴론
Aquatic Scourge=바다의 재앙
Ares=아레스
Artemis=아르테미스
Astrum Aureus=아스트룸 아우레우스
Astrum Deus=아스트룸 데우스
Brimstone Elemental=유황 정령
Calamitas Clone=칼라미타스의 복제체
Ceaseless Void=끝없는 공허
Crabulon=크래뷸론
Cragmaw Mire=크래그모 마이어
Cryogen=크라이오젠
Desert Scourge=사막의 재앙
Devourer of Gods=신들의 포식자
Dragonfolly=드래곤폴리
Giant Clam=거대 조개
Great Sand Shark=거대 모래상어
Hive Mind=군체 의식
Leviathan=레비아탄
Mauler=마울러
Nuclear Terror=핵의 공포
Old Duke=늙은 공작
Perforator=천공기
Perforators=천공기 무리
Plaguebringer Goliath=역병전차 골리앗
Polterghast=폴터가스트
Profaned Guardian=부정한 수호자
Providence=프로비던스
Providence, the Profaned Goddess=부정한 여신 프로비던스
Ravager=파괴수
Signus=시그너스
Slime God=슬라임 신
Calamitas=칼라미타스
Supreme Cataclysm=대격변
Supreme Catastrophe=대재앙
Thanatos=타나토스
Storm Weaver=폭풍을 엮는 자
Yharon=야론
Meldosaurus=멜도사우루스
Sailfish=돛새치
Astrageldon=아스트라겔돈
Leviathan and Anahita=레비아탄과 아나히타
Supreme Calamitas=대마녀 칼라미타스
Akan Kirves=아칸 키르베스
Erhan=에르한
Fowl Emperor=가금류 황제
Keeper=파수꾼
King Slayer III=킹 슬레이어 III
Nebuleus=네뷸레우스
Omega Cleaver=오메가 클리버
Omega Gigapora=오메가 기가포라
Omega Obliterator=오메가 옵리터레이터
Patient Zero=최초 감염자
Seed of Infection=감염의 씨앗
Ukon Kirves=우콘 키르베스
Basan=바산
Cockatrice=코카트리스
Warden=감시자
Eaglecrest Golem=이글크레스트 골렘
Skull Digger=해골 발굴자
Akka=아카
Ukko=우코
Dylith=딜리스
Alrok=알록
Ancient Automaton=고대 자동인형
Void Ventriloquist=공허의 복화술사
The Fool=광대
Eymen=에이멘
Noza=노자
Omega Slayer=오메가 슬레이어
Obsidian Watcher=흑요석 감시자
Avatar of Emptiness=공허의 화신
Nameless Deity=이름 없는 신
Goozma=구즈마
Void Destroyer=공허의 파괴자
Cruiser=순양함
Nihility Twin=허무의 쌍둥이
Prophet=예언자
Luminaris=루미나리스
Hell Acropolis=지옥의 성채
Apsychos=아프시코스
Sir Nautilus=노틸러스 경
Insurgent=반란군
Menace=위협
Mirage=신기루
Paraffin=파라핀
Seth=세트
Dragon Skull=용의 두개골";
    private const string Labels=@"Recipe=조합법|Recipe List=조합법 목록|Favorite Recipes=즐겨찾기 조합법|Favorited Recipes=즐겨찾기한 조합법|Favorites Window=즐겨찾기 창|Storage Interface=저장소 인터페이스|Crafting Interface=제작 인터페이스|Storage Crafting=저장소 제작|Crafting Menu=제작 메뉴|Recipe Browser=조합법 브라우저|Crafting Recipes=제작 조합법|Item Storage=아이템 보관함|Storage Inventory=저장소 소지품|Chest Inventory=상자 내용물|Character Inventory=캐릭터 소지품|Quest=퀘스트|Quests=퀘스트 목록|Quest Log=퀘스트 기록|Merchant=상인|Item Name=아이템 이름|Recipe Window=조합법 창|Crafting Window=제작 창|Hotbar=단축바|Window=창|Panel=패널|Show=표시|Hide=숨기기|Toggle=전환|List=목록|View=보기|Right-click=우클릭|Left-click=좌클릭|Click here=여기를 클릭|Click to continue=클릭하여 계속|Next Page=다음 페이지|Previous Page=이전 페이지|Small Dragon=작은 용|Tiny Dragon=작은 용|Item=아이템|Healing=치유|Chaos=혼돈|Rage=분노|Wrath=진노|Chest=상자|Door=문|Shop=상점|Safe=금고|Piggy Bank=돼지 저금통|Pouch=주머니|Personal Storage=개인 보관함|Treasure Chest=보물 상자|Ammo Box=탄약 상자|Primary=주요
Main Config=기본 설정
Visual Effects=시각 효과
Normal=보통
Expert=전문가
Master=마스터
Personal Config=개인 설정
Client Settings=클라이언트 설정
Server Settings=서버 설정
Default Settings=기본 설정
Mod Settings=모드 설정
Misc=기타
Miscellaneous=기타
Other=기타
General=일반
Enable=켜기
Disable=끄기
Active=활성
Inactive=비활성
Idle=대기
Always=항상
Never=사용 안 함
Always On=항상 켜기
Always Off=항상 끄기
Hidden=숨김
Hide=숨기기
Show=표시
Random=무작위
Automatic=자동
Manual=수동
Auto=자동
Apply=적용
Accept=수락
OK=확인
Confirm=확인
Next=다음
Previous=이전
Power=전력
No Power=전력 없음
Data=데이터
Name=이름
Time=시간
Value=가치
Amount=수량
Total Defense=총 방어력
Total Damage=총 피해
Scale Background=배경 확대·축소
Cursor Scale=커서 배율
UI Scale=인터페이스 배율
Screenshake Intensity=화면 흔들림 강도
Screen Shake=화면 흔들림
Max Particles=최대 입자 수
Particle Limit=입자 제한
Photosensitivity Mode=광과민성 보호 모드
Flight Time=비행 시간
Horizontal Speed=수평 속도
Acceleration Multiplier=가속도 배율
Launch Velocity=발사 속도
Grapple Range=갈고리 사거리
Attack Range=공격 범위
Attack Damage=공격 피해
Base Damage=기본 피해
Critical Damage=치명타 피해
Critical Chance=치명타 확률
Rogue Damage=로그 피해
Throwing Damage=투척 피해
Ritual Damage=의식 피해
Maximum Life=최대 체력
Maximum Mana=최대 마나
Maximum Health=최대 체력
Max Health=최대 체력
Health=체력
Defense Damage=방어력 손상
Life Regen=체력 재생
Mana Regen=마나 재생
Mana Cost=마나 소모량
Mana Usage=마나 소모량
Movement=이동
Speed=속도
Melee Speed=근접 공격 속도
Mining Speed=채굴 속도
Mining Power=채굴 위력
Melee Critical Strike Chance=근접 치명타 확률
Magic Critical Strike Chance=마법 치명타 확률
Summon Critical Strike Chance=소환 치명타 확률
Ranged Critical Strike Chance=원거리 치명타 확률
Ritual Critical Strike Chance=의식 치명타 확률
Rogue Critical Strike Chance=로그 치명타 확률
Melee and Magic Damage=근접 및 마법 피해
Melee and Ranged Damage=근접 및 원거리 피해
Spawn Rate=생성 빈도
Minion Damage=소환수 피해
Max Minions=최대 소환수 수
Pick Power=곡괭이 위력
Axe Power=도끼 위력
Hammer Power=망치 위력
Pole Power=낚싯대 위력
Bait Power=미끼 위력
Damage Taken=받는 피해
Critical Strike Damage=치명타 피해
Damage Multiplier=피해 배율
All Recipes=모든 조합법
Nearby Chests=주변 상자
No favorited recipes=즐겨찾기에 추가한 조합법이 없습니다
Click to Refresh=클릭하여 새로 고침
Filter by Name=이름으로 필터링
Filter by Tooltip=설명으로 필터링
Mod Filter=모드 필터
Place item here=여기에 아이템 놓기
Show inherited recipes=상속된 조합법 표시
Show unique recipes=고유 조합법 표시
Recipe Order=조합법 순서
Creative Sort=여정 모드 순서
Item ID=아이템 ID
Alphabetical=이름순
Rarity=희귀도
Craftable=제작 가능
Unresearched=미연구
Yoyo=요요
Throwing=투척
Use Ammo Type=사용 탄약 종류
Ammo Type=탄약 종류
Cycle Ammo Types=탄약 종류 전환
Pickaxes=곡괭이
Axes=도끼
Hammers=망치
Armor and Vanity=방어구 및 치장품
Legs=다리
Vanity=치장품
Tile=타일
Tiles=타일
Crafting Stations=제작대
Containers=보관함
Wiring=배선
Statues=조각상
Doors=문
Chairs=의자
Tables=탁자
Light Sources=광원
Torches=횃불
Place Tile=타일 설치
Solid=고체
Background=배경
Walls=벽면
Potions and Food=물약 및 음식
Health Potions=체력 물약
Heal Life=체력 회복
Mana Potions=마나 물약
Heal Mana=마나 회복
Buff Potions=버프 물약
Food=음식
Pets=펫
Light Pets=광원 펫
Mounts=탈것
Carts=광산 수레
Hooks=갈고리
Dyes=염료
Hair Dyes=머리 염료
Boss Summons=보스 소환 아이템
Progression Order=진행 순서
Consumables=소모품
Captured NPC=포획한 NPC
Grab Bags=꾸러미
Fishing Crate (Pre-Hardmode)=낚시 상자 (하드모드 이전)
Fishing Crate (Hardmode)=낚시 상자 (하드모드)
Boss Bag (Pre-Hardmode)=보스 가방 (하드모드 이전)
Boss Bag (Hardmode)=보스 가방 (하드모드)
Expected Value=기대 가치
Fishing=낚시
Poles=낚싯대
Bait=미끼
Bobbers=낚시찌
Quest Fish=퀘스트 물고기
Extractinator=추출기
Close ({0})=닫기 ({0})
Press {0} to toggle={0} 키로 전환
Set hotkey to toggle=전환 단축키 설정
Always show=항상 표시
Show when inventory=소지품을 열 때 표시
Loot=전리품
Recipe added by {0}={0}에서 추가한 조합법
Boss=보스
Bosses=보스
Boss Log=보스 기록
Boss Checklist=보스 목록
Bestiary Entry=생물 도감 항목
Health Bar=체력바
Boss Health Bar=보스 체력바
Boss Rush=보스 러시
Events=이벤트
Music=음악
Coins=동전
Ore=광석
Magic Storage=매직 스토리지
Shop=상점
Deposit All=모두 보관
Quick Stack=빠른 정리
Sort=정렬
Favorite=즐겨찾기
Favorites=즐겨찾기
Crafting=제작
Recipes=조합법
Blocks=블록
Right click to throw!=우클릭하면 던집니다!
Right-click to open=우클릭하여 열기
Right click to open!=우클릭하여 열기!
<right> to open=<right> 눌러 열기
<right> to use=<right> 눌러 사용
Left Click=좌클릭
Right Click=우클릭
Middle Click=휠 클릭
Right-click to open the control panel=우클릭하여 제어판 열기
Default is On=기본값은 켜짐
Default is Off=기본값은 꺼짐
Can be placed=설치 가능
Can be placed in water=물속에 설치 가능
Counts as a water source=수원으로 인정됩니다
Counts as a lava source=용암 공급원으로 인정됩니다
Counts as a honey source=꿀 공급원으로 인정됩니다
Only usable at night=밤에만 사용 가능
Only usable during the day=낮에만 사용 가능
Can be reused infinitely=횟수 제한 없이 재사용 가능
Uses gel for ammo=젤을 탄약으로 사용합니다
Grants immunity to knockback=넉백에 면역이 됩니다
Allows flight and slow fall=비행 및 느린 낙하 가능
Can be extractinated=추출기에 넣을 수 있습니다
Do Not Distribute=배포 금지
Who are you?=누구세요?
I am content.=지금 생활에 만족해요.
I like {NPCName}.={NPCName} 님이 좋아요.
I love {NPCName}.={NPCName} 님이 정말 좋아요.
I dislike {NPCName}.={NPCName} 님은 좀 불편해요.
I hate {NPCName}.={NPCName} 님은 정말 싫어요.
I love {BiomeName}.={BiomeName} 지역이 정말 좋아요.
I like {BiomeName}.={BiomeName} 지역이 좋아요.
I hate {BiomeName}.={BiomeName} 지역이 정말 싫어요.
I am too far from home.=집에서 너무 멀리 왔어요.
I hate not having a home.=집이 없어서 정말 싫어요.
I love having so much space.=이렇게 널찍하니 정말 좋아요.
I dislike how crowded I am.=여긴 사람이 너무 많아서 불편해요.
I hate how crowded I am.=여긴 너무 북적거려서 정말 싫어요.
Power.=힘.
Calamity Config=칼라미티 설정
Calamity Combination=칼라미티 조합
I dislike {BiomeName}.={BiomeName} 지역은 별로예요.
Insufficient energy!=에너지가 부족합니다!
Right Click while holding Shift to cycle through styles=Shift 키를 누른 채 우클릭하면 다음 스타일로 바뀝니다
Right click while the yoyo is out to make it circle around your cursor=요요를 던진 상태에서 우클릭하면 요요가 커서 주위를 맴돕니다
Right click again or let go to return to normal=다시 우클릭하거나 버튼에서 손을 떼면 원래대로 돌아옵니다
Can only use one Crux Card at a time=크럭스 카드는 한 번에 하나만 사용할 수 있습니다
Strike enemies with daggers to build Spirit Level=단검으로 적을 공격하면 영혼 레벨이 상승합니다
Heat=열기
Sickness=질병
Cold=냉기
Typeless=무속성
All types=모든 속성
Other Settings=기타 설정
Mod Configuration=모드 설정
Mod Config=모드 설정
Mod Configs=모드 설정
Configuration=설정
Client Configuration=클라이언트 설정
Server Configuration=서버 설정
Mod Packs=모드 팩
Resource Packs=리소스 팩
Download=다운로드
Open Mods Folder=모드 폴더 열기
Enable All=모두 켜기
Disable All=모두 끄기
Save Changes=변경 사항 저장
Restore Defaults=기본값 복원
Refresh=새로 고침
Reset to Default=기본값으로 초기화
Reset to Defaults=기본값으로 초기화
Update=업데이트
Update All=모두 업데이트
Loading=불러오는 중
Loading...=불러오는 중...
Saving...=저장 중...
Continue=계속
Exit to Main Menu=메인 메뉴로 나가기
Return to Main Menu=메인 메뉴로 돌아가기
Exit Game=게임 종료
Open=열기
Move to Cloud=클라우드로 이동
Move off Cloud=로컬로 이동
Character=캐릭터
World=월드
World Name=월드 이름
Create World=월드 생성
Create Character=캐릭터 생성
Select Character=캐릭터 선택
Journey=여정
Classic=클래식
Hardcore=하드코어
Softcore=소프트코어
Mediumcore=미디엄코어
Difficulty=난이도
Small=소형
Medium=중형
Large=대형
Map=지도
Map Style=지도 스타일
Minimap=미니맵";
}


