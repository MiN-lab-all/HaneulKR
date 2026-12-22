using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// The numbers here are the ten rows trained with the encoder. Never feed
// keys, commands, user chat, file paths or a speaker's saved name to the model.
internal static class KoreanRole
{
    internal const int Generic=0,Effect=1,Name=2,Menu=3,Dialogue=4,Casual=5,Lore=6,Quest=7,Event=8,Commanding=9;
    static Regex Rule(string s)=>new(s,Patterns.Compile|RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    static readonly Regex NameKey=Rule(@"displayname|^(?:npcname|buffname|itemname|projectilename|prefix|mapobject|bestiary_biometext)\.|\.(?:itemname|npcname|projectilename|titlename)$");
    static readonly Regex LoreKey=Rule(@"bestiary|\.lore\b|\.flavo[u]?rtext|\.origins\.|\.legend\.");
    static readonly Regex QuestKey=Rule(@"(?<!\bre)quest|\.objectives?\.|\.mission\b|\.tasks?\.|\.challenges?\b|\.fishing\.caught|\.census|achievements?\.|(?:^|\.)conditions?\.");
    static readonly Regex Person=Rule(@"\b(?:npcchat|dialog(?:ue)?s?|cutscenes?|townnpcmood|talk|dialoguebox|adv|chats?|townnpcs?|conversation|solyn)\b|dialogue|legacydialog|\.chat|\.talk|townnpcmood|greeting|\.taunt|\.dialog|^anglerquestchatter\.");
    // A request about a quest in a dialogue block is speech. A quest title,
    // tracker or menu in the same story is still a label or an objective.
    static readonly Regex Spoken=Rule(@"\.(?:npcchat|dialogues?|cutscenes?|chats?|talk|townnpcmood|conversation|dialog|greetings?)\.|\.line[0-9]+$|^anglerquestchatter\.");
    static readonly Regex Objective=Rule(@"\.(?:[a-z0-9_]*(?:objective|description|summary|title|reward|tooltip|button|tracker|category|label|condition)[a-z0-9_]*|tasks?)(?:$|\.)");
    static readonly Regex Noble=Rule(@"ancient|deity|threat|tyrant|overlord|empress|yharim|calamitas|\.boss|\.taunt|\.draedon|\.shenyo\.");
    static readonly Regex Familiar=Rule(@"angler|pirate|child|kid|nymph|goblin|bandit|dryad|victortalk|zombie|rogue|demolitionist|brimstonewitch|forestspirit|prankster|\.(?:angry|tease)$");
    static readonly Regex Interface=Rule(@"config|settings|\.gui\.|\.ui\.|options|keybind|\.button|\.label|menu|tmodloader\.|^ui\.|interface|\.hotkey|^gameui\.|\.filters?\.");
    static readonly Regex Mechanics=Rule(@"\.buffs?\.|\.items\.|\.effects?\.|\.modifiers?\.|\.stats?\.|tooltip|effectdesc|buffdescription|\.armor|ability|passive|skill|damage|\.shpcmodules|\.godsmith|projectiles?|oncooldown|^armor(?:set)?bonus");
    static readonly Regex Events=Rule(@"\.event|\.message|\.status|\.announce|death|\.warning|^legacymisc|\.broadcast|\.spawn|\.despawn|\.notifications?\.|\.kill|\.alert|\.battle");
    static readonly Regex Combat=Rule(@"\b(?:damage|critical strike|enemies|pierc\w*|cooldown|knockback|mana|movement speed|defense|projectiles?|attack speed|life regen\w*|stacks?)\b");
    internal static int Classify(string key,string source)
    {
        if(NameKey.IsMatch(key))return Name;
        if(LoreKey.IsMatch(key))return Lore;
        if(QuestKey.IsMatch(key) && (!Spoken.IsMatch(key) || Objective.IsMatch(key) || !Person.IsMatch(key)))return Quest;
        if(Person.IsMatch(key))return Noble.IsMatch(key)?Commanding:Familiar.IsMatch(key)?Casual:Dialogue;
        if(Interface.IsMatch(key))return Menu;
        if(Mechanics.IsMatch(key))return Effect;
        if(Events.IsMatch(key))return Event;
        return Combat.IsMatch(source)?Effect:Generic;
    }
}

