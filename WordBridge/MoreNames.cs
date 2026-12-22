using System;
using System.Collections.Generic;
namespace WordBridge;
internal static class MoreNames{
    // Only used by GameTerms for keys that explicitly identify a displayed name.
    const string Mods=@"Thornweaver=가시술사|Grovetender=숲지기|Sunlit=햇살이 비치는|Drifting=떠도는|Bamboo=대나무|Brass=황동|Finch=되새|Battle Axe=전투도끼|Silence=침묵|Moonlit=달빛이 비치는|Starlit=별빛이 비치는|Clouded=흐린|Vampiric=흡혈의|Vital=생명의|Plagued=역병에 물든|Fungal=곰팡이|Symbiote=공생체|Alchemical=연금술의|Marble=대리석|Accursed=저주받은|Stormy=폭풍의|Flooded=물에 잠긴|Silencing=침묵의|Aureate=황금빛|Trapped=함정이 설치된|Sunken=가라앉은|Fragrant=향기로운|Haunted=귀신 들린|Resilient=불굴의|Spiteful=악의에 찬|Hollowed=속이 빈|Radiating=빛나는|Sealed=봉인된|Charged=충전된|Overcharged=과충전된|Fallen=타락한|Fleshy=살점|Frosted=서리 낀|Shimmering=반짝이는|Weathered=풍화된|Smoldering=그을린|Withering=시들어 가는|Gleaming=번쩍이는|Burnished=윤이 나는|Molten=녹아내린|Scorched=불에 탄|Encrusted=뒤덮인|Tainted=오염된|Sanguine=핏빛|Seething=들끓는|Scarlet=진홍색|Cobalt=코발트|Floral=꽃무늬|Prismatic=오색|Ceremonial=의식용|Unbreakable=부서지지 않는|Jade=비취|Abyssal=심연의|Ethereal=천상의|Spectral=유령의|Blighted=역병에 걸린|Parasitic=기생|Ghoulish=섬뜩한|Aggressive=공격적인|Hurried=성급한|Viral=바이러스|Suspicious Looking=수상해 보이는|Feral=야성의|Spiked=가시 돋친|Celestial=천상의|Gilded=금빛|Frigid=혹한의|Haunting=섬뜩한|Sanctified=신성한|Abandoned=버려진|Forsaken=버림받은|Enchanted=마법에 걸린|Fractured=금이 간|Corroded=부식된|Frostbound=서리에 묶인|Cursed=저주받은|Rusty=녹슨|Heavy=무거운|Faded=빛바랜|Forgotten=잊힌|Sunless=해가 들지 않는|Crescent=초승달|Twilight=황혼|Crystalline=결정질|Volcanic=화산의|Worn=낡은|Sacred=성스러운|Stolen=도난당한|Quiver=화살통|Arrowhead=화살촉|Bandolier=탄띠|Sash=허리띠|Tunic=상의|Bangle=팔찌|Striders=각반|Gauntlets=건틀릿|Stompers=장화|Piercer=관통자|Cutter=절단기|Diver=잠수부|Gardener=정원사|Decanter=술병|Plush=봉제 인형|Plushie=봉제 인형|Satchel=가방|Chronicle=연대기|Locket=로켓 목걸이|Sickle=낫|Sentry=센트리|Sentry Staff=센트리 지팡이|Sigil=인장|Condenser=응축기|Signet=인장|Gong=징|Keepsake=기념품|Vial=약병|Trinket=장신구|Caster=시전자|Sheath=칼집|Warhorn=전쟁 나팔|War Hammer=전쟁망치|Harpoon=작살|Hornet=말벌|Geode=정동석|Talisman=부적|Totem=토템|Cask=술통|Ripper=절단기|Footprints=발자국|Rifle=소총|Greatbow=대궁|Handgun=권총|Greatsword=대검|Shortsword=단검|Sabre=세이버|Shortbow=단궁|Javelin=투창|Longbow=장궁|Chakram=차크람|Blaster=블래스터|Wisp=도깨비불|Cloak=망토|Burst=폭발|Bloom=꽃|Barrage=탄막|Bombardment=폭격|Downpour=폭우|Raindrop=빗방울|Shard=파편|Shield=방패|Stardust=별의 먼지|Moondust=달가루|Plank=널빤지|Lattice=격자|Sprout=새싹|Cocoon=고치|Battery=전지|Potion=물약|Infusion=주입액|Syringe=주사기|Scale=비늘|Scales=비늘|Torch=횃불|Pylon=파일런|Backpack=배낭|Door=문|Trapdoor=지하문|Coral=산호|Vessel=그릇|Seashell=조개껍데기|Starfish=불가사리|Barnacle=따개비|Reef=산호초|Moss=이끼|Anemone=말미잘|Slime=슬라임|Geyser=간헐천|Thorns=가시|Raven=까마귀|Hawk=매|Lantern=등불|Scourge=재앙|Traveler=여행자|Miner=광부|Prisoner=죄수|Captain=선장|Watchman=파수꾼|Librarian=사서|Herald=전령|Sentinel=파수꾼|Oracle=예언자|Devourer=포식자|Behemoth=거수|Tyrant=폭군|Serpent=뱀|Great=위대한|Mist=안개|Haze=아지랑이|Winter=겨울|Fate=운명|Wrath=분노|Gaze=시선|Greed=탐욕|Ocean=바다|Vexation=고뇌|Evasion=회피|Illusion=환영|Constellation=별자리|Shroud=장막|Helix=나선|Rejuvenation=회복|Disruption=교란|Amplifier=증폭기|Emitter=방출기|Armor-piercing=철갑|Pressurized=고압|Searing=작열하는|Frozen=얼어붙은|Electrical=전기|Telekinetic=염동력|Mended=수선한|Illustrious=찬란한|Inescapable=피할 수 없는|Northern=북방의|Southern=남방의|Distant=머나먼|Stealthy=은밀한|Vehement=격렬한|Hypercharged=초고압|Deepsea=심해|Slithering=기어 다니는|Midnight=한밤의|Ash Cloud=잿구름|Sunbeam=햇살|Blossoming=꽃피는";
    internal static void Extend(Dictionary<string,string> words, Dictionary<string,string> prefix,Dictionary<string,string> suffix){
        bool noun=false;
        foreach(string e in Mods.Split('|')){
            int sep=e.IndexOf('=');
            string name=e[..sep],value=e[(sep+1)..];
            if(name=="Quiver")noun=true;
            if(name=="Armor-piercing")noun=false;
            if(!words.TryGetValue(name,out var result))result=value;
            if(noun){words.TryAdd(name,result);suffix.TryAdd(name,result);}
            else prefix.TryAdd(name,value);
        }
    }
    internal static string Possession(string s){
        if(s.Length>62||s.Length<5)return null;
        var split=s.IndexOf("'s ",StringComparison.Ordinal);
        if(split<0)split=s.IndexOf("’s ",StringComparison.Ordinal);
        if(split<2)return null;
        var tail=GameTerms.Component(s[(split+3)..]);
        string head=s[..split] switch{"Thornweaver"=>"가시술사","Grovetender"=>"숲지기","Winter"=>"겨울","Fate"=>"운명",_=>GameTerms.Component(s[..split])};
        if(head==null || tail==null)return null;
        return head+(head.EndsWith("의",StringComparison.Ordinal)?" ":"의 ")+tail;
    }
}